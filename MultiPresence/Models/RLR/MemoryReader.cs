using System.Text;

namespace MultiPresence.Models.RLR
{
    internal static partial class MemoryReader
    {
        private const string HubId = "worldmap";
        private static readonly Dictionary<int, string> stateNames = new();

        public static void Reset()
        {
            addresses = null;
            stateNames.Clear();
            processId = 0;
            nextScan = DateTime.MinValue;
        }

        public static GameSnapshot ReadSnapshot()
        {
            var a = ResolveAddresses();
            var loading = new GameSnapshot { State = "Loading" };
            var flow = ReadFlow(a);
            if (flow == null) return loading;
            var (current, stack) = flow.Value;
            if (stack.Contains("MainMenu")) return new GameSnapshot();
            if (current is "Loading" or "PostLoading" or "LoadingSequence" or "LoadingRequested") return loading;

            ulong session = Pointer(a.Session);
            if (session == 0 || Pointer(session) != a.SessionVtable || Hypervisor.Read<byte>(session + a.ActiveOffset, true) != 1) return loading;
            string id = LevelId(session + a.NameOffset);
            if (id.Length == 0) return loading;
            string uid = Pointer(session + a.UidOffset).ToString("X16") + Pointer(session + a.UidOffset + 8).ToString("X16");
            bool known = Levels.TryGet(id, out var level);
            if (known && level.Uid != uid) return loading;

            GameSnapshot snapshot;
            if (id == HubId)
            {
                snapshot = new GameSnapshot { State = "Hub", World = level.World, Level = level.Level };
            }
            else
            {
                snapshot = new GameSnapshot
                {
                    State = stack.Contains("PauseMenu") ? "Paused" : "Ingame",
                    World = known ? level.World : "",
                    Level = known ? level.Level : "",
                    Lums = ReadLums(a)
                };
                snapshot = ReadTeensies(a, snapshot);
            }

            if (Pointer(a.Session) != session || Hypervisor.Read<byte>(session + a.ActiveOffset, true) != 1 || LevelId(session + a.NameOffset) != id) return loading;
            return snapshot;
        }

        private static (string Current, string[] Stack)? ReadFlow(Addresses a)
        {
            ulong root = Pointer(a.Registry);
            ulong registry = root == 0 ? 0 : Pointer(root + a.RegistryOffset);
            if (registry == 0) return null;
            ulong entries = Pointer(registry);
            uint count = Hypervisor.Read<uint>(registry + 8, true);
            uint capacity = Hypervisor.Read<uint>(registry + 12, true);
            if (entries == 0 || count > capacity || capacity > 4096) throw Invalid("component registry");
            uint type = Hypervisor.Read<uint>(a.StateTypeId, true);
            ulong state = 0;
            for (uint i = 0; i < count && state == 0; i++)
                if (Hypervisor.Read<uint>(entries + i * 24, true) == type) state = Pointer(entries + i * 24 + a.EntryValueOffset);
            if (state == 0) return null;
            if (Pointer(state + a.CurrentPairOffset) != a.StateEnum) throw Invalid("gameplay state");
            ulong stateCount = Pointer(a.StateEnum + 0x18);
            ulong stateTree = Pointer(a.StateEnum);
            if (stateTree == 0 || stateCount == 0) return null;
            if (stateCount > 256) throw Invalid("gameplay state count");
            int current = Hypervisor.Read<int>(state + a.CurrentOffset, true);
            ulong array = Pointer(state + a.StackArrayOffset);
            uint size = Hypervisor.Read<uint>(state + a.StackCountOffset, true);
            uint limit = Hypervisor.Read<uint>(state + a.StackCountOffset + 4, true);
            if (array == 0 || size == 0 || size > limit || limit > 64) return null;
            var stack = new string[size];
            for (uint i = 0; i < size; i++)
            {
                if (Pointer(array + i * 16) != a.StateEnum) throw Invalid("gameplay state stack");
                stack[i] = StateName(stateTree, (int)stateCount, Hypervisor.Read<int>(array + i * 16 + 8, true));
            }
            return (StateName(stateTree, (int)stateCount, current), stack);
        }

        private static string StateName(ulong node, int count, int id)
        {
            if (id < 0 || id >= count) throw Invalid("gameplay state value");
            if (stateNames.TryGetValue(id, out var cached)) return cached;

            // The game's enum descriptor indexes its names in a binary tree ordered by numeric ID.
            for (int visited = 0; node != 0 && visited < count; visited++)
            {
                int key = Hypervisor.Read<int>(node + 0x1C, true);
                if (key == id)
                {
                    string name = Hypervisor.ReadString(node + 0x20, 64, true);
                    if (name.Length is 0 or >= 64) throw Invalid("gameplay state name");
                    stateNames.Add(id, name);
                    return name;
                }
                node = Pointer(id < key ? node : node + 0x10);
            }
            throw Invalid("gameplay state tree");
        }

        private static int? ReadLums(Addresses a)
        {
            ulong score = Pointer(a.Score);
            if (score == 0 || Pointer(score) != a.ScoreVtable) return null;
            uint count = Hypervisor.Read<uint>(score + a.LumsCountOffset, true);
            ulong array = Pointer(score + a.LumsArrayOffset);
            if (count == 0) return 0;
            if (count > 32 || array == 0) throw Invalid("Lums");
            long total = 0;
            for (uint i = 0; i < count; i++)
            {
                int value = Hypervisor.Read<int>(array + i * 4, true);
                if (value is < 0 or > 100000) throw Invalid("Lums value");
                total += value;
            }
            return (int)total;
        }

        private static GameSnapshot ReadTeensies(Addresses a, GameSnapshot snapshot)
        {
            ulong mode = Pointer(a.GameMode);
            if (mode == 0 || Pointer(mode) != a.GameModeVtable) return snapshot;
            ulong prisoners = Pointer(mode + a.PrisonerOffset);
            if (prisoners == 0 || Pointer(prisoners) != a.PrisonerVtable) return snapshot;
            if (Hypervisor.Read<uint>(prisoners + a.PrisonerModeOffset, true) > a.PrisonerMaxMode) return snapshot;
            ulong list = prisoners - a.PrisonerListAdjust;
            if (Pointer(list) != a.PrisonerListVtable) throw Invalid("Teensies list");
            uint total = Hypervisor.Read<uint>(list + a.TeensyCountOffset, true);
            ulong entries = Pointer(list + a.TeensyEntriesOffset);
            if (total == 0 || entries == 0) return snapshot;
            if (total > 64) throw Invalid("Teensies count");
            int rescued = 0;
            var data = Hypervisor.ReadArray(entries, (int)total * 12, true);
            for (int i = 0; i < total; i++)
                if (data[i * 12 + a.TeensyFreedOffset] == 1 || data[i * 12 + a.TeensyFlagOffset] != 0) rescued++;
            return snapshot with { Teensies = rescued, MaxTeensies = (int)total };
        }

        private static string LevelId(ulong address)
        {
            bool heap = Hypervisor.Read<byte>(address + 15, true) != 0;
            byte[] bytes = heap ? (Pointer(address) == 0 ? [] : Hypervisor.ReadArray(Pointer(address), 64, true)) : Hypervisor.ReadArray(address, 16, true);
            int end = Array.IndexOf(bytes, (byte)0);
            if (end <= 0) return "";
            string id = Encoding.ASCII.GetString(bytes, 0, end);
            return id.Length >= 2 && id.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_') ? id : "";
        }

        private static ulong Pointer(ulong address) => Hypervisor.Read<ulong>(address, true);

        private static InvalidDataException Invalid(string field) => new("Rayman Legends Retold: invalid " + field + ".");
    }
}
