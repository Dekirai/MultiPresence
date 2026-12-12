using System.Globalization;

namespace MultiPresence.Models.PHAS
{
    public static class GameText
    {
        private static readonly Dictionary<(int LevelType, bool Restricted), string> Maps = new Dictionary<(int LevelType, bool Restricted), string>

        {
            [(4, false)] = "10 Ridgeview Court",
            [(9, false)] = "13 Willow Street",
            [(3, false)] = "42 Edgefield Road",
            [(1, false)] = "6 Tanglewood Drive",
            [(6, false)] = "Bleasdale Farmhouse",
            [(5, true)] = "Brownstone High School Restricted",
            [(5, false)] = "Brownstone High School",
            [(11, false)] = "Camp Woodwind",
            [(7, false)] = "Grafton Farmhouse",
            [(10, false)] = "Maple Lodge Campsite",
            [(13, false)] = "Nell's Diner",
            [(12, true)] = "Point Hope Restricted",
            [(12, false)] = "Point Hope",
            [(8, true)] = "Prison Restricted",
            [(8, false)] = "Prison",
            [(2, true)] = "Sunny Meadows Restricted",
            [(2, false)] = "Sunny Meadows",
            [(14, false)] = "Test_Map",
            [(0, false)] = "Training",
        };
        private static readonly Dictionary<(int LevelType, bool Restricted, int SeasonalEvent), string> EventMaps = new Dictionary<(int LevelType, bool Restricted, int SeasonalEvent), string>

        {
            [(6, false, 5)] = "Elderwood Palace Lodge",
            [(11, false, 5)] = "Coffee World",
            [(7, false, 5)] = "Cauldron Lake",
            [(13, false, 5)] = "Oh Deer Diner",
        };
        private static readonly Dictionary<int, string> Difficulties = new Dictionary<int, string>
        {
            { 0, "Amateur" },
            { 1, "Intermediate" },
            { 2, "Professional" },
            { 3, "Nightmare" },
            { 4, "Insanity" },
            { 5, "Challenge Mode" },
            { 6, "Custom" },
            { 7, "Custom" },
            { 8, "Custom" },
            { 9, "Apocalypse" },
            { 10, "Apocalypse" },
            { 11, "Apocalypse" }
        };
        private static readonly Dictionary<string, string> DifficultyKeys = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Contract_Amateur", "Amateur" },
            { "Contract_Intermediate", "Intermediate" },
            { "Contract_Professional", "Professional" },
            { "Contract_Nightmare", "Nightmare" },
            { "Contract_Insanity", "Insanity" },
            { "Contract_Apocalypse", "Apocalypse" },
            { "Contract_Challenge", "Challenge Mode" },
            { "Contract_Custom", "Custom" }
        };
        public static string GetDifficulty(int id, string nameKey = "")
        {
            if (!string.IsNullOrEmpty(nameKey) && DifficultyKeys.TryGetValue(nameKey, out var localized))
            {
                return localized;
            }

            return Difficulties.TryGetValue(id, out var name) ? name : id.ToString(CultureInfo.InvariantCulture);
        }

        public static string GetMap(int levelType, bool restricted = false, int seasonalEvent = 0)
        {
            if (EventMaps.TryGetValue((levelType, restricted, seasonalEvent), out var eventName))
            {
                return eventName;
            }

            return Maps.TryGetValue((levelType, restricted), out var name) ? name : levelType.ToString(CultureInfo.InvariantCulture);
        }

        public static string GetRoom(string nativeName)
        {
            if (string.IsNullOrWhiteSpace(nativeName) || nativeName.Any(char.IsControl))
            {
                return "";
            }

            return nativeName.Trim();
        }
    }
}
