using System.Text;

namespace MultiPresence.Models.TDPR
{
    internal static partial class MemoryReader
    {
        private const int MainMenuState = 2;
        private const int MissionState = 10;
        private const int NodeLimit = 8192;

        public static void Reset()
        {
            addresses = null;
            processId = 0;
            nextScan = DateTime.MinValue;
        }

        public static GameSnapshot ReadSnapshot()
        {
            var a = ResolveAddresses();
            var loading = new GameSnapshot { State = "Loading" };
            int current = Hypervisor.Read<int>(a.Current, true);
            int next = Hypervisor.Read<int>(a.Next, true);
            if (current < 0 || current > a.StateCount || next < 0 || next > a.StateCount) throw Invalid("game state");
            if (current == MainMenuState) return new GameSnapshot();
            if (current != MissionState || next != MissionState + 1) return loading;

            int number = Hypervisor.Read<int>(a.Mission, true);
            int? difficulty = ReadDifficulty(a);
            if (difficulty == null) return loading;
            bool known = Missions.TryGet(number, out var mission);
            var snapshot = new GameSnapshot
            {
                State = "Ingame",
                Campaign = known ? mission.Campaign : "",
                Mission = known ? mission.Mission : "",
                Difficulty = Missions.Difficulty(difficulty)
            };

            if (Hypervisor.Read<int>(a.Current, true) != current || Hypervisor.Read<int>(a.Next, true) != next || Hypervisor.Read<int>(a.Mission, true) != number) return loading;
            return snapshot;
        }

        private static int? ReadDifficulty(Addresses a)
        {
            ulong app = Pointer(a.App);
            if (app == 0) return null;
            ulong quest = 0;
            foreach (ulong entry in Entries(app + a.AggregateOffset))
            {
                ulong member = Pointer(entry + a.MemberOffset);
                if (member == 0) continue;
                ulong vtable = Pointer(member);
                if (vtable != 0 && Hypervisor.Read<ulong>(vtable + a.GetSlot, true) == a.QuestGet)
                {
                    quest = member;
                    break;
                }
            }
            if (quest == 0) return null;

            string name = Text(a.Name, 32);
            if (name.Length == 0) throw Invalid("difficulty key");
            foreach (ulong entry in Entries(quest + a.QuestOffset))
            {
                ulong text = Pointer(entry + 8);
                ulong length = Pointer(entry + 16);
                if (text == 0 || length != (ulong)name.Length) continue;
                if (string.Equals(Text(text, name.Length + 1), name, StringComparison.OrdinalIgnoreCase)) return Hypervisor.Read<int>(entry + a.ValueOffset, true);
            }
            return null;
        }

        private static IEnumerable<ulong> Entries(ulong table)
        {
            var a = addresses ?? throw Invalid("addresses");
            ulong buckets = Pointer(table + a.BucketsOffset);
            uint size = Hypervisor.Read<uint>(table + a.SizeOffset, true);
            if (buckets == 0 || size is 0 or > 65536) throw Invalid("hash table");
            var data = Hypervisor.ReadArray(buckets, (int)size * 8, true);
            int visited = 0;
            for (int i = 0; i < size; i++)
            {
                for (ulong node = BitConverter.ToUInt64(data, i * 8); node != 0; node = Pointer(node + a.NextOffset))
                {
                    if (++visited > NodeLimit) throw Invalid("hash table nodes");
                    ulong entry = Pointer(node);
                    if (entry != 0) yield return entry;
                }
            }
        }

        private static string Text(ulong address, int length)
        {
            var bytes = Hypervisor.ReadArray(address, length, true);
            int end = Array.IndexOf(bytes, (byte)0);
            return Encoding.ASCII.GetString(bytes, 0, end < 0 ? bytes.Length : end);
        }

        private static ulong Pointer(ulong address) => Hypervisor.Read<ulong>(address, true);

        private static InvalidDataException Invalid(string field) => new("Thief: The Dark Project Remastered: invalid " + field + ".");
    }
}
