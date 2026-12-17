namespace MultiPresence.Models.GOW
{
    internal static partial class MemoryReader
    {
        private sealed record StatsState(int? Level, int? Health, int? MaxHealth, int Hacksilver, int Experience);

        private static StatsState? ReadStats(ulong soldier)
        {
            var wallet = ReadWallet();
            if (wallet == null)
            {
                return null;
            }

            var power = Attribute(soldier, Hash(PowerLevelAttribute));
            return new StatsState(
                power.HasValue && float.IsFinite(power.Value) ? Math.Max(1, (int)power.Value) : null,
                Round(ReadFloat(soldier + fields["Health"])),
                MaxHealth(soldier),
                wallet.Value.Hacksilver,
                wallet.Value.Experience);
        }

        private static int? Round(float value)
        {
            return float.IsFinite(value) && value >= 0 && value < 1000000 ? (int)Math.Floor(value + 0.5) : null;
        }

        private static float? Attribute(ulong instance, ulong hash)
        {
            var manager = Pointer(addresses["AttributeManager"]);
            if (manager == 0 || instance == 0 || (ReadUInt(instance + fields["AttributeFlags"]) & fields["AttributeFlagMask"]) == 0)
            {
                return null;
            }

            var table = Hypervisor.ReadArray(manager + fields["AttributeTable"], (int)fields["AttributeTableSize"], true);
            for (var offset = 0; offset + 16 <= table.Length; offset += 16)
            {
                if (BitConverter.ToUInt64(table, offset) == hash)
                {
                    var index = (ulong)offset / 16 * 4;
                    return ReadFloat(instance + fields["AttributeA"] + index) + ReadFloat(instance + fields["AttributeB"] + index);
                }
            }

            return null;
        }

        private static int? MaxHealth(ulong soldier)
        {
            var creature = Pointer(soldier + fields["HealthCreature"]);
            var definition = Pointer(soldier + fields["HealthDefinition"]);
            if (definition == 0)
            {
                return null;
            }

            var formula = definition + fields["Formula"];
            var terms = Pointer(formula);
            var count = ReadInt(formula + fields["FormulaCount"]);
            if (count is < 0 or > 64 || (count > 0 && terms == 0))
            {
                return null;
            }

            var total = 0f;
            for (var index = 0; index < count; index++)
            {
                var term = Pointer(terms + 8UL * (ulong)index);
                if (term == 0)
                {
                    continue;
                }

                var target = ReadByte(term + fields["TermSource"]) switch
                {
                    0 => creature,
                    1 => soldier,
                    4 => 0UL,
                    _ => ulong.MaxValue
                };
                if (target == ulong.MaxValue)
                {
                    return null;
                }

                var hash = Hypervisor.Read<ulong>(term, true);
                var value = target == 0 || hash == 0 ? null : Attribute(target, hash);
                if (value.HasValue)
                {
                    total += ReadFloat(term + fields["TermWeight"]) * value.Value;
                }
            }

            if (ReadByte(formula + fields["FormulaNegate"]) != 0)
            {
                total = -total;
            }

            var norm = ReadFloat(formula + fields["FormulaNorm"]);
            var scaled = ReadFloat(formula + fields["FormulaScale"]) * total;
            if (norm > 0)
            {
                scaled = Math.Min(Math.Max(scaled / norm, ReadFloat(addresses["ClampLow"])), ReadFloat(addresses["ClampHigh"]));
                scaled = ReadByte(formula + fields["FormulaCurve"]) switch
                {
                    0 => scaled * norm,
                    3 => scaled * scaled * scaled * norm,
                    _ => float.NaN
                };
            }

            var baseValue = ReadFloat(formula + fields["FormulaBase"]);
            var result = ReadByte(formula + fields["FormulaMode"]) switch
            {
                0 => baseValue * (ReadByte(formula + fields["FormulaNoPlusOne"]) != 0 ? scaled : scaled + ReadFloat(addresses["One"])),
                1 => baseValue + scaled,
                _ => float.NaN
            };
            return Round(Math.Min(Math.Max(result, ReadFloat(formula + fields["FormulaMin"])), ReadFloat(formula + fields["FormulaMax"])));
        }

        private static (int Hacksilver, int Experience)? ReadWallet()
        {
            var count = ReadUInt(addresses["ResourceCount"]);
            var holder = Pointer(addresses["ResourceKeys"]);
            var database = Pointer(addresses["ResourceDatabase"]);
            var containers = Pointer(addresses["ResourceContainers"]);
            if (count is 0 or >= 64 || holder == 0 || database == 0 || containers == 0)
            {
                return null;
            }

            var keys = Pointer(holder);
            var hero = Hash(HeroWallet);
            for (var index = 0UL; keys != 0 && index < count; index++)
            {
                if (Hypervisor.Read<ulong>(keys + 16 * index, true) == hero)
                {
                    var container = containers + fields["ResourceStride"] * index;
                    return (Resource(container, database, HacksilverResource), Resource(container, database, ExperienceResource));
                }
            }

            return null;
        }

        private static int Resource(ulong container, ulong database, string name)
        {
            var tree = Pointer(database + fields["DatabaseTree"]);
            var count = ReadUInt(database + fields["DatabaseCount"]);
            var hash = Hash(name);
            var node = 0UL;
            while (tree != 0 && node < count)
            {
                var stored = Hypervisor.Read<ulong>(tree + 16 * node + fields["NodeHash"], true);
                if (stored == hash)
                {
                    var index = ReadUInt(tree + 16 * node);
                    var bits = Pointer(container + fields["ResourceBits"]);
                    var entries = Pointer(container + fields["ResourceEntries"]);
                    if (bits == 0 || entries == 0 || ((ReadUInt(bits + 4UL * (index >> 5)) >> (int)(index & 31)) & 1) == 0)
                    {
                        return 0;
                    }

                    return ReadInt(entries + ((ulong)index << (int)fields["ResourceShift"]) + fields["ResourceValue"]);
                }

                if (stored == ulong.MaxValue)
                {
                    break;
                }

                node = 2 * node + 1 + (hash > stored ? 1UL : 0UL);
            }

            throw Invalid("resource " + name + " not found");
        }
    }
}
