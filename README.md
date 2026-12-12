# Shadow Knight 2D

**Unity 6000.3.30f1 · C# · URP 2D · Android · WebGL**  
[Game page on itch.io](https://lomanhxum.itch.io/shadow-knight-2d) · [C# source](Assets/_Project/Scripts) · [Controls](#controls)

Fight through a forest and ruined halls to reach the Bringer of Death. Chain sword strikes, dash out of an attack, or launch a sword wave while the boss winds up its next move.

## Three stages

| Scene | Challenge |
| --- | --- |
| Level_1 · Forest | Close the distance and chain three attacks. |
| Level_2 · Ruins | Use the airborne slam to attack from above. |
| Level_3 · Boss | Read the second phase and jump over shockwaves. |

## Architecture

```mermaid
flowchart LR
    subgraph Input
        A[Touch and keyboard] --> B[TouchGestureDetector]
    end
    subgraph Gameplay
        C[Player state machine] --> D[PlayerCombat]
        D --> E[Enemies and boss]
        E --> F[LevelSessionManager]
    end
    subgraph Data
        G[EnemyStatsSO]
        H[SaveSystem]
    end
    subgraph Presentation
        I[HUD and home screen]
        J[Audio and camera feedback]
    end
    B --> C
    G --> E
    F --> H
    F --> I
    D --> J
```

## Engineering highlights

- **Touch input.** The gesture detector tracks one finger on the right and checks UI hits so button presses can coexist with movement.
- **Player states.** Eight states separate idle, run, air, attack, dash, slam, hurt and death. State transitions control when a dash can interrupt an attack.
- **Damage.** A `HashSet<int>` tracks targets already hit so overlapping colliders do not multiply damage during a swing.
- **Enemies.** Ground and wall checks guide patrols. The boss adds shockwaves in its second phase.
- **Persistence.** SaveSystem uses local JSON files on Android and PlayerPrefs for WebGL.
- **Rendering and reuse.** Three Sprite Atlases group characters, scenery and UI effects. Object pooling lets gameplay reuse objects across attacks.

## Profiling and playtest checks

![Unity Editor statistics and CPU Profiler during the paused boss fight](Docs/Media/00_Profiler_Stats.png)

The paused Unity Editor view shows 19 batches at 1920 × 1080. The selected Profiler frame shows 440 B of GC allocation in PlayerLoop. Device performance needs a separate capture during active play.

- Hold movement while tapping attack and swiping to jump. Check that movement continues.
- During phase two, jump over a shockwave and check that the HUD stays clear of the action.

## Controls

| Action | Keyboard | Touch |
| --- | --- | --- |
| Move | A / D or left / right arrows | Hold a direction |
| Jump | W or Space | Swipe up |
| Dash | Left Shift | Swipe left or right |
| Attack | J | Attack button |
| Sword wave | K | Skill button |
| Air slam | S in midair | Swipe down in midair |

Swipe on the right half of the screen, away from the buttons.

### Run locally

1. Clone the repository and add the folder containing `Assets`, `Packages` and `ProjectSettings` to Unity Hub.
2. Open with Unity **6000.3.30f1** and wait for package import.
3. Open [Home.unity](Assets/_Project/Scenes/Home.unity) and press **Play**.

## Asset credits

- Hero Knight by Sven Thole, Monsters Creatures Fantasy by LuizMelo and Bringer of Death by Clembod
- Legacy Fantasy Forest by Anokolisa, Free Pixel Art Forest by edermunizz and GothicVania Cemetery by ansimuz
- Animated Portals by Heosphorus, effects and pixel UI by BDragon1727
- UI Audio by Kenney, Oblivion Machine by AlexZavesa and Pixelify Sans via Google Fonts

Third-party assets remain subject to their respective licenses.
