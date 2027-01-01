# Hawks's Battlepass : The High Table

An eight-page battle pass for SPT 5.0.1. Collect Continental coins in raids and exchange them for progress. Coins can spawn alongside valuables and on bosses and guards. The default chances are 75% per boss and 15% per guard.

## Rewards

Claiming a weapon card unlocks the corresponding weapon and compatible High Table parts at Peacekeeper loyalty level 1. Shared parts unlock with the first compatible weapon you claim. The compound bow unlocks all five arrow types, and the HK Mark 23 unlocks .45 Super. Arrows and .45 Super remain tradable on the flea market regardless of pass progress. Weapons are excluded from flea sales by default, and other mods can override that setting. Tarcoin rewards go to the player balance.

| Page | Rewards |
| --- | --- |
| 1 | Kimber Custom TLE/RL II in black and stainless, STI 2011 TTI Combat Master, CMMG Banshee in black and FDE |
| 2 | HK Mark 23, Kimber LAPD, Standard Manufacturing DP-12 in black and FDE |
| 3 | TTI Pit Viper, compound bow, TTI Sand Viper |
| 4 | Italian stiletto, Thompson/Center Contender, QBZ-95 |
| 5 | Luger P08, pencil, HK P30L, HK 437 |
| 6 | AMB-17, CMMG Banshee 5.7, Detonics 1911, Wildey, RM277 |
| 7 | Daniel Defense DDM4 .300 BLK, QBU-191 kit for the QBZ-191, M14 |
| 8 | Q Honey Badger, black suit jacket and trousers, Blood Oath Marker, five Continental coins |

Claiming the stiletto or pencil unlocks its offer and delivers one by mail.

The QBU-191 kit unlocks the barrel and handguard. The translucent parts in the preview show the QBZ-191 and are not included. The suit jacket and trousers unlock separately for both USEC and BEAR.

The M14 M-LOK chassis, QBU-191 barrel and handguard, Blood Oath Marker and Adjudicator medallion are excluded from flea market sales by default.

## Compound bow

Hold fire to draw and release to shoot. Use the shoulder swap control to cancel a draw. The configuration menu includes arrow velocity, damage and gravity. The default full-draw speed is 110 m/s before attachment bonuses. Recoverable arrows have green nocks that light up on impact. You can disable automatic reloading in the configuration menu.

## Project layout

The client project contains the BepInEx plugin and its embedded resources. The server project contains the item definitions, trader rules and pass data. Both target .NET 10. Set the MSBuild property `SPTRoot` to the SPT 5.0.1 game directory when building the server. Use the matching release for external Unity bundles and UI assets. The optional Fika project uses the FikaCore build property to locate Fika.Core.dll. Its assembly ships as Hawks.HighTableBattlePass.Fika.bytes and loads only with Fika.
