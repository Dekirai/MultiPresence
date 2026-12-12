namespace MultiPresence.Models.ROEE;

internal static partial class MemoryReader
{
    private const string LumsPattern = "48 8B 0D ?? ?? ?? ?? 33 FF E8 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? 48 85 C0 74 ?? 39 78 30 74 ?? 48 8B 81 80 1B 00 00 8B 38 BA 01 00 00 00 E8 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? 48 85 C0 74 ?? 83 78 30 00 74 ?? 48 8B 81 80 1B 00 00 03 78 04";
    private static readonly SignaturePattern PlayerGetter = SignaturePattern.Parse("48 8B 01 48 8B D9 8B FA FF 90 10 01 00 00 3B F8 73 ?? 48 8B 83 08 01 00 00 48 8B 04 F8");

    private sealed record LumsLayout(ulong Manager, uint PlayersOffset, uint ScoresOffset, byte ActiveOffset);

    private static LumsLayout ResolveLums(ulong hit)
    {
        ulong manager = CodePatterns.Relative(hit, 3, 7);
        ulong getter = CodePatterns.Relative(hit, 10, 14);
        uint scores = Hypervisor.Read<uint>(hit + 34, true);
        byte active = Hypervisor.Read<byte>(hit + 28, true);
        if (manager != CodePatterns.Relative(hit, 17, 21) || manager != CodePatterns.Relative(hit, 53, 57) ||
            getter != CodePatterns.Relative(hit, 46, 50) || scores != Hypervisor.Read<uint>(hit + 71, true) ||
            active != Hypervisor.Read<byte>(hit + 64, true) ||
            PlayerGetter.IndexOf(Hypervisor.ReadArray(getter + 10, PlayerGetter.Length, true)) != 0)
            throw new InvalidDataException("Invalid Rayman Origins Enhanced Edition Lums operands.");
        return new LumsLayout(manager, Hypervisor.Read<uint>(getter + 31, true), scores, active);
    }

    private static int? ReadLums(LumsLayout layout)
    {
        const int slots = 4;
        if (!Hypervisor.TryRead(layout.Manager, out ulong manager, true) || manager == 0) return null;
        ulong playersField = manager + layout.PlayersOffset;
        ulong scoresField = manager + layout.ScoresOffset;
        if (!Hypervisor.TryRead(playersField + 8, out uint playersCount, true) || playersCount != slots ||
            !Hypervisor.TryRead(scoresField + 8, out uint scoresCount, true) || scoresCount != slots ||
            !Hypervisor.TryRead(playersField, out ulong players, true) || players == 0 ||
            !Hypervisor.TryRead(scoresField, out ulong scores, true) || scores == 0) return null;

        int total = 0;
        bool any = false;
        for (uint slot = 0; slot < slots; slot++)
        {
            if (!Hypervisor.TryRead(players + slot * 8, out ulong player, true)) return null;
            if (player == 0) continue;
            if (!Hypervisor.TryRead(player + layout.ActiveOffset, out int active, true)) return null;
            if (active == 0) continue;
            if (!Hypervisor.TryRead(scores + slot * 4, out int score, true) || score is < 0 or > 100000) return null;
            any = true;
            total += score;
        }
        return any && Hypervisor.TryRead(layout.Manager, out ulong current, true) && current == manager &&
            Hypervisor.TryRead(playersField, out ulong currentPlayers, true) && currentPlayers == players &&
            Hypervisor.TryRead(scoresField, out ulong currentScores, true) && currentScores == scores ? total : null;
    }
}
