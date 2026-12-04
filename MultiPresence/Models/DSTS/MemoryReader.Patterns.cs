namespace MultiPresence.Models.DSTS
{
    internal static partial class MemoryReader
    {
        private const string GameDataPattern = "48 8B 05 ?? ?? ?? ?? 48 85 C0 0F 85 ?? ?? ?? ?? B9 ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 89 44 24 30 48 85 C0 0F 84 ?? ?? ?? ?? 48 8D 0D ?? ?? ?? ?? 48 89 08 33 C9 48 89 48 08";
        private const string GameDataStorePattern = "88 88 B8 00 00 00 48 89 05 ?? ?? ?? ??";
        private const string PlayerDataPattern = "B9 ?? ?? 00 00 E8 ?? ?? ?? ?? 48 89 44 24 48 48 85 C0 74 ?? 48 8B C8 E8 ?? ?? ?? ?? EB ?? 48 8B C7 48 89 46 40";
        private const string PlayerInitPattern = "48 8B D9 C6 41 10 00 48 83 C1 10 4C 8D 05 ?? ?? ?? ?? BA 40 00 00 00 E8 ?? ?? ?? ?? 33 ED 48 C7 43 64 01 00 00 00 48 89 6B 50 48 89 6B 58";
        private const string DifficultyPattern = "E8 ?? ?? ?? ?? 48 8D 8B 94 00 00 00 89 83 80 00 00 00";
        private const string BodyTypePattern = "0F 11 83 D0 01 00 00 89 AB E0 01 00 00";
        private const string LocationPattern = "8B 91 F0 01 00 00 48 81 C1 F4 01 00 00 E9 ?? ?? ?? ??";
        private const string LocationInitPattern = "E8 ?? ?? ?? ?? 48 8D BB F0 01 00 00 48 8B F0";
        private const string ScenePattern = "48 8B 81 F8 00 00 00 48 8B 40 38 8B 40 40 C3 CC 48 8B 81 F8 00 00 00 48 83 C0 08 C3 CC CC CC CC 48 8B 05 ?? ?? ?? ?? C3";
        private const string SceneCreatePattern = "33 C9 48 89 8B E8 00 00 00 48 89 8B F0 00 00 00 48 89 8B F8 00 00 00 48 89 8B 00 01 00 00 48 89 1D ?? ?? ?? ??";
        private static ulong gameSlot, gameTable, sceneSlot, defaultName, moduleBase, moduleSize;
        private static ulong playerOffset, nameOffset, nameSize, levelOffset, playTimeOffset, yenOffset;
        private static ulong difficultyOffset, bodyOffset, numberOffset, prefixOffset;
        private static ulong currentSceneOffset, pendingSceneOffset, sceneInfoOffset, sceneIdOffset;
        private static int processId;
        private static DateTime nextScan;

        private static void ResolveAddresses()
        {
            var process = Hypervisor.Process ?? throw Invalid("process");
            if (process.Id != processId)
            {
                Reset();
                processId = process.Id;
            }
            if (gameSlot != 0 && sceneSlot != 0) return;
            if (DateTime.UtcNow < nextScan) throw Invalid("pattern scan (retry pending)");
            nextScan = DateTime.UtcNow.AddSeconds(30);

            var module = process.MainModule ?? throw Invalid("module");
            ulong start = (ulong)module.BaseAddress.ToInt64();
            uint size = checked((uint)module.ModuleMemorySize);
            var hits = Scan(start, size, GameDataPattern, GameDataStorePattern, PlayerDataPattern, PlayerInitPattern, DifficultyPattern,
                BodyTypePattern, LocationPattern, LocationInitPattern, ScenePattern, SceneCreatePattern);

            ulong game = Target(hits[0], 3, 7, start, size);
            ulong table = Target(hits[0], 43, 47, start, size);
            ulong scene = Target(hits[8], 35, 39, start, size);
            if (Target(hits[1], 9, 13, start, size) != game || Target(hits[9], 33, 37, start, size) != scene) throw Invalid("pattern cross-check");

            ulong number = Hypervisor.Read<uint>(hits[6] + 2, true);
            ulong current = Hypervisor.Read<uint>(hits[8] + 3, true);
            if (Hypervisor.Read<uint>(hits[7] + 8, true) != number || Hypervisor.Read<uint>(hits[9] + 19, true) != current) throw Invalid("offset cross-check");

            playerOffset = Hypervisor.Read<byte>(hits[2] + 36, true);
            nameOffset = Hypervisor.Read<byte>(hits[3] + 5, true);
            nameSize = Hypervisor.Read<uint>(hits[3] + 19, true);
            defaultName = Target(hits[3], 14, 18, start, size);
            levelOffset = Hypervisor.Read<byte>(hits[3] + 33, true);
            playTimeOffset = Hypervisor.Read<byte>(hits[3] + 41, true);
            yenOffset = Hypervisor.Read<byte>(hits[3] + 45, true);
            difficultyOffset = Hypervisor.Read<uint>(hits[4] + 14, true);
            bodyOffset = Hypervisor.Read<uint>(hits[5] + 3, true);
            numberOffset = number;
            prefixOffset = Hypervisor.Read<uint>(hits[6] + 9, true);
            currentSceneOffset = current;
            pendingSceneOffset = Hypervisor.Read<uint>(hits[9] + 5, true);
            sceneInfoOffset = Hypervisor.Read<byte>(hits[8] + 10, true);
            sceneIdOffset = Hypervisor.Read<byte>(hits[8] + 13, true);
            if (playerOffset == 0 || nameSize is 0 or > 0x100 || new[] { nameOffset, levelOffset, playTimeOffset, yenOffset, difficultyOffset, bodyOffset, prefixOffset, pendingSceneOffset, sceneInfoOffset, sceneIdOffset }.Any(offset => offset is 0 or > 0x1000))
                throw Invalid("pattern operands");

            moduleBase = start;
            moduleSize = size;
            gameTable = table;
            sceneSlot = scene;
            gameSlot = game;
        }

        private static ulong Target(ulong match, int operand, int end, ulong start, uint size)
        {
            long target = (long)match + end + Hypervisor.Read<int>(match + (ulong)operand, true);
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

            if (hits.Any(hit => hit == 0)) throw Invalid("missing pattern");
            return hits;
        }
    }
}
