# MIMESIS Infection: design

Status: waiting for approval

## Why
A hidden-role mode for friends playing MIMESIS. One player is secretly the
mimic, so nobody can trust a familiar face or voice. (The reason is my reading,
not something the requester stated.)

## Asked for
- After the round starts, one random player becomes the mimic.
- The mimic presses a button to mimic another player, including voice lines.
- There is only ever one mimic. Victims do not turn.
- Monsters ignore the mimic while disguised. In their normal player body,
  monsters target them as usual.
- Monsters can hurt the mimic but never kill them.

## Proposed rules (my calls, open to correction)
- **Pick:** about 30 seconds after the team enters the dungeon, the host picks
  one living player at random. Only that player is told.
- **Disguise (F):** choose a player from a list and take their look and name for
  45 seconds. 30-second cooldown. Pressing F again ends it early.
- **Voice (V):** while disguised, play a random recorded line from the copied
  player, heard from the mimic's position. 4-second cooldown. The mimic's live
  mic is muted to others while disguised. If the copied player has no recordings
  yet, the mimic sees "No voice lines yet".
- **Dead players:** can be copied too.
- **Combat:** the mimic can hurt survivors, and survivors can hurt the mimic.
  Survivors can also hurt each other, so a wrong guess has a cost and damage
  never reveals who the mimic is.
- **Monster damage to the mimic:** stops at 1 health. Instant-kill grabs do
  not kill either: the mimic is dropped at 1 health. Disguising mid-chase makes
  monsters lose interest.
- **Other damage to the mimic:** players, traps, falls and the environment can
  still kill them.
- **Death:** victims stay dead for the round and spectate as in the normal game.
- **Mimic wins:** every survivor is dead.
- **Survivors win:** the mimic dies, or at least one survivor leaves on the tram.
- **After a win by killing the mimic:** the run continues as a normal round.
- **Reveal:** the mimic's name is shown to all when the round ends. Roles then reset.
- **Disconnects:** if the mimic leaves, no replacement is picked and all are told.
- **Minimum players:** 3. Below that, the mode stays off for the round.
- Monsters and AI mimics treat survivors as they normally do.

## Settings
- Host: on/off, pick delay, disguise time, cooldowns, minimum players,
  survivor-on-survivor damage.
- Each player: own keys.

## Not included
Spreading infection, multiple mimics, new models or maps, AI-generated voices,
public matchmaking support.

## Constraints
- MelonLoader mod. Every player in the lobby installs it.
- The host decides roles, disguises, damage and results. Other clients only ask.
- If anyone lacks the mod or has another version, the round runs without it and
  the host sees who.
- A modified client could still discover the role. This is for friends.
- Voice clips are the ones the game already records. The mod does not save
  clips to disk or send them outside the game session.
- Building needs MIMESIS_Data/Managed from the installed game version. Game
  files are never committed or shipped.
- The game cannot run in the build environment. Live testing is the requester's.

## Approaches
1. **Disguise the real player (chosen, my pick).** Keep the player's own character and
   change its look and name on every client, then use the game's own voice-clip
   playback on it. Keeps movement and inventory normal. Risk: swapping the look
   mid-round is unproven until the game files can be read.
2. **Put the player in control of an AI mimic** using the game's existing
   feature. Reuses more, but appears built for short spells by dead players and
   leaves the original body to hide.
3. **Handle it only on the mimic's own machine.** Others would see nothing, so
   it does not work.

## To verify against the game files, before building the rest
1. A player's look can be swapped mid-round, including held items.
2. Voice clips can be played on a living player's character.
3. Whether players can hurt each other in dungeons, and where to allow it.
4. Monster targeting can skip one player, and monster damage and grabs can be
   told apart from other damage.
5. Which events mark dungeon start, death, tram departure and round end.

If 1 fails, come back with approach 2 rather than switching silently.

## Left to the builder
Message transport, class layout, menu styling, exact text.
