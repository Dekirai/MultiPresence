namespace MultiPresence.Models.DSTS
{
    internal static class GameText
    {
        private static readonly string[] Difficulties = ["", "Story", "Balanced", "Hard", "Mega", "Mega +"];
        private static readonly string[] BodyTypes = ["Type A", "Type B"];

        public static string GetDifficulty(int value) => value >= 1 && value < Difficulties.Length ? Difficulties[value] : "";

        public static string GetBodyType(int value) => value >= 0 && value < BodyTypes.Length ? BodyTypes[value] : "";
    }
}
