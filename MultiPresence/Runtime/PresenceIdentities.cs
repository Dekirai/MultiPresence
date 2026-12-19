using System.Collections.Frozen;

namespace MultiPresence.Runtime;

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

    private static Identity External(string name, string fallback, params (string Key, string Url)[] assets)
    {
        var map = assets.ToDictionary(asset => asset.Key, asset => asset.Url, StringComparer.OrdinalIgnoreCase);
        return new Identity(name, map.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase), fallback);
    }

    private static readonly FrozenDictionary<string, Identity> Identities = new Dictionary<string, Identity>
    {
        ["ball-x-pit"] = Hosted("BALL x PIT", "ball-x-pit", true, "logo"),
        ["borderlands-2"] = Hosted("Borderlands 2", "borderlands-2", true, "logo"),
        ["borderlands-1"] = Hosted("Borderlands GOTY Enhanced", "borderlands-1", true, "logo"),
        ["code-vein"] = Hosted("CODE VEIN", "code-vein", true, "logo"),
        ["crash-bandicoot-4"] = Hosted("Crash Bandicoot 4", "crash-bandicoot-4", true, "logo"),
        ["crash-bandicoot-n-sane-trilogy"] = Hosted("Crash Bandicoot N. Sane Trilogy", "crash-bandicoot-n-sane-trilogy", true, "logo", "crash1", "crash2", "crash3"),
        ["crisis-core-final-fantasy-vii-reunion"] = Hosted("CRISIS CORE –FINAL FANTASY VII–", "crisis-core-final-fantasy-vii-reunion", true, "logo"),
        ["croc-2"] = Hosted("Croc 2", "croc-2", true, "logo"),
        ["cryo"] = Hosted("CRYO", "cryo", true, "logo"),
        ["dark-souls-ii"] = Hosted("DARK SOULS II", "dark-souls-ii", true, "logo"),
        ["dark-souls-iii"] = Hosted("DARK SOULS III", "dark-souls-iii", true, "logo"),
        ["dark-souls-i"] = Hosted("DARK SOULS™ REMASTERED", "dark-souls-i", true, "logo"),
        ["dead-as-disco"] = Hosted("Dead as Disco", "dead-as-disco", false, "logo"),
        ["devil-may-cry-1"] = Hosted("Devil May Cry", "devil-may-cry-1", true, "logo"),
        ["devil-may-cry-2"] = Hosted("Devil May Cry 2", "devil-may-cry-2", true, "logo"),
        ["devil-may-cry-3"] = Hosted("Devil May Cry 3", "devil-may-cry-3", true, "logo"),
        ["devil-may-cry-4"] = Hosted("Devil May Cry 4", "devil-may-cry-4", true, "logo"),
        ["devil-may-cry-5"] = Hosted("Devil May Cry 5", "devil-may-cry-5", true, "logo"),
        ["digimon-story-time-stranger"] = Hosted("Digimon Story Time Stranger", "digimon-story-time-stranger", false, "logo"),
        ["disney-dreamlight-valley"] = Hosted("Disney Dreamlight Valley", "disney-dreamlight-valley", true, "logo"),
        ["dmc-devil-may-cry"] = Hosted("DmC Devil May Cry", "dmc-devil-may-cry", true, "logo"),
        ["drunken-goddess-reflux"] = Hosted("Drunken Goddess Reflux", "drunken-goddess-reflux", false, "logo"),
        ["elden-ring"] = Hosted("ELDEN RING", "elden-ring", true, "logo"),
        ["final-fantasy-resonance"] = Hosted("Final Fantasy Resonance", "final-fantasy-resonance", true, "logo"),
        ["final-fantasy-vii-rebirth"] = Hosted("FINAL FANTASY VII REBIRTH", "final-fantasy-vii-rebirth", true, "logo"),
        ["final-fantasy-vii-remake"] = Hosted("FINAL FANTASY VII REMAKE", "final-fantasy-vii-remake", true, "logo"),
        ["final-fantasy-x"] = Hosted("FINAL FANTASY X", "final-fantasy-x", true, "logo"),
        ["final-fantasy-xv"] = Hosted("FINAL FANTASY XV", "final-fantasy-xv", true, "logo"),
        ["final-fantasy-xvi"] = Hosted("FINAL FANTASY XVI", "final-fantasy-xvi", true, "logo"),
        ["god-of-war"] = Hosted("God of War", "god-of-war", false, "logo"),
        ["granblue-fantasy-relink"] = Hosted("Granblue Fantasy: Relink", "granblue-fantasy-relink", false, "logo"),
        ["gunfire-reborn"] = Hosted("Gunfire Reborn", "gunfire-reborn", true, "logo"),
        ["hello-kitty-island-adventure"] = Hosted("Hello Kitty Island Adventure", "hello-kitty-island-adventure", false, "logo"),
        ["hogwarts-legacy"] = Hosted("Hogwarts Legacy", "hogwarts-legacy", true, "logo"),
        ["kingdom-hearts-0-2-birth-by-sleep"] = Hosted("Kingdom Hearts 0.2 Birth by Sleep", "kingdom-hearts-0-2-birth-by-sleep", true, "logo", "darkworld"),
        ["kingdom-hearts-rechain-of-memories"] = Hosted("Kingdom Hearts Re:Chain of Memories", "kingdom-hearts-rechain-of-memories", true, "logo", "castle", "traversetown", "agrabah", "olympus", "wonderland", "monstro", "halloweentown", "atlantica", "neverland", "hollowbastion", "acre", "twilighttown", "destiny", "battle", "battle_alt", "idle", "riku", "sora"),
        ["kingdom-hearts-i"] = Hosted("Kingdom Hearts Final Mix", "kingdom-hearts-i", true, "logo", "dive", "100acre", "agrabah", "atlantica", "endoftheworld", "hollowbastion", "deepjungle", "wonderland", "traversetown", "neverland", "halloweentown", "monstro", "olympus", "destiny", "disney", "worldmap", "idle", "battle", "battle_alt"),
        ["kingdom-hearts-ii"] = Hosted("Kingdom Hearts II Final Mix", "kingdom-hearts-ii", true, "logo", "bronze", "silver", "gold", "100acre", "beast", "timelessriver", "disney", "agrabah", "portroyal", "hollowbastion", "atlantica", "spaceparanoids", "halloweentown", "twtnw", "pridelands", "twilighttown", "olymp", "landofdragons", "worldmap", "boss", "field", "idle"),
        ["kingdom-hearts-iii"] = Hosted("Kingdom Hearts III", "kingdom-hearts-iii", true, "logo", "kingdomhearts", "realm", "quadratum", "departure", "tower", "destinyislands", "dive", "worldmap", "100acre", "arendelle", "monstropolis", "corona", "olympus", "sanfransokyo", "graveyard", "finalworld", "toybox", "twilighttown", "caribbean", "darkworld", "radiantgarden", "battlegates", "scala", "remind"),
        ["kingdom-hearts-birth-by-sleep"] = Hosted("Kingdom Hearts: Birth by Sleep", "kingdom-hearts-birth-by-sleep", true, "logo", "acre", "destiny", "radiant", "tower", "board", "unknown", "aqua", "ventus", "terra", "worldmap", "cod", "deepspace", "disneytown", "dwarf", "dominion", "graveyard", "mirage", "neverland", "olymp", "tlod", "battle_alt", "idle", "battle"),
        ["kingdom-hearts-dream-drop-distance"] = Hosted("Kingdom Hearts: Dream Drop Distance", "kingdom-hearts-dream-drop-distance", true, "logo", "musketeers", "traversetown", "prankster", "twtnw", "symphony", "grid", "cloches", "destiny", "mysterious", "radiant", "worldmap", "0", "1", "battle_alt", "battle", "idle"),
        ["labyrinthine"] = Hosted("Labyrinthine", "labyrinthine", true, "logo", "backrooms", "bamboo", "brick", "carnival", "cornfield", "castle", "fog", "forest", "crypts", "kept", "dead", "manor", "mines", "sewers", "ruins", "swamp", "trenches", "unkept", "snowy"),
        ["legacy-of-kain-defiance-remastered"] = Hosted("Legacy of Kain Defiance Remastered", "legacy-of-kain-defiance-remastered", true, "logo"),
        ["legacy-of-kain-soul-reaver-1"] = Hosted("Legacy of Kain Soul Reaver Remastered", "legacy-of-kain-soul-reaver-1", true, "logo"),
        ["legacy-of-kain-soul-reaver-2"] = Hosted("Legacy of Kain Soul Reaver 2 Remastered", "legacy-of-kain-soul-reaver-2", true, "logo"),
        ["mega-man-11"] = Hosted("Mega Man 11", "mega-man-11", true, "logo", "acidman", "impactman", "blockman", "tundraman", "bounceman", "torchman", "blastman", "fuseman", "wiley"),
        ["mega-man-battle-network"] = Hosted("Mega Man Battle Network", "mega-man-battle-network", true, "logo"),
        ["mega-man-battle-network-2"] = Hosted("Mega Man Battle Network 2", "mega-man-battle-network-2", true, "logo"),
        ["mega-man-battle-network-3"] = Hosted("Mega Man Battle Network 3", "mega-man-battle-network-3", true, "logo"),
        ["mega-man-battle-network-4"] = Hosted("Mega Man Battle Network 4", "mega-man-battle-network-4", true, "logo"),
        ["mega-man-battle-network-5"] = Hosted("Mega Man Battle Network 5", "mega-man-battle-network-5", true, "logo", "protoman", "colonel"),
        ["mega-man-battle-network-6"] = Hosted("Mega Man Battle Network 6", "mega-man-battle-network-6", true, "logo", "falzar", "gregar"),
        ["mega-man-x5"] = Hosted("Mega Man X5", "mega-man-x5", true, "logo"),
        ["mega-man-x6"] = Hosted("Mega Man X6", "mega-man-x6", true, "logo"),
        ["mega-man-x7"] = Hosted("Mega Man X7", "mega-man-x7", true, "logo"),
        ["mega-man-x8"] = Hosted("Mega Man X8", "mega-man-x8", true, "logo"),
        ["minecraft-dungeons-ii"] = Hosted("Minecraft Dungeons II", "minecraft-dungeons-ii", true, "logo"),
        ["nier-automata"] = Hosted("NieR:Automata", "nier-automata", false, "logo"),
        ["persona-4-golden"] = Hosted("Persona 4 Golden", "persona-4-golden", true, "logo"),
        ["persona-5-royal"] = Hosted("Persona 5 Royal", "persona-5-royal", true, "logo", "battle", "idle"),
        ["persona-5-strikers"] = Hosted("Persona 5 Strikers", "persona-5-strikers", true, "logo"),
        ["persona-5-tactica"] = Hosted("Persona 5 Tactica", "persona-5-tactica", true, "logo", "battle", "idle"),
        ["phantom-blade-zero"] = Hosted("Phantom Blade Zero", "phantom-blade-zero", false, "logo"),
        ["phasmophobia"] = Hosted("Phasmophobia", "phasmophobia", true, "logo"),
        ["pokeone"] = Hosted("PokéOne", "pokeone", true, "logo"),
        ["pragmata"] = Hosted("PRAGMATA", "pragmata", false, "logo"),
        ["project-diva-mega-mix"] = Hosted("Hatsune Miku: Project DIVA Mega Mix+", "project-diva-mega-mix", true, "logo"),
        ["rayman"] = Hosted("Rayman", "rayman", true, "logo"),
        ["rayman-legends-retold"] = Hosted("Rayman Legends Retold", "rayman-legends-retold", false, "logo"),
        ["rayman-origins-enhanced-edition"] = Hosted("Rayman Origins Enhanced Edition", "rayman-origins-enhanced-edition", false, "logo"),
        ["resident-evil-1"] = Hosted("Resident Evil", "resident-evil-1", true, "logo", "chris", "rebecca", "jill"),
        ["resident-evil-0"] = Hosted("Resident Evil 0", "resident-evil-0", true, "logo"),
        ["resident-evil-2-remake"] = Hosted("Resident Evil 2", "resident-evil-2-remake", true, "logo"),
        ["resident-evil-3-remake"] = Hosted("Resident Evil 3", "resident-evil-3-remake", true, "logo"),
        ["resident-evil-4-remake"] = Hosted("Resident Evil 4", "resident-evil-4-remake", true, "logo"),
        ["resident-evil-4-2005"] = Hosted("Resident Evil 4 (2005)", "resident-evil-4-2005", true, "logo", "castle", "island", "village", "ada", "logo_alt"),
        ["resident-evil-5"] = Hosted("Resident Evil 5", "resident-evil-5", true, "logo"),
        ["resident-evil-6"] = Hosted("Resident Evil 6", "resident-evil-6", true, "logo"),
        ["resident-evil-7"] = Hosted("Resident Evil 7 Biohazard", "resident-evil-7", true, "logo"),
        ["resident-evil-requiem"] = Hosted("Resident Evil Requiem", "resident-evil-requiem", true, "logo"),
        ["resident-evil-revelations"] = Hosted("Resident Evil Revelations", "resident-evil-revelations", true, "logo"),
        ["resident-evil-revelations-2"] = Hosted("Resident Evil Revelations 2", "resident-evil-revelations-2", true, "logo"),
        ["resident-evil-8"] = Hosted("Resident Evil Village", "resident-evil-8", true, "logo"),
        ["scott-pilgrim-ex"] = Hosted("Scott Pilgrim EX", "scott-pilgrim-ex", false, "logo"),
        ["scott-pilgrim-vs-the-world"] = Hosted("Scott Pilgrim vs The World", "scott-pilgrim-vs-the-world", true, "logo"),
        ["shadow-generations"] = Hosted("Shadow Generations", "shadow-generations", true, "logo"),
        ["shadow-of-the-colossus"] = External(
            "Shadow of the Colossus",
            "https://image.api.playstation.com/vulcan/img/rnd/202010/2319/XtqYrG2LWer39eExYBsh9J5x.png",
            ("logo", "https://image.api.playstation.com/vulcan/img/rnd/202010/2319/XtqYrG2LWer39eExYBsh9J5x.png"),
            ("cover", "https://image.api.playstation.com/vulcan/img/rnd/202010/2319/XtqYrG2LWer39eExYBsh9J5x.png"),
            ("art", "https://image.api.playstation.com/vulcan/img/rnd/202010/2823/PrHhn64rGQoXEI2ZCxqeRFhM.png"),
            ("poster", "https://image.api.playstation.com/vulcan/img/rnd/202010/2823/13c4K2rs7knjs7aMjTAL4mib.png"),
            ("banner", "https://image.api.playstation.com/vulcan/img/rnd/202010/2823/TcLaQrg7bZt09VnqinmU92YH.jpg"),
            ("title", "https://image.api.playstation.com/vulcan/img/rnd/202010/2621/LbiryJQBtK6oyt8s8EqE0Ths.png")),
        ["shin-megami-tensei-iii"] = Hosted("Shin Megami Tensei III Nocturne", "shin-megami-tensei-iii", true, "logo", "idle", "battle"),
        ["shin-megami-tensei-v"] = Hosted("Shin Megami Tensei V", "shin-megami-tensei-v", true, "logo", "idle", "battle"),
        ["silent-hill-2"] = Hosted("SILENT HILL 2", "silent-hill-2", true, "logo"),
        ["silent-hill-f"] = Hosted("SILENT HILL f", "silent-hill-f", true, "logo"),
        ["sonic-adventure-2"] = Hosted("Sonic Adventure 2", "sonic-adventure-2", true, "logo", "amy", "darkchao", "herochao", "tails", "chaos", "tikal", "shadow", "metalsonic", "knuckles", "rogue", "eggman", "sonic"),
        ["sonic-adventure-dx"] = Hosted("Sonic Adventure DX", "sonic-adventure-dx", true, "logo", "metal", "knuckles", "sonic", "big", "amy", "tails", "super", "102"),
        ["sonic-frontiers"] = Hosted("Sonic Frontiers", "sonic-frontiers", false, "logo"),
        ["sonic-generations"] = Hosted("Sonic Generations", "sonic-generations", true, "logo"),
        ["marvels-spider-man-2"] = Hosted("Marvel's Spider-Man 2", "marvels-spider-man-2", true, "logo"),
        ["marvels-spider-man-remastered"] = Hosted("Marvel's Spider-Man Remastered", "marvels-spider-man-remastered", true, "logo"),
        ["marvels-spider-man-miles-morales"] = Hosted("Marvel's Spider-Man: Miles Morales", "marvels-spider-man-miles-morales", true, "logo"),
        ["stellar-blade"] = Hosted("Stellar Blade™", "stellar-blade", true, "logo"),
        ["tekken-8"] = Hosted("TEKKEN 8", "tekken-8", true, "logo"),
        ["the-binding-of-isaac-rebirth"] = Hosted("The Binding of Isaac: Rebirth", "the-binding-of-isaac-rebirth", true, "logo", "floor_caves", "floor_catacombs", "floor_basement", "floor_burningbasement", "floor_cellar", "floor_cathedral", "floor_ashpit", "floor_corpse", "floor_dankdepths", "floor_downpour", "floor_depths", "floor_dross", "floor_darkroom", "floor_chest", "floor_floodedcaves", "floor_questionmark", "floor_mines", "floor_necropolis", "floor_home", "floor_gehenna", "floor_mausoleum", "floor_sheol", "floor_thevoid", "floor_womb", "floor_utero", "floor_scarredwomb", "char_azazel", "char_eve", "char_apollyon", "char_isaac", "char_bethany", "char_judas", "char_eden", "char_cain", "char_thelost", "char_lazarus", "char_keeper", "char_questionmark", "char_lilith", "char_magdalene", "char_samson", "char_esau", "char_thesoul"),
        ["thief-the-dark-project-remastered"] = Hosted("Thief: The Dark Project Remastered", "thief-the-dark-project-remastered", false, "logo"),
        ["ty-the-tasmanian-tiger"] = Hosted("TY the Tasmanian Tiger", "ty-the-tasmanian-tiger", true, "logo"),
        ["vampire-crawlers"] = Hosted("Vampire Crawlers", "vampire-crawlers", true, "logo"),
        ["vampire-survivors"] = Hosted("Vampire Survivors", "vampire-survivors", true, "logo", "book"),
        ["visions-of-mana"] = Hosted("Visions of Mana", "visions-of-mana", true, "logo"),
        ["ys-i-chronicles"] = Hosted("Ys I Chronicles+", "ys-i-chronicles", true, "logo"),
    }.ToFrozenDictionary();
}
