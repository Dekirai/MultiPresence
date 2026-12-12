namespace MultiPresence.Models.PRAG
{
    internal static partial class MemoryReader
    {
        private const int TitleMode = 3;
        private const int InGameMode = 5;
        private const int ProcessState = 1;
        private const uint MainModeManagerType = 0xD7DC360C;
        private const uint GuiManagerType = 0xD5883B3B;
        private const uint MapDataManagerType = 0xF939209C;
        private const uint StageAreaParamType = 0x96624EE4;
        private const uint DifficultyLevelSystemType = 0xDA65B080;
        private const uint ObjectiveManagerType = 0xFB180B89;
        private const uint ObjectiveNodeType = 0x2E8DFB25;
        private const uint ObjectiveInfoType = 0x75CE3C05;
        private const uint ObjectiveStatusType = 0x8D13413D;
        private const uint TextMessageDataType = 0x1212733B;
        private const uint CharacterManagerType = 0xBE8CBE23;
        private const uint PlayerHandleType = 0xD6680746;
        private const uint CharacterCoreType = 0x365D5E91;
        private const uint PlayerUpdaterType = 0xFBAC28DA;
        private const uint HitPointType = 0x651F4D05;

        private static readonly (string Name, string Pattern, int Operand, int Field, int FieldSize)[] Patterns =
        [
            ("MainMode", "48 8B 05 ?? ?? ?? ?? 48 85 C0 0F 84 ?? ?? ?? ?? 8B 40 28", 3, 18, 1),
            ("MainModePlay", "48 8B 05 ?? ?? ?? ?? 48 85 C0 0F 84 ?? ?? ?? ?? 80 78 38 00 0F 84 ?? ?? ?? ?? 48 89 D7", 3, 18, 1),
            ("Gui", "48 8B 05 ?? ?? ?? ?? 48 85 C0 0F 84 ?? ?? ?? ?? 4C 8B B8 98 00 00 00", 3, 19, 4),
            ("Difficulty", "48 8B 05 ?? ?? ?? ?? 48 85 C0 74 ?? 81 78 6C 0F 47 95 BF", 3, 14, 1),
            ("Objective", "48 8B 15 ?? ?? ?? ?? 48 85 D2 0F 84 ?? ?? ?? ?? 80 7A 6C 00", 3, 0, 0),
            ("Character", "48 8B 15 ?? ?? ?? ?? 48 85 D2 0F 84 ?? ?? ?? ?? 8B 7B 38", 3, 0, 0),
        ];
    }
}
