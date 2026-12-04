using System.Text;

namespace MultiPresence.Models.DSTS
{
    internal static partial class MemoryReader
    {
        private const int TitleScene = 1;
        private const int BattleScene = 6;
        private static readonly int[] LoadingScenes = [0, 2, 3, 4];
        private static readonly int[] IngameScenes = [5, 8, 9, 10, 11];
        private static readonly Dictionary<ulong, string> typeNames = new();

        public static void Reset()
        {
            gameSlot = gameTable = sceneSlot = defaultName = moduleBase = 0;
            playerOffset = nameOffset = nameSize = levelOffset = playTimeOffset = yenOffset = 0;
            difficultyOffset = bodyOffset = numberOffset = prefixOffset = 0;
            currentSceneOffset = pendingSceneOffset = sceneInfoOffset = sceneIdOffset = 0;
            moduleSize = 0;
            processId = 0;
            nextScan = DateTime.MinValue;
            typeNames.Clear();
        }

        public static GameSnapshot ReadSnapshot()
        {
            ResolveAddresses();
            ulong manager = Pointer(sceneSlot);
            if (manager == 0) return new GameSnapshot { State = "Loading" };
            if (TypeName(manager) != ".?AVSceneManager@@") throw Invalid("scene manager");

            ulong current = Pointer(manager + currentSceneOffset);
            if (current == 0 || Pointer(manager + pendingSceneOffset) != 0) return new GameSnapshot { State = "Loading" };
            ulong info = Pointer(current + sceneInfoOffset);
            if (info == 0) return new GameSnapshot { State = "Loading" };
            int scene = Hypervisor.Read<int>(info + sceneIdOffset, true);
            if (scene == TitleScene) return new GameSnapshot();
            if (LoadingScenes.Contains(scene)) return new GameSnapshot { State = "Loading" };
            if (scene != BattleScene && !IngameScenes.Contains(scene)) return new GameSnapshot { State = "Loading" };

            ulong game = Pointer(gameSlot);
            if (game == 0 || Pointer(game) != gameTable) return new GameSnapshot { State = "Loading" };
            ulong player = Pointer(game + playerOffset);
            if (player == 0 || TypeName(player) != ".?AVCPlayerData@@") throw Invalid("player data");

            var snapshot = ReadPlayer(new GameSnapshot { State = scene == BattleScene ? "Battle" : "Ingame" }, player);
            if (Pointer(sceneSlot) != manager || Pointer(manager + currentSceneOffset) != current || Pointer(game + playerOffset) != player)
                return new GameSnapshot { State = "Loading" };
            return snapshot;
        }

        private static GameSnapshot ReadPlayer(GameSnapshot snapshot, ulong player)
        {
            string name = CString(player + nameOffset, (int)nameSize);
            int yen = Hypervisor.Read<int>(player + yenOffset, true);
            int level = Hypervisor.Read<int>(player + levelOffset, true);
            int difficulty = Hypervisor.Read<int>(player + difficultyOffset, true);
            int body = Hypervisor.Read<int>(player + bodyOffset, true);
            int number = Hypervisor.Read<int>(player + numberOffset, true);
            string prefix = CString(player + prefixOffset, 8);
            double playTime = Hypervisor.Read<double>(player + playTimeOffset, true);
            if (yen < 0 || level is < 1 or > 999 || difficulty is < 1 or > 5 || body is < 0 or > 1 || number < 0 ||
                !double.IsFinite(playTime) || playTime < 0) throw Invalid("player values");

            return snapshot with
            {
                Nickname = name == CString(defaultName, (int)nameSize) ? "" : name,
                Yen = yen,
                Level = level,
                Difficulty = GameText.GetDifficulty(difficulty),
                BodyType = GameText.GetBodyType(body),
                Location = Locations.Get(prefix, number),
                PlayTime = (int)Math.Min(playTime, int.MaxValue)
            };
        }

        private static string CString(ulong address, int size)
        {
            var bytes = Hypervisor.ReadArray(address, size, true);
            int end = Array.IndexOf(bytes, (byte)0);
            if (end < 0) throw Invalid("string");
            return Encoding.UTF8.GetString(bytes, 0, end).Trim();
        }

        private static string TypeName(ulong instance)
        {
            ulong table = Pointer(instance);
            if (table < moduleBase + 8 || table >= moduleBase + moduleSize) throw Invalid("object type");
            if (typeNames.TryGetValue(table, out var name)) return name;

            ulong locator = Pointer(table - 8);
            if (locator < moduleBase || locator + 16 > moduleBase + moduleSize) throw Invalid("type locator");
            uint descriptor = Hypervisor.Read<uint>(locator + 12, true);
            if (descriptor > moduleSize - 144) throw Invalid("type descriptor");
            var bytes = Hypervisor.ReadArray(moduleBase + descriptor + 16, 128, true);
            int end = Array.IndexOf(bytes, (byte)0);
            name = Encoding.ASCII.GetString(bytes, 0, end < 0 ? bytes.Length : end);
            typeNames[table] = name;
            return name;
        }

        private static ulong Pointer(ulong address) => Hypervisor.Read<ulong>(address, true);

        private static InvalidDataException Invalid(string field) => new("Digimon Story Time Stranger: invalid " + field + ".");
    }
}
