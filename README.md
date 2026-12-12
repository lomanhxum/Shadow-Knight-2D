# Shadow Knight 2D

**Unity 6000.3.30f1 · C# · URP 2D · Android · WebGL**  
[Game page on itch.io](https://lomanhxum.itch.io/shadow-knight-2d) · [Download Android APK v1.0](https://github.com/lomanhxum/Shadow-Knight-2D/releases/download/v1.0.0/ShadowKnight2D.apk) · [C# source](Assets/_Project/Scripts) · [Controls](#controls)

Fight through a forest and ruined halls to reach the Bringer of Death. Chain sword strikes, dash out of an attack, or launch a sword wave while the boss winds up its next move.

## Gameplay

| Forest | Ruins | Boss Lair |
| --- | --- | --- |
| ![Dash tutorial in the forest](Docs/Media/forest.png) | ![Spike pit in the ruins](Docs/Media/ruins.png) | ![Bringer of Death encounter](Docs/Media/boss.png) |
| **Main menu** | **Stage select** | **Upgrade shop** |
| ![Shadow Knight main menu](Docs/Media/home.png) | ![Stage selection and progress](Docs/Media/stages.png) | ![Health, attack and cooldown upgrades](Docs/Media/shop.png) |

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
        G["ScriptableObjects (EnemyStatsSO, UpgradeConfigSO)"]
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

**Redmi Note 14 (Android)**

- Holding a movement button while tapping attack or swiping worked without touch conflicts.
- Saved progress persisted after force-closing and reopening the app.

## Controls

*Mobile (Touch / Android APK):*

- Left Side (`<` / `>`): Hold to Move Left / Right
- Bottom-Right Buttons: Tap **ATK** (3-Hit Sword Combo) | Tap **SKILL** (Sword Wave Projectile)
- Right Open Area (Swipe Gestures):
  - Swipe Up: Jump
  - Swipe Left / Right: Dash (brief invincibility i-frame; supports Dash-Cancel mid-attack)
  - Swipe Down (in mid-air): Slam Attack (fast dive + AoE ground impact)

*PC (WebGL Keyboard):*

- `A` / `D`: Move Left / Right
- `W` / `Space`: Jump
- `Left Shift`: Dash (i-frame)
- `J`: 3-Hit Attack Combo
- `K`: Skill (Sword Wave)
- `S` (in mid-air): Slam Attack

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
