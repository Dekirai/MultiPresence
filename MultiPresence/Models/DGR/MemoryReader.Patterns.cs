namespace MultiPresence.Models.DGR
{
    internal static partial class MemoryReader
    {
        private const string WorldPattern = "48 8B 05 ?? ?? ?? ?? 4C 8B C3 49 8B 08 48 39 81 C0 02 00 00 74 ?? FF C2 49 83 C0 08";
        private const string NamesPattern = "40 53 48 83 EC 20 80 3D ?? ?? ?? ?? 00 48 8B D9 74 ?? 48 8D 05 ?? ?? ?? ?? 48 8B D1 48 8B C8 48 83 C4 20 5B E9 ?? ?? ?? ?? 48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 8B D3 C6 05 ?? ?? ?? ?? 01";
        private const string LevelLabelPattern = "48 8B 0D ?? ?? ?? ?? 48 85 C9 0F 84 ?? ?? ?? ?? 48 85 D2 0F 84 ?? ?? ?? ?? 45 33 C0 E8 ?? ?? ?? ?? 48 85 C0 0F 84 ?? ?? ?? ?? 48 8B 88 28 02 00 00 48 85 C9 74 ?? E8 ?? ?? ?? ?? 48 8B D8 48 85 C0 74 ?? 48 8B C8 E8 ?? ?? ?? ?? 84 C0 74 ??";
        private const string WorldSubsystemsPattern = "33 DB 49 8D 8F E8 09 00 00 48 8B D3 E8 ?? ?? ?? ?? 49 8B CF 48 8B D8 E8";
        private const string DifficultyPattern = "E8 ?? ?? ?? ?? 84 C0 75 ?? 48 8B 83 D0 02 00 00 48 85 C0 74 ?? 8B 88 00 01 00 00 83 F9 01 7E ?? B0 01 39 8B 9C 01 00 00 74 ?? 0F B6 83 54 02 00 00";
        private const string ProgressGetterPattern = "48 89 5C 24 08 57 48 83 EC 20 48 8B F9 33 C9 E8 ?? ?? ?? ?? 80 3D ?? ?? ?? ?? 00 48 8B D8 74 ?? 48 85 C0 74 ?? 48 8B C8 E8 ?? ?? ?? ?? EB ?? 48 85 DB 74 ?? 33 C9 E8 ?? ?? ?? ?? 48 85 C0 74 ?? 48 8D 50 30 48 63 40 38 3B 43 38 7F ?? 48 8B C8 48 8B 43 30 48 39 14 C8 75 ?? B0 01 EB ?? 32 C0 84 C0 75 ?? 33 DB 48 8D 8F 00 01 00 00 48 8B D3 48 8B 5C 24 30 48 83 C4 20 5F E9 ?? ?? ?? ??";
        private const string SubsystemLookupPattern = "48 89 5C 24 08 57 48 83 EC 20 48 8B DA 48 8B F9 48 85 D2 0F 84 ?? ?? ?? ?? 80 3D ?? ?? ?? ?? 00 48 89 54 24 38 74 ?? 48 8B CA E8 ?? ?? ?? ?? 48 8D 4F 08";
        private const string FinalLevelPattern = "40 53 48 83 EC 20 48 8B D9 E8 ?? ?? ?? ?? 84 C0 75 ?? 48 8B 83 D0 02 00 00 48 85 C0 74 ?? 8B 88 00 01 00 00 83 F9 01 7E ?? 39 8B 9C 01 00 00 75 ?? B0 01";

        private static void ResolveAddresses()
        {
            var process = Hypervisor.Process ?? throw Invalid("process");
            if (process.Id != processId)
            {
                Reset();
                processId = process.Id;
            }
            if (worldSlot != 0) return;
            if (DateTime.UtcNow < nextScan) throw new InvalidDataException("Waiting to retry Drunken Goddess Reflux patterns.");
            nextScan = DateTime.UtcNow.AddSeconds(30);

            var module = process.MainModule ?? throw Invalid("module");
            moduleStart = (ulong)module.BaseAddress.ToInt64();
            moduleSize = checked((uint)module.ModuleMemorySize);
            var header = Hypervisor.ReadArray(moduleStart, 4096, true);
            int pe = BitConverter.ToInt32(header, 0x3C);
            if (BitConverter.ToUInt16(header) != 0x5A4D || pe < 64 || pe > header.Length - 24 ||
                BitConverter.ToUInt32(header, pe) != 0x4550 || BitConverter.ToUInt16(header, pe + 4) != 0x8664) throw Invalid("PE header");
            int count = BitConverter.ToUInt16(header, pe + 6);
            int table = pe + 24 + BitConverter.ToUInt16(header, pe + 20);
            if (count is < 1 or > 96 || table + count * 40 > header.Length) throw Invalid("PE section table");

            var patterns = new[] { WorldPattern, NamesPattern, LevelLabelPattern, WorldSubsystemsPattern, DifficultyPattern }.Select(SignaturePattern.Parse).ToArray();
            var prefixes = patterns.Select(p => p.Bytes.TakeWhile(b => b.HasValue).Select(b => b.GetValueOrDefault()).ToArray()).ToArray();
            var hits = new ulong[patterns.Length];
            int overlap = patterns.Max(p => p.Length) - 1;
            const int chunk = 1024 * 1024;
            for (int i = 0; i < count; i++)
            {
                int section = table + i * 40;
                if ((BitConverter.ToUInt32(header, section + 36) & 0x20000000) == 0) continue;
                uint length = BitConverter.ToUInt32(header, section + 8);
                uint rva = BitConverter.ToUInt32(header, section + 12);
                if ((ulong)rva + length > moduleSize) throw Invalid("executable section");
                for (long offset = 0; offset < length; offset += chunk)
                {
                    ulong address = moduleStart + rva + (ulong)offset;
                    byte[] bytes = Hypervisor.ReadArray(address, (int)Math.Min(length - offset, chunk + overlap), true);
                    for (int j = 0; j < patterns.Length; j++)
                    {
                        var pattern = patterns[j];
                        for (int pos = 0; pos <= bytes.Length - pattern.Length; pos++)
                        {
                            int found = bytes.AsSpan(pos).IndexOf(prefixes[j]);
                            if (found < 0) break;
                            pos += found;
                            if (pos > bytes.Length - pattern.Length) break;
                            if (pattern.IndexOf(bytes.AsSpan(pos, pattern.Length)) < 0) continue;
                            ulong match = address + (ulong)pos;
                            if (hits[j] != 0 && hits[j] != match) throw Invalid("ambiguous pattern");
                            hits[j] = match;
                        }
                    }
                }
            }
            if (hits.Any(hit => hit == 0)) throw Invalid("missing pattern");

            ulong world = hits[0], names = hits[1], label = hits[2], worldSubsystems = hits[3], difficulty = hits[4];
            ulong pool = Target(names, 21, 25);
            if (Target(names, 44, 48) != pool || Target(names, 8, 13) != Target(names, 58, 63)) throw Invalid("name patterns disagree");

            ulong getter = Target(label, 55, 59);
            ulong finalLevel = Target(label, 71, 75);
            if (!Matches(getter, ProgressGetterPattern) || !Matches(finalLevel, FinalLevelPattern)) throw Invalid("progress patterns");
            ulong lookup = Target(getter, 123, 127);
            if (Target(worldSubsystems, 13, 17) != lookup || !Matches(lookup, SubsystemLookupPattern)) throw Invalid("subsystem patterns disagree");

            ruleOffset = Hypervisor.Read<int>(difficulty + 12, true);
            levelCountOffset = Hypervisor.Read<int>(difficulty + 23, true);
            gameLevelOffset = Hypervisor.Read<int>(difficulty + 36, true);
            if (Target(finalLevel, 10, 14) != Target(difficulty, 1, 5) ||
                Hypervisor.Read<int>(finalLevel + 21, true) != ruleOffset ||
                Hypervisor.Read<int>(finalLevel + 32, true) != levelCountOffset ||
                Hypervisor.Read<int>(finalLevel + 43, true) != gameLevelOffset) throw Invalid("level patterns disagree");

            namesPool = pool;
            instanceOffset = Hypervisor.Read<int>(label + 45, true);
            instanceSubsystems = Hypervisor.Read<int>(getter + 105, true);
            worldSubsystemsOffset = Hypervisor.Read<int>(worldSubsystems + 5, true);
            subsystemMap = Hypervisor.Read<byte>(lookup + (ulong)SignaturePattern.Parse(SubsystemLookupPattern).Length - 1, true);
            difficultyOffset = Hypervisor.Read<int>(difficulty + 45, true);
            worldSlot = Target(world, 3, 7);
        }

        private static ulong Target(ulong match, int operand, int end)
        {
            long target = (long)match + end + Hypervisor.Read<int>(match + (ulong)operand, true);
            if (target < (long)moduleStart || target > (long)(moduleStart + moduleSize) - 8) throw Invalid("pattern target");
            return (ulong)target;
        }

        private static bool Matches(ulong address, string signature)
        {
            var pattern = SignaturePattern.Parse(signature);
            return pattern.IndexOf(Hypervisor.ReadArray(address, pattern.Length, true)) == 0;
        }
    }
}
