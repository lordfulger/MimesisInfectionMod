# Mimesis Infection

A hidden-role game mode for MIMESIS. Shortly after the dungeon starts, one random player
secretly becomes the mimic. Nobody else is told until the round is over.

By Lordfulger. Built for MIMESIS **0.4.3** and MelonLoader **0.7.3**.

**Comments and bug reports:** [open an issue on GitHub](https://github.com/lordfulger/MimesisInfectionMod/issues)

## Install
Everyone in the lobby needs the same version.

1. Install MelonLoader 0.7.3 for MIMESIS and start the game once.
2. Copy `Mods/MimesisInfection.dll` into the `Mods` folder inside your MIMESIS folder.

If you had the earlier `Infection.dll`, delete it. Don't keep both.

## Choose the game mode
The main menu has a **MODE** button. Click it to switch between **NORMAL** and
**INFECTION**. Only the host's choice counts, and it is remembered. In Normal the
game plays as usual, so you can leave the mod installed.

## How to play
- **The mimic wins** if every other player dies.
- **Survivors win** if the mimic dies, or if any survivor leaves on the tram.
- Players can hurt each other during a round.
- The mimic needs recordings to copy a voice. The game records players as they talk.

| Mimic control | Default |
|---|---|
| Choose who to mimic, or stop | F, then Up/Down and Enter |
| Play one of their voice lines | V |

While disguised, monsters ignore the mimic, their microphone is muted, and
spectators see the copied name. In their normal body monsters attack them, but
can only hurt them, never kill them. Players, traps, falls and the
contamination in the dungeon still can.

All MIMESIS players share one character model, so a disguise does not change
how the mimic looks. Watch what your friends are carrying.

## Settings
Edit `UserData/MelonPreferences.cfg` while the game is closed.

`[Infection_Host]` (host only)
| Setting | Default |
|---|---|
| GameMode | "Normal" |
| MinPlayers | 3 |
| PickDelaySeconds | 30 |
| DisguiseSeconds | 45 |
| DisguiseCooldownSeconds | 30 |
| VoiceCooldownSeconds | 4 |
| SurvivorsCanHurtEachOther | true |
| AllowPlayersWithoutMod (testing only) | false |

`[Infection_Keys]`: `DisguiseKey` ("F") and `VoiceKey` ("V").

## If something goes wrong
- **"No mimic this round"** names the player who is missing the mod, or says
  there are too few players.
- Otherwise look for `[Mimesis Infection]` lines in `MelonLoader/Latest.log`.
- A key that the game also uses is reported there when you become the mimic.

Then [report it on GitHub](https://github.com/lordfulger/MimesisInfectionMod/issues). Say what happened and include those log lines.

Voice lines stay in the game session. The mod does not save or upload them.
