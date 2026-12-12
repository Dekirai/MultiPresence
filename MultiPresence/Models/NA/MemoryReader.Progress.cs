namespace MultiPresence.Models.NA
{
    internal static partial class MemoryReader
    {
        private static (string Title, string Objective) ReadMainScenario()
        {
            return GameText.MainScenario(ReadInt(addresses["MainScenario"]));
        }
    }
}
