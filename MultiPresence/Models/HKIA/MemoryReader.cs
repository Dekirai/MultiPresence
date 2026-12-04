using System.Text;

namespace MultiPresence.Models.HKIA
{
    internal static partial class MemoryReader
    {
        private const int MaxPlayers = 2;
        private const int ConnectedPlayer = 2;
        private const int StartRegion = 1;
        private static readonly Dictionary<(ulong, string), ulong> fields = new();
        private static readonly Dictionary<ulong, (string Name, string Namespace)> classes = new();

        public static void Reset()
        {
            liaisonSlot = levelSlot = sessionSlot = 0;
            resolved = false;
            traitOffset = currentLevelOffset = levelInfoOffset = sceneNameOffset = phaseOffset = subPhaseOffset = modelOffset = 0;
            readyPhase = readySubPhase = 0;
            processId = 0;
            nextScan = DateTime.MinValue;
            fields.Clear();
            classes.Clear();
        }

        public static GameSnapshot ReadSnapshot()
        {
            ResolveAddresses();
            ulong level = Singleton(levelSlot, "LevelManager", "Sunblink");
            if (level == 0 || Pointer(level + Field(level, "transitionCoroutine")) != 0 ||
                Hypervisor.Read<int>(level + phaseOffset, true) != readyPhase || Hypervisor.Read<int>(level + subPhaseOffset, true) != readySubPhase)
                return new GameSnapshot { State = "Loading" };

            ulong current = Pointer(level + currentLevelOffset);
            ulong info = current == 0 ? 0 : Pointer(current + levelInfoOffset);
            if (info == 0) return new GameSnapshot { State = "Loading" };
            var type = Class(info);
            if (type == ("LevelInformation", "Sunblink") && Text(Pointer(info + sceneNameOffset)).Contains("HKR_MainMenu", StringComparison.Ordinal))
                return new GameSnapshot();
            if (type != ("IslandLevelInformation", "Sunblink.Game")) return new GameSnapshot { State = "Loading" };

            ulong liaison = Singleton(liaisonSlot, "LocalPlayerTeleportLiaison", "Sunblink.Game");
            ulong trait = liaison == 0 ? 0 : Pointer(liaison + traitOffset);
            if (trait == 0 || Class(trait) != ("TeleportPlayerActionClientTrait", "Sunblink.Game")) return new GameSnapshot { State = "Loading" };
            ulong player = Pointer(trait + Field(trait, "<GameObject>k__BackingField"));
            if (player == 0 || Class(player) != ("ClientGameObject", "Sunblink.Game") ||
                Hypervisor.Read<byte>(player + Field(player, "<IsDestroyedOrWillBeDestroyed>k__BackingField"), true) != 0)
                return new GameSnapshot { State = "Loading" };

            ulong location = LocationTrait(player);
            if (location == 0) return new GameSnapshot { State = "Loading" };
            int region = Hypervisor.Read<int>(location + Field(location, "<LastMacroRegion>k__BackingField"), true);
            if (region is < 0 or > 255) throw Invalid("region");
            ulong data = Pointer(location + Field(location, "<CurrentLocation>k__BackingField"));
            if (region == 0 && data == 0) return new GameSnapshot { State = "Loading" };

            string area = Locations.GetRegion(region == 0 ? StartRegion : region);
            string place = data == 0 ? "" : Locations.GetLocation(Text(Pointer(data + Field(data, "SerializedName"))));
            var snapshot = new GameSnapshot { State = "Ingame", Region = area, Location = place == area ? "" : place };
            snapshot = ReadSession(snapshot);

            if (Pointer(level + currentLevelOffset) != current || Pointer(liaison + traitOffset) != trait) return new GameSnapshot { State = "Loading" };
            return snapshot;
        }

        private static ulong LocationTrait(ulong player)
        {
            ulong list = Pointer(player + Field(player, "trackedTraits"));
            if (list == 0) return 0;
            ulong items = Pointer(list + 0x10);
            int count = Hypervisor.Read<int>(list + 0x18, true);
            if (items == 0 || count is < 0 or > 512 || count > Hypervisor.Read<int>(items + 0x18, true)) throw Invalid("trait list");
            for (int i = 0; i < count; i++)
            {
                ulong tracked = Pointer(items + 0x20 + (ulong)i * 8);
                if (tracked == 0) continue;
                ulong trait = Pointer(tracked + Field(tracked, "Trait"));
                if (trait != 0 && Class(trait) == ("LocationIndicatorClientTrait", "Sunblink.Game")) return trait;
            }
            return 0;
        }

        private static GameSnapshot ReadSession(GameSnapshot snapshot)
        {
            if (sessionSlot == 0) return snapshot;
            ulong manager = Singleton(sessionSlot, "GameSessionManager", "Sunblink.GameSession");
            ulong model = manager == 0 ? 0 : Pointer(manager + modelOffset);
            if (model == 0) return snapshot;
            int status = Hypervisor.Read<int>(model + Field(model, "otherPlayerConnectionStatus"), true);
            if (status is < 0 or > 8) throw Invalid("session status");
            return snapshot with { Players = status == ConnectedPlayer ? 2 : 1, MaxPlayers = MaxPlayers };
        }

        private static ulong Singleton(ulong slot, string expectedClass, string expectedNamespace)
        {
            ulong klass = Pointer(slot);
            if (klass < 0x10000 || (klass & 7) != 0) return 0;
            if (Class(klass, true) != ("SingletonInterface`3", "Sunblink")) throw Invalid("singleton type");
            ulong statics = Pointer(klass + 0xB8);
            ulong instance = statics == 0 ? 0 : Pointer(statics);
            if (instance == 0) return 0;
            var type = Class(instance);
            if (type.Name.Length == 0) return 0;
            if (type != (expectedClass, expectedNamespace)) throw Invalid(expectedClass);
            return Pointer(instance + 0x10) == 0 ? 0 : instance;
        }

        private static (string Name, string Namespace) Class(ulong address, bool isClass = false)
        {
            ulong klass = isClass ? address : Pointer(address);
            if (classes.TryGetValue(klass, out var cached)) return cached;
            if (!Address(klass) || (klass & 7) != 0 ||
                !Hypervisor.TryRead<ulong>(klass + 0x10, out ulong name, true) || !Address(name) || !Hypervisor.TryRead<byte>(name, out _, true) ||
                !Hypervisor.TryRead<ulong>(klass + 0x18, out ulong space, true) || !Address(space) || !Hypervisor.TryRead<byte>(space, out _, true))
                return ("", "");
            var value = (CString(name), CString(space));
            classes[klass] = value;
            return value;
        }

        private static bool Address(ulong address) => address is >= 0x10000 and <= 0x7FFFFFFFFFFF;

        private static ulong Field(ulong instance, string name)
        {
            ulong klass = Pointer(instance);
            if (fields.TryGetValue((klass, name), out ulong cached)) return cached;
            for (ulong type = klass, depth = 0; type != 0 && depth < 16; type = Pointer(type + 0x58), depth++)
            {
                ulong list = Pointer(type + 0x80);
                for (ulong index = 0; list != 0 && index < 512; index++)
                {
                    ulong field = list + index * 0x20;
                    if (Pointer(field + 0x10) != type) break;
                    if (CString(Pointer(field)) != name) continue;
                    int offset = Hypervisor.Read<int>(field + 0x18, true);
                    if (offset is < 0x10 or > 0x10000) throw Invalid("field offset for " + name);
                    return fields[(klass, name)] = (ulong)offset;
                }
            }
            throw Invalid("field " + name);
        }

        private static string CString(ulong address) => address == 0 ? "" : Hypervisor.ReadString(address, 96, true);

        private static string Text(ulong address)
        {
            if (address == 0) return "";
            int length = Hypervisor.Read<int>(address + 0x10, true);
            if (length is < 0 or > 512) throw Invalid("string");
            return length == 0 ? "" : Encoding.Unicode.GetString(Hypervisor.ReadArray(address + 0x14, length * 2, true));
        }

        private static ulong Pointer(ulong address) => Hypervisor.Read<ulong>(address, true);

        private static InvalidDataException Invalid(string field) => new("Hello Kitty Island Adventure: invalid " + field + ".");
    }
}
