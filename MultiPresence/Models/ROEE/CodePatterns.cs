namespace MultiPresence.Models.ROEE;

internal static class CodePatterns
{
    internal static ulong Relative(ulong instruction, int displacement, int end)
    {
        var module = Hypervisor.Process?.MainModule ?? throw Invalid("main module");
        long start = module.BaseAddress.ToInt64();
        int operand = Hypervisor.Read<int>(instruction + (uint)displacement, true);
        long target = checked((long)instruction + end + operand);
        if (target < start || target > start + module.ModuleMemorySize - 8) throw Invalid("relative target");
        return (ulong)target;
    }

    internal static ulong[] Resolve(string[] signatures, int optionalIndex)
    {
        var module = Hypervisor.Process?.MainModule ?? throw Invalid("main module");
        ulong start = (ulong)module.BaseAddress.ToInt64();
        var header = Hypervisor.ReadArray(start, 4096, true);
        int pe = BitConverter.ToInt32(header, 0x3c);
        if (BitConverter.ToUInt16(header) != 0x5a4d || pe < 64 || pe > header.Length - 24 ||
            BitConverter.ToUInt32(header, pe) != 0x4550 || BitConverter.ToUInt16(header, pe + 4) != 0x8664)
            throw Invalid("PE header");
        int count = BitConverter.ToUInt16(header, pe + 6);
        int table = pe + 24 + BitConverter.ToUInt16(header, pe + 20);
        if (count is < 1 or > 96 || table + count * 40 > header.Length) throw Invalid("section table");

        var patterns = signatures.Select(SignaturePattern.Parse).ToArray();
        var hits = new ulong[patterns.Length];
        int overlap = patterns.Max(p => p.Length) - 1;
        const int block = 1024 * 1024;
        for (int section = table; section < table + count * 40; section += 40)
        {
            uint flags = BitConverter.ToUInt32(header, section + 36);
            // Game logic is in read-only executable code, irrespective of the PE section name.
            if ((flags & 0xE0000020) != 0x60000020) continue;
            uint rva = BitConverter.ToUInt32(header, section + 12);
            uint size = BitConverter.ToUInt32(header, section + 8);
            if ((ulong)rva + size > (ulong)module.ModuleMemorySize) throw Invalid("section size");
            for (long offset = 0; offset < size; offset += block)
            {
                ulong address = start + rva + (ulong)offset;
                var bytes = Hypervisor.ReadArray(address, (int)Math.Min(block + overlap, size - offset), true);
                for (int i = 0; i < patterns.Length; i++)
                {
                    var pattern = patterns[i];
                    byte first = pattern.Bytes[0] ?? throw Invalid("signature prefix");
                    int limit = Math.Min(block, bytes.Length - pattern.Length + 1);
                    for (int pos = 0; pos < limit; pos++)
                    {
                        int next = bytes.AsSpan(pos, limit - pos).IndexOf(first);
                        if (next < 0) break;
                        pos += next;
                        if (pattern.IndexOf(bytes.AsSpan(pos, pattern.Length)) != 0) continue;
                        if (hits[i] == 0) hits[i] = address + (uint)pos;
                        else if (i == optionalIndex) hits[i] = ulong.MaxValue;
                        else throw Invalid("ambiguous signature " + (i + 1));
                    }
                }
            }
        }
        if (hits[optionalIndex] == ulong.MaxValue) hits[optionalIndex] = 0;
        for (int i = 0; i < hits.Length; i++)
            if (i != optionalIndex && hits[i] == 0) throw Invalid("missing signature " + (i + 1));
        return hits;
    }

    private static InvalidDataException Invalid(string field) => new("Rayman Origins Enhanced Edition: invalid " + field + ".");
}
