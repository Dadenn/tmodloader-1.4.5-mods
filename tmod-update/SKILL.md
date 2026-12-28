---
name: tmod-update
description: Update tModLoader (Terraria) mods to a newer tModLoader/Terraria version, then build and test them in real game windows without touching the player's saves. Use when a mod is "for a different Terraria version", fails to load, or needs checking together with other mods.
---

# Updating tModLoader mods

`modkit.ps1` does the mechanical work. Run it with
`powershell -NoProfile -ExecutionPolicy Bypass -File <this folder>\modkit.ps1 <command> -Work <work folder>`.
It writes only to the work folder; the player's worlds and mods are read, never changed.
Needs: tModLoader, and Visual Studio (its compiler and decompiler are used, nothing is installed).

## Order of work

1. `setup` once per tModLoader version. Makes `game.cs` (whole game decompiled, searchable) and public reference copies.
2. Find the source: the mod's repository, and any branch or fork for the new version, before editing anything. Note the licence.
   No source: `unpack` the `.tmod`, then `decompile`. A decompiled mod is for the player's own use, not for uploading.
3. `refs <mod.tmod>` lists everything the mod uses that is gone. This is the to-do list; group by cause, look up the new form with `game "<regex>" 40`, fix every mod with the same cause in one pass.
4. `icon <source>` if `icon_small.png` is missing (required since 1.4.5).
5. `build <source>`; add `-Internals` if the mod uses private game members, `-Refs a.dll` for a mod it depends on. Build dependencies first.
6. `check` each mod alone, several step lists at once, one window each:
   `check -Test ModA -Steps "jit,special;inv,use:0/2;use:1/2;proj,npc" -Max 90`
   Steps: `jit` every method compiles, `fx` shaders, `inv` item icons and tooltips, `use` every item, `proj` projectiles, `npc` creatures, `special` checks written for known mods, `all` opens the big mods' windows with screenshots, `useheavy`/`projheavy` world-changing items (allow 200 s), `new` lists every new vanilla item (from `FirstNew` in `NewItems.cs`) in the item browsers, storage, tooltips and worn, `newuse:i/n` uses each one, `boss:i/n` fights and kills the bosses (`boss:<npc id>/1000` one boss, `boss:0/1` opens every bag), `events` hardmode, invasions and moons then saves, `reload` (next start, same folder) checks nothing was lost, `mine:i/n` digs, `bags` lists new drops, `fargo` Fargo trades, `counter` MEAC number, `idle`. `x:i/n` runs part i of n.
7. `check -Test <all> -Enabled <all>` with every mod on, and `server -Enabled <all>`. Conflicts only show here.
8. Look at the screenshots (`sheet out.png a.png,b.png`). A clean log does not prove the picture is right.
9. Hand over the `.tmod` files plus a patch against the original source. Copy into the real `Mods` folder only with the player's OK and with the game closed. Never ship `ModCheck.tmod`.

At most 4-5 windows at once on a 16-thread / 32 GB computer. Windows left open by a test are killed by process id; never kill all `dotnet`, the player may be playing.

## Judging results

- "exceptions touching the mods: 0" and "finished" is the goal. "TIME LIMIT" means the part did not finish: split it, do not count it as passed.
- Test artefacts: a boss's helper projectile spawned without its boss; plain SpriteBatch use of a shader that needs its own vertex format; an achievement or buff check read before the game refreshed it.
- `edit failure`, `Patch skipped` and similar warnings mean a feature is silently off. Fix them; the mod "loads" but an option does nothing.
- A raw key such as `Mods.X.Something` on screen is a wrong localisation key (upper/lower case counts).

## 1.4.4 to 1.4.5: what changed

| Old | New |
|---|---|
| `Main.hasFocus` | `FocusHelper.IsSelectedApplication`, `FocusHelper.AllowInputProcessing` |
| `Main.item[i]` is `Item` | `WorldItem`; the item is `.inner`; `Item` is no longer an `Entity` |
| `Item.NewItem(..., noGrabDelay)` | `NewItemOwnership.GrabDelayForLocalPlayer` |
| `Item.netID` | `.type` |
| `TooltipLine.OverrideColor` | `Color` |
| `item.GetSource_Loot()` | `player.GetSource_OpenItem(type)` |
| `player.selectedItem = n` | `player.selectedItemState.Select(n)` |
| projectile `PreDraw`/`PostDraw` | first parameter is now `Player` |
| `ModProjectile.DrawBehind` | `Projectile.drawLayer` |
| `BossLoot(ref string, ref int)` | `BossLoot(ref int potionType, ref int potionStack, ref int heartStack)` |
| `GetAttackDamage_ScaledByStrength` | `GetAttackDamage_ScaledByDifficulty` |
| `NPC.netUpdate2`, `Main.superFast`, `Main.upTimer` | gone |
| `new ScreenShaderData(Ref<Effect>, ..)` | `Asset<Effect>` |
| `Main.InitTargets(int, int)` | `InitTargets()`; targets are `WorldSceneLayerTarget` |
| crafting code in `Main` | `Terraria.UI.CraftingUI` (no `On_`/`IL_` class: use `MonoModHooks.Modify`) |
| `Main.popupText`, `Chest.maxItems` constant | `PopupText.popupText`; chests vary in size |
| scope zoom inside the camera method | `Player.GetPanControlValues`, hook `ModPlayer.ModifyZoom` |
| overriding protected UI `DrawSelf` against public references | keep it `protected`; `modkit` leaves these members alone |

Drawing:
- The sky is a separate layer (`Main.skyTarget`). A full-screen effect must put the sky under the world first, or it turns black.
- An additive blend in the world layer must not raise alpha (alpha source Zero, destination One), or black boxes hide the sky.
- A pixel shader that reads texture slot 1 must also read slot 0, or the game crashes when creating the pipeline.
- Sun and moon: `Main.LastCelestialBodyPosition` (fraction of the screen).
- PNG files become `.rawimg` when packaged, so `Mod.GetFileBytes("x.png")` returns null. Use the loaded texture.

Code:
- IL patches matching a local variable number (`MatchStloc(17)`) break every version. Prefer a mod hook; otherwise match a call or field, and log and skip when it is not found.
- Decompiled `((ModX)this).Method(...)` is usually `base.Method(...)`; left as it is, it calls itself forever.
- `InGameNotificationsTracker.AddNotification` from a thread or while drawing breaks the list: wrap it in `Main.QueueMainThreadAction`.
- Remove built-in error reporting to the author's server before testing; it would send reports about the altered copy.

Testing:
- Single player pauses when its window loses focus and behind full-screen menus; ModCheck keeps stepping. A "hang" there is just the pause.
- Test servers use `-noupnp -ip 127.0.0.1`, so nothing opens on the router.
