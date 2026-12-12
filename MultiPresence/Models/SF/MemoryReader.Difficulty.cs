namespace MultiPresence.Models.SF;

internal static partial class MemoryReader
{
    // The game writes GetGameDifficulty's result to the player's BlackboardStatus in both setup paths.
    private const string DifficultyPattern = "BA 39 75 DB 32 48 8B 88 ?? ?? ?? ?? E8 ?? ?? ?? ?? 33 D2 48 8B CF 48 8B D8 E8 ?? ?? ?? ?? 48 8D 4C 24 ?? 88 83 ?? ?? ?? ?? E8 ?? ?? ?? ?? 44 0F B6 C0 BA 3B 00 00 00";
    private const string DifficultyCheckPattern = "48 8B 5F 28 48 8B CF E8 ?? ?? ?? ?? 48 8B C8 33 D2 E8 ?? ?? ?? ?? 48 8D 4C 24 ?? 88 83 ?? ?? ?? ?? E8 ?? ?? ?? ?? 44 0F B6 C0 BA 3B 00 00 00";

    private static uint ResolveDifficulty(ulong hit, ulong check)
    {
        uint offset = Hypervisor.Read<uint>(hit + 37, true);
        if (offset > 0x1000 || offset != Hypervisor.Read<uint>(check + 29, true) ||
            CodePatterns.Relative(hit, 26, 30) != CodePatterns.Relative(check, 18, 22))
            throw new InvalidDataException("Sonic Frontiers: inconsistent difficulty operands.");
        return offset;
    }

    private static string ReadDifficulty(ulong playerStatus, uint offset)
    {
        if (playerStatus == 0 || !Hypervisor.TryRead(playerStatus + offset, out byte value, true)) return "";
        return value switch { 0 => "Easy", 1 => "Normal", 2 => "Hard", 3 => "Extreme", _ => "" };
    }
}
