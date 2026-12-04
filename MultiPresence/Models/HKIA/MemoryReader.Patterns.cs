namespace MultiPresence.Models.HKIA
{
    internal static partial class MemoryReader
    {
        private const string LiaisonPattern = "48 8B 0D ?? ?? ?? ?? 83 B9 ?? ?? ?? ?? 00 75 ?? E8 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 85 C0 74 ?? 48 39 58 28 75 ?? 48 C7 40 28 00 00 00 00";
        private const string LiaisonRegisterPattern = "48 8B 0D ?? ?? ?? ?? 83 B9 ?? ?? ?? ?? 00 75 ?? E8 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? 48 8B D8 83 B9 ?? ?? ?? ?? 00 75 ?? E8 ?? ?? ?? ?? 45 33 C0 33 D2 48 8B CB E8 ?? ?? ?? ?? 84 C0 74 ?? 48 85 DB 74 ?? 48 83 7B 28 00 75 ?? 48 89 7B 28";
        private const string LevelManagerPattern = "48 8B 0D ?? ?? ?? ?? 83 B9 ?? ?? ?? ?? 00 75 ?? E8 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 85 C0 74 ?? 48 8B 40 68 48 85 C0 74 ?? 48 8B 58 28 48 85 DB 74 ?? 48 8B 5B 18";
        private const string LevelReadyPattern = "48 8B 0D ?? ?? ?? ?? 83 B9 ?? ?? ?? ?? 00 75 ?? E8 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 85 C0 74 ?? 83 78 28 06 75 ?? 83 78 2C 10 75 ??";
        private const string SessionManagerPattern = "48 8B 0D ?? ?? ?? ?? 83 B9 ?? ?? ?? ?? 00 75 ?? E8 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 85 C0 74 ?? 4C 8B 40 38 4D 85 C0 74 ?? 48 8B 15 ?? ?? ?? ?? B9 05 00 00 00";
        private static ulong liaisonSlot, levelSlot, sessionSlot;
        private static ulong traitOffset, currentLevelOffset, levelInfoOffset, sceneNameOffset, phaseOffset, subPhaseOffset, modelOffset;
        private static int readyPhase, readySubPhase, processId;
        private static bool resolved;
        private static DateTime nextScan;

        private static void ResolveAddresses()
        {
            var process = Hypervisor.Process ?? throw Invalid("process");
            if (process.Id != processId)
            {
                Reset();
                processId = process.Id;
            }
            if (resolved) return;
            if (DateTime.UtcNow < nextScan) throw new InvalidDataException("Waiting to retry Hello Kitty Island Adventure patterns.");
            nextScan = DateTime.UtcNow.AddSeconds(30);

            var module = process.Modules.Cast<System.Diagnostics.ProcessModule>().FirstOrDefault(value => string.Equals(value.ModuleName, "GameAssembly.dll", StringComparison.OrdinalIgnoreCase)) ?? throw Invalid("GameAssembly module");
            ulong start = (ulong)module.BaseAddress.ToInt64();
            uint size = checked((uint)module.ModuleMemorySize);
            var hits = Scan(start, size, LiaisonPattern, LiaisonRegisterPattern, LevelManagerPattern, LevelReadyPattern, SessionManagerPattern);
            if (hits.Take(4).Any(hit => hit == 0)) throw Invalid("missing pattern");

            ulong liaison = Target(hits[0], start, size);
            ulong level = Target(hits[2], start, size);
            ulong session = hits[4] == 0 ? 0 : Target(hits[4], start, size);
            if (Target(hits[1], start, size) != liaison || Target(hits[3], start, size) != level) throw Invalid("pattern cross-check");

            ulong trait = Hypervisor.Read<byte>(hits[0] + 41, true);
            if (Hypervisor.Read<byte>(hits[0] + 47, true) != trait) throw Invalid("trait offset cross-check");
            currentLevelOffset = Hypervisor.Read<byte>(hits[2] + 41, true);
            levelInfoOffset = Hypervisor.Read<byte>(hits[2] + 50, true);
            sceneNameOffset = Hypervisor.Read<byte>(hits[2] + 59, true);
            phaseOffset = Hypervisor.Read<byte>(hits[3] + 40, true);
            readyPhase = Hypervisor.Read<byte>(hits[3] + 41, true);
            subPhaseOffset = Hypervisor.Read<byte>(hits[3] + 46, true);
            readySubPhase = Hypervisor.Read<byte>(hits[3] + 47, true);
            ulong model = session == 0 ? 0UL : Hypervisor.Read<byte>(hits[4] + 41, true);
            if (new[] { trait, currentLevelOffset, levelInfoOffset, sceneNameOffset, phaseOffset, subPhaseOffset }.Any(offset => offset < 0x10) || (session != 0 && model < 0x10))
                throw Invalid("pattern operands");

            traitOffset = trait;
            modelOffset = model;
            liaisonSlot = liaison;
            levelSlot = level;
            sessionSlot = session;
            resolved = true;
        }

        private static ulong Target(ulong match, ulong start, uint size)
        {
            long target = (long)match + 7 + Hypervisor.Read<int>(match + 3, true);
            if (target < (long)start || target > (long)start + size - 8) throw Invalid("pattern target");
            return (ulong)target;
        }

        private static ulong[] Scan(ulong start, uint size, params string[] signatures)
        {
            var header = Hypervisor.ReadArray(start, 4096, true);
            int pe = BitConverter.ToInt32(header, 0x3C);
            if (BitConverter.ToUInt16(header) != 0x5A4D || pe < 64 || pe > header.Length - 24 ||
                BitConverter.ToUInt32(header, pe) != 0x4550 || BitConverter.ToUInt16(header, pe + 4) != 0x8664) throw Invalid("PE header");
            int count = BitConverter.ToUInt16(header, pe + 6);
            int table = pe + 24 + BitConverter.ToUInt16(header, pe + 20);
            if (count is < 1 or > 96 || table + count * 40 > header.Length) throw Invalid("PE section table");

            var patterns = signatures.Select(SignaturePattern.Parse).ToArray();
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
                if ((ulong)rva + length > size) throw Invalid("executable section");
                for (long offset = 0; offset < length; offset += chunk)
                {
                    ulong address = start + rva + (ulong)offset;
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

            return hits;
        }
    }
}
