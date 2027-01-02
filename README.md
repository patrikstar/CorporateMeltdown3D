# Corporate Meltdown

A comedic stealth-puzzle game for Android, built with Unity 6 and URP. You sneak through a corporate office, set up pranks and watch the company's stock price fall. Push it from $100 down to $90, then walk out of the front door before anyone catches you.

> Work in progress: the game is still being developed.

![A co-worker slips in the ACME Corp office](docs/screenshots/office.png)

| Plan the job | Hack a computer |
|---|---|
| ![Office plan with items, targets and patrol routes](docs/screenshots/plan.png) | ![Memory mini-game while copying data](docs/screenshots/hacking.png) |
| **Prepare at home** | **Wait for the right moment** |
| ![Apartment with the wardrobe, gear closet and computer](docs/screenshots/apartment.png) | ![Board meeting in the conference room](docs/screenshots/event.png) |

## Gameplay

- **Plan at home.** Between jobs you return to your apartment, where you study the office plan, pack up to two items, change costume and build virus drives on your computer.
- **Dress for the job.** Your outfit is your role. In the right one the boss greets you and guards notice you only up close. In the wrong one you stand out, and guards spot you from farther away.
- **Prank the office.** Banana peels, wet floors, salty coffee, a pulled server cable, falling boxes, a runaway conveyor, a fire alarm, a mad printer, memes in the investor slides, fake emails from the boss, a glued chair, an air horn, a spiked water cooler, silly announcements, swapped shipping labels, a forklift joyride, thrown pallets, a hijacked teleprompter, a studio wind machine, blinding spotlights, data theft and a virus attack. Each one moves the stock price.
- **Drive.** At the airport you can take a baggage tug: hook up carts, ram mountains of suitcases, knock people down like pins and send loose carts rolling into a crowd. The engine is loud, so security comes to look.
- **Stay out of sight.** The boss, the secretary and security notice you when you walk in front of them, but they can't see through walls. You have three lives.
- **Pick your moment.** Each working day has its own random schedule of meetings, presentations and other events. A prank at the right time multiplies the damage.

There are five companies to take down, **Startup Garage** (warm-up), **ACME Corp** (full-size office), **Big Box Logistics** (warehouse with a forklift to drive), **Newsflash TV** (news studio that goes live on air) and **Delay Airways** (airport terminal with a tug to drive), plus an interactive tutorial. Each company opens a matching outfit in the wardrobe.

## Technical highlights

- **Scenes built from code.** Editor scripts generate every game scene, including rooms, furniture, characters, NPC routes and item icons. One menu command rebuilds them all, so level changes are made and reviewed as C# code.
- **NPC behaviour.** A state machine on top of NavMesh handles patrolling, investigating, alarms and falls. Daily routines cover desk work, coffee, water and toilet breaks.
- **Data-driven design.** Companies, pranks, NPC profiles and office plans are ScriptableObjects.
- **Loose coupling.** Gameplay systems talk through a small static event bus (`GameEvents`).
- **One input layer.** `GameInput` turns touch and mouse into tap, drag and zoom events, so the rest of the code does not depend on the device.
- **Procedural animation.** Characters are made of primitives and animated in code, without animation clips.
- **Mobile optimisation.** Static geometry is combined by material and map tile, character meshes are merged by material, and one component draws all world labels.
- **Localisation.** The game is in English, Ukrainian, Polish and Spanish. The English phrase is the key, and translations live in one table, `Assets/_Project/Resources/Strings.txt`. New text goes through `Loc.T` and needs a row there; without one it stays in English.

## Tech stack

| | |
|---|---|
| Engine | Unity 6000.6.9f1 |
| Rendering | Universal Render Pipeline 17.6 |
| Language | C# |
| Packages | Input System 1.20, AI Navigation 2.0 |
| UI | UI Toolkit (HUD) and IMGUI (menus and panels) |
| Target | Android 8.0+ (API 26), ARM64, IL2CPP |

## Running the project

1. Clone the repository and open it in Unity **6000.6.9f1**.
2. Open `Assets/_Project/Scenes/MainMenu.unity` and press Play.

After changing the scene builders or the data they generate, run **CorporateMeltdown → Scenes → Build ALL Scenes** from the Unity menu bar.

To retake the screenshots above, run **CorporateMeltdown → Take README Screenshots**. It plays through the scenes and saves the Game view to `docs/screenshots`.

To build for Android, use **File → Build Profiles → Android → Build**.

**Controls:** tap to move and interact, drag to pan the camera, pinch to zoom. On the baggage tug, drag anywhere to steer and drag straight back to reverse. In the editor, use the mouse and the scroll wheel, and drive with the mouse, WASD or the arrow keys.

## Project structure

```
Assets/_Project/
├── Scripts/
│   ├── Core/       game state, progress, inventory, news and events, UI
│   ├── Gameplay/   player, NPCs, prank targets, traps, camera
│   └── Editor/     scene builders and build tools
├── Data/           ScriptableObjects: companies, NPCs, pranks, plans
├── Scenes/         generated scenes
└── Art/            generated item icons
```

## License

No license is granted. The source is published for viewing as part of my portfolio. All rights reserved.
