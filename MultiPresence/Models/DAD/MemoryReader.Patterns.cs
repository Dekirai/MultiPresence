namespace MultiPresence.Models.DAD
{
    internal static partial class MemoryReader
    {
        private const string WorldPattern = "48 8B 05 ?? ?? ?? ?? 48 83 C4 28 C3 33 C0";
        private const string NamesPattern = "48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 8B D8 C6 05 ?? ?? ?? ?? 01";
        private const string SubsystemsPattern = "48 8B B8 28 02 00 00 48 85 FF 0F 84 ?? ?? ?? ?? 40 38 2D ?? ?? ?? ?? 74 ?? 48 85 DB 74 ?? 48 8B CB E8 ?? ?? ?? ?? 48 81 C7 00 01 00 00";
        private const string BpmPattern = "80 B9 CC 00 00 00 00 74 ?? F3 0F 10 81 C8 00 00 00 F3 41 0F 11 00 C3";
        private const string SoundPattern = "48 83 EC 28 48 8B 89 C8 00 00 00 48 85 C9 74 ?? 41 B8 01 00 00 00 C7 44 24 30 00 00 00 00 48 8D 54 24 30 E8 ?? ?? ?? ?? 8B 44 24 30 0F 57 C0 F3 48 0F 2A C0 F3 0F 59 05";
        private const string ComponentLengthPattern = "8B 81 2C 04 00 00 C3";
        private const string TextPattern = "48 8B 51 30 48 83 C1 20 48 85 D2 48 8D 42 08 48 0F 44 C1 C3";
        private const string SoundLengthPattern = "41 83 F8 02 75 ?? 8B 41 2C 89 02 33 C0 C3 41 83 F8 01 75 ?? F3 0F 10 49 54";
        private static ulong worldSlot, namesPool, subsystemsOffset, bpmValueOffset, bpmSetOffset, soundOffset, componentLengthOffset;
        private static ulong localizedOffset, sourceOffset, localizedStringOffset, soundSamplesOffset, soundFrequencyOffset, textDisplayFunction;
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
            if (worldSlot != 0 && namesPool != 0 && soundSamplesOffset != 0) return;
            if (DateTime.UtcNow < nextScan) throw Invalid("pattern scan (retry pending)");
            nextScan = DateTime.UtcNow.AddSeconds(30);

            var module = process.MainModule ?? throw Invalid("module");
            process.Refresh();
            var fmod = process.Modules.Cast<System.Diagnostics.ProcessModule>().FirstOrDefault(value => string.Equals(value.ModuleName, "fmod.dll", StringComparison.OrdinalIgnoreCase)) ?? throw Invalid("FMOD module");
            ulong start = (ulong)module.BaseAddress.ToInt64();
            uint size = checked((uint)module.ModuleMemorySize);
            var hits = Scan(start, size, WorldPattern, NamesPattern, SubsystemsPattern, BpmPattern, SoundPattern, ComponentLengthPattern, TextPattern);
            var fmodHits = Scan((ulong)fmod.BaseAddress.ToInt64(), checked((uint)fmod.ModuleMemorySize), SoundLengthPattern);

            ulong world = Target(hits[0], start, size);
            ulong names = Target(hits[1], start, size);
            ulong subsystems = Hypervisor.Read<uint>(hits[2] + 41, true);
            ulong bpmSet = Hypervisor.Read<uint>(hits[3] + 2, true);
            ulong bpmValue = Hypervisor.Read<uint>(hits[3] + 13, true);
            ulong sound = Hypervisor.Read<uint>(hits[4] + 7, true);
            ulong componentLength = Hypervisor.Read<uint>(hits[5] + 2, true);
            ulong localized = Hypervisor.Read<byte>(hits[6] + 3, true);
            ulong source = Hypervisor.Read<byte>(hits[6] + 7, true);
            ulong localizedString = Hypervisor.Read<byte>(hits[6] + 14, true);
            ulong samples = Hypervisor.Read<byte>(fmodHits[0] + 8, true);
            ulong frequency = Hypervisor.Read<byte>(fmodHits[0] + 24, true);
            if (subsystems is 0 or > 0x1000 || bpmSet is 0 or > 0x1000 || bpmValue is 0 or > 0x1000 || sound is 0 or > 0x1000 || componentLength is 0 or > 0x1000 ||
                localized == 0 || source == 0 || localizedString == 0 || samples == 0 || frequency == 0) throw Invalid("pattern operands");

            worldSlot = world;
            namesPool = names;
            subsystemsOffset = subsystems;
            bpmSetOffset = bpmSet;
            bpmValueOffset = bpmValue;
            soundOffset = sound;
            componentLengthOffset = componentLength;
            localizedOffset = localized;
            sourceOffset = source;
            localizedStringOffset = localizedString;
            textDisplayFunction = hits[6];
            soundSamplesOffset = samples;
            soundFrequencyOffset = frequency;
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

            if (hits.Any(hit => hit == 0)) throw Invalid("missing pattern");
            return hits;
        }
    }
}
