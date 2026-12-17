namespace MultiPresence.Models.PBZ
{
    internal static class GameText
    {
        private static readonly Dictionary<string, string> Difficulties = new()
        {
            ["Easy"] = "Wayfarer",
            ["Normal"] = "Pathbreaker",
            ["Hard"] = "Hellwalker",
            ["NightMare"] = "66 Days"
        };

        public static string Difficulty(string value) => Difficulties.GetValueOrDefault(value, "");
    }
}
