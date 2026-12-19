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

## Product vision — the complete direction (decided by Dom, Dec 3, 2026)
This is direction, not a task. Read it so your work points the right way. **Do not start any web3 build work from this section** — no Privy, token, pass, or contract work. The current work is unchanged: verify the classic run, then the super-premium polish, then perps/prediction UI glue, then the Fellowship package. The phases below come after the Fellowship.

- **The goal:** Exit Liquidity goes full web3 with the Unity engine — the best web3 roguelite out there. Steam is secondary / optional, not the home.
- **Quality bar (Dom, Dec 8, 2026): almost AAA.** This is not a prototype that ships — it should feel like a polished, big-studio game: tight controls, clean readable UI, smooth motion, great sound. The super-premium polish brief is the first step toward that bar.
- **The model (Fableborne route):** a free-to-play native Unity app on iOS and Android, plus a super premium WebGL webapp as the home base. Crypto is hidden: players log in with email through Privy, no wallet or seed phrase needed to play. ERC-8426 passes live on Robinhood Chain and also sit in Apple Wallet / Google Wallet through Pocket Wallet. Dual economy: fiat in-app purchases inside the app (stores take 30%), and a token-only webshop outside the app with a bonus for paying in the token, skipping the 30%. Timed seasons with leaderboards and a prize pool.
- **Telegram is a funnel only.** A bot and a light Mini App for onboarding, referrals, and leaderboards that point players to the full game. Telegram forces TON exclusively, so the Robinhood / ERC-8426 stack cannot live inside Telegram.
- **What stays the same:** the mechanics are Exit Liquidity's own — roguelite trading, 45-second sessions, 8 layers, escape to reality. Perps and prediction modes. Unity is the engine, one codebase.
- **Open, not decided:** whether the game gets its own token. Do not assume one. Pass model (sold, earned, or both), season length, and prize pool split are also Dom's call, not decided yet.
- **Security (standing rule from Dom, Nov 17, 2026):** iron-gated. Validate inputs, never trust client-side data for anything authoritative, no secrets in code, no keys held, no real transactions without approval. Nothing ships, lists, or sells without Dom's say-so.

## Status (2026-12-19, updated by Claude): build shelf and fire feedback on `duet/build-shelf`
Not merged; merges only after Dom playtests. Powerups/boons brief (Dec 18). Tests 1205/0 (27 new). Unity glue type-checks against API stubs only, so nothing here is verified in Play Mode.
- **Item 1, build shelf (done).** The owned build sits on a raised card between the news wire and the keys: each indicator is a small card with glyph, name and a one-line effect, KEPT first in gold, cursed in red. 1-3 owned show as tall cards, 4-6 as two rows, 7-12 as three rows of name-only cards. Tap a card for its full rules text. Chart (400) and keys (96) keep their size; the column ends at 910 of 960. Files: `UiBootstrapper.Shelf.cs` (new), `UiBootstrapper.cs`, old glyph row removed from `UiBootstrapper.Shop.cs`.
- **Item 2, fire feedback (done).** When an owned indicator fires, its card lights and punches for 0.25s, a chip sound plays (climbing a whole tone per fire in the same trade), and a tag lands on the chart by the price: "DIP SNIPER +$12.40", "STOP LOSS GOT YOU OUT", "TAX HARVEST +1 ALPHA". Fires from one trade play 0.18s apart. Layer start fires Airdrop, Dev Wallet loan, Time Dilation and a Sticky Note drain. Always-on effects (leverage, MEV, funding, short) only light their card. Ape Mode's 2s hold now says so on a close press. Fair Value now actually draws its line (it was sold but never drawn). Files: `BuildFx.cs`, `FireTags.cs` (new), `AudioController.cs`, `CandleChart.cs`, `GameManager.cs`.
  - **Core, additive only:** `CloseResult.Fired` (indicator id, mult it added, grew flag), `CloseResult.Why`, and a `GameSession.OnTradeClosed` event. Gap proven: stop-loss and time-up closes ran inside `Tick`/`EndLevel` and their result was discarded, and the only record of what fired was a joined text in the pop. No formula changed; reference vectors untouched.
- **Item 3, shop cards (done).** Buyable cards sway slightly and lift 8px under the pointer; cost reads "4 ALPHA" or "NEED 2 MORE"; header shows the alpha you hold; bought cards get a gold OWNED stamp. No reroll: the Core has no reroll rule (Dom's call, see PR). Files: `ShopCardFeel.cs` (new), `UiBootstrapper.Shop.cs`.
- **Item 4, consumables (cut, gap flagged in the PR).** Still no Core code that uses one.
- **Item 5, slot cap:** proposed in the PR (5 slots, KEPT free, Sticky Note Seed to 7), not in code.
- ProjectSettings untouched (m_AlwaysIncludedShaders safe).
- **Dom, check:** the shelf reads at a glance on the recording; a Dip Sniper or Top Ticker win shows its tag and sound without drowning the trade pop; nothing clips at 9:16 with 6 and with 9 indicators owned; tapping a shelf card mid-trade doesn't get in the way of BUY/SELL; shop sway feels calm, not wobbly.

## Status (2026-12-16, updated by Claude): Balatro-feel polish on `polish/balatro-feel`
Not merged. Core untouched, tests 1178/1178. Unity glue type-checks against API stubs only, so nothing here is verified in Play Mode yet. Pull the branch on the MacBook to try it.
- **Item 0, roguelite shop (minimal version, done).** The layer-cleared card now has a shop under the stats: three tactile indicator cards (glyph, name, what it does, cost in alpha), rolled from the run's own shop RNG and never offering one you own or KEPT. Tap a card you can afford to buy it: alpha is spent, the indicator goes into the run, and it lands with a two-coin clink, gold sparks and a floating "UNLOCKED: NAME". Cards you can't afford fade; cursed ones read red with "CURSED." up front. During the run the info line under the news wire is now the owned row: one glyph chip per indicator, KEPT in gold. Wired to existing Core state only (`Run.Credits`, `Run.Indicators`, `Run.ShopRng`, `GameData.Indicators`), no Core math changed. New `UiBootstrapper.Shop.cs`; wiring in `UiBootstrapper.cs`, `GameManager.cs`, `AudioController.cs`.
  - **Cut, needs Core work first:** consumables. The 5 consumables have data in `LevelData.cs` and two slots in `RunState`, but nothing in the Core uses one yet, so tappable consumable buttons would do nothing. Also no indicator slot cap (the Core has none), so Sticky Note Seed ("+2 indicator slots") is held out of the shop for now.
  - **Dom, check:** the three cards fit on the cleared card above NEXT LAYER at 9:16; buying feels like an unlock; the owned row reads at a glance on the recording; prices feel fair for the alpha you earn per layer.
- **Item 1, 3-beat intro (done).** START RUN on the title now plays your three beats, word for word, before the LAYER 8 card. Each beat lands with a quick punch-in, tap anywhere (or Space / Enter) to advance, SKIP or Escape to jump straight to the layer card. Each beat also moves on by itself after 3.2s, so it is under 10s with no taps. PLAY AGAIN on the end screen skips the intro. Files: `BeatCards.cs` (new), `UiBootstrapper.cs`, `GameManager.cs`, `InputController.cs`.
  - **Dom, check:** the three lines read big and clear at 9:16, the red / green / gold words pop, tapping feels instant, SKIP works, and BUY is live as soon as the layer card's OPEN THE CHART is pressed.
- **Item 2a, felt table and raised cards (done).** The flat black background is now an animated felt: soft grain that drifts very slowly, faint scanlines that roll down like an old CRT, and a vignette on the corners. Top bar, score row, chart and news wire are raised cards: rounded corners, a hairline border and a soft drop shadow, 8px in from the edges with small gaps between them. The chart card is taller (300 to 400) and the buttons bigger (72 to 96 tall), using the empty space that sat under the buttons at 9:16. All art is generated in code (`UiArt.cs`, `FeltBackground.cs`), no image assets.
  - **Dom, check:** corners look round, not jagged; the felt moves only if you stare at it; scanlines read as texture, not stripes; nothing overlaps on the score row; the bottom of the column still fits on screen at 9:16.
- **Item 2b, chunky type and keys (done).** Every button is now a key: a coloured rounded face sitting on a darker lip. Pressing drops the face onto the lip and squashes the key (wider, shorter), and it springs back with a small overshoot on release. Disabled keys sink flat into a dark panel fill with a faded label, so live and dead buttons read apart at a glance. HUD numbers are bigger and bolder with a hard drop shadow (equity, target and streak 22 to 28, timer 20 to 30, button labels 20 to 26-28); long prices and balances shrink to fit instead of wrapping. `ButtonFeel.cs` rewritten, sizes in `UiBootstrapper.cs`.
  - **Dom, check:** first BUY tap feels physical; LOCK greys flat when it can't be pressed and pops gold when it can; nothing wraps or clips in the top bar or score row with a long ticker.
- **Item 2c, juice (done).** While a layer is live, every 1% of the starting bank that equity moves floats up off the EQUITY number (green +, red -) and punches it, a few a second at most. A 4% swing in one frame gives a small screen shake. LIQUIDATED and MARGIN CALLED shake hard with a red flash. LOCK IN fires a fountain of gold sparks out of the key, a warm gold flash and a nudge, over the layer-cleared card as it fades in. Trade pops (+$12 / -$8) punch in. B / S / L on the keyboard now animate their keys too. New `Juice.cs`; wiring in `UiBootstrapper.cs` and `GameManager.cs`.
  - **Dom, check:** pops feel alive but don't spam during a choppy chart (tell me if the 1% step should be bigger); the margin-call shake is strong but not nauseating; LOCK IN sparks read as a win on the recording.
- **Item 2d, chart glow (done).** Every candle sits in a soft halo of its own colour; the forming candle glows brighter and gently breathes. The current-price line and the gold entry line each have a soft glow band. Purely additive in `CandleChart.cs`: the Dec 16 origin fix (6b5f864) is untouched.
  - **Dom, check:** candles look lit, not blurry; the breathing on the live candle is noticeable but calm; no frame drops on the MacBook.
- **Item 3, story cards between layers (built, copy is a DRAFT for Dom).** The layer-cleared card now opens with a raised story card that types out one or two lines about the layer you're climbing into, then the bank and alpha stats below it. Tap anywhere (or Space / Enter) to finish the line at once; NEXT LAYER works any time. All seven lines live in `StoryCopy.cs`. Rewritten Dec 16 in the captor's voice per the vision addendum (short, cold, funny, the captor unseen and unnamed), using only the layer names, what each layer already does in play and the captor's gifts. **Dom: approve or rewrite these before this merges; nothing else needs to change to swap them.**
  - **Dom, check:** each line reads in under 3 seconds; the voice fits; you want to climb one more layer.
- **Item 4, synth sound (done).** `AudioController.cs` is now a small synth: oscillators (sine, square, triangle, saw, noise) with pitch sweeps and envelopes, rendered to clips once and cached; still no audio assets. BUY is a rising two-step blip, SELL a falling one, and both now sound on every press that does something (closing a short with BUY too). LOCK IN is a bright C-E-G-C arpeggio sting over a soft low punch. The timer ticks every second for the last 10s (was 5s), up a whole tone and louder each second. Layer clear is a bell chime (skipped after LOCK IN, whose sting covers it). Margin call is a low thud with a crunch and a sour tail. Escaping plays a four-note fanfare into a held chord. A low hum loop fades in under a live layer and out on every overlay.
  - **Dom, check:** after Setup Main Scene, every one of these is audible in Play Mode on the MacBook speakers; the hum is there but easy to forget (tell me louder or quieter); the last 10s make you tense; nothing crackles when sounds stack.
- **Music, panic metal loop (done, Dec 16 music direction).** An original synth-metal loop plays under every live layer: palm-muted low-E chug through a saturating "amp", kick with a double-kick run at the end of bar 2, snare on 2 and 4, a tritone stab for menace. Two bars at 140 BPM, generated in code (`MetalLoop.cs`), no licensed audio. It sits low under the trade sounds, and from 20s left it speeds up to 15% faster and a touch louder by 0s, so the squeeze is felt, not heard as noise. It cuts out on the layer-cleared card, the story cards and the menu, so the captor's lines land in near silence. Levels are three constants at the top of `AudioController.cs`.
  - **Dom, check:** it reads as tension, not annoyance; you can still hear every BUY / SELL blip over it; the speed-up in the last 20s makes you rush; it stops on the cleared card.
- **Parody headline pack (done, display only).** Every pump and dump headline on the news wire now shows a line from the Dec 16 parody pack, rotating through all eight of each before any repeats. The Core still picks every headline, its timing, whether it is fake and how it moves the chart; only the words on the card change (`ParodyHeadlines.cs`). Dip, spike and rug headlines keep their Core wording, because "nothing changed", "it will fade" and "WARNING" are the tells the player reads. The two captor meta lines now close the Echo Chamber and Market Maker story cards. Long headlines shrink a little to fit the news card. The Core templates themselves (`Core/LevelData.cs`) are untouched, so perps and prediction modes still show the old wording until their UI is built.
  - **Dom, check:** each headline still tells you which way to trade at a glance; nothing clips on the news card; the joke lands on the recording.

## Status (2026-12-11, updated by Malfoy)
- **SUPER PREMIUM polish MERGED to `main`.** Two implementations landed in layers: cc's 6 polish commits from `claude/bold-mayer-ca1k0k` (title screen, HUD, button states, transitions, chart grid, LOCK IN sound, Dec 8-9) as the base, then Duet's four PRs on top (#1 palette, #4 chart, #2 button states, #3 transitions), which were stronger in every overlapping area. Conflicts hand-resolved per area; cc's ColorBlock tint, coroutine fades, and cream grid tint are superseded by Duet's ButtonFeel, OverlayFader, and frame-rate-independent chart easing. Core untouched by both. Malfoy re-ran the suite on the merged result: **PASS 1178 / FAIL 0**.
- Design calls now live: SNIPED pop is eggshell (Palette.Cream); panel surfaces are recessed, darker than the top bar; transitions are fades only, no slides; chart right-gutter price tag still has no number (HUD-pass item, pre-existing).
- Neither implementation was verified in the Unity editor. **Dom: pull `main` once on the MacBook, re-run Setup Main Scene for sound, and play a full classic run.** Check: title wordmark and START RUN press feel; HUD with no overlaps and no blue-grey; BUY greys while long, SELL greys while short, LOCK quiet when unavailable and gold when live; fades with no cuts and BUY responsive as the intro fades out; chart glide smooth on breakout; LOCK IN beep present; zero red Console errors.
- Next after the playtest verdict: perps and prediction UI glue, then the Unity Fellowship package (deadline Dec 18, 2026, 5pm ET). Do not redo the polish pass; it is merged.

## Status (2026-12-09, updated by cc)
- **Polish 2: HUD done, pushed to `claude/bold-mayer-ca1k0k`** (not yet merged). Changes, all in `Assets/Scripts/Unity/UiBootstrapper.cs` and `Assets/Scripts/Unity/Palette.cs`, polish-only — no logic touched, Core untouched:
  - `Palette.Panel`, `Palette.PanelEdge`, and `Palette.Dim` were off-brand blue-greys (left over from before the design system brief). Brought them into the stated dark green-black / muted gray-green family, since they're the backgrounds/text used across the score row, chart, news wire, timer track, and disabled buttons — fixing them here is what "define once, use everywhere" means.
  - Found and fixed a real overlap bug: the score row's "45s" timer text and the third score cell ("STREAK MULT" value) occupied the same screen space (both around x=380, same vertical band) — they'd visually collide. `ScoreCell` now takes explicit x/width instead of a fixed stride, so the three cells (Equity/Target/Streak Mult) and the timer sit in non-overlapping columns.
  - Score row now sits on the same elevated surface color as the chart/news panels (`Palette.Panel`) instead of blending into the page background — it reads as one glanceable HUD block instead of floating text.
  - Bolded the top-bar layer/price text and the score values for hierarchy (primary HUD info vs. labels).
- **What Dom should look at in Play Mode:** press Play, start a run, and check the HUD at a glance — top bar (LAYER / ticker+price / MENU), the thin timer bar, and the score row (EQUITY / TARGET / STREAK MULT / countdown) should all look like one cohesive dark-green panel, nothing overlapping or off-color (no blue-grey anywhere). Confirm the countdown number doesn't collide with the Streak Mult value as the run progresses.
- Mac Remote Control bridge is disconnected again (`claude remote-control` process stopped) — this polish pass is code-only and unverified visually; still waiting on a reconnect or Dom's own playtest for both this and Task #1 (full-run verification) below.

## Status (2026-12-09, updated by cc) — Polish 6: sound
- **Polish 6: lock sound added, pushed to `claude/bold-mayer-ca1k0k`** (not yet merged). Changes in `Assets/Scripts/Unity/AudioController.cs` and `Assets/Scripts/Unity/GameManager.cs`, polish-only, Core untouched. **This is now the last of the 6 SUPER PREMIUM polish prompts — all pushed to the branch, none yet merged or visually confirmed.**
  - Checked every action the brief names (buy, lock, sell, layer clear, win, margin call) against what actually plays a sound. Five of six already did. **LOCK IN had no sound at all** — `OnLock()` called `_session.PressLock()` with no audio feedback, the one real gap. Added `AudioController.LockSound()` (a single confident 740Hz/0.08s beep, distinct from Buy/Sell/Tick's frequencies) and call it from `OnLock()` right alongside the existing successful-lock path.
  - `AudioListener` setup in `ProjectSetup.cs` already looks correct (on Main Camera) — not a code gap, just needs Dom's Play-Mode confirmation per the brief, same as before.
- **What Dom should look at in Play Mode:** tap LOCK IN when it's available and confirm you now hear a distinct short beep (previously: silence). Also do the general audibility check the brief asks for (buy/sell/headline/tick/clear/win/lose tones all audible).
- Mac bridge still disconnected — unverified visually, same as the entries below. **All 6 SUPER PREMIUM polish prompts are now pushed; next step is Dom's playtest/review (or a reconnected Mac bridge) before this goes further.**

## Status (2026-12-09, updated by cc) — Polish 5: chart
- **Polish 5: chart grid color done, pushed to `claude/bold-mayer-ca1k0k`** (not yet merged). Change is in `Assets/Scripts/Unity/CandleChart.cs` only, polish-only, Core untouched.
  - The grid lines were drawn in a hardcoded off-palette blue-grey, same leftover issue fixed in the HUD panels (Polish 2). Now a faint cream at 10% alpha, in line with the design system.
  - Reviewed the rest of `CandleChart.cs` against the brief ("candles crisp and readable, smooth updates, clear green/red"): candle wicks are a fixed crisp 1px, bodies have a sane minimum width/height so doji candles stay visible, the view range already eases smoothly (`_vlo`/`_vhi` lerp 18%/frame) as new candles form, and up/down color already uses the on-palette `Palette.Up`/`Palette.Down`. Didn't find anything else worth changing without adding scope the brief didn't ask for (e.g. a price-gutter label would be a new element, not a polish fix to what's there).
- **What Dom should look at in Play Mode:** the three horizontal grid lines behind the candles should now read as a faint cream tint, not a blue-grey one — subtle, but should match the rest of the dark-green HUD rather than standing out.
- Mac bridge still disconnected — unverified visually, same as the entries below.

## Status (2026-12-09, updated by cc) — Polish 4: transitions
- **Polish 4: overlay fades done, pushed to `claude/bold-mayer-ca1k0k`** (not yet merged). Change is in `Assets/Scripts/Unity/UiBootstrapper.cs` only, polish-only, Core untouched.
  - Each overlay (Title/Intro/Intermission/End) now has a `CanvasGroup` and fades in over 0.2s when shown (`ShowOverlay`), instead of popping in via `SetActive`.
  - `HideOverlays()` — called standalone when "OPEN THE CHART" dismisses the intro overlay to reveal the live chart/HUD underneath — now fades the active overlay out over 0.2s before deactivating it, instead of an instant cut. This is the one case where an overlay is dismissed with no replacement overlay following it.
  - When one overlay replaces another (e.g. Title → Intro), the old one is hidden instantly and the new one fades in — avoids a more complex crossfade for a change this small, while still softening every transition the brief named (title → intro → chart → intermission → end).
- **What Dom should look at in Play Mode:** every overlay should ease in/out over about 0.2s — no more instant pop/cut, especially noticeable tapping "OPEN THE CHART" (intro fades away to reveal the chart) and at run start/end.
- Mac bridge still disconnected — unverified visually, same as the entries below.

## Status (2026-12-09, updated by cc) — Polish 3: buttons
- **Polish 3: button states done, pushed to `claude/bold-mayer-ca1k0k`** (not yet merged). Change is in `Assets/Scripts/Unity/UiBootstrapper.cs` only, polish-only, Core untouched.
  - Every button built by `MakeButton` was missing `targetGraphic`, so Unity's built-in press/disabled tinting was silently doing nothing — BUY/SELL looked identical whether `interactable` was true or false. All buttons now wire `targetGraphic` + a shared `ColorBlock`: subtle brighten on hover, darken on press (tap feedback), and a washed-out/faded tint when disabled, all over a quick 0.08s fade.
  - Removed the one-off manual LOCK button color hack in `Refresh()` (`LockButton.GetComponent<Image>().color = ...`) — it's superseded by the same shared mechanism, so LOCK now dims the same way BUY/SELL do instead of a bespoke special case.
- **What Dom should look at in Play Mode:** tap BUY/LOCK/SELL and confirm each visibly darkens on press and springs back. When BUY/SELL become non-interactable (after a position is taken / when none is) or LOCK is unavailable, confirm they look visibly "off" (washed out), not just unresponsive.
- Mac bridge still disconnected (same as Polish 2 entry below) — unverified visually.

## Status (2026-12-04, updated by Malfoy)
- **Green-screen bug is FIXED and MERGED to `main`** (merge `8192660`, Dec 4). Malfoy reviewed cc's fix, merged `claude/bold-mayer-ca1k0k`, and re-ran the core test suite on his side: **PASS 1178 / FAIL 0**. The fix only touched `Assets/Scripts/Unity/UiBootstrapper.cs` and `Assets/Scripts/Unity/GameManager.cs` — `Assets/Scripts/Core` untouched.
  - Root cause (cc, confirmed): `UiBootstrapper.MakeButton()` put an `Image` and the label `Text` on the same GameObject. Both are `Graphic`-derived components sharing one `CanvasRenderer`, so they fought over its mesh and `Build()` never completed. Fix: the label is now a child GameObject. A try/catch around `_ui.Build(this)` in `GameManager.Awake()` now logs any future `Build()` exception clearly before rethrowing — no more silent abort.
  - cc confirmed live on the MacBook Dec 1: title screen renders fully (EXIT LIQUIDITY, tagline, how-to-play, START RUN, top-runs board), HUD bar + score row visible behind it, Console 0 errors / 0 warnings / 0 logs, full Hierarchy under Canvas > Root present with correct active/inactive state on all four overlays.
- **Dom still needs to pull `main` on the MacBook and confirm the title screen himself** — cc's report is not a substitute for Dom seeing it. Then play a full classic run (see Current task).
- Housekeeping, found but not acted on: a duplicate nested `Exit-Liquidity-Unity/` folder (with its own `.git`) exists inside the project on the MacBook checkout — looks like an accidental copy, untracked, safe to delete whenever convenient.
- Everything from the previous status entry (manifest.json, Main.unity / Setup Main Scene, AudioListener) still holds.

## Current task — verify a full classic run now that the title screen works
The title screen render is confirmed fixed (see Status). What's left to close this out:
1. Pull `main` on the MacBook (the fix is merged), press Play, and play a full classic run: START RUN → layer intro overlay → OPEN THE CHART → buy / lock in / sell → clear a layer → intermission → next layer → through to a run ending (win or margin call).
2. Confirm no red errors in the Console at any point during that run.
3. Core tests already re-run by Malfoy after the merge: **PASS 1178 / FAIL 0**. If dotnet is available on the MacBook, run them there too (`cd Tools/tests && dotnet run`) as a second check.
4. Optional: delete the duplicate nested `Exit-Liquidity-Unity/` folder noted above.

**Acceptance criteria:**
- Pressing Play shows the title screen: "EXIT LIQUIDITY", how-to-play text, START RUN button, top-runs board. **✅ confirmed by cc 2026-12-01; Dom's own confirmation still pending.**
- START RUN → layer intro overlay → OPEN THE CHART → the full HUD (score row, chart with candles, news wire, BUY / LOCK / SELL buttons) renders and a full classic run is playable (buy, lock in, clear a layer, see the intermission). — not yet verified end-to-end.
- No red errors in the Console during a full run. — clean through the title screen; full-run check still pending.
- Core tests still pass 1178/1178. — **✅ re-run by Malfoy after the merge, 1178/1178.**

## Update (2026-11-29 ~08:30 AST) — screenshot evidence, read before diagnosing
- Malfoy re-examined Dom's 8:54 PM screenshot (`Screen_Shot_2026-11-28_at_8.54.32_PM.png`) at full resolution. What it shows: the dark-green Background fills the whole Game view, and the top bar renders correctly — "LAYER 8", "$WAGMI", MENU button — in a narrow, correctly centred column at the top. Nothing else renders: no score row, no chart panel, no news wire, no BUY / LOCK / SELL buttons, and no title overlay (which should be a near-opaque dark panel covering the column with "EXIT LIQUIDITY" + START RUN).
- What this rules out: CanvasScaler / aspect ratio / layout geometry. The column is the right width, in the right place, and the top bar sits exactly where it should. Do not spend time on aspect ratios, the scaler, or repositioning panels.
- What it points to: `Build()` very likely threw an exception partway — after the top bar, before the overlays were created — so `Awake` never reached `ShowTitle` and the session never started. (If `Build` had completed, the score row, chart, news and buttons would be visible even if `ShowTitle` had failed; if only `ShowTitle` had failed, the HUD would still show. Neither shows, so the break is inside `Build`, between the top bar and the overlays.)
- Prime suspects in that window, in order: (1) `TimerFill` — it is the only `Image` in `Build` created on an unparented GameObject (`new GameObject("TimerFill").AddComponent<Image>()`, then `SetParent`, then `.rectTransform`); every other `Image` is parented before `AddComponent`. If its `rectTransform` is null there, `Build` dies on the next line. (2) `chartGo.AddComponent<CandleChart>()` — custom `MaskableGraphic`; check it adds cleanly at runtime. (3) Anything in `MakeButton` / `ScoreCell` that only runs after the top bar.
- Fastest arbiter, still: open the Console tab and read the first red error + top stack frame — it names the exact line. Then expand Canvas > Root in the Hierarchy and list which children exist: if Root stops after the top-bar Panel (plus the 8px timer panel), that confirms the abort point.
- If you already pushed a fix for this, ignore this update.

## Next up — SUPER PREMIUM polish (Dom's direction, Dec 4, 2026)
Dom wants the game to feel **super premium**. Not more features, not new modes — the same game, but polished until it feels like a real product. This is the brief. Do it after the full classic run is verified (Current task above), so you are polishing a working game, not a broken one. The title-screen prompt (1) can start in parallel, since the title screen is confirmed working.

**The vibe to aim for:** a high-end trading terminal. Dark, precise, confident. Bloomberg terminal meets a polished indie game. Nothing flashy, nothing cluttered. Every element earns its place. If it looks like a placeholder, it is not done.

**Design system (define once, use everywhere):**
- Palette: dark green-black background (already there). Green for up / profit. Red for down / loss. Gold / amber for "KEPT" carry-over and premium accents only. White / eggshell for primary text. Muted gray-green for secondary text. No other colors.
- Typography: one clean font family, clear hierarchy — big for the title and layer number, medium for scores, small for labels. Consistent sizes across screens. No tiny unreadable text.
- Spacing: generous, consistent padding. Nothing cramped. Elements breathe.
- Motion: fast and subtle. Fades / slides at 0.15–0.25s. Never slow, never bouncy.

**The prompts, in order:**
1. **Title screen.** Make it feel like a real game title screen, not a prototype. Big "EXIT LIQUIDITY" wordmark, clean tagline, how-to-play text that reads in seconds, a START RUN button that feels good to press, top-runs board laid out cleanly. The title overlay should be a near-opaque dark panel that owns the screen.
2. **HUD polish.** Top bar, score row, news wire: consistent spacing, typography, and colors. Everything aligned, everything readable at a glance. The score row should make the player's state obvious (bank, layer, position) without hunting.
3. **Buttons with states.** BUY / LOCK / SELL (and START RUN, MENU) need clear enabled / disabled / pressed states, and press feedback — a subtle scale or color shift on press, so every tap feels answered. No dead clicks, no button that looks clickable when it is not.
4. **Transitions.** Smooth fades between title → layer intro → chart → intermission → end screens. No abrupt cuts. Fast (0.15–0.25s), consistent.
5. **Chart polish.** Candles crisp and readable, smooth updates as new candles form, clear green / red. The chart is the heart of the game — it should look sharp.
6. **Sound check.** Beeps and tones should match the action (buy, lock, sell, layer clear, win, margin call). AudioListener is on the Main Camera; confirm sounds are audible in Play Mode after a pull + re-run of Setup Main Scene.

**Rules for this pass:**
- Polish only. Do not add modes, features, or mechanics. Do not change game logic or the core.
- Keep every change small and commit after each prompt, so a bad polish step can be reverted without losing the rest.
- After each prompt, update the Status section with what changed and what Dom should look at in Play Mode.
- Core tests must still pass 1178/1178 after the whole pass (Malfoy re-runs on his side).

## After the polish
- Perps + prediction UI glue (setup screens, HUDs, end screens, title buttons) — core is done, UI is missing.
- Dom's playtest feedback on feel / controls / pacing / look.
- Fellowship package: 2–3 min gameplay video, playable build, roadmap, vision/goals statement (Malfoy assembles after the playtest).

---

# Exit Liquidity polish brief — Dom's Dec 16 playtest verdict

Dom, Dec 16, 2026, after finishing a round on the MacBook: "it runs great" and
"lets clean it up, add some cool story scenes and a little more info at the
beginning and make the ui look better but still with that balatro and clover
type feel. I feel like just as is looks like something from msdos and no cool
sounds. ... I want ppl to fall in love with the game!"

This brief is ready to drop into HANDOFF.md / hand to cc and Duet the moment
Dom says go. It is sequenced so the Fellowship application is never at risk.

## Order of operations (do not reorder)

1. **Insurance recording first.** Before any polish lands, Dom records one
   clean full classic run of the current build at 9:16 (Setup Main Scene,
   record before Play). That footage alone can carry the Fellowship video.
2. **Polish on a branch, never straight to main.** `polish/balatro-feel`.
   Small commits, one item per commit, so any step can be reverted alone.
3. **Merge only after Dom playtests the branch** and the core suite passes
   1178/1178. Malfoy reviews the diff before merge, as always.
4. **Re-record Thursday** with the new look for the Fellowship video. If the
   polish slips, the insurance recording ships instead. Deadline: Dec 18,
   2026, 6pm AST. Aim to submit Dec 17 evening or Dec 18 morning.

## The feel to aim for

Balatro / CloverPit energy, Exit Liquidity identity. Chunky, tactile,
juicy, a little CRT. Not a copy of either game: no borrowed assets, fonts,
sounds, or layout. Our palette stays: dark green-black, green up, red down,
gold for KEPT and premium, eggshell text. People fall in love with feel
first, so every tap should answer back.

## Work items, in priority order

### 1. Intro that teaches the loop in 3 beats
The opening needs "a little more info at the beginning" (Dom). One intro
card sequence before the first chart, skippable, under 10 seconds total:
- Beat 1: You start at Layer 8, THE BOTTOM. Eight layers between you and
  REALITY.
- Beat 2: 45 seconds a layer. BUY low, SELL high, LOCK IN to keep what
  you made.
- Beat 3: Clear the target to climb. Miss it and the market keeps you.
Big chunky type, one line per beat, tap to advance. Reuse the existing
overlay system; no new scene.

### 2. Tactile UI and juice
- Panels as raised cards: border, subtle shadow, rounded feel, sitting on
  an animated dark-green felt background with faint scanlines and vignette.
- Bigger, chunkier type hierarchy. Nothing tiny, nothing MSDOS.
- Button squash on press (scale down and spring back), stronger enabled /
  disabled contrast than today.
- Number pops on equity changes (green up, red down), screen shake on big
  swings and margin calls, a gold burst / particles on LOCK IN.
- Chart glow so candles feel lit, not drawn. Keep the Dec 16 origin fix
  (commit 6b5f864) intact.

### 3. Story scene cards between layers
Short scene cards on the existing intermission overlay, one or two lines
each, escalating as layers climb from 8 to 0. Tone: deep and fun, the
simulation getting thinner the higher you go. Draft copy for Dom to approve
or rewrite before it ships; do not invent lore beyond the layer names
without his sign-off. Keep each card under 3 seconds to read, tap to skip.

### 4. Sound that makes clicking feel good
Synth only, no audio assets to license or download:
- Distinct blips for BUY and SELL, a real sting for LOCK IN (today's beep
  is the placeholder Dom called out).
- Rising tension tone as the 45s timer dies, layer-clear chime, margin
  call thud, win fanfare sting.
- Low ambient hum under the run, quiet enough to forget.
- Confirm every sound is audible in Play Mode after Setup Main Scene.
  Dom's verdict was "no cool sounds," so this item is not optional.

## Rules for this pass

- Polish and presentation only. No new modes, no mechanic changes, Core
  (`Assets/Scripts/Core`) untouched, tests stay 1178/1178.
- No secrets in code, no client-trusted authoritative data, no web3 build
  work during the Fellowship sprint (standing guardrails).
- "KEPT" stays KEPT. Never call the carry-over a mint or NFT in game.
- Each commit updates HANDOFF.md Status with what Dom should look at.
- If an item cannot land cleanly by Thursday, cut it and ship the rest.
  A smaller polish that runs beats a bigger one that breaks the build.

## Dom's acceptance check (5 minutes on the MacBook)

- Intro teaches the loop without him explaining it out loud.
- First tap on BUY feels good. LOCK IN feels like a win.
- He can hear every action, and the timer makes him tense.
- Story cards make him want to climb one more layer.
- Zero red Console errors through a full classic run at 9:16.
- The recorded run looks like a game people fall in love with, not a
  terminal.

## Addendum Dec 16, 2026 (Dom, after insurance run recording)

Dom: "no powerups or the rougelite aspects. thats one of the major selling
points that its a rouge game" and "i did pretty good on that run tho lol".

The roguelite layer is item zero, ahead of pure polish. Good news: the Core
already honors all 23 indicators and 5 consumables in LevelData.cs
(Diamond Hands, Insider, 2x Lever, Ape Mode, Paid Shill, Circuit Breaker,
etc.) and RunState tracks owned indicators and shop RNG. What is missing
is the Unity shop UI between layers: offer 3 random indicators/consumables
as tactile cards (Balatro shop feel), buy with alpha, owned indicators
shown as a row of glyph chips during the run, consumables as tappable
buttons. Wire to existing Core state only; do not change Core math.
If the full shop cannot land cleanly by Thursday, ship a minimal version:
3-card choice between layers, owned row visible. This is the selling
point Dom wants in the Fellowship video.

## Vision addendum Dec 16, 2026 (Dom, verbatim intent)

"I want people to feel like they are trading for their lives. The thing
holding them captive gave them a pack of cigarettes and a bottle of
whiskey and energy drinks. I love the lore and the stakes and the way
these games are designed."

Reference trailers Dom sent Dec 16: CloverPit demo trailer
(youtu.be/CtX2WIBqsds), Balatro demo (youtu.be/VUyP21iQ_-g), How Balatro
Was Made (youtu.be/g86eP48WN78).

What to take from CloverPit (watched, frame-checked): a diegetic room,
not a menu. The machine is physical, the ATM/debt counter is always
visible, stakes are literal ("PAY YOUR DEBTS", "YOU DON'T HAVE ENOUGH
COINS"), wins flood the screen with coin totals and unlock cards
("CONGRATULATIONS! YOU UNLOCKED: RAGING CAPITALIST"), charms/powerups
sit on a shelf beside the machine where you can see your build.

Exit Liquidity translation (our identity, no borrowed assets):
- The player is a captive. The terminal is the cell. The captor is
  unseen; the market is the lock. Eight layers up is REALITY.
- Diegetic props on screen edges: cigarette pack, whiskey bottle,
  energy drink cans, provided by the captor. They are also the
  consumable/powerup flavor: energy drink = Time Dilation, whiskey =
  Ape Mode courage, cigarettes = streak saver. Story and mechanics
  are the same objects.
- Stakes always visible: equity vs target reads like a debt counter.
  Timer is the captor's patience. LOCK IN is paying the toll to climb.
- Wins flood: equity pops, gold burst, unlock-style cards for new
  indicators ("UNLOCKED: INSIDER").
- Story cards between layers are the captor talking: short, cold,
  funny. Escalating as the simulation thins toward Layer 0.
- Sound: room tone, terminal hum, lighter flick, can crack, glass
  clink, synth blips under it all. Trading for your life should
  sound like a room you cannot leave.

## Music direction Dec 16, 2026 (Dom)

Dom: "some cool music maybe heavy metal but obviously not too loud but
just enough to instill a slight panic feeling lol".

Synth/looped metal energy, low in the mix: palm-muted chug or driving
bass pulse that tightens as the 45s timer dies, double-kick feel under
big swings, silence or room tone on story cards so the captor feels
close. Panic, not noise: the player should feel hunted, not annoyed.
No licensed tracks; generate or compose original loops only.

## Parody headline pack Dec 16, 2026 (Dom, post-submission)

Dom: "This game is art that speaks, we can subliminally shed light on
how people make coins from any headline good and bad. I'm deep in the
trenches and I find it all so funny and how it mirrors the real world
and shows people's true nature."

Fake names only, parody not defamation. Captor wrote half of them.
Headlines move the chart because players believe them, that is the joke
and the thesis.

Pump-flavored:
- "CEO spotted buying his own memecoin with the company card"
- "Chip giant earnings leak: three GPUs in a trench coat"
- "Influencer launches $TRUSTME, deletes account, launches $TRUSTME2"
- "Celebrity tweets ticker by accident, devs call it a partnership"
- "Exchange lists coin, founder immediately sells, calls it liquidity"
- "AI agent makes $1M trading, turns out it was the dev's cousin"
- "ETF approved for a coin that does not exist yet"
- "Whale buys dip, posts screenshot, sells into your buy"

Dump-flavored:
- "Dev wallet moves funds to exchange, community calls it bullish"
- "Audit firm confirms contract is, quote, probably fine"
- "Founder doxxed as three teenagers and a VPN"
- "Roadmap update: same roadmap, new font"
- "Partnership announced with company that closed in 2022"
- "Liquidity lock expires, dev says trust me bro"
- "Influencer deletes sponsored post, keeps the bag"
- "Treasury spent on marketing, marketing was one tweet"

Captor meta:
- "Half these headlines are mine. The other half might as well be."
- "You are not trading the coin. You are trading each other."

## Powerups/boons interface brief Dec 18, 2026 (Dom, first post-submit build item)

Dom, Dec 17 playtest: "make the power ups/boones appear more in the
interface and make them fun". Fellowship submitted Dec 18, PR #6
polish merged to main, tests 1178/0. This is the next build item.
Branch + PR, merge only after Dom playtests. Core untouched unless
a gap is proven; tests stay 1178/0 or grow.

Where we are: Core honors all 23 indicators and 5 consumables.
Shop exists: 3-card choice between layers, owned indicators shown
as glyph chips. Problem: during trading the owned build is nearly
invisible, and when an indicator triggers the player cannot tell.

Build:
1. Owned build prominent in HUD during trading. Shelf or chip row
   with readable names and one-line effects, not tiny glyphs alone.
   Player should glance and know their build mid-run. 540x960
   portrait, nothing clipped, chart and BUY/SELL/LOCK IN keep
   priority.
2. Activation feedback. When an indicator triggers: pop on its
   chip, a sound, and a small chart annotation naming what fired
   (for example "Dip Sniper +$12"). Juice, not noise; respect the
   existing motion rules (0.15 to 0.25s, never bouncy).
3. Shop cards tactile. Clear effect text, price vs alpha earned
   readable at a glance, owned state obvious, reroll or skip if
   Core supports it. Balatro/CloverPit feel, same design system.
4. Consumables as tappable buttons during trading IF Core usage
   code exists. If it does not, flag the exact gap in the PR
   instead of inventing rules. Captor props flavor where fitting:
   cigarettes, whiskey, energy drinks as consumable skins. KEPT
   stays KEPT, no mint or NFT language.
5. Indicator slot cap vs unlimited is Dom's open call. Propose a
   cap with reasoning in the PR (Sticky Note Seed is held out
   today because there is no cap), do not decide it in code.

Housekeeping, do not revert: GraphicsSettings Always Included
Shaders (UI/Default + Sprites/Default) was fixed on Dom's Mac for
the Fellowship WebGL build and lives only there until he commits
it. If your branch touches ProjectSettings, keep
m_AlwaysIncludedShaders non-empty or the next WebGL export goes
magenta. Player Settings Company DosYDos, Product Exit Liquidity.
