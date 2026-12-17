namespace MultiPresence.Models.DGR
{
    internal static partial class MemoryReader
    {
        private static GameSnapshot? ReadProgress(ulong progress)
        {
            int ruleField = Field(progress, "MainGameRule");
            int levelField = Field(progress, "CurrentGameLevel");
            if (ruleField != ruleOffset || levelField != gameLevelOffset) throw Invalid("progress layout");
            ulong rule = Pointer(progress + (ulong)ruleField);
            if (rule == 0) return null;
            if (ClassName(rule) != "BCS_MainGameRuleDataAsset" || Field(rule, "GameLevelDatas") + 8 != levelCountOffset) throw Invalid("game rule layout");

            int levelCount = Hypervisor.Read<int>(rule + (ulong)levelCountOffset, true);
            int level = Hypervisor.Read<int>(progress + (ulong)levelField, true);
            int wins = Int(progress, "CurrentLevelWinCount");
            int playerLevel = Int(progress, "CurrentPlayerLevel");
            int experience = Int(progress, "CurrentTotalXP");
            int coins = Int(progress, "CurrentCoins");
            int life = Int(progress, "CurrentLP");
            int maxLife = Int(progress, "CurrentMaxLP");
            int difficulty = Hypervisor.Read<byte>(progress + (ulong)difficultyOffset, true);
            if (levelCount is < 1 or > 64 || level < 1 || level > levelCount || wins is < 0 or > 999 || playerLevel is < 1 or > 999 ||
                experience < 0 || coins < 0 || maxLife is < 1 or > 99 || life < 0 || life > maxLife)
            {
                return null;
            }

            bool finalLevel = levelCount > 1 && level == levelCount;
            return new GameSnapshot
            {
                State = "Ingame",
                Level = level,
                LevelName = finalLevel ? GameText.FinalLevel : GameText.Level(level),
                Round = wins + 1,
                Difficulty = GameText.Difficulty(finalLevel ? 1 : difficulty),
                PlayerLevel = playerLevel,
                Experience = experience,
                Coins = coins,
                Life = life,
                MaxLife = maxLife
            };
        }

        private static GameSnapshot ReadPhase(GameSnapshot snapshot, ulong mainGame, ulong searchMode)
        {
            if (Flag(searchMode, "bIsGamePhase")) return snapshot with { Phase = GameText.Searching };
            if (!Flag(mainGame, "bIsGamePhase")) return snapshot;

            var player = Alcohol(ObjectProperty(mainGame, "Player"), "BCS_Drinker_Player");
            var femme = Alcohol(ObjectProperty(mainGame, "Bartender"), "BCS_Drinker_Bartender");
            return snapshot with
            {
                Phase = GameText.Drinking,
                Alcohol = player.Current,
                MaxAlcohol = player.Maximum,
                FemmeAlcohol = femme.Current,
                FemmeMaxAlcohol = femme.Maximum
            };
        }

        private static (int? Current, int? Maximum) Alcohol(ulong drinker, string type)
        {
            if (!IsA(drinker, type)) return (null, null);
            ulong status = ObjectProperty(drinker, "DrinkerStatus");
            if (ClassName(status) != "BCS_DrinkerStatusComponent") return (null, null);
            int current = Int(status, "AlcoholCurrent");
            int maximum = Int(status, "AlcoholMax");
            return maximum is < 1 or > 999 || current < 0 ? (null, null) : (current, maximum);
        }
    }
}
