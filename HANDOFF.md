# Handoff — Exit Liquidity Unity (for Claude Code)

## Who does what
- **Malfoy (Muse)** directs: writes these briefs, reviews your changes, runs the test suite on his side, catches issues. He cannot drive the MacBook or Unity — Dom does the playtesting.
- **Claude Code (cc)** implements: code changes in this repo, commits + pushes to `main`.
- **Dom** playtests on the MacBook (Unity 6000.0.64f1, macOS Monterey) and reports what he sees to Malfoy.

## Workflow
1. Read this file. It is the current brief.
2. `git pull` first — Malfoy pushes fixes and briefs to `main`.
3. Do the work in the "Current task" section. Keep changes focused; don't refactor unrelated code.
4. If dotnet is available on the MacBook, run the core tests (`cd Tools/tests && dotnet run`) — all 1178 must pass. If dotnet is not available there, say so in your status update; Malfoy runs the suite on his side after each push and will flag failures.
5. Commit with a clear message and push to `main`.
6. Update the "Status" section below with what you changed and what Dom should check in Unity.
7. Malfoy reviews the diff and writes the next brief. Dom playtests and reports back to Malfoy.

## Standing rules
- Core (`Assets/Scripts/Core`) is pure C#, no UnityEngine. Keep it that way.
- Never put secrets, keys, or credentials in code.
- Never trust client-side data for anything authoritative (the local board is forgeable by design).
- The web game is a separate repo — don't touch it from here.
- Fellowship deadline is Dec 18, 2026, 5pm ET. Phase 0 goal: a playable classic vertical slice + gameplay video.

## Status (2026-11-28 ~21:00 AST)
- Project opens clean in Unity 6000.0.64f1 on the MacBook. No Safe Mode, no compile errors.
- `Packages/manifest.json` has UGUI 2.0.0 + audio module 1.0.0 (both built-in, resolve offline).
- `Assets/Scenes/Main.unity` exists (GameManager + Main Camera). Setup menu: Exit Liquidity > Setup Main Scene (ProjectSetup.cs — fixed 2026-11-28: it now creates the Scenes folder first and checks the save result).
- AudioListener added to Main Camera (commit c972ee1) — beeps should now be audible after a pull + re-run of Setup Main Scene.
- Pressing Play runs the game: Canvas + EventSystem are created at runtime, the top HUD bar renders ("LAYER 8", "$WAGMI", MENU button).

## Current task — FIX: only the top HUD bar renders
**Symptom (Dom, 2026-11-28 20:52–20:54 AST):** In Play Mode the Game view shows only the dark-green background and the thin top HUD strip (LAYER 8 / $WAGMI / MENU). No title screen ("EXIT LIQUIDITY" + START RUN), no score row, no chart, no news wire, no BUY / LOCK / SELL buttons — at any aspect ratio (tried Free Aspect, 16:9). Dom stopped and re-ran; same result. No red errors reported in the Console yet (Dom has not opened the Console tab).

**What Malfoy already checked (VM copy, all looks correct):**
- `UiBootstrapper.Build` creates Canvas (ScreenSpaceOverlay, scaler 480x960, match height), background, 480px root column, top bar, timer bar, score row, chart panel + `CandleChart`, news, info, pop line, button row, footer, and the four overlays (Title/Intro/Intermission/End). Geometry (anchors, pivots, y-cursor) reads correctly.
- `GameManager.Awake` calls `Build`, then `NewAttractSession` → `StartAttract` → `_ui.ShowTitle(...)`, which sets `TitleOverlay` active. So the title screen should appear on start.
- `CandleChart.OnPopulateMesh` has early returns for empty data and guards on rect size.
- `LocalBoard.Read` is try/catch-wrapped.
- Core `StartAttract` / `PrepLevel` / `NewSeed` / `RunState.NewRun` are plain C#; the core test suite passes 1178/1178.

**Diagnose first (do not guess):**
1. With the game running in Play Mode, expand Canvas > Root in the Hierarchy. List exactly which children exist under Root. If only the top-bar panel is there, `Build` aborted partway — check the Console for the red error and fix that. If all panels + overlays are there, it is a rendering/positioning issue — inspect the RectTransforms.
2. Open the Console tab and report any red errors verbatim (first line + top stack frame).

**Acceptance criteria:**
- Pressing Play shows the title screen: "EXIT LIQUIDITY", how-to-play text, START RUN button, top-runs board.
- START RUN → layer intro overlay → OPEN THE CHART → the full HUD (score row, chart with candles, news wire, BUY / LOCK / SELL buttons) renders and a full classic run is playable (buy, lock in, clear a layer, see the intermission).
- No red errors in the Console during a full run.
- Core tests still pass 1178/1178.

## Update (2026-11-29 ~08:30 AST) — screenshot evidence, read before diagnosing
- Malfoy re-examined Dom's 8:54 PM screenshot (`Screen_Shot_2026-11-28_at_8.54.32_PM.png`) at full resolution. What it shows: the dark-green Background fills the whole Game view, and the top bar renders correctly — "LAYER 8", "$WAGMI", MENU button — in a narrow, correctly centred column at the top. Nothing else renders: no score row, no chart panel, no news wire, no BUY / LOCK / SELL buttons, and no title overlay (which should be a near-opaque dark panel covering the column with "EXIT LIQUIDITY" + START RUN).
- What this rules out: CanvasScaler / aspect ratio / layout geometry. The column is the right width, in the right place, and the top bar sits exactly where it should. Do not spend time on aspect ratios, the scaler, or repositioning panels.
- What it points to: `Build()` very likely threw an exception partway — after the top bar, before the overlays were created — so `Awake` never reached `ShowTitle` and the session never started. (If `Build` had completed, the score row, chart, news and buttons would be visible even if `ShowTitle` had failed; if only `ShowTitle` had failed, the HUD would still show. Neither shows, so the break is inside `Build`, between the top bar and the overlays.)
- Prime suspects in that window, in order: (1) `TimerFill` — it is the only `Image` in `Build` created on an unparented GameObject (`new GameObject("TimerFill").AddComponent<Image>()`, then `SetParent`, then `.rectTransform`); every other `Image` is parented before `AddComponent`. If its `rectTransform` is null there, `Build` dies on the next line. (2) `chartGo.AddComponent<CandleChart>()` — custom `MaskableGraphic`; check it adds cleanly at runtime. (3) Anything in `MakeButton` / `ScoreCell` that only runs after the top bar.
- Fastest arbiter, still: open the Console tab and read the first red error + top stack frame — it names the exact line. Then expand Canvas > Root in the Hierarchy and list which children exist: if Root stops after the top-bar Panel (plus the 8px timer panel), that confirms the abort point.
- If you already pushed a fix for this, ignore this update.

## Next up (after this fix)
- Perps + prediction UI glue (setup screens, HUDs, end screens, title buttons) — core is done, UI is missing.
- Dom's playtest feedback on feel/controls/pacing/look (pending — Dom plays once the title screen works).
- Fellowship package: 2–3 min gameplay video, playable build, roadmap, vision/goals statement (Malfoy assembles after the playtest).
