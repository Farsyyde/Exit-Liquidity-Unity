// Exit Liquidity v2 — reference vectors generated from the REAL web game script.
// Loads index (1).html in Node with DOM stubs, drives its actual global
// functions (startPerps, startPred, tick, pressBuy, pressSell, pressLock,
// predCall, perpLiqPrice, perpFundingDelta, predResolve) and records outputs.
// The C# core in Assets/Scripts/Core must reproduce these bit-for-bit.
// Read-only w.r.t. the web game: it never writes to the repo files.
const fs = require('fs');
const vm = require('vm');
const path = require('path');

const HOME = process.env.HOME;
const HTML = fs.readFileSync(path.join(HOME, 'workspace/exit-liquidity-repo/index (1).html'), 'utf8');
const SRC = HTML.match(/<script>([\s\S]*)<\/script>/)[1];

// ---------- DOM stubs ----------
const ctxStub = new Proxy({}, {
  get(t, p) { if (p in t) return t[p]; return function () { return {}; }; },
  set() { return true; },
});
function makeEl() {
  return {
    textContent: '', innerHTML: '', value: '', disabled: false,
    style: {}, dataset: {}, scrollTop: 0, clientWidth: 480, clientHeight: 300,
    width: 0, height: 0, className: '',
    classList: { add() {}, remove() {}, toggle() {}, contains() { return false; } },
    addEventListener() {}, appendChild() {}, remove() {},
    querySelector() { return null; }, querySelectorAll() { return []; },
    getContext() { return ctxStub; }, click() {}, focus() {},
    setAttribute() {}, getAttribute() { return null; }, closest() { return null; },
  };
}
const elements = {};
const sandbox = {
  console,
  document: {
    getElementById: (id) => (elements[id] = elements[id] || makeEl()),
    addEventListener() {}, createElement: () => makeEl(),
    createTextNode: () => makeEl(),
    body: makeEl(), querySelector: () => null, querySelectorAll: () => [],
  },
  window: { devicePixelRatio: 1 },
  localStorage: { getItem: () => null, setItem() {}, removeItem() {} },
  performance: { now: () => 0 },
  requestAnimationFrame: () => {},
  setTimeout: () => 0, setInterval: () => 0, clearTimeout() {}, clearInterval() {},
  getComputedStyle: () => ({ getPropertyValue: () => '' }),
  URL: { createObjectURL: () => '', revokeObjectURL() {} },
  navigator: {},
};
sandbox.window.window = sandbox.window;
vm.createContext(sandbox);
// The context has its own intrinsics; grab its Math so setRandom() can patch it.
sandbox.Math = vm.runInContext('Math', sandbox);

// mulberry32 for patching Math.random (deterministic blankRun seeds).
function mulberry32(a) {
  return function () {
    a |= 0; a = a + 0x6D2B79F5 | 0;
    let t = Math.imul(a ^ a >>> 15, 1 | a);
    t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t;
    return ((t ^ t >>> 14) >>> 0) / 4294967296;
  };
}
function setRandom(seed) { sandbox.Math.random = mulberry32(seed); }

const run = (code) => vm.runInContext(code, sandbox);
const get = (expr) => vm.runInContext(`(${expr})`, sandbox);

run(SRC); // boot: S=blankRun(); prepLevel(); showTitle(); (rAF is a no-op stub)

const out = {};

// ---------- 1. RNG ----------
out.rng = {};
for (const seed of [1, 42, 3322990728]) {
  const r = mulberry32(seed);
  const doubles = []; for (let i = 0; i < 10; i++) doubles.push(r());
  const g = mulberry32(seed);
  const gauss = [];
  for (let i = 0; i < 5; i++) {
    let u = 0; while (u === 0) u = g();
    gauss.push(Math.sqrt(-2 * Math.log(u)) * Math.cos(6.283185307 * g()));
  }
  out.rng[String(seed)] = { doubles, gauss };
}

// ---------- 2. Market (seed 42, level 0): warmup like PrepLevel, then 500 ticks ----------
{
  const M = run(`(function(){ const m = makeMarket(LEVELS[0], mulberry32(42));
    for(let k=0;k<52*4;k++) stepMarket(m, 0, 12);
    m.nextEv = m.t + 12;
    const prices=[]; const heads=[];
    for(let k=0;k<500;k++){ const f = stepMarket(m, 0, 12); if(f) heads.push({t:f.t, type:f.type, fake:f.fake, n:f.n}); prices.push(m.p); }
    return { prices, heads: heads.slice(0,8), p0: m.p0, t0: m.t }; })()`);
  out.market = M;
}

// Perps transition + end instrumentation (diagnostic; does not change game rules).
run(`globalThis.__perpEvents = [];
const __epl = endPerpsLayer;
endPerpsLayer = function(w, r){ __perpEvents.push({layer: S.i, won: !!w, reason: r||null, bank: Math.max(0, Lv.cash-Lv.debt), ppLayers: PP.layers, liqs: PP.liqs, trades: PP.trades}); return __epl(w, r); };
globalThis.__end = null;
const __spe = showPerpsEnd;
showPerpsEnd = function(w, r){ __end = {won: !!w, reason: r||null}; return __spe(w, r); };`);

// ---------- 3. Perps unit tables ----------
out.perpsLiq = [];
for (const lev of [2, 5, 10]) for (const dir of [1, -1]) for (const entry of [0.25, 1.0]) {
  out.perpsLiq.push({ lev, dir, entry, liq: run(`perpLiqPrice({entry:${entry},dir:${dir},lev:${lev}})`) });
}
out.perpsFunding = [];
for (const dir of [1, -1]) for (const hot of [true, false]) {
  out.perpsFunding.push({ dir, hot, margin: 100, delta: run(`perpFundingDelta({dir:${dir},margin:100},${hot})`) });
}

// ---------- 4. predResolve table ----------
out.predResolve = [];
for (const planted of [true, false]) for (const outcome of ['yes', 'no']) for (const call of ['yes', 'no', 'fake', null]) {
  const m = `{planted:${planted},outcome:'${outcome}'}`;
  const c = call === null ? 'null' : `'${call}'`;
  out.predResolve.push({ planted, outcome, call, r: run(`predResolve(${m},${c})`) });
}

// ---------- 5. Prediction queue (seeded) ----------
function startPredSeeded(randSeed) {
  setRandom(randSeed);
  run('startPred()');
  return { seed: get('S.seed'), queue: get('P.queue').map((m) => ({ cat: m.cat, q: m.q, outcome: m.outcome, planted: m.planted, r: m.r })) };
}
out.predQueue = startPredSeeded(777);

// ---------- 6. Prediction sessions, scripted call patterns ----------
function runPredSession(randSeed, pattern) {
  setRandom(randSeed);
  run('startPred()');
  const seed = get('S.seed');
  const rounds = [];
  let guard = 0;
  while (get('mode') === 'predict' && guard++ < 30000) {
    run('tick()');
    // Record a round the moment it resolves (played increments), even if
    // this was the 10th round and the session just ended.
    const played = get('P.played');
    if (played > rounds.length) {
      rounds.push({
        round: played,
        score: get('P.score'), streak: get('P.streak'),
        correct: get('P.correct'), fakes: get('P.fakes'),
        lastResult: get('P.lastResult'),
      });
    }
    if (get('mode') !== 'predict') break;
    const pending = get('P.pending');
    if (pending && !pending.called && pattern !== 'none') {
      const m = pending.m;
      const call = pattern === 'correct' ? (m.planted ? 'fake' : m.outcome) : pattern;
      run(`predCall('${call}')`);
    }
  }
  return {
    seed, pattern, played: get('P.played'), correct: get('P.correct'),
    fakes: get('P.fakes'), best: get('P.best'), score: get('P.score'),
    streak: get('P.streak'), rounds,
  };
}
out.predSessions = [
  runPredSession(777, 'yes'),
  runPredSession(777, 'fake'),
  runPredSession(777, 'correct'),
  runPredSession(777, 'none'),
];

// ---------- 7. Perps sessions, scripted play ----------
// Driver: ticks the real game loop; presses buttons at chosen level-ticks;
// on layer intro (mode 'pause' + fresh level) resumes with mode='perps'.
// Records per-layer outcomes and layer-0 snapshots.
function runPerpsSession(randSeed, lev, rule, plan) {
  setRandom(randSeed);
  run(`perpPick.lev=${lev}; perpPick.rule='${rule}'; startPerps();`);
  run('__perpEvents.length=0; __end=null;');
  const seed = get('S.seed');
  const layers = [];
  const snaps0 = [];
  let guard = 0;
  let prevLayerIdx = -1;
  while (guard++ < 60000) {
    const mode = get('mode');
    if (mode === 'pause') {
      // Intro (fresh level prepped) vs run end (level still done).
      if (get('Lv.done') === false && get('S.i') < 8) {
        // Layer transition: record the layer just finished, then continue.
        layers.push({
          layerIndex: get('S.i') - 1 >= 0 ? get('S.i') - 1 : 0,
          bank: get('S.bank'), ppLayers: get('PP.layers'),
          trades: get('PP.trades'), liqs: get('PP.liqs'), best: get('PP.best'),
        });
        run(`mode='perps';`);
        continue;
      }
      break; // run ended
    }
    if (mode !== 'perps') break;
    const lt = get('M.t') - get('Lv.t0');
    const li = get('S.i');
    if (li === 0 && [0, 50, 100, 150, 200, 300, 449].includes(lt)) {
      const pos = get('Lv.pos');
      snaps0.push({
        lt, price: get('M.p'), equity: get('equity()'),
        margin: pos ? pos.margin : null,
        liq: pos ? run('perpLiqPrice(Lv.pos)') : null,
        posDir: pos ? pos.dir : null,
      });
    }
    if (plan.openAt != null && lt === plan.openAt && !get('Lv.pos')) {
      run(plan.openDir === -1 ? 'pressSell()' : 'pressBuy()');
    }
    if (plan.closeAt != null && lt === plan.closeAt && get('Lv.pos')) {
      // Close whatever is open (BUY covers a short, SELL closes a long).
      run(get('Lv.pos').dir === 1 ? 'pressSell()' : 'pressBuy()');
    }
    if (plan.lockWhenReady && !get('Lv.pos') && get('Lv.cash') - get('Lv.debt') >= get('Lv.target')) {
      run('pressLock()');
    }
    if (li !== prevLayerIdx) { prevLayerIdx = li; }
    run('tick()');
  }
  return {
    seed, lev, rule, plan,
    layers, snaps0,
    // Snapshot (deep copy): __perpEvents/__end are live globals, reset per session.
    events: JSON.parse(JSON.stringify(get('__perpEvents'))),
    end: JSON.parse(JSON.stringify(get('__end'))),
    final: {
      won: get('__end') ? get('__end').won : false, layers: get('PP.layers'), bank: get('S.bank'),
      trades: get('PP.trades'), best: get('PP.best'), liqs: get('PP.liqs'),
      levelIndex: get('S.i'), mode: get('mode'),
    },
  };
}
out.perpsSessions = [
  // A: 2x standard, long at tick 10, close at tick 100, lock when ready.
  runPerpsSession(4242, 2, 'standard', { openAt: 10, openDir: 1, closeAt: 100, lockWhenReady: true }),
  // B: 10x hardcore, long at tick 5, hold to liquidation or layer end.
  runPerpsSession(4242, 10, 'hardcore', { openAt: 5, openDir: 1, closeAt: null, lockWhenReady: true }),
  // C: 5x standard, short at tick 5, cover at tick 200, lock when ready.
  runPerpsSession(4242, 5, 'standard', { openAt: 5, openDir: -1, closeAt: 200, lockWhenReady: true }),
  // D: 2x standard, different seed, long at tick 5, close at 250, lock when ready.
  runPerpsSession(9911, 2, 'standard', { openAt: 5, openDir: 1, closeAt: 250, lockWhenReady: true }),
];

const outPath = path.join(HOME, 'workspace/exit-liquidity-unity/Tools/ref/reference.json');
fs.writeFileSync(outPath, JSON.stringify(out, null, 1));
console.log('wrote', outPath, JSON.stringify(out).length, 'bytes');
console.log('predQueue seed', out.predQueue.seed, 'queue size', out.predQueue.queue.length);
for (const s of out.predSessions) console.log('pred', s.pattern, 'played', s.played, 'correct', s.correct, 'fakes', s.fakes, 'best', s.best, 'score', s.score);
for (const s of out.perpsSessions) console.log('perps', s.lev + 'x', s.rule, 'plan', JSON.stringify(s.plan), 'final', JSON.stringify(s.final));
