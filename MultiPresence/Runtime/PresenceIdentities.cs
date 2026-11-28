using System.Collections.Frozen;

namespace MultiPresence.Runtime;

// Every presence publishes through the shared MultiPresence Discord application. Each identity gives the name
// Discord shows ("Playing <name>") and the art files hosted under ArtBaseUrl/<folder>/<asset>.png. Existing
// games are keyed by their previous Discord application ID and keep that application's name and art; a large
// image key a game never had falls back to its icon.png (or logo.png), as Discord did for the old applications.
internal static class PresenceIdentities
{
    public const string ArtBaseUrl = "https://dekirai.crygod.de/multipresence/games";

    internal sealed record Identity(string Name, FrozenDictionary<string, string> Assets, string? Fallback);

    public static Identity Get(string key)
    {
        return Identities.TryGetValue(key, out var identity)
            ? identity
            : throw new InvalidOperationException($"No Discord presence identity is registered for '{key}'.");
    }

    private static Identity Hosted(string name, string folder, bool icon, params string[] assets)
    {
        var map = assets.ToDictionary(asset => asset, asset => $"{ArtBaseUrl}/{folder}/{asset}.png", StringComparer.OrdinalIgnoreCase);
        var fallback = icon ? $"{ArtBaseUrl}/{folder}/icon.png" : map.GetValueOrDefault("logo");
        return new Identity(name, map.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase), fallback);
    }

    private static readonly FrozenDictionary<string, Identity> Identities = new Dictionary<string, Identity>
    {
        ["1571202130096951326"] = Hosted("BALL x PIT", "ball-x-pit", true, "logo"),
        ["1486344469862420611"] = Hosted("Borderlands 2", "borderlands-2", true, "logo"),
        ["1489591356023115786"] = Hosted("Borderlands GOTY Enhanced", "borderlands-1", true, "logo"),
        ["1394051549348630548"] = Hosted("CODE VEIN", "code-vein", true, "logo"),
        ["1395058700892377190"] = Hosted("Crash Bandicoot 4", "crash-bandicoot-4", true, "logo"),
        ["1396527703255027785"] = Hosted("Crash Bandicoot N. Sane Trilogy", "crash-bandicoot-n-sane-trilogy", true, "logo", "crash1", "crash2", "crash3"),
        ["1271522314248523837"] = Hosted("CRISIS CORE –FINAL FANTASY VII–", "crisis-core-final-fantasy-vii-reunion", true, "logo"),
        ["1566448655983050842"] = Hosted("Croc 2", "croc-2", true, "logo"),
        ["1563470423520317513"] = Hosted("CRYO", "cryo", true, "logo"),
        ["1344011274803220542"] = Hosted("DARK SOULS II", "dark-souls-ii", true, "logo"),
        ["1344011934206529618"] = Hosted("DARK SOULS III", "dark-souls-iii", true, "logo"),
        ["1343654813866528900"] = Hosted("DARK SOULS™ REMASTERED", "dark-souls-i", true, "logo"),
        ["dead-as-disco"] = Hosted("Dead as Disco", "dead-as-disco", false, "logo"),
        ["1358367799285649418"] = Hosted("Devil May Cry", "devil-may-cry-1", true, "logo"),
        ["1358481854235414598"] = Hosted("Devil May Cry 2", "devil-may-cry-2", true, "logo"),
        ["1358354576310534247"] = Hosted("Devil May Cry 3", "devil-may-cry-3", true, "logo"),
        ["1358474125336772771"] = Hosted("Devil May Cry 4", "devil-may-cry-4", true, "logo"),
        ["1358118109004828802"] = Hosted("Devil May Cry 5", "devil-may-cry-5", true, "logo"),
        ["1563798798738923562"] = Hosted("Disney Dreamlight Valley", "disney-dreamlight-valley", true, "logo"),
        ["1358513563446022235"] = Hosted("DmC Devil May Cry", "dmc-devil-may-cry", true, "logo"),
        ["1344571255453515849"] = Hosted("ELDEN RING", "elden-ring", true, "logo"),
        ["1572684677343609012"] = Hosted("Final Fantasy Resonance", "final-fantasy-resonance", true, "logo"),
        ["1332349500572045312"] = Hosted("FINAL FANTASY VII REBIRTH", "final-fantasy-vii-rebirth", true, "logo"),
        ["1270065791957471242"] = Hosted("FINAL FANTASY VII REMAKE", "final-fantasy-vii-remake", true, "logo"),
        ["1457341286649565339"] = Hosted("FINAL FANTASY X", "final-fantasy-x", true, "logo"),
        ["1286960651738288160"] = Hosted("FINAL FANTASY XV", "final-fantasy-xv", true, "logo"),
        ["1285884197084336161"] = Hosted("FINAL FANTASY XVI", "final-fantasy-xvi", true, "logo"),
        ["1426303485208559616"] = Hosted("Granblue Fantasy Relink", "granblue-fantasy-relink", false, "logo"),
        ["1342886727953416313"] = Hosted("Gunfire Reborn", "gunfire-reborn", true, "logo"),
        ["1324797968682979481"] = Hosted("Hogwarts Legacy", "hogwarts-legacy", true, "logo"),
        ["1562380887138631770"] = Hosted("Kingdom Hearts 0.2 Birth by Sleep", "kingdom-hearts-0-2-birth-by-sleep", true, "logo", "darkworld"),
        ["1342148362471866460"] = Hosted("Kingdom Hearts Re:Chain of Memories", "kingdom-hearts-rechain-of-memories", true, "logo", "castle", "traversetown", "agrabah", "olympus", "wonderland", "monstro", "halloweentown", "atlantica", "neverland", "hollowbastion", "acre", "twilighttown", "destiny", "battle", "battle_alt", "idle", "riku", "sora"),
        ["827214883190734889"] = Hosted("Kingdom Hearts Final Mix", "kingdom-hearts-i", true, "logo", "dive", "100acre", "agrabah", "atlantica", "endoftheworld", "hollowbastion", "deepjungle", "wonderland", "traversetown", "neverland", "halloweentown", "monstro", "olympus", "destiny", "disney", "worldmap", "idle", "battle", "battle_alt"),
        ["826145131152408625"] = Hosted("Kingdom Hearts II Final Mix", "kingdom-hearts-ii", true, "logo", "bronze", "silver", "gold", "100acre", "beast", "timelessriver", "disney", "agrabah", "portroyal", "hollowbastion", "atlantica", "spaceparanoids", "halloweentown", "twtnw", "pridelands", "twilighttown", "olymp", "landofdragons", "worldmap", "boss", "field", "idle"),
        ["827190870724837406"] = Hosted("Kingdom Hearts III", "kingdom-hearts-iii", true, "logo", "kingdomhearts", "realm", "quadratum", "departure", "tower", "destinyislands", "dive", "worldmap", "100acre", "arendelle", "monstropolis", "corona", "olympus", "sanfransokyo", "graveyard", "finalworld", "toybox", "twilighttown", "caribbean", "darkworld", "radiantgarden", "battlegates", "scala", "remind"),
        ["839545395368820806"] = Hosted("Kingdom Hearts: Birth by Sleep", "kingdom-hearts-birth-by-sleep", true, "logo", "acre", "destiny", "radiant", "tower", "board", "unknown", "aqua", "ventus", "terra", "worldmap", "cod", "deepspace", "disneytown", "dwarf", "dominion", "graveyard", "mirage", "neverland", "olymp", "tlod", "battle_alt", "idle", "battle"),
        ["906904369151213629"] = Hosted("Kingdom Hearts: Dream Drop Distance", "kingdom-hearts-dream-drop-distance", true, "logo", "musketeers", "traversetown", "prankster", "twtnw", "symphony", "grid", "cloches", "destiny", "mysterious", "radiant", "worldmap", "0", "1", "battle_alt", "battle", "idle"),
        ["1340678671123349546"] = Hosted("Labyrinthine", "labyrinthine", true, "logo", "backrooms", "bamboo", "brick", "carnival", "cornfield", "castle", "fog", "forest", "crypts", "kept", "dead", "manor", "mines", "sewers", "ruins", "swamp", "trenches", "unkept", "snowy"),
        ["1569355364712054825"] = Hosted("Legacy of Kain Defiance Remastered", "legacy-of-kain-defiance-remastered", true, "logo"),
        ["1563488496893558804"] = Hosted("Legacy of Kain Soul Reaver Remastered", "legacy-of-kain-soul-reaver-1", true, "logo"),
        ["1563497877014061078"] = Hosted("Legacy of Kain Soul Reaver 2 Remastered", "legacy-of-kain-soul-reaver-2", true, "logo"),
        ["981534050781122570"] = Hosted("Mega Man 11", "mega-man-11", true, "logo", "acidman", "impactman", "blockman", "tundraman", "bounceman", "torchman", "blastman", "fuseman", "wiley"),
        ["1434620367053525092"] = Hosted("Mega Man Battle Network", "mega-man-battle-network", true, "logo"),
        ["1434620841689092188"] = Hosted("Mega Man Battle Network 2", "mega-man-battle-network-2", true, "logo"),
        ["1434621170854006966"] = Hosted("Mega Man Battle Network 3", "mega-man-battle-network-3", true, "logo"),
        ["1434621259463004341"] = Hosted("Mega Man Battle Network 4", "mega-man-battle-network-4", true, "logo"),
        ["1435202230553673728"] = Hosted("Mega Man Battle Network 5", "mega-man-battle-network-5", true, "logo", "protoman", "colonel"),
        ["1257021467699449866"] = Hosted("Mega Man Battle Network 6", "mega-man-battle-network-6", true, "logo", "falzar", "gregar"),
        ["1434181145234374837"] = Hosted("Mega Man X5", "mega-man-x5", true, "logo"),
        ["1434202150510006314"] = Hosted("Mega Man X6", "mega-man-x6", true, "logo"),
        ["1434314908643889322"] = Hosted("Mega Man X7", "mega-man-x7", true, "logo"),
        ["1434619803204845719"] = Hosted("Mega Man X8", "mega-man-x8", true, "logo"),
        ["1563088056142008380"] = Hosted("Minecraft Dungeons II", "minecraft-dungeons-ii", true, "logo"),
        ["1388911702321664031"] = Hosted("Persona 4 Golden", "persona-4-golden", true, "logo"),
        ["1404353962911469648"] = Hosted("Persona 5 Royal", "persona-5-royal", true, "logo", "battle", "idle"),
        ["1389246400126255136"] = Hosted("Persona 5 Strikers", "persona-5-strikers", true, "logo"),
        ["1482730815220617226"] = Hosted("Persona 5 Tactica", "persona-5-tactica", true, "logo", "battle", "idle"),
        ["1562392149192871977"] = Hosted("Phasmophobia", "phasmophobia", true, "logo"),
        ["1556140941792903248"] = Hosted("PokéOne", "pokeone", true, "logo"),
        ["1373346929479647252"] = Hosted("Project Diva Mega Mix+", "project-diva-mega-mix", true, "logo"),
        ["1472904074314645658"] = Hosted("Rayman", "rayman", true, "logo"),
        ["1212466561068171294"] = Hosted("Resident Evil", "resident-evil-1", true, "logo", "chris", "rebecca", "jill"),
        ["1566462142948057200"] = Hosted("Resident Evil 0", "resident-evil-0", true, "logo"),
        ["1349630099510657079"] = Hosted("Resident Evil 2", "resident-evil-2-remake", true, "logo"),
        ["1467486061952372879"] = Hosted("Resident Evil 3", "resident-evil-3-remake", true, "logo"),
        ["1343156987021754399"] = Hosted("Resident Evil 4", "resident-evil-4-remake", true, "logo"),
        ["982193093388427314"] = Hosted("Resident Evil 4 (2005)", "resident-evil-4-2005", true, "logo", "castle", "island", "village", "ada", "logo_alt"),
        ["1212083539567186002"] = Hosted("Resident Evil 5", "resident-evil-5", true, "logo"),
        ["1212349543463518268"] = Hosted("Resident Evil 6", "resident-evil-6", true, "logo"),
        ["1401528728567418993"] = Hosted("Resident Evil 7 biohazard", "resident-evil-7", true, "logo"),
        ["1479128647133560892"] = Hosted("Resident Evil Requiem", "resident-evil-requiem", true, "logo"),
        ["1571590244606681168"] = Hosted("Resident Evil Revelations", "resident-evil-revelations", true, "logo"),
        ["1213180163446149121"] = Hosted("Resident Evil Revelations 2", "resident-evil-revelations-2", true, "logo"),
        ["1402217219546677248"] = Hosted("Resident Evil Village", "resident-evil-8", true, "logo"),
        ["1394219480871342223"] = Hosted("Scott Pilgrim vs The World", "scott-pilgrim-vs-the-world", true, "logo"),
        ["1564332536660889841"] = Hosted("Shadow Generations", "shadow-generations", true, "logo"),
        ["1459518206002855988"] = Hosted("Shin Megami Tensei III Nocturne", "shin-megami-tensei-iii", true, "logo", "idle", "battle"),
        ["1458883872250007562"] = Hosted("Shin Megami Tensei V", "shin-megami-tensei-v", true, "logo", "idle", "battle"),
        ["1569367946139148430"] = Hosted("SILENT HILL 2", "silent-hill-2", true, "logo"),
        ["1459970389064290304"] = Hosted("SILENT HILL f", "silent-hill-f", true, "logo"),
        ["982562008228560986"] = Hosted("Sonic Adventure 2", "sonic-adventure-2", true, "logo", "amy", "darkchao", "herochao", "tails", "chaos", "tikal", "shadow", "metalsonic", "knuckles", "rogue", "eggman", "sonic"),
        ["1345421793787117653"] = Hosted("Sonic Adventure DX", "sonic-adventure-dx", true, "logo", "metal", "knuckles", "sonic", "big", "amy", "tails", "super", "102"),
        ["1430902391665987605"] = Hosted("Sonic Generations", "sonic-generations", true, "logo"),
        ["1566075815274217522"] = Hosted("Spider-Man 2", "marvels-spider-man-2", true, "logo"),
        ["1266485584822796331"] = Hosted("Spider-Man Remastered", "marvels-spider-man-remastered", true, "logo"),
        ["1266464310360670241"] = Hosted("Spider-Man꞉ Miles Morales", "marvels-spider-man-miles-morales", true, "logo"),
        ["1384106213213737002"] = Hosted("Stellar Blade™", "stellar-blade", true, "logo"),
        ["1569375240146915338"] = Hosted("TEKKEN 8", "tekken-8", true, "logo"),
        ["1378819491902918758"] = Hosted("The Binding of Isaac: Rebirth", "the-binding-of-isaac-rebirth", true, "logo", "floor_caves", "floor_catacombs", "floor_basement", "floor_burningbasement", "floor_cellar", "floor_cathedral", "floor_ashpit", "floor_corpse", "floor_dankdepths", "floor_downpour", "floor_depths", "floor_dross", "floor_darkroom", "floor_chest", "floor_floodedcaves", "floor_questionmark", "floor_mines", "floor_necropolis", "floor_home", "floor_gehenna", "floor_mausoleum", "floor_sheol", "floor_thevoid", "floor_womb", "floor_utero", "floor_scarredwomb", "char_azazel", "char_eve", "char_apollyon", "char_isaac", "char_bethany", "char_judas", "char_eden", "char_cain", "char_thelost", "char_lazarus", "char_keeper", "char_questionmark", "char_lilith", "char_magdalene", "char_samson", "char_esau", "char_thesoul"),
        ["983292674863943720"] = Hosted("TY the Tasmanian Tiger", "ty-the-tasmanian-tiger", true, "logo"),
        ["1562723812523647096"] = Hosted("Vampire Crawlers", "vampire-crawlers", true, "logo"),
        ["1283783524423438409"] = Hosted("Vampire Survivors", "vampire-survivors", true, "logo", "book"),
        ["1279828464613982333"] = Hosted("Visions of Mana", "visions-of-mana", true, "logo"),
        ["1435551695315927111"] = Hosted("Ys I Chronicles+", "ys-i-chronicles", true, "logo"),
    }.ToFrozenDictionary();
}
