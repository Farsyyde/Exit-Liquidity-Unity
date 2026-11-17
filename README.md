# Exit Liquidity v2 — Unity rebuild

Phase 0 vertical slice (Dec 18, 2026 Fellowship sprint) + Phase 1 mode ports.
Unity 6 LTS (6000.0.64f1).

## What this is

A Unity rebuild of the Exit Liquidity web game (single HTML file, live at
exitliquidity.exchange). Classic mode (Phase 0) plus perps and prediction
(Phase 1, pure C# core, verified). The shop, full story, and Steamworks come
in later phases (see the rebuild plan in
`~/workspace/goals/exit-liquidity-game-hosting/files/exit-liquidity-v2-rebuild-plan.md`).

## Layout

- `Assets/Scripts/Core/` — pure C#, zero UnityEngine dependency. The game rules,
  ported bit-for-bit from the web game and verified against reference vectors
  generated from the real game script (`Tools/ref/reference.json`).
  - `SeededRandom.cs` — mulberry32 + Box-Muller gauss
  - `MarketSim.cs` — 100ms market step, event queue, headlines
  - `LevelData.cs` — levels, headlines, indicators, consumables
  - `RunState.cs` — run state + pure trading formulas
  - `GameSession.cs` — classic loop: prep level, tick, trade, lock-in, layer flow
  - `PerpsSession.cs` — perps: leverage 2x/5x/10x, liquidation, funding, HARDCORE/STANDARD
  - `PredictionSession.cs` — prediction: 24-market bank, 10 rounds, YES/NO/FAKE, scoring
  - `Guard.cs` — input/boundary validation for the core (security rule)
  - `RunReceipt.cs` — deterministic FNV-1a receipt checksum (tamper-evident, verify by replay)
- `Assets/Scripts/Unity/` — MonoBehaviour glue: GameManager, UI built in code,
  candlestick chart, procedural audio, keyboard input, local leaderboard.
  (Classic only so far; perps/prediction UI glue is still to do.)
- `Assets/Editor/ProjectSetup.cs` — creates the Main scene.
- `Assets/Scenes/Main.unity` — created by ProjectSetup (not hand-authored).
- `Tools/ref/` — reference-vector generator (`gen-reference.js`, Node) + `reference.json`.
- `Tools/tests/` — dotnet test harness (compiles Core, checks against the vectors).

## Open the project

1. Install Unity Hub + Unity 6 LTS 6000.0.64f1 (or use the editor at
   `~/Unity/6000.0.64f1/Editor/Unity` on this machine, if present).
2. Open this folder in the Hub / editor. First open generates
   `ProjectSettings/` and `Library/` (a few minutes).
3. Menu: Exit Liquidity > Setup Main Scene (creates `Assets/Scenes/Main.unity`).
4. Press Play. Title screen runs the market in attract mode; START RUN begins.

NOTE (2026-11-17): the editor on this VM cannot be licensed headlessly.
Unity no longer supports manual/offline activation of Personal licenses
(the .alf route is dead, do not retry). Activation must be online by
signing in inside Unity Hub/Editor. The MacBook is the compile machine:
sign in there with the Unity ID and Personal activates automatically.

## Verify the core without the editor

```
cd Tools/tests && ~/.dotnet-sdk/dotnet run
```

The harness compiles the Core files and checks them against the reference
vectors (RNG, market warmup, headline stream, trade math, lock-in credits,
perps liquidation/funding/session traces, prediction queue/scoring/session
traces, security validation, receipt checksums). All checks must pass.

## Rules (ported from the web game)

- 8 layers counting down (start Layer 8, escape to Layer 0 = Reality).
- 45s clock per layer (450 ticks at 100ms); target = bank * (1 + gain).
- All-in / all-out trading, 0.5% fee per side (0 with MEV Shield).
- Streak multiplier: 1 + streak * 0.1 (0.2 with Compounder).
- Headlines land 1.2s before the move (2.4s with Insider); some are fake.
- Lock in only with no open position and equity at or above target.
- Layer clear alpha: 3 base + up to 6 surplus + up to 4 speed (locked only).
- Perps: leverage 2x/5x/10x, liquidation at 80% of margin lost (keep 20%),
  funding 0.1% of margin every 5s, HARDCORE ends the run / STANDARD ends the layer.
- Prediction: 10 rounds, 6s call window, ~3s resolution beat, right call +100x
  mult, right FAKE +150x mult, wrong -50 and streak reset, no call no penalty.

## Boundaries

- Do NOT touch the live web game files or deploy anything.
- Do NOT push to GitHub. The Steam scaffold in the web repo is untouched.
- Steam wording: the carry-over mechanic is "KEPT", never "mint" or "NFT".
  No Vercel analytics tags in any Steam build.
- Security (Dom, 2026-11-17): validate every core input/boundary; never
  trust client-side values for anything authoritative (leaderboards,
  rewards); no secrets in code; keep the simulation deterministic and
  tamper-evident where possible (RunReceipt checksum, verify by replay).
