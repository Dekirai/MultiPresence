namespace MultiPresence.Models.PRAG
{
    internal static partial class MemoryReader
    {
        private sealed record PlayerState(int? Health, int? MaxHealth);

        private static PlayerState ReadPlayer()
        {
            var manager = Pointer(addresses["Character"]);
            if (manager == 0)
            {
                return new PlayerState(null, null);
            }

            Require(manager, CharacterManagerType, "character manager");
            var handle = Pointer(manager + 0x90);
            if (handle == 0)
            {
                return new PlayerState(null, null);
            }

            Require(handle, PlayerHandleType, "player handle");
            var core = Pointer(handle + 0x20);
            if (core == 0)
            {
                return new PlayerState(null, null);
            }

            Require(core, CharacterCoreType, "player core");
            var updater = Pointer(core + 0xA8);
            if (updater == 0)
            {
                return new PlayerState(null, null);
            }

            Require(updater, PlayerUpdaterType, "player updater");
            var hitPoint = Pointer(updater + 0x148);
            if (hitPoint == 0)
            {
                return new PlayerState(null, null);
            }

            Require(hitPoint, HitPointType, "player hit points");
            var health = ReadInt(hitPoint + 0x18);
            var maximum = ReadInt(hitPoint + 0x20);
            if (maximum <= 0 || health < 0 || health > maximum)
            {
                return new PlayerState(null, null);
            }

            return new PlayerState(health, maximum);
        }

        private static string ReadDifficulty()
        {
            var system = Pointer(addresses["Difficulty"]);
            if (system == 0)
            {
                return "";
            }

            Require(system, DifficultyLevelSystemType, "difficulty system");
            return GameText.Difficulty(ReadUInt(system + fields["Difficulty"]));
        }
    }
}
