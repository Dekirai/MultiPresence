// Official English map labels from the game's own CH_Mes_Main_Sys_MapName (main story) and
// AO_Mes_Main_Sys_MapName (Separate Ways) message resources,
// extracted read-only from the user's Resident Evil 4 Remake installation (Steam build 22377325).
// Game text copyright belongs to CAPCOM. Areas without a map label only show their region.
using System.Collections.Frozen;

namespace MultiPresence.Models.RE4R
{
    public static class Locations
    {
        public sealed record Result(string Region, string Room, string Source, string Confidence)
        {
            public string FullLocation => Room.Length == 0 ? Region : Region.Length == 0 ? Room : $"{Region} / {Room}";
        }

        public static Result Get(int mapSceneId, string room)
        {
            string region = GetRegion(mapSceneId);
            if (room.Length > 0)
            {
                return new Result(region, room, "Map label", "Mapped area");
            }

            return region.Length > 0 ? new Result(region, "", "Map region", "Region only") : new Result("", "", "", "Unknown");
        }

        public static string GetRegion(int mapSceneId)
        {
            return mapSceneId switch
            {
                10000 => "Village",
                20000 => "Castle",
                30000 => "Island",
                _ => "",
            };
        }

        public static string GetName(Guid id)
        {
            return Names.GetValueOrDefault(id) ?? string.Empty;
        }

        private static readonly FrozenDictionary<Guid, string> Names = new Dictionary<Guid, string>
        {
            [new("2d828842-2314-4152-a5f5-b4d98f7dbef4")] = "Hunter's Lodge",
            [new("3f599d8c-369a-4654-9faa-b61358935734")] = "Village Square",
            [new("9275491f-e636-474a-948c-273ffe139c85")] = "Town Hall",
            [new("b9c837aa-5830-4b61-bf32-ee167682710e")] = "Abandoned Factory",
            [new("ae642fec-0e9b-460d-9d60-52107cf193a9")] = "Valley",
            [new("1bf30221-cb18-4be7-8c60-e2b033f1fc62")] = "Village Chief's Manor",
            [new("421888a5-651c-45e3-90ff-8de0b8b28564")] = "Farm",
            [new("f8f6b8dc-b520-4ea1-8465-457e0f97e0c5")] = "Villa",
            [new("17887fed-7e90-4edd-bb64-a3151eab11cc")] = "Checkpoint",
            [new("60c15875-43ef-403a-8913-373c7b39e9a9")] = "Church",
            [new("6858c0bb-e8df-420f-a92c-bc9e73eacba4")] = "Fish Farm",
            [new("22c8e964-73de-4ff7-9906-c92d884f709f")] = "Quarry",
            [new("d8314fc2-fcfe-4068-b2d2-9d27cafe0222")] = "Slaughterhouse",
            [new("791d19da-7bc6-4b25-8462-62e799d65e69")] = "Forest Altar",
            [new("dab2dd40-3b45-4a81-b6d8-377b62dbee66")] = "Lake",
            [new("bf446493-80e6-42ce-9db7-453dce92b836")] = "Lakeside Settlement",
            [new("5609aa40-73bb-43d3-8899-9e0348453948")] = "Small Cave Shrine",
            [new("f9c4b7b9-ec73-45ab-89eb-df36906e34d4")] = "Boat House",
            [new("831ddab6-ff0d-4960-805d-ff557e6ca8fa")] = "Mural Cave",
            [new("3d63f62b-e68f-437a-b6ac-5be88e90381d")] = "Large Cave Shrine",
            [new("8ff5eab0-8bbc-4189-957e-d28475dc2580")] = "Chapel",
            [new("77e3ed60-f7e8-4c58-ade2-6a688730b35a")] = "Castle Gate",
            [new("39d9d2bc-08b2-45cb-a7af-fb4b8ddda285")] = "Audience Chamber",
            [new("01a08f85-c36e-4276-8508-3ea3ffd436f4")] = "Dungeons",
            [new("2b60c425-951f-4534-b0ac-c300bbd0992c")] = "Treasury",
            [new("6ccd2322-f41b-4339-9207-870c52386c5a")] = "Water Hall",
            [new("c576ed9e-e5e7-4ddd-ac36-ca38dcc02a40")] = "Wine Cellar",
            [new("98b9b69f-ccf9-4849-8c20-f7026a229b8c")] = "Bindery",
            [new("72886140-7090-413a-a418-9e55b65f6490")] = "Castle Battlements",
            [new("d0ce3701-2b3f-4963-86ee-66cf54966db7")] = "Courtyard",
            [new("9a862042-080f-4b82-bcf2-d12b8a6e9f9c")] = "Gallery",
            [new("ccf94fa4-f44a-4e50-81d9-90ff58400527")] = "Mausoleum",
            [new("3dfe3247-ee6f-4ad7-95e5-5c26a6cc6eda")] = "Library",
            [new("db623f87-eb8b-4b92-a596-51a5ce159871")] = "Grand Hall",
            [new("4fd149b8-a0fb-4a5b-85c3-59bcf2760dd9")] = "Armory",
            [new("66c44f3a-aeef-45e3-b29e-3f95c54e871c")] = "Dining Hall",
            [new("1159ed72-621d-4f12-b971-eefaaa5f60c6")] = "Ballroom",
            [new("c7946542-27b6-448c-8e96-28523ae4de77")] = "Ancient Chantry",
            [new("7286eb4b-a079-4bf9-95cf-0473da70ce3e")] = "Antechamber",
            [new("db92e30a-1557-41a9-bb56-c50c7a86f72b")] = "Throne Room",
            [new("71ba9905-c528-4417-a4fa-acbd97db610a")] = "Dock",
            [new("be1af815-c301-4639-873d-c91829fce19a")] = "Stopover",
            [new("d7fd2fb0-4b85-498e-90a8-4f388cf36c9c")] = "Mines",
            [new("a1d7157e-c395-46aa-bcd7-41dd8ddd2f48")] = "Underground Laboratory",
            [new("9ea2bd1e-c8a8-4141-8c46-0eb65aeaca3e")] = "Blast Furnace",
            [new("82a1e1bd-6bdf-4ac5-9b9b-001c7f808081")] = "Hive",
            [new("c9b3876c-22c9-4d22-bc38-74b1ce49b086")] = "Depths",
            [new("7b84fffc-4a17-4282-9e98-69178335f21b")] = "Clock Tower",
            [new("faf4be46-df2b-41c4-b656-f46ac43efe8a")] = "Wharf",
            [new("ed5077e1-8b3d-4b29-a8bd-1874f21cd6f3")] = "Utilities",
            [new("bf67f830-9f3e-498f-8a71-818e6686d61f")] = "Freezer",
            [new("e4559029-2658-43a7-808c-2edf97e55604")] = "Dissection",
            [new("e399fc47-52ca-42e8-8ed5-0518d6d3c2ac")] = "Surveillance",
            [new("e0778f0d-1854-47e6-9c38-633ce2bb8ee4")] = "Holding Cell",
            [new("f99314b8-7d5d-4bee-ab21-2362126f86fb")] = "Incubation Lab",
            [new("a78a7260-3e15-4032-b577-3e5590bf7107")] = "Systems",
            [new("3935c3ae-0a96-48ef-b3a6-588bc1acde65")] = "Facility 1 Storage",
            [new("c518845d-cc10-440f-b19b-65d73e449641")] = "Facility 2",
            [new("c5c12f41-bb20-4df4-8a55-1952ebcb29e1")] = "Cargo Depot",
            [new("4093338d-b23b-44bb-8a0b-612e621c9519")] = "Waste Disposal",
            [new("8051af19-42dd-400e-abd8-bf987c626e4b")] = "Amber Storeroom",
            [new("4c09d52e-7b43-4467-af0c-74906e330aed")] = "Campsite",
            [new("5ef7f77d-7715-4a73-99e0-1dd43117aede")] = "Ruins",
            [new("b554e3c0-01c3-40e7-acc7-a46af2b2925a")] = "Stronghold",
            [new("e26e665f-2e46-4dd9-ab3f-506cbc8f0daa")] = "Bulwark Gate",
            [new("fc97db00-080d-47f3-864f-44bc87a205ac")] = "Specimen Storage",
            [new("f16b3fa3-c60f-4dbc-bb34-ab4d24541f68")] = "Sanctuary Approach",
            [new("43630c30-17c8-4cb0-86b1-4276967e6dba")] = "Sanctuary",
            [new("8bb9485a-a05f-4a52-b364-4cfcb260a1e2")] = "Luis's Laboratory",
            [new("138b14a8-c744-4166-896c-49605162209c")] = "Loading Docks",
            [new("eb644740-213d-433f-8f0b-c4f8b45824b5")] = "Underground Passage",
            [new("f8b09e1b-142a-4621-a716-6f72d2a6d742")] = "Cliffside Ruins",
            [new("0ccfd95b-1af6-4715-9668-3577c9957dc4")] = "Cliff",
            [new("ea56cb3f-f336-4712-91b8-c652dbda1abc")] = "Fortified Tower",
            [new("36c02cab-ba43-46b9-a741-940dda45a1d7")] = "Hall of Tribulation",
            [new("f828796c-0797-4d04-b525-b223fee3b859")] = "Treasure Room",
            [new("94920b8f-6bf5-48bf-a6f8-33f2d946b01d")] = "Collection Room",
            [new("5d2a606f-c4fd-470b-88ff-eac7c00c3892")] = "Gregorio's Waterway",
            [new("98125082-bcee-4226-a32a-b1a22c556eaa")] = "Cavern",
            [new("5febada6-9709-41c2-9b00-50041f3ce72b")] = "Path of Penitence",
            [new("33012ef3-6fd1-4b98-8840-3e916d12fc3b")] = "Facility 1 Loft",
            [new("109c727b-fc07-495b-a71c-fb1ce5d31509")] = "Freight Lift",
            [new("deade4f9-d2a7-4948-a22b-5a7b69ac75c5")] = "Laboratory Storage",
            [new("af7ba6e4-5605-4754-be97-e5fd49407611")] = "The Amber Laboratory",
            [new("1906ce43-e8b4-43ab-8327-f397ee1c42a3")] = "Monitoring Room",
            [new("7ca753f0-fc11-4662-bbc1-bf7658ded890")] = "Behavioral Testing",
            [new("d32eaa51-c0a2-4af9-b75a-b9337320b051")] = "Comms Control Room",
            [new("2c482e0d-0ba0-4c5f-97d2-9c74704d868f")] = "Guard Tower",
            [new("131c0968-dc94-458e-a964-81f9f40bf2b8")] = "Defensive Line",
        }.ToFrozenDictionary();
    }
}
