using System.Text;

namespace MultiPresence.Models.DGR
{
    internal static partial class MemoryReader
    {
        private const string ProgressClass = "BCS_PlayerProgressSubsystem";
        private const string MainGameClass = "BCS_MainGameSubsystem";
        private const string SearchModeClass = "BCS_SearchModeSubsystem";
        private const string TitleWorld = "Boot";
        private const int SuperStruct = 0x40;
        private const int ChildProperties = 0x50;
        private const int PropertiesSize = 0x58;
        private const int SubsystemEntry = 0x18;
        private static readonly Dictionary<uint, string> names = new();
        private static readonly Dictionary<(ulong, string), int> fields = new();
        private static ulong worldSlot, namesPool, currentWorld, moduleStart;
        private static uint moduleSize;
        private static int processId, instanceOffset, instanceSubsystems, worldSubsystemsOffset, subsystemMap;
        private static int ruleOffset, levelCountOffset, gameLevelOffset, difficultyOffset;
        private static DateTime nextScan;

        public static void Reset()
        {
            worldSlot = namesPool = currentWorld = moduleStart = 0;
            moduleSize = 0;
            processId = instanceOffset = instanceSubsystems = worldSubsystemsOffset = subsystemMap = 0;
            ruleOffset = levelCountOffset = gameLevelOffset = difficultyOffset = 0;
            nextScan = DateTime.MinValue;
            names.Clear();
            fields.Clear();
        }

        public static GameSnapshot ReadSnapshot()
        {
            ResolveAddresses();
            ulong world = Pointer(worldSlot);
            if (world != currentWorld)
            {
                fields.Clear();
                currentWorld = world;
            }
            if (world == 0 || ClassName(world) != "World") return new GameSnapshot { State = "Loading" };
            if (Name(world) == TitleWorld) return new GameSnapshot();

            int instanceField = Field(world, "OwningGameInstance");
            if (instanceField != instanceOffset) throw Invalid("game instance layout");
            ulong instance = Pointer(world + (ulong)instanceField);
            ulong progress = Subsystem(instance + (ulong)instanceSubsystems, ProgressClass);
            ulong mainGame = Subsystem(world + (ulong)worldSubsystemsOffset, MainGameClass);
            ulong searchMode = Subsystem(world + (ulong)worldSubsystemsOffset, SearchModeClass);
            if (progress == 0 || mainGame == 0 || searchMode == 0) return new GameSnapshot { State = "Loading" };

            var snapshot = ReadProgress(progress);
            if (snapshot == null) return new GameSnapshot { State = "Loading" };
            snapshot = ReadPhase(snapshot, mainGame, searchMode);
            if (Pointer(worldSlot) != world || Pointer(world + (ulong)instanceField) != instance ||
                Subsystem(instance + (ulong)instanceSubsystems, ProgressClass) != progress ||
                Subsystem(world + (ulong)worldSubsystemsOffset, MainGameClass) != mainGame)
            {
                return new GameSnapshot { State = "Loading" };
            }
            return snapshot;
        }

        private static ulong Subsystem(ulong collection, string type)
        {
            ulong map = collection + (ulong)subsystemMap;
            ulong data = Pointer(map);
            int count = Hypervisor.Read<int>(map + 8, true);
            if (data == 0 || count is < 1 or > 512) return 0;
            var entries = Hypervisor.ReadArray(data, count * SubsystemEntry, true);
            for (int i = 0; i < count; i++)
            {
                ulong key = BitConverter.ToUInt64(entries, i * SubsystemEntry);
                ulong value = BitConverter.ToUInt64(entries, i * SubsystemEntry + 8);
                if (key == 0 || value == 0 || (key & 7) != 0 || (value & 7) != 0) continue;
                if (!Hypervisor.TryRead<ulong>(value + 0x10, out var valueClass, true) || valueClass != key) continue;
                if (Name(key) == type) return value;
            }
            return 0;
        }

        private static ulong Pointer(ulong address) => Hypervisor.Read<ulong>(address, true);
        private static int Int(ulong obj, string name)
        {
            int offset = Field(obj, name);
            if (offset == 0) throw Invalid("property " + name);
            return Hypervisor.Read<int>(obj + (ulong)offset, true);
        }

        private static bool Flag(ulong obj, string name)
        {
            int offset = Field(obj, name);
            if (offset == 0) throw Invalid("property " + name);
            return Hypervisor.Read<byte>(obj + (ulong)offset, true) != 0;
        }

        private static string Name(ulong obj) => obj == 0 ? "" : FName(obj + 0x18);
        private static string ClassName(ulong obj) => obj == 0 ? "" : Name(Pointer(obj + 0x10));
        private static ulong ObjectProperty(ulong obj, string name)
        {
            int offset = Field(obj, name);
            return offset == 0 ? 0 : Pointer(obj + (ulong)offset);
        }

        private static bool IsA(ulong obj, string expected)
        {
            ulong type = obj == 0 ? 0 : Pointer(obj + 0x10);
            for (int depth = 0; type != 0 && depth < 48; depth++, type = Pointer(type + SuperStruct))
            {
                if (Name(type) == expected) return true;
            }
            return false;
        }

        private static int Field(ulong obj, string name)
        {
            if (obj == 0) return 0;
            var type = Pointer(obj + 0x10);
            if (fields.TryGetValue((type, name), out int cached)) return cached;
            var cls = type;
            for (int depth = 0; cls != 0 && depth < 48; depth++, cls = Pointer(cls + SuperStruct))
            {
                var field = Pointer(cls + ChildProperties);
                for (int i = 0; field != 0 && i < 2048; i++, field = Pointer(field + 0x18))
                {
                    if (FName(field + 0x20) != name) continue;
                    int offset = Hypervisor.Read<int>(field + 0x44, true);
                    int size = Hypervisor.Read<int>(cls + PropertiesSize, true);
                    if (offset <= 0 || offset >= size) throw Invalid("property offset for " + name);
                    return fields[(type, name)] = offset;
                }
            }
            return fields[(type, name)] = 0;
        }

        private static string FName(ulong address)
        {
            ulong value = Pointer(address);
            uint id = (uint)value;
            if (!names.TryGetValue(id, out var name))
            {
                uint block = id >> 16;
                uint last = Hypervisor.Read<uint>(namesPool + 8, true);
                if (block > last || last >= 8192) throw Invalid("name block");
                uint offset = (id & 0xffff) * 2;
                ulong chunk = Pointer(namesPool + 0x10 + block * 8);
                if (chunk == 0) throw Invalid("name pool");
                ushort header = Hypervisor.Read<ushort>(chunk + offset, true);
                bool wide = (header & 1) != 0;
                int length = (header >> 6) * (wide ? 2 : 1);
                uint limit = block == last ? Hypervisor.Read<uint>(namesPool + 12, true) : 131072;
                if (length == 0 || offset + 2 + length > limit || limit > 131072) throw Invalid("name length");
                var bytes = Hypervisor.ReadArray(chunk + offset + 2, length, true);
                names[id] = name = (wide ? Encoding.Unicode : Encoding.UTF8).GetString(bytes);
            }
            uint number = (uint)(value >> 32);
            return number == 0 ? name : $"{name}_{number - 1}";
        }

        private static InvalidDataException Invalid(string field) => new("Drunken Goddess Reflux: invalid " + field + ".");
    }
}
