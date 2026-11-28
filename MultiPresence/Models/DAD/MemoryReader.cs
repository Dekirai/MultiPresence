using System.Text;

namespace MultiPresence.Models.DAD
{
    internal static partial class MemoryReader
    {
        private const ulong SuperOffset = 0x40;
        private const ulong ChildPropertiesOffset = 0x50;
        private const ulong StructSizeOffset = 0x58;
        private const ulong NextFieldOffset = 0x18;
        private const ulong FieldNameOffset = 0x20;
        private const ulong PropertyOffset = 0x44;
        private const ulong StructPropertyStruct = 0x70;
        private const ulong DisplayStringSlot = 0x28;
        private static readonly Dictionary<uint, string> names = new();
        private static readonly Dictionary<(ulong, string), int> fields = new();
        private static ulong currentWorld;

        public static void Reset()
        {
            worldSlot = namesPool = 0;
            subsystemsOffset = bpmValueOffset = bpmSetOffset = soundOffset = componentLengthOffset = 0;
            localizedOffset = sourceOffset = localizedStringOffset = soundSamplesOffset = soundFrequencyOffset = textDisplayFunction = 0;
            currentWorld = 0;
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
            if (Name(world) == "Level_MainMenu") return new GameSnapshot();

            ulong instance = ObjectProperty(world, "OwningGameInstance");
            ulong gameState = ObjectProperty(world, "GameState");
            if (instance == 0 || !IsA(gameState, "PagodaGameState")) return new GameSnapshot { State = "Loading" };

            ulong songComponent = ObjectProperty(gameState, "SongPlayerComponent");
            int runtime = Field(songComponent, "SongRuntimeData");
            if (runtime == 0) return new GameSnapshot { State = "Loading" };

            ulong runtimeStruct = StructOf(songComponent, "SongRuntimeData");
            int songMember = Member(runtimeStruct, "CurrentSong");
            int timeMember = Member(runtimeStruct, "CurrentSongTime");
            int pausedMember = Member(runtimeStruct, "bPaused");
            if (songMember < 0 || timeMember < 0 || pausedMember < 0) throw Invalid("song runtime layout");

            bool hub = Name(world).StartsWith("L_DiveBar", StringComparison.Ordinal);
            ulong song = Pointer(songComponent + (ulong)(runtime + songMember));
            if (!IsA(song, "PagodaSong")) return new GameSnapshot { State = hub ? "Hub" : "Loading" };

            float elapsed = Hypervisor.Read<float>(songComponent + (ulong)(runtime + timeMember), true);
            ulong settings = ObjectProperty(ObjectProperty(world, "PersistentLevel"), "WorldSettings");
            bool paused = Hypervisor.Read<byte>(songComponent + (ulong)(runtime + pausedMember), true) != 0 ||
                (IsA(settings, "WorldSettings") && ObjectProperty(settings, "PauserPlayerState") != 0);
            var snapshot = ReadSong(new GameSnapshot { State = hub ? "Hub" : paused ? "Paused" : "Ingame" }, instance, song, elapsed);
            if (!hub) snapshot = ReadScore(snapshot, instance);
            if (Pointer(worldSlot) != world || ObjectProperty(world, "GameState") != gameState ||
                ObjectProperty(gameState, "SongPlayerComponent") != songComponent ||
                Pointer(songComponent + (ulong)(runtime + songMember)) != song)
            {
                return new GameSnapshot { State = "Loading" };
            }
            return snapshot;
        }

        private static ulong Pointer(ulong address) => Hypervisor.Read<ulong>(address, true);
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
            for (int depth = 0; type != 0 && depth < 48; depth++, type = Pointer(type + SuperOffset))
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
            var property = FindProperty(type, name);
            if (property == 0) return fields[(type, name)] = 0;
            int offset = Hypervisor.Read<int>(property + PropertyOffset, true);
            int size = Hypervisor.Read<int>(type + StructSizeOffset, true);
            if (offset <= 0 || offset >= size) throw Invalid("property offset for " + name);
            return fields[(type, name)] = offset;
        }

        private static ulong FindProperty(ulong type, string name)
        {
            for (int depth = 0; type != 0 && depth < 48; depth++, type = Pointer(type + SuperOffset))
            {
                var field = Pointer(type + ChildPropertiesOffset);
                for (int i = 0; field != 0 && i < 2048; i++, field = Pointer(field + NextFieldOffset))
                {
                    if (FName(field + FieldNameOffset) == name) return field;
                }
            }
            return 0;
        }

        private static ulong StructOf(ulong obj, string name)
        {
            var property = obj == 0 ? 0 : FindProperty(Pointer(obj + 0x10), name);
            return property == 0 ? 0 : Pointer(property + StructPropertyStruct);
        }

        private static int Member(ulong structure, string name)
        {
            if (structure == 0) return -1;
            if (fields.TryGetValue((structure, name), out int cached)) return cached;
            var property = FindProperty(structure, name);
            if (property == 0) return fields[(structure, name)] = -1;
            int offset = Hypervisor.Read<int>(property + PropertyOffset, true);
            int size = Hypervisor.Read<int>(structure + StructSizeOffset, true);
            if (offset < 0 || offset >= size) throw Invalid("struct member offset for " + name);
            return fields[(structure, name)] = offset;
        }

        private static string FString(ulong address)
        {
            ulong data = Pointer(address);
            int count = Hypervisor.Read<int>(address + 8, true);
            if (data == 0 || count <= 1) return "";
            if (count > 512) throw Invalid("string length");
            return Encoding.Unicode.GetString(Hypervisor.ReadArray(data, (count - 1) * 2, true)).Trim();
        }

        private static string Text(ulong address)
        {
            ulong data = Pointer(address);
            if (data == 0) return "";
            ulong display = Pointer(Pointer(data) + DisplayStringSlot);
            if (display == textDisplayFunction)
            {
                ulong localized = Pointer(data + localizedOffset);
                return localized != 0 ? FString(localized + localizedStringOffset) : FString(data + sourceOffset);
            }
            var code = Hypervisor.ReadArray(display, 5, true);
            return code[0] == 0x48 && code[1] == 0x8D && code[2] == 0x41 && code[4] == 0xC3 ? FString(data + code[3]) : "";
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

        private static InvalidDataException Invalid(string field) => new("Dead as Disco: invalid " + field + ".");
    }
}
