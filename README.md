# tModLoader 1.4.5-dev mod updates (unofficial)

Unofficial rebuilds of 8 mods so they run on the tModLoader 1.4.5-dev beta. All credit goes to the original authors; please don't report problems with these builds to them. When an author releases an official 1.4.5 version, use that instead.

**First, switch tModLoader to the 1.4.5 beta in Steam:**

1. In Steam, right-click **tModLoader** and choose **Properties**.
2. Open **Betas** (it may be called **Game Versions & Betas**).
3. In the private beta / access code box, type `iamacontributor` (one word, no spaces) and confirm.
4. Pick **1.4.5-dev** and let Steam finish updating.

**Then install the mods:** close the game, copy the files from `Mods/` into `Documents\My Games\Terraria\tModLoader-dev\Mods`, start the game and turn them on. Magic Storage needs SerousCommonLib, and MSStarterBag needs Magic Storage.

| Mod | Original source | Starting commit | Licence |
|---|---|---|---|
| Fargowiltas | https://github.com/Fargo-Team/FargosMutantMod | 71f51cd | MIT |
| ImproveGame (Quality of Terraria) | https://github.com/487666123/ImproveGame | 23742b4 | MIT |
| LifeSourcesLight | https://github.com/chev2/terraria-mods | d7c40e8 | GPL-3.0 |
| MagicStorage | https://github.com/blushiemagic/MagicStorage | 7fefdec | MIT |
| MapWorldVIew | https://github.com/Drovyng/MapWorldVIew | 934ed83 | MIT |
| MSStarterBag | https://github.com/00oskkon/MSStarterBag | 40d842f | MIT |
| SerousCommonLib | https://github.com/absoluteAquarian/SerousCommonLib | e9eedaf | MIT |
| Wikithis | https://github.com/BasicallyIAmFox/Wikithis | 86fd2c0 | Apache-2.0 |

- `patches/`: every change made to each author's source, December 2026
- `sources/`: full changed source for LifeSourcesLight
- `licences/`: the authors' licences
- `tmod-update/`: the scripts and in-game test mod used to update and check the mods

ImproveGame also needs SilkyUIFramework, which is not included because its author states no licence.
Beyond the 1.4.5 update, Fargowiltas has 23 extra trades for new 1.4.5 boss bag, trophy, crate and banner drops.

**28 December 2026, multiplayer fixes**

- Fargowiltas 3.4.0.1: Instahouse, long bridges and tracks, obsidian bridges, Galactic Reformer, spawn-boosting items and Map Viewer work on servers; Supreme Renewals no longer freeze the game. Betsy Egg crystals and disarming bombs were also changed, but not tested. Universal Collapse still does not fully work on servers.
- ImproveGame 1.8.3.1: a globe that finds nothing should give itself back on servers (not tested); the fishing machine (Autofisher) catches fish again, tested in single player and on a private server.

**28 December 2026, second ImproveGame fix**

The version number is still 1.8.3.1, so if you downloaded it earlier, download it again.

- Pointing at a filled slot in the fishing machine, Quick Shimmer or Open Bag window no longer stops the menus from drawing.
- The open fishing machine window shows new catches in single player, and it no longer overlaps the 1.4.5 crafting window.
- On servers, right-clicking the last item out of a fishing machine slot now really removes it.
- Crafting with materials in Extreme Storage, the Big Backpack and the potion and banner bags uses them up. Before, it was free in single player and refused on servers. The banner bag was not tested.

**28 December 2026, third ImproveGame fix**

The version number is still 1.8.3.1, so download it again if you have an earlier copy.

- The Wand of Space can be dragged open again. Before, it only ever placed one tile. All shapes were tested in single player and on a private server; cancelling a drag with right-click was not tested.
- The Explorer Drone no longer disappears if you hold the button a moment too long.
- The other drag wands (Wand of Construction, Magick Wand and similar) start once per use instead of many times per click.

**28 December 2026, Magic Storage and Fargowiltas fix**

The version numbers are unchanged (Magic Storage 0.7.0.11, Fargowiltas 3.4.0.1), so download both again if you have earlier copies.

- Magic Storage: taking items out through the crafting screen on a server no longer causes a read error, and closing the window before the server answers no longer causes a null error.
- Fargowiltas: the World Token works on servers. Before, right-clicking it could kick the player and leave the character in Journey mode. The server now changes the world and all players together. Tested with one player on a private server, and in single player.
- Everyone on a server needs this Fargowiltas file, because it adds a network message.

**28 December 2026, Fargowiltas reforge fix**

The version number is still 3.4.0.1, so download it again if you have an earlier copy.

- The Goblin Tinkerer's reforge window (the "Automatic Reforge" one) accepts items again. Closing it gives the item back with the modifier you paid for, and saving and quitting with an item inside returns it to your bag.
- The Potion Cooler's add slot accepts potions again.
- Tested in single player and on a private server; save and quit only in single player.
- Not working on servers: putting items into chests through the Chizard's search window. It is left off there because it could overwrite another player's item.

**28 December 2026, Fargowiltas Dye Trader and Home key fix**

The version number is still 3.4.0.1, so download it again if you have an earlier copy.

- The Dye Trader's shop opens for a character that has never been saved with Fargowiltas. Before, it failed with an error.
- The Home key uses your recall potion or mirror instead of the item in your hand. It does nothing while you are still swinging an item.
- Tested on a private server.

**29 December 2026, fishing machines in different places**

The ImproveGame version number is still 1.8.3.1, so download it again if you have an earlier copy.

- Each fishing machine (Autofisher) catches the fish of the biome it stands in. Before, every machine used the biome the player was in.
- On servers, machines far away from the players catch fish too. Before, they caught nothing.
- On servers, the machine window shows the right amount after part of a stack went into a chest.
- Tested with five machines in single player and on a private server with one player.

**29 December 2026, Fargowiltas Potion Cooler and torch fix**

The version number is still 3.4.0.1, so download it again if you have an earlier copy. Everyone on a server needs this file.

- Potion Cooler: one player carrying a cooler gives the stored buffs to everyone in the world. Before, each player needed their own. Each player can still untick buffs for themselves.
- It also takes Slice of Cake, Bewitching Table, War Table, campfires, Heart Lantern, Star in a Bottle, Sunflower, Bast Statue, Sharpening Station, Ammo Box, Crystal Ball and Alchemy Flask. One of each is enough; potions and food still need 30.
- Potions are no longer lost on servers when two stacks go in quickly or two players add the same potion at once.
- Clicks in the cooler window no longer reach the buttons behind it, and the search text stays when another player adds something.
- Only the best stored food is used. Candles, Marshmallow and Bottled Honey are not accepted.
- The Torch God option no longer turns torches purple underground. Torches that already changed stay purple until you replace them.
- The cooler was tested in single player and with two players on a private server.

**29 December 2026, Crate Potion in fishing machines**

The ImproveGame version number is still 1.8.3.1, so download it again if you have an earlier copy.

- A Crate Potion on the closest player now raises a fishing machine's crate chance from 10% to 25%, the same as normal fishing in 1.4.5. Before, it only reached 20%.
- The machine's catch odds were compared with normal fishing, and every filter was tested, in single player and on a private server with one player.
- Clicking an item in the Filter Catches window blocks it.

Everyone who plays together needs the same versions. Usable items were tested on a private server and the main Fargowiltas fixes also in single player.
