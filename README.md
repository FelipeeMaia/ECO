# ECO

A top-down action roguelite made in Unity. The station records how you fight and builds an Echo out of your own habits. To win, you have to stop playing like yourself.

**[Read the Game Design Document](https://oneboltshort.notion.site/ECO-4454dca28fbc810fb5add716a2346a6f)**: how the station reads your habits, the attack made for each one, every number and the reasons behind each design decision.

![Fighting the Echo](docs/echo-fight.png)

![Combat room](docs/combat.png)

**Status:** prototype in development. In-game text is in Brazilian Portuguese.

## Running it

Requires **Unity 6000.6.9f1** (URP) and Git LFS. Open `Assets/_Eco/Eco.unity` and press Play.

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Aim and shoot | Mouse, left button | Right stick, RT |
| Dodge | Space or right button | LT or A |
| Start or restart | Enter or R | Start |
| Pause | P or Esc | Select |
| Mute | M, or the speaker button | |
| Show what the station has learned | Tab | |

## How the Echo works

The game tracks eight habits: which way you dodge, dodging too early, retreating when hurt, hiding behind cover, circling direction, fighting from afar, fighting up close, and holding down the trigger. The Echo exploits up to three of your strongest ones, each with its own attack.

- **Breaking a habit:** resist the same attack twice and the Echo is stunned, taking double damage.
- **Prediction:** it follows the sequence of your dodges, so simply switching sides is not enough.
- **Relearning:** at half health it drops what it knew and uses what it saw in the current fight.

While you fight, the game tells you when a habit is registered. The Echo mixes the current run with a fading memory of the previous one, introduces itself by acting out your habits, and wears one ring of light per habit: resisting cracks the ring, breaking the habit shatters it.

## Where to look

Everything lives in `Assets/_Eco`.

- `EcoConfig.asset`: every design number, from dash speed to Echo health.
- `Scripts/PlayerProfile.cs`: what is recorded about the player.
- `Scripts/Habit.cs` and `Scripts/DodgePredictor.cs`: which habits exist and how the next dodge is predicted.
- `Scripts/EchoBrain.cs`: how the Echo imitates, exploits and relearns.
- `Scripts/Commands.cs`: the command interface shared by the player, the enemies and the Echo.
- `Scripts/Station.cs`: procedural room generation.
- `Scripts/ArmAim.cs`: keeps the gun on target and tucks it in near walls.
- **ECO > Reconstruir cena** (editor menu): rebuilds the scene, materials and lighting. It overwrites manual changes to those.

## How it was made

ECO is an experiment in agentic development, built in one day in Unity with Claude, an AI coding agent. I directed the design, played every version, and decided what stayed. The dodge predictor, for example, came from a playtest: I noticed that dodging the other way was enough to fool the boss. The 3D models and base sound effects are CC0 assets, listed in the credits.

## Credits

Third-party assets, all released under [CC0](http://creativecommons.org/publicdomain/zero/1.0/):

- Astronaut and mechs: [Ultimate Space Kit](https://quaternius.com/packs/ultimatespacekit.html) by Quaternius
- Station pieces: [Space Station Kit](https://kenney.nl/assets/space-station-kit) by Kenney, recolored
- Sound effects: [Sci-fi Sounds](https://kenney.nl/assets/sci-fi-sounds) by Kenney, edited and layered

Music and the win and lose sounds are synthesized in code.
