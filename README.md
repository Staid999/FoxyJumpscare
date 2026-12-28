[README.md](https://github.com/user-attachments/files/36913986/README.md)
# FoxyJumpscare
Foxy jumpscare that happens randomly while playing stp
# Foxy Jumpscare 1.0.0

A client mod for SPT 5.0. Every second there is a random chance that Foxy jumpscares you.

**Warning:** sudden loud noise and fast-moving imagery.

## Settings (F12)

Needs a Configuration Manager plugin that works on SPT 5.0.

| Setting | Default | Range |
|---|---|---|
| Enabled | on | on / off |
| Chance (1 in X each second) | 5000 | 10 to 10000 |
| Volume | 100 | 0 to 100 |
| Test jumpscare | off | triggers one after 3 seconds |

It can trigger in menus as well as in raids.

## Building

You need the .NET 10 SDK and an SPT 5.0 install that has been launched at least once (so `BepInEx\interop` exists). Close the game, then run:

    dotnet build -c Release

The game path defaults to `F:\SPT\`. For another location (keep the trailing backslash):

    dotnet build -c Release -p:GameDir=D:\MySPT\

The build **replaces** `BepInEx\plugins\FoxyJumpscare` with the new DLL and assets.

## Credits

- Foxy and Five Nights at Freddy's belong to Scott Cawthon. This is an unofficial fan mod.
- Green screen video: https://www.youtube.com/watch?v=O8yYqVspInc
