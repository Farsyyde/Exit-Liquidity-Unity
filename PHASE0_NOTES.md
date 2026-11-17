# Phase 0 notes — Exit Liquidity v2 (Unity)

Updated: 2026-11-17 (Dec 18 Fellowship sprint).

## Status

- [x] Plan read; engine Unity, confirmed by Dom.
- [x] Web game rules extracted from `index (1).html` (read-only; never modified).
- [x] Reference vectors generated from the REAL game script
      (`/tmp/el-ref/reference.json`, via `/tmp/el-ref/gen-reference.js`).
- [x] Pure C# core written (`Assets/Scripts/Core/`), no UnityEngine dependency.
- [x] Core verified: 35/35 tests pass (`/tmp/el-tests`, `dotnet run`).
      RNG bit-identical, market prices match to 1e-9, trade math, lock-in
      credits, scripted 8-layer win, timeout loss.
- [x] Unity glue written (`Assets/Scripts/Unity/` + `Assets/Editor/`):
      GameManager, code-built UI (480px column), candlestick chart,
      procedural audio, keyboard input, local leaderboard.
- [x] All 13 C# files parse clean (Roslyn check).
- [x] Unity editor install: Unity 6 LTS 6000.0.64f1 (changeset 5360b7cd7953),
      4.47 GB tarball downloaded (MD5 verified: 5a042bfe56be86ba259b647a2616f05d),
      extracted to `~/Unity/6000.0.64f1/` (7.5 GB, debug symbols excluded).
      Editor binary: `~/Unity/6000.0.64f1/Editor/Unity`. Runs and starts up.
- [x] Editor first open attempted in batchmode. It created ProjectSettings/
      and Library/ but STOPPED ON LICENSING (see below). Exit code 198.
      Log: `~/tmp/unity-install/editor-first-open.log`.
- [ ] BLOCKED — Unity license: "No valid Unity Editor license found. Please
      activate your license." (`[Licensing::Client] Error: Code 404 ... Found
      0 entitlement groups and 0 free entitlements`.) No Unity ID or license
      exists on this machine, and activation needs a Unity ID sign-in, which
      cannot be done headlessly. Script compilation did NOT run
      (Library/ScriptAssemblies/ is empty) and the Main scene was NOT created
      (executeMethod never ran). This is the one remaining gate.
- [x] Manual activation file generated and ready:
      `~/workspace/exit-liquidity-unity/Unity_v6000.0.64f1.alf` (also at
      `~/tmp/unity-install/Unity_v6000.0.64f1.alf`).
      NEXT STEP (needs Dom + a browser): with a free Unity ID, upload the .alf
      at https://license.unity3d.com/manual, download the .ulf, and place it at
      `~/.local/share/unity3d/Unity/Unity_lic.ulf`. Then re-run:
      `~/Unity/6000.0.64f1/Editor/Unity -batchmode -nographics -quit
      -projectPath ~/workspace/exit-liquidity-unity
      -executeMethod ExitLiquidity.Editor.ProjectSetup.CreateMainScene
      -logFile ~/tmp/unity-install/editor-second-open.log`
      That will compile the scripts and create Assets/Scenes/Main.unity.
      After that, open the project in the editor (or a Linux player build)
      to play the vertical slice.

## Install notes

- Unity Hub AppImage from the public CDN returns S3 AccessDenied, so the
  editor is installed directly from the Linux tarball:
  `https://download.unity3d.com/download_unity/5360b7cd7953/LinuxEditorInstaller/Unity.tar.xz`
  (from `releases-linux.json`, latest 6000.0 LTS).
- Extract to `~/Unity/6000.0.64f1/`; editor binary at
  `~/Unity/6000.0.64f1/Editor/Unity`.
- No Unity Hub needed for headless editor use. For interactive use on a
  stronger machine, open the project folder in Unity Hub with 6000.0.64f1.
- Windows Build Support (Mono) module is NOT installed yet; needed later for
  the Steam build. It is listed in `releases-linux.json` as `windows-mono`.
- This VM has 7.7 GB RAM with ~0.5 GB free while the agent runtime is up.
  The editor may be slow or OOM here; if so, the project + verified core are
  ready to open on a stronger machine.

## What is NOT done (later phases)

- Shop between levels (Phase 1). Phase 0 auto-advances via the intermission
  CONTINUE button; the `OnLevelCleared` hook is where the shop plugs in.
- Unity glue for perps and prediction (screens, HUDs, LIQ line, market
  panel). The pure C# core for both modes is done and verified; see below.
- Story beyond layer names/lore/intro cards (Phase 2, Claude's lane).
- Animation/juice beyond the chart and pops (Phase 3, Claude's lane).
- Steamworks, achievements, global board, store page (Phase 4).
- No deployment, no GitHub push, no changes to the web game or Steam scaffold.

## Phase 1 — perps + prediction core port (done 2026-11-17, license-independent)

- New pure C# core (zero UnityEngine dependency):
  `Assets/Scripts/Core/PerpsSession.cs` (LONG/SHORT, leverage 2x/5x/10x,
  liquidation at 80% of margin lost, funding 0.1% of margin every 5s,
  HARDCORE/STANDARD rules, same 8 layers / 45s clock / 0.5% fee),
  `Assets/Scripts/Core/PredictionSession.cs` (24-market bank verbatim,
  10 rounds, 6s call window, ~3s beat, YES/NO/FAKE, +100/+150/-50 scoring),
  `Assets/Scripts/Core/Guard.cs` (input/boundary validation),
  `Assets/Scripts/Core/RunReceipt.cs` (FNV-1a receipt checksum).
- Carry-over stays "KEPT" everywhere (never mint/NFT wording).
- Reference vectors regenerated from the REAL web game script (the old
  /tmp copies were wiped): `Tools/ref/gen-reference.js` loads the whole
  game in Node with DOM stubs and drives its actual functions;
  `Tools/ref/reference.json` holds RNG, market, liq/funding tables,
  predResolve table, prediction queue, 4 scripted prediction sessions,
  4 scripted perps sessions (incl. 5 liquidations + the zero-bank lock
  quirk, see below).
- Test harness recreated (old /tmp copy wiped): `Tools/tests/` (dotnet 8
  SDK at ~/.dotnet-sdk; install once needed TMPDIR outside /tmp, which is
  a 512MB tmpfs). `dotnet run` → **1178/1178 pass**: RNG bit-identical,
  market prices to 1e-9, liq/funding tables, predResolve table, queue
  order, all prediction sessions (incl. all-correct 1790 pts), all perps
  sessions (layer snapshots, event sequences, final banks), security
  validation, receipt checksums, classic smoke run.
- Rules confirmed as ambiguous in the web game and reproduced exactly:
  (1) the clock running out ends the layer as a LOSS even if the bank is
  above target — only LOCK IN clears a layer (10x script ends with
  $693.97 bank and a loss); (2) a zero bank makes the target $0, so
  lock-in succeeds trivially — the 5x script "wins" with 3 of 8 layers
  cleared and a $0 bank after five liquidations (design question for the
  Unity version: require bank > 0 to lock in); (3) funding fires on
  absolute market ticks (M.t % 50 == 0, warmup included), so the first
  funding event lands 42 ticks into a level; (4) no call resets the
  streak with no point penalty, a wrong call costs -50 AND resets.
- Security (Dom's standing rule): Guard validates leverage (2/5/10),
  direction (+/-1), rule/call enums, outcomes, market-def sanity, and
  finite prices/banks/margins every tick; scores are clamped at 0;
  RunReceipt gives a deterministic tamper-evident checksum over
  seed+log+trades+bank (verify by replay; never trust client-side values
  alone for leaderboards/rewards); no secrets in code.
- LICENSE UPDATE (2026-11-17): manual/offline activation of Personal
  licenses is no longer supported by Unity (the .alf route is dead, do
  not retry). Activation must be online by signing in inside Unity
  Hub/Editor. The MacBook is the compile machine. The editor on this VM
  was NOT run for this phase (still unlicensed); all verification is via
  the dotnet harness. Windows Build Support still not installed.
