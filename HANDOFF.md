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

## Status (2026-12-01)
- **Green-screen bug (only the top HUD bar rendered) is FIXED and confirmed live in Play Mode on the MacBook** (commit `cf18d69` on branch `claude/bold-mayer-ca1k0k`, not yet merged to `main`):
  - Root cause: `UiBootstrapper.MakeButton()` put an `Image` and the label `Text` on the same GameObject. Both are `Graphic`-derived components that share one `CanvasRenderer`, so they fought over its mesh, and this cascaded into `Build()` not completing. Fix: the label is now a child GameObject instead.
  - Also added a try/catch around `_ui.Build(this)` in `GameManager.Awake()` that clearly logs the exception (`Debug.LogError` + `Debug.LogException`) before rethrowing, in case `Build()` ever partially fails again — no more silent abort.
  - Confirmed live on the MacBook: title screen renders fully (EXIT LIQUIDITY, tagline, how-to-play, START RUN, top-runs board), HUD bar + score row visible behind it, Console shows 0 errors / 0 warnings / 0 logs, and the full Hierarchy under Canvas > Root is present with correct active/inactive state on all four overlays.
  - Only `Assets/Scripts/Unity/UiBootstrapper.cs` and `Assets/Scripts/Unity/GameManager.cs` changed — `Assets/Scripts/Core` untouched.
- **Not yet done:** merging `claude/bold-mayer-ca1k0k` to `main`; re-running the 1178-test core suite against this change (dotnet wasn't available in the environment this was diagnosed from); verifying a full classic run end-to-end (see Current task below).
- Housekeeping, found but not acted on: a duplicate nested `Exit-Liquidity-Unity/` folder (with its own `.git`) exists inside the project on the MacBook checkout — looks like an accidental copy, untracked, safe to delete whenever convenient.
- Everything from the previous status entry (manifest.json, Main.unity / Setup Main Scene, AudioListener) still holds.

## Current task — verify a full classic run now that the title screen works
The title screen render is confirmed fixed (see Status). What's left to close this out:
1. Pull `claude/bold-mayer-ca1k0k` (or merge it into `main`) on the MacBook, press Play, and play a full classic run: START RUN → layer intro overlay → OPEN THE CHART → buy / lock in / sell → clear a layer → intermission → next layer → through to a run ending (win or margin call).
2. Confirm no red errors in the Console at any point during that run.
3. Run the core test suite (`cd Tools/tests && dotnet run`) — all 1178 must still pass.
4. Optional: delete the duplicate nested `Exit-Liquidity-Unity/` folder noted above.

**Acceptance criteria:**
- Pressing Play shows the title screen: "EXIT LIQUIDITY", how-to-play text, START RUN button, top-runs board. **✅ confirmed 2026-12-01.**
- START RUN → layer intro overlay → OPEN THE CHART → the full HUD (score row, chart with candles, news wire, BUY / LOCK / SELL buttons) renders and a full classic run is playable (buy, lock in, clear a layer, see the intermission). — not yet verified end-to-end.
- No red errors in the Console during a full run. — clean through the title screen; full-run check still pending.
- Core tests still pass 1178/1178. — not yet re-run against this change.

## Update (2026-11-29 ~08:30 AST) — screenshot evidence, read before diagnosing
- Malfoy re-examined Dom's 8:54 PM screenshot (`Screen_Shot_2026-11-28_at_8.54.32_PM.png`) at full resolution. What it shows: the dark-green Background fills the whole Game view, and the top bar renders correctly — "LAYER 8", "$WAGMI", MENU button — in a narrow, correctly centred column at the top. Nothing else renders: no score row, no chart panel, no news wire, no BUY / LOCK / SELL buttons, and no title overlay (which should be a near-opaque dark panel covering the column with "EXIT LIQUIDITY" + START RUN).
- What this rules out: CanvasScaler / aspect ratio / layout geometry. The column is the right width, in the right place, and the top bar sits exactly where it should. Do not spend time on aspect ratios, the scaler, or repositioning panels.
- What it points to: `Build()` very likely threw an exception partway — after the top bar, before the overlays were created — so `Awake` never reached `ShowTitle` and the session never started. (If `Build` had completed, the score row, chart, news and buttons would be visible even if `ShowTitle` had failed; if only `ShowTitle` had failed, the HUD would still show. Neither shows, so the break is inside `Build`, between the top bar and the overlays.)
- Prime suspects in that window, in order: (1) `TimerFill` — it is the only `Image` in `Build` created on an unparented GameObject (`new GameObject("TimerFill").AddComponent<Image>()`, then `SetParent`, then `.rectTransform`); every other `Image` is parented before `AddComponent`. If its `rectTransform` is null there, `Build` dies on the next line. (2) `chartGo.AddComponent<CandleChart>()` — custom `MaskableGraphic`; check it adds cleanly at runtime. (3) Anything in `MakeButton` / `ScoreCell` that only runs after the top bar.
- Fastest arbiter, still: open the Console tab and read the first red error + top stack frame — it names the exact line. Then expand Canvas > Root in the Hierarchy and list which children exist: if Root stops after the top-bar Panel (plus the 8px timer panel), that confirms the abort point.
- If you already pushed a fix for this, ignore this update.

## Next up (after this fix)
- Perps + prediction UI glue (setup screens, HUDs, end screens, title buttons) — core is done, UI is missing.
- Dom's playtest feedback on feel/controls/pacing/look — title screen now works, so playtesting can actually start.
- Fellowship package: 2–3 min gameplay video, playable build, roadmap, vision/goals statement (Malfoy assembles after the playtest).
