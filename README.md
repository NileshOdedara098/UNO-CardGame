# UNO Card Game — Unity (C# / URP)

A clean, modular Unity implementation of classic **UNO** for **2–6 players** (1 human + 1–5 AI), built to showcase decoupled game architecture, Strategy-pattern AI, procedural audio, URP particle VFX, custom Editor tooling, and **112 automated tests**.

> **Preview:** *Add a gameplay GIF or screenshot here (e.g., `![Gameplay Preview](docs/gameplay-preview.gif)`).*

## Features

- **Full Official UNO Ruleset**: 108-card data-driven deck, automatic discard reshuffling, UNO call + 2-card penalty, 2-player Reverse-as-Skip, and immediate play-or-pass on drawn playable cards.
- **Match Modes & Stacking Rules**: Play single-round **Quick Match** or multi-round **Points 500** (official card scoring), with configurable penalty stacking (**Off**, **Matching**, or **Escalating**).
- **Wild +4 Bluff & Challenge**: Tracks whether a Wild Draw Four was legally played and resolves challenges automatically (guilty bluffer draws the penalty; failed challenger draws `penalty + 2`).
- **3 AI Difficulty Tiers**:
  - **Casual**: Random playable cards, occasional stacking, and a 15% Wild +4 challenge rate.
  - **Standard**: Prioritizes color/number matches before wilds, picks its most common color, and always stacks when possible.
  - **Tactical**: Threat-aware—disrupts opponents at `<= 2` cards (`+4 → +2 → Skip → Reverse`), saves wilds, sheds high-point cards, and scales challenge rates up to 65%.
- **Polished Table UX**: One-click hand sorting, pooled card animations, active-turn highlights, in-game Rules modal with input guards, pause menu, mute persistence, and ranked end-screen standings.

## Architecture Highlights

Core game rules live in pure C# (`RuleEngine`, `Card`, `PlayerBase`, `IAiStrategy`, `Colors`) with zero dependencies on `MonoBehaviour`, `UnityEngine.UI`, or `TMPro`—an invariant enforced by automated architecture tests.

- **Coroutine State Machine (`GameManager`)**: Orchestrates `Setup → PlayerTurn → PenaltyProcessing → CardEffect → GameOver` cleanly without brittle update-loop flags.
- **Strategy & Factory Patterns (`AiStrategies`, `PlayerManager`)**: Six pluggable `IAiStrategy` classes handle turn decisions, while `PlayerFactory` creates human and difficulty-configured AI players behind `IPlayer`.
- **UI Object Pooling (`UIManager.CardPool`)**: Recycles `Card_UI` prefabs across hand refreshes and discard animations, resetting transforms, covers, and button listeners to avoid GC spikes.
- **Procedural Audio & URP VFX (`AudioManager`, `VfxManager`)**: Synthesizes all 10 gameplay SFX in memory at 44.1 kHz (with optional Inspector clip overrides) and spawns 5 color-tinted URP particle prefabs safely guarded for EditMode.
- **Custom Editor Tool (`Window > UNO Card Generator`)**: Batch-generates all 108 `CardData_UNO` ScriptableObjects with sprites and color tints and wires them into `CardDatabase.asset`.

## Automated Testing (112 Tests)

- **110 EditMode Tests** (8 suites): Verify pure rules & Wild +4 math (`RuleEngineTests`), multi-round scoring & AI heuristics (`Sprint3GameplayTests`), deck/turn logic (`DeckManagerTests`, `TurnManagerTests`, `PlayerAndAiTests`), procedural audio/pooling/VFX (`Sprint4PolishTests`, `Sprint5VfxAndUiTests`), and domain purity + zero missing prefab scripts (`ArchitectureTests`).
- **2 PlayMode Smoke Tests** (`PlayModeSmokeTests`): Verify end-to-end `Start.unity` Menu → Setup → Gameplay transitions and UI layout bounds without errors.

Run via **Window > General > Test Runner** in Unity (EditMode & PlayMode).

## Project Structure

```text
Assets/
├── Art/            # 9-slice UI sprites, table backdrop, and URP particle textures/materials
├── Prefabs/        # Card, Player HUD, and 5 URP VFX prefabs
├── Resources/      # CardDatabase.asset, card sprites, fonts, and 108 CardData_UNO assets
├── Scenes/         # Start.unity (Menu, Setup, Gameplay, Rules, End Screen)
├── Scripts/        # Editor/, Scriptables/, UNO-Game/ (core systems), Utility/
└── Tests/          # Editor/ (110 unit & architecture tests) and PlayMode/ (smoke tests)
```

## Getting Started

1. Clone the repository and open it in **Unity Hub** using **Unity `6000.7.0f1`** (URP, TextMeshPro, Unity Test Framework):
   ```bash
   git clone https://github.com/NileshOdedara098/UNO-CardGame.git
   ```
2. Open `Assets/Scenes/Start.unity`.
3. Press **Play**, choose AI count (1–5), stacking rules, match mode, and difficulty, and start a match.

## Author & License

**Nilesh Odedara** — [GitHub](https://www.google.com/search?q=https%3A%2F%2Fgithub.com%2FNileshOdedara098) · [LinkedIn](https://www.google.com/search?q=https%3A%2F%2Fwww.linkedin.com%2Fin%2Fnilesh-odedara-52b638193%2F)

Licensed under the [MIT License](https://www.google.com/search?q=LICENSE).