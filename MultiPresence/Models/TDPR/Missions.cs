namespace MultiPresence.Models.TDPR
{
    internal static class Missions
    {
        private const string DarkProject = "The Dark Project";
        private const string TarnishedMirror = "The Tarnished Mirror";

        private static readonly Dictionary<int, (string Campaign, string Mission)> Names = new()
        {
            [1] = (DarkProject, "A Keeper's Training"),
            [2] = (DarkProject, "Lord Bafford's Manor"),
            [3] = (DarkProject, "Break from Cragscleft Prison"),
            [4] = (DarkProject, "Down in the Bonehoard"),
            [5] = (DarkProject, "Assassins"),
            [6] = (DarkProject, "The Sword"),
            [7] = (DarkProject, "The Haunted Cathedral"),
            [9] = (DarkProject, "The Lost City"),
            [10] = (DarkProject, "Undercover"),
            [11] = (DarkProject, "Return to the Cathedral"),
            [12] = (DarkProject, "Escape!"),
            [13] = (DarkProject, "Strange Bedfellows"),
            [14] = (DarkProject, "Into The Maw of Chaos"),
            [15] = (DarkProject, "Thieves' Guild"),
            [16] = (DarkProject, "The Mage Towers"),
            [17] = (DarkProject, "Song of the Caverns"),
            [18] = (DarkProject, "Blooper Reel"),
            [21] = (TarnishedMirror, "A Lone Vessel Docked"),
            [22] = (TarnishedMirror, "Faraway Tides"),
            [23] = (TarnishedMirror, "The Whispering Reefs"),
            [24] = (TarnishedMirror, "Untold Fathoms"),
        };

        private static readonly string[] Difficulties = ["Normal", "Hard", "Expert", "Impossible"];

        public static bool TryGet(int number, out (string Campaign, string Mission) mission) => Names.TryGetValue(number, out mission);

        public static string Difficulty(int? value) => value is >= 0 and < 4 ? Difficulties[value.Value] : "";
    }
}
