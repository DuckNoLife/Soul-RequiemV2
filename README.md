<div align="center">

# Soul Requiem

**A top-down dark-fantasy action RPG with telegraphed bullet-hell boss fights, built in Unity 6.**

![Unity](https://img.shields.io/badge/Unity-6000.3.6f1-000000?logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-333%20scripts-512BD4?logo=csharp&logoColor=white)
![Render pipeline](https://img.shields.io/badge/URP-2D%20Renderer-2F6DB5)
![Platform](https://img.shields.io/badge/Platform-Windows%20PC-0078D6?logo=windows&logoColor=white)
![Status](https://img.shields.io/badge/Release%201-Chapters%201%E2%80%934%20playable-2E7D32)

[![Soul Requiem gameplay video](https://img.youtube.com/vi/Q8z8UuN26os/maxresdefault.jpg)](https://youtu.be/Q8z8UuN26os)

**[▶ Watch the gameplay video on YouTube](https://youtu.be/Q8z8UuN26os)**

</div>

---

## Contents

- [About](#about)
- [Highlights](#highlights)
- [World and chapters](#world-and-chapters)
- [Controls](#controls)
- [Tech stack](#tech-stack)
- [Architecture](#architecture)
- [Core systems](#core-systems)
- [Repository layout](#repository-layout)
- [Getting started](#getting-started)
- [Testing](#testing)
- [Development process](#development-process)
- [Use of AI tools](#use-of-ai-tools)
- [Roadmap](#roadmap)
- [Credits](#credits)

---

## About

Soul Requiem follows **Ren**, a young swordsman in the year 1176 who refused a cult's ceremonial substance known as *the Gift*. He fights through rival factions to recover the scattered relics of a murdered saint, and each relic he wins changes how he fights.

The game is built around one idea: **hard, but fair.** Bosses never get weaker and Ren never out-levels them. Every dangerous attack is warned before it lands, so a player wins by reading patterns and improving, not by grinding stats.

> Final Year Project (COMP1682), BSc Computing, **University of Greenwich**.
> **Release 1** contains Chapters 1–4, playable from start to finish. Chapter 5 and the endings are planned for Release 2.

## Highlights

| | |
|---|---|
| **15 boss fights** | Each boss has its own mechanic, named attacks and a warning before every major attack. Bosses are kept inside their arena by an automatic arena seal. |
| **Real-time combat** | 8-direction movement, three-hit katana combo, dodge roll with invulnerability frames, healing flasks, hit-stop and screen shake. |
| **Mantras** | Defeating a boss grants a relic that unlocks a set of active skills. Three sockets (F / R / C), full three-socket sets, and always-on passives. |
| **Nine katanas** | Each sword has its own passive effect, so finding one changes how you play rather than just adding damage. |
| **Puzzles and minigames** | Levers, bells, valves, crate puzzles, a 16-pane rotating rose window, and Burlap's Drill Yard training stations, including a maths exam on trapdoors. |
| **Secret areas** | Three optional areas hidden off the main path, each with its own challenge and reward. |
| **Navigation and saving** | Quest tracker with a waypoint arrow, minimap with fog of war, campfire checkpoints, stage-based respawn and automatic saving. |
| **Data-driven content** | Maps, encounters, gates, puzzles and cutscenes are configured in Tiled. Most new content needs no code changes. |
| **Audio** | Around 400 sound effects, music per area and per boss, and music that ducks during dialogue. |

## World and chapters

Release 1 contains **10 playable scenes** plus the title screen.

| Chapter | Main map | Linked areas |
|---|---|---|
| 1 | Greystone Plains | Hermit's Hollow *(secret)* |
| 2 | Undercity of Vael | Kroven Deep *(secret)* |
| 3 | Vale of Graves | King's Barrow *(secret)* |
| 4 | Catacombs of Naming | The Margin, Burlap's Drill Yard, The Unwritten |

## Controls

Keyboard and mouse. Every action can be rebound in **Settings ▸ Controls**.

| Action | Key |
|---|---|
| Move | `W` `A` `S` `D` |
| Attack | `J` / Left mouse |
| Dodge roll | `Q` |
| Healing flask | `E` |
| Mantras I / II / III | `F` / `R` / `C` |
| Interact / rest at a campfire | `T` |
| Mantras panel · Inventory · Map | `L` · `B` · `M` |
| Pause | `Esc` |

## Tech stack

| Area | Choice |
|---|---|
| Engine | Unity **6000.3.6f1**, Universal Render Pipeline (2D Renderer, Light2D) |
| Language | C#, split into six assembly definitions |
| Input and UI | Unity Input System, UI Toolkit (UXML / USS) |
| Level design | [Tiled](https://www.mapeditor.org/) `.tmx` maps imported with SuperTiled2Unity |
| Data | ScriptableObjects (enemies, skills, weapons), JSON (quests, sound mix, save file) |
| Testing | Unity Test Framework (NUnit): EditMode and PlayMode |
| Art pipeline | PixelLab (generation) and Aseprite (hand correction) |
| Project management | Jira (Agile Scrum, eight two-week sprints), Git |

## Architecture

The code is split into **layers**. A layer may use the layers below it, never the layers above. Unity assembly definitions enforce the rule, so an upward reference is a **compile error**, not a convention.

```mermaid
flowchart TB
    subgraph Dev["Development only — stripped from release builds"]
        EDT["Editor tools<br/>map and enemy builders, compile report"]
        DEV["DevTools<br/>F1–F11 test keys"]
        TST["Tests<br/>EditMode + PlayMode"]
    end
    UI["UI<br/>HUD, menus, title screen"]
    VIS["Visual<br/>depth fade, blob shadows, Soul Lantern light"]
    GP["Gameplay<br/>player, enemies and bosses, world, flow"]
    CORE["Core<br/>input, settings, sound, Tiled properties"]
    UNITY["Unity 6<br/>URP 2D · Input System · UI Toolkit · SuperTiled2Unity"]
    DATA[("Content as data<br/>Tiled maps · ScriptableObjects · JSON · save file")]

    Dev --> UI & VIS & GP
    UI --> GP
    VIS --> GP
    UI --> CORE
    VIS --> CORE
    GP --> CORE
    CORE --> UNITY
    DATA -. read by .-> GP
```

**How the layers talk to each other**

- **Gameplay never calls the UI.** The UI reads game state, or subscribes to C# events such as `Health.Died`. To pause gameplay, a menu sets `GameInput.Blocked`, and Gameplay only reads that switch.
- **Systems communicate through world flags.** A lever, a cleared zone or a solved puzzle sets a named flag such as `lever_z5`. Gates, quests and cutscenes check flag conditions written in Tiled (`unlock_when = z5_cleared,lever_z5`). No system holds a reference to another.
- **Content lives outside the code.** Map layout, encounters, gates, puzzles and cutscene scripts are Tiled custom properties. Enemy stats, skills and katanas are ScriptableObjects. Balancing or rebuilding a level does not require a recompile.

**Design patterns used:** Observer (world flags, C# events) · Strategy (`IEnemySkills` boss brains on a shared `EnemyAI` body) · Registry/Factory (`MechanismRegistry`: Tiled type → puzzle class) · Interpreter (text-based cutscene scripts) · Composition (player combat split into melee, dodge, flask and strike components).

## Core systems

| System | How it works |
|---|---|
| **Enemy movement** | Context steering: if the path to Ren is clear the enemy walks straight, otherwise it scores 16 directions and takes the best one. It detects being stuck after 0.5 s and switches side. No pathfinding grid is needed. |
| **Enemy vision** | Line-of-sight raycasts. Walls block sight and melee hits; water blocks walking but not sight. |
| **Anti-exploit AI** | Detection, attack and leash ranges. A melee enemy hit from a spot it cannot reach gives up, returns home and heals. |
| **Bullet patterns** | Rings and fans with a randomly rotated offset. The gaps move, but they are always the same size. |
| **Boss arena** | Every physics step the boss is clamped inside its zone. Invisible barriers appear only where the room has open doorways. |
| **Story conditions** | Flag expressions in Tiled: `,` = AND, `\|` = OR. Old save files keep working after the story changes. |
| **Checkpoints and respawn** | The game saves when a campfire is lit or used, when a chapter starts and when a stage is cleared. Dying restarts the current stage: its enemies reset, story flags are kept. |
| **Performance** | Effect lights are capped per frame (8 flashes + 8 bullet glows), off-screen map lights are culled every 0.2 s, and the heaviest arena runs in its own scene. |
| **Save system** | One small JSON file (about 10 KB) holding flags, respawn point, flasks, skills and equipped katana. The maps and content are rebuilt from the game files on load. |

## Repository layout

```text
Assets/
├── Scripts/
│   ├── Core/          input, settings, sound, Tiled property parsing
│   ├── Gameplay/      player, enemies, bosses, world, encounters, flow, saving
│   ├── UI/            HUD, menus, title screen (UI Toolkit)
│   ├── Visual/        depth fade, blob shadows, Soul Lantern light
│   └── DevTools/      F1–F11 test keys (Editor / Development builds only)
├── Editor/            "Soul Requiem ▸ …" menus: scene, map and enemy builders, compile report
├── Tests/
│   ├── EditMode/      unit and data-validation tests
│   └── PlayMode/      map smoke tests (every playable scene loads cleanly)
├── Resources/         runtime data: skills, weapons, quests, minimaps, VFX, audio, UI
├── Enemies/           enemy prefabs and EnemyDefinition assets per map
├── GamePackage/       tilesets and Tiled maps (*.tmx)
└── Scenes/            Title + 10 playable scenes
```

## Getting started

### Requirements

- Windows 10 or 11
- **Unity 6000.3.6f1** (install through Unity Hub)

### Open the project

1. Clone the repository:
   ```bash
   git clone https://github.com/DuckNoLife/Soul-RequiemV2.git
   ```
2. In Unity Hub, choose **Add ▸ Add project from disk** and select the cloned folder.
3. Open `Assets/Scenes/Title.unity` and press **Play**.

> **About art and audio:** third-party art, audio and fonts are **not stored in this repository**, because the asset licences do not allow redistribution. The source code, scenes, maps and data are complete and the project compiles, but a fresh clone will show missing sprites and sounds. To play the game, use the **Windows build submitted with the coursework**, or watch the [gameplay video](https://youtu.be/Q8z8UuN26os).

### Build

**File ▸ Build Profiles ▸ Windows**. All scenes are already listed in the build settings. Test keys (`F1`–`F11`) are compiled only into Editor and Development builds.

## Testing

| Layer | What it covers |
|---|---|
| **193 EditMode tests** | Logic and data: world-flag expressions, quest files, map data contracts, save data, flasks, loadout, effect-light budget, code hygiene |
| **10 PlayMode smoke tests** | Each playable scene loads and initialises without errors |
| **Compile report** | An editor tool writes compiler errors and assembly-rule violations to a readable report after every change |
| **Play-testing** | Every change is play-tested; each sprint's map was reviewed with the supervisor and peer testers |

The PlayMode smoke suite passed 10 of 10 in the final pre-submission run (8 December 2026).

**Run the tests in the Editor:** **Window ▸ General ▸ Test Runner**, then **EditMode ▸ Run All** and **PlayMode ▸ Run All**.

**Run the tests from the command line:**

```bash
Unity.exe -batchmode -projectPath "<project folder>" -runTests -testPlatform EditMode -testResults results-editmode.xml
Unity.exe -batchmode -projectPath "<project folder>" -runTests -testPlatform PlayMode -testResults results-playmode.xml
```

## Development process

- **Agile Scrum adapted for a solo developer**, from 15 August to 28 November 2026: eight two-week sprints (S0–S7). Each sprint delivered **one playable map**, reviewed with the supervisor before the next sprint began.
- Tracked in Jira: **69 of 77 work items completed**, 350 of 395 story points delivered in Release 1.
- Scope was managed with **MoSCoW**. Chapter 5 and the endings were deliberately moved to Release 2 so that Chapters 1–4 could be polished and tested.

## Use of AI tools

AI tools were used openly during development, as described in the project report:

- **Claude** supported coding, tests and documentation. All game design, logic decisions and final review were done by the author, and every change was compiled, tested and play-tested before it was kept.
- **Gemini** wrote prompts for **PixelLab**, which generated most character sprites, effects and sound effects.
- Generated animation frames were **corrected by hand in Aseprite**, because the original characters are hand-drawn and generated motion often broke between frames.
- All AI tools followed one shared rules file, so architecture rules, naming and documentation stayed consistent.

## Roadmap

**Release 2:**

- [ ] Chapter 5 — *The Faint Lake*, the final boss and three endings
- [ ] Object pooling for bullets and visual effects
- [ ] Full gamepad menu navigation and accessibility presets
- [ ] Local play-test telemetry (attempts per boss, flask use)
- [ ] Public release on itch.io

## Credits

| | |
|---|---|
| **Design, programming, level design, animation cleanup** | Giap Minh Duc |
| **Supervisor** | Doan Trung Tung, University of Greenwich |
| **Tilesets and environment art** | [EPIC RPG World](https://rafaelmatos.itch.io/) asset packs by Rafael Matos · Tiny Swords by Pixel Frog |
| **Music and audio** | [Psychronic](https://pixabay.com/users/psychronic-13092015/) (Pixabay) |
| **Generated sprites, effects and sound effects** | PixelLab, corrected in Aseprite |
| **Tools** | Unity, Tiled, SuperTiled2Unity, Aseprite, Jira |

Third-party assets remain the property of their creators and are used under their own licences.
