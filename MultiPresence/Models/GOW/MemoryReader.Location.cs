namespace MultiPresence.Models.GOW
{
    internal static partial class MemoryReader
    {
        private static ulong lastPlayer;
        private static int lastRegion = -1;

        private sealed record LocationState(string Realm, string Region);

        private static void ForgetRegion()
        {
            lastPlayer = 0;
            lastRegion = -1;
        }

        private static LocationState? ReadLocation(ulong player, ulong soldier)
        {
            if (player != lastPlayer)
            {
                lastPlayer = player;
                lastRegion = -1;
            }

            var zone = ReadZone(soldier);
            if (zone == 0)
            {
                zone = Pointer(soldier + fields["ZoneFallback"]);
            }

            if (zone == 0 || TypeName(zone) != ZoneType)
            {
                return null;
            }

            var realms = ReadList(addresses["LocationTables"], RealmType);
            var regions = ReadList(addresses["LocationTables"] + 8, RegionType);
            if (realms == null || regions == null)
            {
                return null;
            }

            var regionHash = 0UL;
            var slot = Lookup(Pointer(addresses["ZoneMap"]), Hash(Hypervisor.ReadString(zone + fields["ZoneName"], 64, true)), 16, 8);
            if (slot != 0)
            {
                regionHash = Hypervisor.Read<ulong>(slot, true);
            }

            var index = -1;
            for (var entry = 0; regionHash != 0 && entry < regions.Value.Count; entry++)
            {
                var descriptor = Pointer(regions.Value.Entries + fields["RegionStride"] * (ulong)entry + fields["EntryDescriptor"]);
                if (descriptor != 0 && Hypervisor.Read<ulong>(descriptor, true) == regionHash)
                {
                    index = entry;
                    break;
                }
            }

            if (index >= 0)
            {
                lastRegion = index;
            }
            else if (lastRegion >= 0 && lastRegion < regions.Value.Count)
            {
                index = lastRegion;
            }
            else
            {
                return new LocationState("", "");
            }

            var region = GameText.Region(DescriptorText(regions.Value.Entries + fields["RegionStride"] * (ulong)index));
            var realm = "";
            for (var entry = 0; entry < realms.Value.Count; entry++)
            {
                var address = realms.Value.Entries + fields["RealmStride"] * (ulong)entry;
                var first = ReadInt(address + fields["RealmFirst"]);
                var count = ReadInt(address + fields["RealmCount"]);
                if (index >= first && index < first + count)
                {
                    realm = GameText.Realm(DescriptorText(address));
                    break;
                }
            }

            return new LocationState(realm, region == realm ? "" : region);
        }

        private static (ulong Entries, int Count)? ReadList(ulong address, string type)
        {
            var list = Pointer(address);
            if (list == 0)
            {
                return null;
            }

            var count = ReadInt(list + fields["ListCount"]);
            var entries = Pointer(list + fields["ListEntries"]);
            if (entries == 0 || count is <= 0 or >= 4096 || TypeName(entries) != type)
            {
                return null;
            }

            return (entries, count);
        }

        private static int DescriptorText(ulong entry)
        {
            var descriptor = Pointer(entry + fields["EntryDescriptor"]);
            return descriptor == 0 ? -1 : ReadInt(descriptor + fields["DescriptorText"]);
        }

        private static ulong ReadZone(ulong soldier)
        {
            if ((ReadByte(soldier + fields["ZoneForce"]) & fields["ZoneForceBit"]) != 0)
            {
                return Pointer(soldier + fields["Zone"]);
            }

            var controller = Pointer(soldier + fields["Controller"]);
            var mode = controller == 0 ? 0 : ReadInt(controller + fields["ControllerMode"]);
            var vehicle = 0UL;
            if (mode is 2 or 3)
            {
                vehicle = Pointer(controller + fields["Vehicle"]);
            }
            else if (mode == 4)
            {
                var mount = Pointer(controller + fields["Mount"]);
                if (mount != 0 && (ReadByte(mount + fields["MountFlag"]) & 1) != 0)
                {
                    vehicle = Pointer(controller + fields["Vehicle"]);
                    if (vehicle == 0)
                    {
                        return 0;
                    }
                }
            }

            if (vehicle != 0)
            {
                var server = Pointer(addresses["ObjectServer"]);
                var item = server == 0 ? 0 : Pointer(server + 8UL * Hypervisor.Read<ushort>(vehicle + fields["VehicleIndex"], true) + fields["ServerTable"]);
                return item == 0 ? 0 : Pointer(item + fields["ObjectZone"]);
            }

            return unchecked(ReadUInt(soldier + fields["SoldierState"]) - 1) <= 1 ?Pointer(soldier + fields["Zone"]) : 0;
        }
    }
}
