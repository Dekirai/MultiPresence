namespace MultiPresence.Models.DAD
{
    internal static partial class MemoryReader
    {
        private static GameSnapshot ReadScore(GameSnapshot snapshot, ulong instance)
        {
            var playersField = Field(instance, "LocalPlayers");
            if (playersField == 0) return snapshot;
            ulong players = instance + (ulong)playersField;
            int count = Hypervisor.Read<int>(players + 8, true);
            ulong data = Pointer(players);
            if (count is < 1 or > 4 || data == 0) return snapshot;

            ulong local = Pointer(data);
            ulong controller = ObjectProperty(local, "PlayerController");
            ulong playerState = ObjectProperty(controller, "PlayerState");
            if (!IsA(playerState, "PagodaPlayerState")) return snapshot;

            ulong attributes = ObjectProperty(playerState, "PlayerOnlyAttributeSet");
            ulong scores = ObjectProperty(playerState, "ScoreComponent");
            if (!IsA(attributes, "PagodaPlayerOnlyAttributeSet")) return snapshot;

            float? score = Attribute(attributes, "TotalCombatScore");
            float? combo = Attribute(attributes, "ComboCount");
            int maxComboField = IsA(scores, "PagodaPlayerStateScoreComponent") ? Field(scores, "MaxComboCount") : 0;
            int? maxCombo = maxComboField == 0 ? null : Hypervisor.Read<int>(scores + (ulong)maxComboField, true);
            if (maxCombo is < 0 or > 1000000) throw Invalid("max combo");
            if (ObjectProperty(controller, "PlayerState") != playerState || ObjectProperty(playerState, "PlayerOnlyAttributeSet") != attributes) return snapshot;

            return snapshot with
            {
                Score = score.HasValue ? (int)Math.Floor(score.Value + 0.5f) : null,
                Combo = combo.HasValue ? (int)Math.Floor(combo.Value + 0.5f) : null,
                MaxCombo = maxCombo
            };
        }

        private static float? Attribute(ulong attributes, string name)
        {
            int field = Field(attributes, name);
            int current = Member(StructOf(attributes, name), "CurrentValue");
            if (field == 0 || current < 0) return null;
            float value = Hypervisor.Read<float>(attributes + (ulong)(field + current), true);
            if (!float.IsFinite(value) || value < 0 || value > 1000000000) throw Invalid(name);
            return value;
        }
    }
}
