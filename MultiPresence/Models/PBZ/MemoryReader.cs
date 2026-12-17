using System.Text;

namespace MultiPresence.Models.PBZ
{
    internal static partial class MemoryReader
    {
        private const string TitleWorld = "PBZ_StartMenu_";
        private const string PlayerClass = "PBZCharacter_Player";
        private const string AttributeClass = "BasicAttributeSet";
        private const string AttributeStruct = "GameplayAttributeData";
        private const string DifficultyEnum = "EDifficultMode";
        private const int SuperStruct = 0x40;
        private const int ChildProperties = 0x50;
        private const int PropertiesSize = 0xA8;
        private const int FieldNext = 0x10;
        private const int FieldName = 0x20;
        private const int FieldOffset = 0x44;
        private const int StructType = 0x70;
        private const int EnumType = 0x78;
        private const int EnumNames = 0x40;
        private const int EnumCount = 0x50;
        private const int AttributeCurrent = 0xC;
        private const int StartSeconds = 2;
        private static readonly Dictionary<uint, string> names = new();
        private static readonly Dictionary<(ulong, string), (ulong Field, int Offset)> fields = new();
        private static ulong worldSlot, namesPool, currentWorld, moduleStart;
        private static uint moduleSize;
        private static int processId;
        private static DateTime nextScan;

        public static void Reset()
        {
            worldSlot = namesPool = currentWorld = moduleStart = 0;
            moduleSize = 0;
            processId = 0;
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
            if (Name(world).StartsWith(TitleWorld, StringComparison.Ordinal)) return new GameSnapshot();

            ulong instance = ObjectProperty(world, "OwningGameInstance");
            ulong state = ObjectProperty(world, "GameState");
            if (instance == 0) return new GameSnapshot { State = "Loading" };
            if (Flag(instance, "IsLoadingLevel") || Count(instance, "LoadingContributors") != 0 ||
                OptionalInt(state, "ElapsedTime") is not >= StartSeconds) return new GameSnapshot { State = "Loading" };

            ulong controller = Controller(instance);
            ulong pawn = ObjectProperty(controller, "AcknowledgedPawn");
            if (!IsA(pawn, PlayerClass)) return new GameSnapshot { State = "Loading" };

            var snapshot = ReadPlayer(instance, pawn);
            if (snapshot == null || Pointer(worldSlot) != world || ObjectProperty(world, "OwningGameInstance") != instance ||
                Controller(instance) != controller || ObjectProperty(controller, "AcknowledgedPawn") != pawn)
            {
                return new GameSnapshot { State = "Loading" };
            }
            return snapshot;
        }

        private static ulong Controller(ulong instance)
        {
            int offset = Field(instance, "LocalPlayers");
            if (offset == 0) return 0;
            ulong players = Pointer(instance + (ulong)offset);
            int count = Hypervisor.Read<int>(instance + (ulong)offset + 8, true);
            if (players == 0 || count is < 1 or > 8) return 0;
            return ObjectProperty(Pointer(players), "PlayerController");
        }

        private static ulong Pointer(ulong address) => Hypervisor.Read<ulong>(address, true);
        private static string Name(ulong obj) => obj == 0 ? "" : FName(obj + 0x18);
        private static string ClassName(ulong obj) => obj == 0 ? "" : Name(Pointer(obj + 0x10));
        private static ulong ObjectProperty(ulong obj, string name)
        {
            int offset = Field(obj, name);
            return offset == 0 ? 0 : Pointer(obj + (ulong)offset);
        }

        private static int? OptionalInt(ulong obj, string name)
        {
            int offset = Field(obj, name);
            return offset == 0 ? null : Hypervisor.Read<int>(obj + (ulong)offset, true);
        }

        private static bool Flag(ulong obj, string name)
        {
            int offset = Field(obj, name);
            if (offset == 0) throw Invalid("property " + name);
            return Hypervisor.Read<byte>(obj + (ulong)offset, true) != 0;
        }

        private static int Count(ulong obj, string name)
        {
            int offset = Field(obj, name);
            if (offset == 0) throw Invalid("property " + name);
            return Hypervisor.Read<int>(obj + (ulong)offset + 8, true);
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

        private static int Field(ulong obj, string name) => Property(obj, name).Offset;

        private static (ulong Field, int Offset) Property(ulong obj, string name)
        {
            if (obj == 0) return (0, 0);
            var type = Pointer(obj + 0x10);
            if (fields.TryGetValue((type, name), out var cached)) return cached;
            var cls = type;
            for (int depth = 0; cls != 0 && depth < 48; depth++, cls = Pointer(cls + SuperStruct))
            {
                var field = Pointer(cls + ChildProperties);
                for (int i = 0; field != 0 && i < 2048; i++, field = Pointer(field + FieldNext))
                {
                    if (FName(field + FieldName) != name) continue;
                    int offset = Hypervisor.Read<int>(field + FieldOffset, true);
                    int size = Hypervisor.Read<int>(cls + PropertiesSize, true);
                    if (offset <= 0 || offset >= size) throw Invalid("property offset for " + name);
                    return fields[(type, name)] = (field, offset);
                }
            }
            return fields[(type, name)] = (0, 0);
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

        private static InvalidDataException Invalid(string field) => new("Phantom Blade Zero: invalid " + field + ".");
    }
}
