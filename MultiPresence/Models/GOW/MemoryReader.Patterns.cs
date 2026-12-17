namespace MultiPresence.Models.GOW
{
    internal static partial class MemoryReader
    {
        private const string PlayerType = "goPlayer";
        private const string SoldierType = "goSoldier";
        private const string ZoneType = "wadContext";
        private const string QuestType = "Quest";
        private const string RealmType = "Realm";
        private const string RegionType = "Region";
        private const string ResourceDatabaseName = "RESOURCES_PERM_DATA";
        private const string HeroWallet = "HERO";
        private const string HacksilverResource = "Hacksilver";
        private const string ExperienceResource = "EconomyXP";
        private const string PowerLevelAttribute = "PowerLevel";

        private static readonly int[] FadeOperands = [4, 20, 33, 46, 59, 72, 85, 98];

        private const string ResourceDatabasePattern = "48 83 EC 28 48 8B 05 ?? ?? ?? ?? 48 85 C0 75 ?? 45 33 C9 4C 8D 15 ?? ?? ?? ?? B0 52";
        private const string ResourceSearchPattern = "49 8B C1 48 03 C0 49 8B 44 C3 08 48 3B D0 74 ?? 48 83 F8 FF 74 ?? 33 C9 48 3B D0 0F 97 C1 FF C1 46 8D 04 51";

        private static readonly (string Name, string Pattern)[] Patterns =
        [
            ("Objective", "4C 8D 15 ?? ?? ?? ?? 41 8B F4 45 8B F4 45 8B CC 41 B0 ?? 0F 1F 40 00 0F 1F 84 00 00 00 00 00 41 0F B6 D0 4D 8D 52 01 41 80 E8 61 41 80 F8 19 45 0F B6 42 FF 8D 42 E0 0F B6 C8 0F 47 CA 0F B6 C1 49 03 C1 4C 69 C8 01 04 00 00 49 8B C1 48 C1 E8 06 4C 33 C8 45 84 C0 75 ?? 48 8B 1D ?? ?? ?? ?? 48 85 DB 74 ?? 4C 8D 44 24 20 49 8B D1 48 8B CB E8 ?? ?? ?? ?? 84 C0 74 ?? 48 8B 44 24 20 80 78 40 04 75 ?? 41 BE ?? ?? ?? ?? EB ?? 48 8B 15 ?? ?? ?? ?? 48 85 D2 74 ?? 4C 89 64 24 20 48 85 DB 74 ?? 4C 8D 44 24 20 48 8B CB E8 ?? ?? ?? ?? 84 C0 74 ?? 48 8B 44 24 20 48 8B 48 10 44 8B 71 08"),
            ("QuestRoot", "40 56 48 8B B1 10 10 00 00 45 33 D2 4C 8B C2 48 85 F6 0F 84 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? 48 3B D1 0F 84 ?? ?? ?? ?? 48 89 5C 24 10 48 89 7C 24 18 4D 85 C0 75 ?? 44 0F B6 4E 10 48 8D 46 20 45 84 C9 49 0F 44 C2 4C 8B D0 EB ?? 48 8B 5E 08 33 D2 4C 8B 5E 18 49 8B C0 4C 8D 4B 01 49 F7 F1 48 6B C2 58 48 8B FA 4A 8B 04 18 4C 3B C0 74 ?? 48 85 C0 74 ?? 48 8B C2 4C 8D 4A 01 33 D2 48 3B D8 49 0F 45 D1 48 3B FA 74 ?? 48 6B C2 58 4A 8B 04 18 4C 3B C0 75 ?? EB ?? 48 C7 C2 FF FF FF FF 4C 8B CA 49 C1 E9 3F 41 80 F1 01 74 ?? 48 6B C2 58 4D 8D 53 08 4C 03 D0 45 84 C9 74 ?? 4D 8B 42 28 4C 3B C1 0F 85 ?? ?? ?? ??"),
            ("Player", "48 8B 05 ?? ?? ?? ?? 48 85 C0 0F 84 ?? ?? ?? ?? 48 8B 40 08 4D 8B D4 F7 40 10 00 00 08 00 4C 0F 45 D0 49 8B CA E8 ?? ?? ?? ?? 48 85 C0 75 ?? 49 8B 82 D0 4A 00 00 48 85 C0 0F 84 ?? ?? ?? ?? 4C 8D 88 50 0C 00 00"),
            ("ZoneGetter", "45 33 C0 F7 41 10 00 00 08 00 41 8B C0 48 0F 45 C1 F6 80 A3 5E 00 00 01 74 ?? 48 8B 81 C8 4A 00 00 C3 48 8B 51 08 8B 82 48 01 00 00 85 C0 0F 84 ?? ?? ?? ?? 83 F8 01 74 ?? 0F 8E ?? ?? ?? ?? 83 F8 03 7E ?? 83 F8 04 75 ?? 4C 8B 8A 60 01 00 00 4D 85 C9 74 ?? 41 F6 81 B0 00 00 00 01 EB ?? 4C 39 82 40 01 00 00 74 ?? 83 F8 01 7E ?? 85 C0 74 ?? 83 F8 03 7E ?? 83 F8 04 75 ?? 48 8B 82 60 01 00 00 48 85 C0 74 ?? F6 80 B0 00 00 00 01 74 ?? 48 8B 82 40 01 00 00 EB ?? 48 8B 82 40 01 00 00 48 85 C0 74 ?? 48 85 C0 74 ?? 0F B7 48 0E 48 8B 05 ?? ?? ?? ?? 48 8B 8C C8 30 33 00 00 4C 8B 41 40 49 8B C0 C3 8B 81 40 03 00 00 FF C8 83 F8 01 0F 86 ?? ?? ?? ?? 49 8B C0 C3"),
            ("Region", "48 8B 0D ?? ?? ?? ?? 4C 8D 44 24 28 49 8B D2 4C 89 64 24 20 E8 ?? ?? ?? ?? 84 C0 74 ?? 48 8B 44 24 28 48 8B 08 48 89 4C 24 20 4C 8D 44 24 28 4C 89 64 24 28 48 8D 54 24 20 48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 85 C0 74 ?? 48 8B 40 10 8B 70 10"),
            ("RegionLookup", "40 53 49 8B 00 45 33 D2 48 89 74 24 10 48 8B F2 48 89 7C 24 18 48 8B D9 48 85 C0 74 ?? 4C 8B 01 45 8B CA 4D 63 58 04 45 85 DB 7E ?? 49 8B 78 08 45 8B C2 48 8D 57 10 66 0F 1F 84 00 00 00 00 00 48 8B 0A 48 39 01 0F 84 ?? ?? ?? ?? 41 FF C1 49 FF C0 48 83 EA 80 4D 3B C3 7C ?? 49 8B CA 48 8B 06 48 8B 74 24 10 48 8B 7C 24 18 48 85 C9 74 ?? 48 85 C0 0F 84 ?? ?? ?? ?? 4C 63 41 74 44 8B 49 78 45 03 C8 45 3B C1 0F 8D ?? ?? ?? ?? 48 8B 4B 08 49 8B D0 4D 63 D9 48 8B 59 08 4B 8D 0C C0 48 C1 E1 04 4C 8D 4B 10 4C 03 C9"),
            ("Fade", "F3 0F 10 05 ?? ?? ?? ?? 0F 57 C9 0F 2F C1 77 ?? F3 0F 10 05 ?? ?? ?? ?? 0F 2F C1 77 ?? F3 0F 10 05 ?? ?? ?? ?? 0F 2F C1 77 ?? F3 0F 10 05 ?? ?? ?? ?? 0F 2F C1 77 ?? F3 0F 10 05 ?? ?? ?? ?? 0F 2F C1 77 ?? F3 0F 10 05 ?? ?? ?? ?? 0F 2F C1 77 ?? F3 0F 10 05 ?? ?? ?? ?? 0F 2F C1 77 ?? F3 0F 10 05 ?? ?? ?? ?? 0F 2F C1 77 ?? 32 C0 C3 B0 01 C3"),
            ("Shell", "81 0D ?? ?? ?? ?? FF FF 00 00 89 05 ?? ?? ?? ?? C7 44 24 30 01 00 00 00 C7 44 24 38 20 00 00 00 C7 05 ?? ?? ?? ?? 20 00 00 00 C6 05 ?? ?? ?? ?? 00 C6 05 ?? ?? ?? ?? 01 48 8B 8C 24 20 01 00 00"),
            ("ShellLua", "81 0D ?? ?? ?? ?? FF FF 00 00 89 05 ?? ?? ?? ?? C7 44 24 30 01 00 00 00 C7 44 24 38 20 00 00 00 C7 05 ?? ?? ?? ?? 20 00 00 00 C6 05 ?? ?? ?? ?? 00 C6 05 ?? ?? ?? ?? 01 B8 01 00 00 00"),
            ("PlayerHealth", "48 83 EC 38 48 8B 0D ?? ?? ?? ?? 48 85 C9 74 ?? 48 8B 49 08 48 85 C9 74 ?? 84 D2 74 ?? F3 0F 10 81 88 03 00 00"),
            ("PlayerMaxHealth", "40 53 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 49 8B D8 84 D2 74 ?? 48 85 C0 74 ?? 48 8B 48 08 48 8B 91 80 03 00 00 48 85 D2 75 ?? 0F 57 C0 F3 0F 11 44 24 38 8B 44 24 38 48 98 48 89 03 33 C0 48 83 C4 20 5B C3 48 8B 89 78 03 00 00 48 83 C2 08 45 33 C0 E8 ?? ?? ?? ??"),
            ("MeterMaxEval", "40 53 48 83 EC 20 48 8B DA E8 ?? ?? ?? ?? 80 7B 2B 00 0F 28 C8 F3 0F 58 0D ?? ?? ?? ?? 0F 28 D0 74 ?? 0F 28 C8 0F B6 4B 0C F3 0F 10 43 10 85 C9 74 ?? 83 F9 01 75 ?? F3 0F 58 C2 F3 0F 5F 43 14 F3 0F 5D 43 18"),
            ("FormulaSum", "48 8B 05 ?? ?? ?? ?? 48 85 C0 74 ?? 4C 8B 68 08 EB ?? 4C 8B EB 48 63 6A 08 4C 8B C6 45 0F 57 C0 0F 57 D2 48 85 ED 0F 8E ?? ?? ?? ?? 4C 8B 25 ?? ?? ?? ?? 48 89 BC 24 98 00 00 00 4C 89 74 24 58 4C 8B 32 66 0F 1F 44 00 00 49 8B 3E 0F B6 4F 0C 85 C9 74 ?? 83 E9 01 74 ?? 83 E9 01 74 ?? 83 E9 01 74 ?? 83 F9 01 75 ?? 4C 8B C3 E9 ?? ?? ?? ?? 4D 85 FF 74 ?? 4D 8B C7 EB ?? 48 8D 8E B0 45 00 00 E8 ?? ?? ?? ?? 4C 8B C0 EB ?? 48 8B 8E 70 3A 00 00 E8 ?? ?? ?? ?? 4C 8B C0 EB ?? 4D 8B C5 EB ?? 4C 8B C6 4D 85 C0 74 ?? 48 8B 07 48 85 C0 74 ?? 49 8D 8C 24 E0 00 00 00 48 8B D3 4C 8D 89 00 08 00 00 49 3B C9 74 ?? 90 48 39 01 74 ?? 48 83 C1 10 48 FF C2 49 3B C9 75 ?? EB ?? 48 85 D2 78 ?? 41 F7 40 10 00 00 08 00 48 8B C3 F3 0F 10 47 08 49 0F 45 C0 F3 0F 10 8C 90 E0 4E 00 00 F3 0F 58 8C 90 E0 4C 00 00 F3 0F 59 C1 F3 0F 58 D0"),
            ("FormulaPost", "41 38 5C 24 29 74 ?? 0F 57 15 ?? ?? ?? ?? F3 45 0F 10 4C 24 20 45 0F 2F C8 F3 41 0F 10 7C 24 1C F3 0F 59 FA 0F 86 ?? ?? ?? ?? 41 0F B6 4C 24 28 F3 41 0F 5E F9 F3 0F 5F 3D ?? ?? ?? ?? F3 0F 5D 3D ?? ?? ?? ??"),
            ("AttributeGet", "48 8B 05 ?? ?? ?? ?? 41 8B CB 48 05 E0 00 00 00 48 8D 90 00 08 00 00 48 3B C2 0F 84 ?? ?? ?? ?? 4C 39 00 74 ?? 48 83 C0 10 FF C1 48 3B C2 74 ?? EB ?? 85 C9 78 ?? F7 46 10 00 00 08 00 48 63 C1 4C 0F 45 DE 48 8B 74 24 38 F3 41 0F 10 84 83 E0 4E 00 00 F3 41 0F 58 84 83 E0 4C 00 00"),
            ("DifficultyUI", "48 83 EC 28 84 D2 74 ?? 48 0F BF 05 ?? ?? ?? ?? 49 89 00 B8 01 00 00 00 48 83 C4 28 C3 41 0F B7 08 E8 ?? ?? ?? ??"),
            ("SaveSlotHeader", "0F BF 05 ?? ?? ?? ?? 41 89 87 10 01 00 00 8B 05 ?? ?? ?? ?? 41 89 87 14 01 00 00"),
            ("NewGamePlusSave", "0F B6 05 ?? ?? ?? ?? 48 89 54 24 20 41 88 87 40 01 00 00 41 C6 87 41 01 00 00 01"),
            ("NewGamePlusLoad", "41 80 79 07 00 0F 95 05 ?? ?? ?? ?? 41 80 79 06 00 0F 95 05 ?? ?? ?? ?? 41 80 79 08 00 0F 95 05 ?? ?? ?? ?? 41 80 79 09 00 0F 94 05"),
            ("ResourceContainers", "44 8B 15 ?? ?? ?? ?? 41 8B C9 45 85 D2 7E ?? 48 8B 05 ?? ?? ?? ?? 48 8B 10 4C 39 02 74 ?? FF C1 48 83 C2 10 41 3B CA 7C ?? EB ?? 48 63 C1 4C 8D 0C 80 49 C1 E1 04 4C 03 0D ?? ?? ?? ??"),
            ("ResourceValue", "E8 ?? ?? ?? ?? 4C 8B 4F 18 44 8B C3 44 8B D3 41 83 E0 1F 49 C1 EA 05 43 8B 04 91 44 0F A3 C0 73 ?? 48 8B 47 10 48 8B D3 48 C1 E2 06 8B 44 02 30"),
            ("ResourceIndex", "C7 06 FF FF FF FF E8 ?? ?? ?? ?? 48 85 C0 75 ?? 48 8B 5C 24 30 48 8B 74 24 38 48 83 C4 20 5F C3 48 8B 78 10 48 8B D3 44 8B 40 18 48 8B CF E8 ?? ?? ?? ?? 85 C0 78 ?? 48 63 C8 48 03 C9 8B 0C CF 89 0E")
        ];
    }
}
