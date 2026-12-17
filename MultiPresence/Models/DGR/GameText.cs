using System.Globalization;

namespace MultiPresence.Models.DGR
{
    internal static class GameText
    {
        public const string FinalLevel = "99 Showdowns in Hell";
        public const string Drinking = "Drinking with Femme";
        public const string Searching = "Searching the Bar";

        private static readonly string[] Difficulties = ["Straight", "Strong"];

        public static string Level(int level) => "Level " + level.ToString(CultureInfo.InvariantCulture);

        public static string Difficulty(int value) => value >= 0 && value < Difficulties.Length ? Difficulties[value] : "";
    }
}
