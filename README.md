# MultiPresence
> **MultiPresence** enables Discord Rich Presence for games that don’t natively support it.

---

## Features

- **Universal support** for games without native Rich Presence  
- **Extensible** via memory readers and configs  
- **Blacklist** unwanted games  
- **Custom placeholders** for personalized presence text  
- **Config editor** with placeholders, validation and a presence preview
- **Game selection** with a preferred game, manual selection and pause/resume
- **Tray integration** for easy access and autostart  

---

## Requirements

- **OS:** Windows 10/11 (64-bit)  
- **Runtime:** [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/9.0)  

---

## Installation

1. Download the latest release from [GitHub Releases](https://github.com/Dekirai/MultiPresence/releases).  
2. Extract `MultiPresence.zip` to a folder of your choice.  
3. Ensure [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) is installed.  

---

## ▶Quick Start

1. Run **`MultiPresence.exe`**.  
2. If your game doesn’t show up, try **"Run as administrator"**.  
3. Right-click the tray icon to open:  
   - **Edit presence...** (edit text, assets and buttons with a preview)
   - **Select game**, **Preferred game...** and **Pause presence**
   - **Autostart** (launch on Windows startup)  
   - **Blacklist or whitelist** the current active game

---

## Configuration

### Placeholders

Customize your presence text:  
1. Run MultiPresence once to create missing configuration files in `Assets/Config`.
2. Open **Edit presence...** from the tray menu, then select the game and presence state. Use the fields or JSON tab to edit the configuration; double-click a placeholder or asset to insert it.
3. Click **Save** to apply changes. The preview uses current values when available and otherwise shows labeled sample values. It displays asset keys rather than downloading asset images. You can still open the config folder and edit JSON files directly; saved changes are loaded automatically. Existing files are preserved when starting, building, or updating MultiPresence.
4. See the [Placeholder Guide](https://github.com/Dekirai/MultiPresence/wiki/How-to-use-placeholders) for full details.  

Default templates are included in the executable. Release archives do not contain user configuration files. [Config.zip](https://github.com/Dekirai/MultiPresence/raw/refs/heads/main/Config.zip) is available if you explicitly want to restore defaults; replacing files from it will discard your customizations.

### Game selection

- **Select game** lists supported games that are running. Select one manually, or leave it on **Automatic**. Manual selection ends when that game closes.
- **Preferred game...** saves the game Automatic should prioritize when several are running. Without a running preferred game, the current game remains selected.
- **Pause presence** clears the Discord presence until you choose **Resume presence**. This does not close the game.
- **Restart detection** restarts the current reader and detects running games again. While paused, it leaves the presence paused.

<details>
<summary>Placeholder Demo (Outdated Version)</summary>

[![Placeholder Demo](https://img.youtube.com/vi/x0avvmvQ5BQ/0.jpg)](https://www.youtube.com/watch?v=x0avvmvQ5BQ)

</details>

---

## Preview

![image1](https://i.imgur.com/DjwHD70.png)![image2](https://i.imgur.com/wcqO9WE.png)![image3](https://i.imgur.com/lKCBPmu.png)![image4](https://i.imgur.com/sBCDT1D.png)

---

## Blacklisting games

1. Open the tray menu of MultiPresence by right-clicking the icon
2. Run a game and click on "Blacklist current game"
- Blacklisting takes effect immediately.
- To allow a blacklisted running game again, open **Select game**, then the game and **Whitelist and select**.

---

## Supported Games

> **Note:** Supported platforms have been confirmed; games may work on other platforms.

<details>
<summary>View Game List</summary>

| Game                                        | Platform                                                                                                                         | Notes                                |
|---------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------|--------------------------------------|
| BALL x PIT ¹                                | [Steam](https://store.steampowered.com/app/2062430/)                                                                             |                                      |
| Borderlands GOTY Enhanced                   | [Steam](https://store.steampowered.com/app/729040/Borderlands_Game_of_the_Year_Enhanced/)                                        |                                      |
| Borderlands 2                               | [Steam](https://store.steampowered.com/app/49520/Borderlands_2/)                                                                 |                                      |
| Code Vein                                   | [Steam](https://store.steampowered.com/app/678960/CODE_VEIN/)                                                                    | Only base game tested                |
| Crash Bandicoot 4: It's About Time ¹        | [Steam](https://store.steampowered.com/app/1378990/Crash_Bandicoot_4_Its_About_Time/)                                            |                                      |
| Crash Bandicoot N. Sane Trilogy             | [Steam](https://store.steampowered.com/app/731490/Crash_Bandicoot_N_Sane_Trilogy/)                                               | Supports all games                   |
| Crisis Core -Final Fantasy VII- Reunion ¹   | [Steam](https://store.steampowered.com/app/1608070/CRISIS_CORE_FINAL_FANTASY_VII_REUNION/)                                       |                                      |
| Croc 2 ¹                                    | [Steam](https://store.steampowered.com/app/4198360/Croc_2/)                                                                      |                                      |
| Cryo ¹                                      | [Steam](https://store.steampowered.com/app/2564910/CRYO/)                                                                        |                                      |
| Dark Souls Remastered                       | [Steam](https://store.steampowered.com/app/570940/DARK_SOULS_REMASTERED/)                                                        |                                      |
| Dark Souls II SotFS                         | [Steam](https://store.steampowered.com/app/335300/DARK_SOULS_II_Scholar_of_the_First_Sin/)                                       |                                      |
| Dark Souls III                              | [Steam](https://store.steampowered.com/app/374320/DARK_SOULS_III/)                                                               |                                      |
| Dead as Disco ¹                             | [Steam](https://store.steampowered.com/app/3404260/)                                                                             | Includes imported songs              |
| Devil May Cry HD Collection                 | [Steam](https://store.steampowered.com/app/631510/Devil_May_Cry_HD_Collection/)                                                  | Supports all games                   |
| Devil May Cry 4                             | [Steam](https://store.steampowered.com/app/329050/Devil_May_Cry_4_Special_Edition/)                                              |                                      |
| Devil May Cry 5 ¹                           | [Steam](https://store.steampowered.com/app/601150/Devil_May_Cry_5/)                                                              | Bloody Palace untested               |
| Digimon Story Time Stranger ¹               | [Steam](https://store.steampowered.com/app/1984270/)                                                                             |                                      |
| Disney Dreamlight Valley ¹                  | [Steam](https://store.steampowered.com/app/1401590/Disney_Dreamlight_Valley/)                                                    |                                      |
| DmC Devil May Cry                           | [Steam](https://store.steampowered.com/app/220440/DmC_Devil_May_Cry/)                                                            | Only base game tested                |
| Drunken Goddess Reflux ¹                    | [Steam](https://store.steampowered.com/app/4150720/)                                                                             |                                      |
| Elden Ring                                  | [Steam](https://store.steampowered.com/app/1245620/ELDEN_RING/)                                                                  | Only with EAC disabled               |
| FINAL FANTASY RESONANCE ¹                   | [Steam](https://store.steampowered.com/app/3259780/)                                                                             |                                      |
| Final Fantasy VII Rebirth ¹                 | [Steam](https://store.steampowered.com/app/2909400/FINAL_FANTASY_VII_REBIRTH/)                                                   |                                      |
| Final Fantasy VII Remake ¹                  | [Steam](https://store.steampowered.com/app/1462040/FINAL_FANTASY_VII_REMAKE_INTERGRADE/)                                         |                                      |
| Final Fantasy X                             | [Steam](https://store.steampowered.com/app/359870/FINAL_FANTASY_XX2_HD_Remaster/)                                                | Enter a new room to make it work     |
| Final Fantasy XV                            | [Steam](https://store.steampowered.com/app/637650/FINAL_FANTASY_XV_WINDOWS_EDITION/)                                             |                                      |
| Final Fantasy XVI ¹                         | [Steam](https://store.steampowered.com/app/2515020/FINAL_FANTASY_XVI/)                                                           | Only base game tested                |
| God of War ¹                                | [Steam](https://store.steampowered.com/app/1593500/)                                                                             |                                      |
| Granblue Fantasy: Relink                    | [Steam](https://store.steampowered.com/app/881020/Granblue_Fantasy_Relink/)                                                      |                                      |
| Gunfire Reborn ¹                            | [Steam](https://store.steampowered.com/app/1217060/Gunfire_Reborn/)                                                              |                                      |
| Hello Kitty Island Adventure ¹              | [Steam](https://store.steampowered.com/app/2495100/)                                                                             |                                      |
| Hogwarts Legacy ¹                           | [Steam](https://store.steampowered.com/app/990080/Hogwarts_Legacy/)                                                              |                                      |
| Hatsune Miku: Project DIVA Mega Mix+        | [Steam](https://store.steampowered.com/app/1761390/Hatsune_Miku_Project_DIVA-Mega-Mix/)                                          |                                      |
| Kingdom Hearts Birth by Sleep Final Mix     | [Steam](https://store.steampowered.com/app/2552430/KINGDOM_HEARTS_HD_1525_ReMIX/)                                                |                                      |
| Kingdom Hearts Dream Drop Distance          | [Steam](https://store.steampowered.com/app/2552440/KINGDOM_HEARTS_HD_28_Final_Chapter_Prologue/)                                 |                                      |
| Kingdom Hearts Re:Chain of Memories         | [Steam](https://store.steampowered.com/app/2552430/KINGDOM_HEARTS_HD_1525_ReMIX/)                                                |                                      |
| Kingdom Hearts Final Mix ¹                  | [Steam](https://store.steampowered.com/app/2552430/KINGDOM_HEARTS_HD_1525_ReMIX/)                                                |                                      |
| Kingdom Hearts II Final Mix ¹               | [Steam](https://store.steampowered.com/app/2552430/KINGDOM_HEARTS_HD_1525_ReMIX/)                                                |                                      |
| Kingdom Hearts 0.2 Birth by Sleep ¹         | [Steam](https://store.steampowered.com/app/2552440/)                                                                             |                                      |
| Kingdom Hearts III ¹                        | [Steam](https://store.steampowered.com/app/2552450/KINGDOM_HEARTS_III__Re_Mind_DLC/)                                             |                                      |
| Labyrinthine ¹                              | [Steam](https://store.steampowered.com/app/1302240/Labyrinthine/)                                                                |                                      |
| Legacy of Kain: Defiance Remastered ¹       | [Steam](https://store.steampowered.com/app/3747730/)                                                                             |                                      |
| Legacy of Kain Soul Reaver 1 ¹              | [Steam](https://store.steampowered.com/app/2521380/)                                                                             | Remastered Collection                |
| Legacy of Kain Soul Reaver 2 ¹              | [Steam](https://store.steampowered.com/app/2521380/)                                                                             | Remastered Collection                |
| Marvel's Spider-Man Remastered              | [Steam](https://store.steampowered.com/app/1817070/Marvels_SpiderMan_Remastered/)                                                | Only base game tested                |
| Marvel's Spider-Man 2 ¹                     | [Steam](https://store.steampowered.com/app/2651280/Marvels_SpiderMan_2/)                                                         |                                      |
| Marvel's Spider-Man: Miles Morales          | [Steam](https://store.steampowered.com/app/1817190/Marvels_SpiderMan_Miles_Morales/)                                             |                                      |
| Mega Man 11                                 | [Steam](https://store.steampowered.com/app/742300/Mega_Man_11/)                                                                  |                                      |
| Mega Man Battle Network Collection Vol. 1   | [Steam](https://store.steampowered.com/app/1798010/Mega_Man_Battle_Network_Legacy_Collection_Vol_1/)                             | Supports all games                   |
| Mega Man Battle Network Collection Vol. 2   | [Steam](https://store.steampowered.com/app/1798020/Mega_Man_Battle_Network_Legacy_Collection_Vol_2/)                             | Supports all games                   |
| Mega Man X Legacy Collection 2              | [Steam](https://store.steampowered.com/app/743900/Mega_Man_X_Legacy_Collection_2/)                                               | Supports all games, no "X Challenge" |
| Minecraft Dungeons II ¹                     | [Steam](https://store.steampowered.com/app/1912410/)                                                                             |                                      |
| NieR:Automata ¹                             | [Steam](https://store.steampowered.com/app/524220/)                                                                              |                                      |
| Persona 4 Golden                            | [Steam](https://store.steampowered.com/app/1113000/Persona_4_Golden/)                                                            |                                      |
| Persona 5 Strikers                          | [Steam](https://store.steampowered.com/app/1382330/Persona_5_Strikers/)                                                          |                                      |
| Persona 5 Royal                             | [Steam](https://store.steampowered.com/app/1687950/Persona_5_Royal/)                                                             |                                      |
| Persona 5 Tactica                           | [Steam](https://store.steampowered.com/app/2254740/Persona_5_Tactica/)                                                           |                                      |
| Phantom Blade Zero ¹                        | [Steam](https://store.steampowered.com/app/4115450/)                                                                             |                                      |
| Phasmophobia ¹                              | [Steam](https://store.steampowered.com/app/739630/Phasmophobia/)                                                                 |                                      |
| PokeOne ¹                                   |                                                                                                                                  |                                      |
| PRAGMATA ¹                                  | [Steam](https://store.steampowered.com/app/3357650/)                                                                             |                                      |
| Rayman: 30th Anniversary Edition            | [Steam](https://store.steampowered.com/app/4094670/Rayman_30th_Anniversary_Edition/)                                             | Only Playstation version             |
| Rayman Legends Retold ¹                     | [Steam](https://store.steampowered.com/app/4084710/)                                                                             |                                      |
| Rayman Origins Enhanced Edition ¹           | [Steam](https://store.steampowered.com/app/4315530/)                                                                             |                                      |
| Resident Evil 0 ¹                           | [Steam](https://store.steampowered.com/app/339340/Resident_Evil_0/)                                                              |                                      |
| Resident Evil 1 Remake ¹                    | [Steam](https://store.steampowered.com/app/304240/Resident_Evil/)                                                                |                                      |
| Resident Evil 2 Remake ¹                    | [Steam](https://store.steampowered.com/app/883710/Resident_Evil_2/)                                                              | [REFramework](https://github.com/praydog/reframework-nightly/releases) recommended |
| Resident Evil 3 Remake ¹                    | [Steam](https://store.steampowered.com/app/952060/Resident_Evil_3/)                                                              | [REFramework](https://github.com/praydog/reframework-nightly/releases) recommended |
| Resident Evil 4 ¹                           | [Steam](https://store.steampowered.com/app/254700/Resident_Evil_4/)                                                              |                                      |
| Resident Evil 4 Remake ¹                    | [Steam](https://store.steampowered.com/app/2050650/Resident_Evil_4/)                                                             | [REFramework](https://github.com/praydog/reframework-nightly/releases) recommended |
| Resident Evil 5                             | [Steam](https://store.steampowered.com/app/21690/Resident_Evil_5/)                                                               |                                      |
| Resident Evil 6                             | [Steam](https://store.steampowered.com/app/221040/Resident_Evil_6/)                                                              |                                      |
| Resident Evil 7 ¹                           | [Steam](https://store.steampowered.com/app/418370/Resident_Evil_7_Biohazard/)                                                    | [REFramework](https://github.com/praydog/reframework-nightly/releases) recommended |
| Resident Evil 8 ¹                           | [Steam](https://store.steampowered.com/app/1196590/Resident_Evil_Village/)                                                       | [REFramework](https://github.com/praydog/reframework-nightly/releases) recommended |
| Resident Evil Requiem ¹                     | [Steam](https://store.steampowered.com/app/3764200/Resident_Evil_Requiem/)                                                       |                                      |
| Resident Evil Revelations ¹                 | [Steam](https://store.steampowered.com/app/222480/Resident_Evil_Revelations/)                                                    | Campaign and Raid Mode               |
| Resident Evil Revelations 2 ¹               | [Steam](https://store.steampowered.com/app/287290/Resident_Evil_Revelations_2/)                                                  | Campaign, Extra Episodes and Raid Mode |
| Scott Pilgrim EX                            | [Steam](https://store.steampowered.com/app/2640950/)                                                                             | Adventure and Arcade                 |
| Scott Pilgrim vs The World ¹                | [Steam](https://store.steampowered.com/app/2215260/Scott_Pilgrim_vs_The_World_The_Game__Complete_Edition/)                       |                                      |
| Shadow of the Colossus                      | PC Recompilation (PS4 Port)                                                                                                      | CUSA08809 / CUSA08034                |
| Shin Megami Tensei III Nocturne             | [Steam](https://store.steampowered.com/app/1413480/Shin_Megami_Tensei_III_Nocturne_HD_Remaster/)                                 |                                      |
| Shin Megami Tensei V: Vengeance             | [Steam](https://store.steampowered.com/app/1875830/Shin_Megami_Tensei_V_Vengeance/)                                              |                                      |
| SILENT HILL 2 ¹                             | [Steam](https://store.steampowered.com/app/2124490/)                                                                             | Remake                               |
| SILENT HILL f ¹                             | [Steam](https://store.steampowered.com/app/2947440/)                                                                             |                                      |
| Sonic Frontiers ¹                           | [Steam](https://store.steampowered.com/app/1237320/)                                                                             |                                      |
| Sonic Adventure DX                          | [Steam](https://store.steampowered.com/app/71250/Sonic_Adventure_DX/)                                                            | Probably won't work with mods        |
| Sonic Adventure 2                           | [Steam](https://store.steampowered.com/app/213610/Sonic_Adventure_2/)                                                            |                                      |
| Sonic x Shadow Generations ¹                | [Steam](https://store.steampowered.com/app/2513280/SONIC_X_SHADOW_GENERATIONS/)                                                  | Pattern search: Shadow Generations only |
| Stellar Blade ¹                             | [Steam](https://store.steampowered.com/app/3489700/Stellar_Blade/)                                                               |                                      |
| TEKKEN 8 ¹                                  | [Steam](https://store.steampowered.com/app/1778820/)                                                                             |                                      |
| The Binding of Isaac: Rebirth ¹             | [Steam](https://store.steampowered.com/app/250900/The_Binding_of_Isaac_Rebirth/)                                                 | Tested with having all DLC's         |
| Thief: The Dark Project Remastered ¹        | [Steam](https://store.steampowered.com/app/4200960/)                                                                             |                                      |
| TY the Tasmanian Tiger                      | [Steam](https://store.steampowered.com/app/411960/TY_the_Tasmanian_Tiger/)                                                       |                                      |
| Vampire Crawlers ¹                          | [Steam](https://store.steampowered.com/app/3265700/)                                                                             |                                      |
| Vampire Survivors ¹                         | [Steam](https://store.steampowered.com/app/1794680/Vampire_Survivors/)                                                           |                                      |
| Visions of Mana ¹                           | [Steam](https://store.steampowered.com/app/2490990/)                                                                             |                                      |
| Ys I Chronicles+                            | [Steam](https://store.steampowered.com/app/223810/Ys_I__II_Chronicles/)                                                          |                                      |

</details>

---

## Information

¹: Requires pattern search.

> [!IMPORTANT]  
> A pattern search can cause a short lag on your machine because the program is currently scanning a lot of memory to find the right address to work with.  
> Depending on the game, it can take a long time to find the address, so be patient.

The presences are always expected to work on the latest version of the game.  
Games on lower versions will never be supported on purpose. They will always use the latest version from their game store.  
If a game receives a patch, I'll do my best to update it as soon as possible.

---

## License

Distributed under the MIT License. See [LICENSE](LICENSE) for more information.
