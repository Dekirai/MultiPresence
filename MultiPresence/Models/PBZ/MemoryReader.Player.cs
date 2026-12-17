namespace MultiPresence.Models.PBZ
{
    internal static partial class MemoryReader
    {
        private static GameSnapshot? ReadPlayer(ulong instance, ulong pawn)
        {
            ulong attributes = ObjectProperty(pawn, "AttributeSetBase");
            if (ClassName(attributes) != AttributeClass) return null;
            float? health = Attribute(attributes, "Health");
            float? maxHealth = Attribute(attributes, "Health_Max");
            if (health is not >= 0 || maxHealth is not > 0 || maxHealth > 1000000) return null;

            int? days = OptionalInt(pawn, "RemainingDays");
            int? dust = OptionalInt(pawn, "ConsciousnessDust");
            if (days is < 0 or > 999) days = null;
            if (dust < 0) dust = null;

            return new GameSnapshot
            {
                State = "Ingame",
                Difficulty = GameText.Difficulty(EnumName(instance, "DifficultMode", DifficultyEnum)),
                Health = (int)MathF.Round(Math.Min(health.Value, maxHealth.Value)),
                MaxHealth = (int)MathF.Round(maxHealth.Value),
                Days = days,
                Dust = dust
            };
        }

        private static float? Attribute(ulong attributes, string name)
        {
            var (field, offset) = Property(attributes, name);
            if (field == 0) return null;
            if (Name(Pointer(field + StructType)) != AttributeStruct) throw Invalid("attribute " + name);
            float value = Hypervisor.Read<float>(attributes + (ulong)offset + AttributeCurrent, true);
            return float.IsFinite(value) ? value : null;
        }

        private static string EnumName(ulong obj, string name, string type)
        {
            var (field, offset) = Property(obj, name);
            if (field == 0) return "";
            ulong enumeration = Pointer(field + EnumType);
            if (Name(enumeration) != type) throw Invalid("enum " + name);
            int value = Hypervisor.Read<byte>(obj + (ulong)offset, true);
            int count = Hypervisor.Read<int>(enumeration + EnumCount, true);
            if (count is < 1 or > 256 || value >= count) return "";
            ulong entries = Pointer(enumeration + EnumNames) & ~1UL;
            string entry = FName(entries + (ulong)value * 8);
            string prefix = type + "::";
            return entry.StartsWith(prefix, StringComparison.Ordinal) ? entry[prefix.Length..] : "";
        }
    }
}
