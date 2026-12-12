namespace MultiPresence.Models.NA
{
    internal static partial class MemoryReader
    {
        private sealed record PlayerState(uint Handle, ulong Instance, string Character, int Level, int Health, int MaxHealth, int Funds, int Experience);

        private static PlayerState? ReadPlayer()
        {
            var handle = ReadUInt(addresses["PlayerHandle"]);
            if (handle == 0)
            {
                return null;
            }

            var index = (handle >> (int)fields["HandleShift"]) & 0xFFFF;
            var table = Pointer(addresses["HandleTable"]);
            if (table == 0 || index >= ReadUInt(addresses["HandleCount"]))
            {
                return null;
            }

            var entry = table + ((ulong)index << (int)fields["HandleStride"]);
            if (((ReadUInt(entry) ^ handle) & 0xFFFFFF00) != 0)
            {
                return null;
            }

            var info = Pointer(entry + fields["EntityInfo"]);
            if (info == 0 || (ReadByte(info + fields["EntityFlags"]) & fields["EntityFlagMask"]) != 0)
            {
                return null;
            }

            var instance = Pointer(info + fields["EntityObject"]);
            if (instance == 0 || TypeName(instance) != PlayerType || Pointer(instance + fields["EntityBackPointer"]) != info)
            {
                return null;
            }

            var level = ReadInt(instance + fields["Level"]);
            var health = ReadInt(instance + fields["Health"]);
            var baseHealth = ReadInt(instance + fields["MaxHealthBase"]);
            var bonusHealth = ReadInt(instance + fields["MaxHealthBonus"]);
            var funds = ReadInt(addresses["Funds"]);
            var experience = ReadInt(addresses["Experience"]);
            if (level is < 1 or > MaximumLevel || health < 0 || baseHealth is < 1 or > 99999 || bonusHealth is < 0 or > 99999 || funds is < 0 or > MaximumFunds || experience is < 0 or > MaximumFunds)
            {
                return null;
            }

            var character = GameText.Character(ReadUInt(instance + fields["PlayerId"]));
            return new PlayerState(handle, instance, character, level, health, baseHealth + bonusHealth, funds, experience);
        }
    }
}
