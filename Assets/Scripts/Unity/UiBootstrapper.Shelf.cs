// Exit Liquidity v2: Unity layer.
// Build shelf (powerups/boons brief Dec 18, item 1). The owned build sits on
// a raised card between the news wire and the keys, always in view while
// trading, CloverPit style: every owned indicator is a small card with its
// glyph, its name and a one-line effect. KEPT is first and gold, cursed ones
// read red. Tap a card for its full description; tap again to close.
//
// Layout tiers inside one 92-tall card (the chart and keys keep their size):
//   1-3 owned: one row of three tall cards, name and a two-line effect
//   4-6 owned: two rows of three, name and a one-line effect
//   7-12 owned: three rows of four, glyph and name only (tap for the effect)
// There is no slot cap in the Core, so nothing here enforces one; 12 shown
// covers every realistic run (see the PR for the proposed cap).
//
// Fire(id) lights a card for 0.25s and punches it (item 2). GameManager
// decides when an indicator fired; this file only draws it.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ExitLiquidity.Core;

namespace ExitLiquidity.Unity
{
    public sealed partial class UiBootstrapper
    {
        public const float ShelfHeight = 92f;
        private const int ShelfMax = 12;
        private const float LitTime = 0.25f;   // motion rules: 0.15 to 0.25s
        private const float DetailTime = 3.5f;

        private sealed class Slot
        {
            public RectTransform Rt;
            public Image Bg;
            public Outline Edge;
            public Text Glyph, Name, Effect;
            public string Id;
            public Color Base;
            public float Lit;
        }

        private readonly Slot[] _slots = new Slot[ShelfMax];
        private readonly List<string> _shelfIds = new List<string>();
        private RunState _shelfRun;
        private string _shelfKey = "";
        private int _shelfTier = -1;
        private Text _shelfEmpty;
        private GameObject _detail;
        private Text _detailText;
        private float _detailTimer;
        private float _shelfW;

        // One line each, short enough for a 148-wide card. Display copy only:
        // the Core descriptions (GameData.Indicators) stay the rules text and
        // show in full when a card is tapped.
        private static readonly Dictionary<string, string> ShortEffect = new Dictionary<string, string>
        {
            { "diamond", "hold wins: up to +1.0x" },
            { "paper", "wins under 3s: +0.5x" },
            { "vwap", "shows the fair value line" },
            { "insider", "news lands 2x early" },
            { "stop", "auto-out at -12%" },
            { "lev2", "every trade 2x" },
            { "lev5", "every trade 5x" },
            { "short", "SELL opens a short" },
            { "mev", "zero trade fees" },
            { "copium", "1st loss keeps streak" },
            { "sniper", "dip buys: +0.75x" },
            { "top", "sell near high: +1.0x" },
            { "time", "+12s every layer" },
            { "airdrop", "+8% bank each layer" },
            { "compound", "streak +0.2x per win" },
            { "bag", "grows on red-to-green" },
            { "whale", "grows on pump buys" },
            { "tax", "losses pay 1 alpha" },
            { "martin", "win after a loss: 2x" },
            { "funding", "shorts earn, longs pay" },
            { "devwallet", "2x bank, harder targets" },
            { "sticky", "+2 slots, may drain one" },
            { "ape", "+2.0x wins, 2s lock" },
        };

        // ---- build ----

        private void BuildShelf(Transform root, float x, float yTop, float w)
        {
            _shelfW = w;
            var card = Card(root, x, yTop, w, ShelfHeight, Palette.Panel);
            card.name = "BuildShelf";
            _shelfEmpty = MakeText(card.transform, "YOUR BUILD\nIndicators you buy between layers sit here.", 15, Palette.Dim, TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(w, ShelfHeight));
            _shelfEmpty.raycastTarget = false;

            for (int i = 0; i < ShelfMax; i++)
            {
                int k = i;
                var go = new GameObject("BuildCard");
                go.transform.SetParent(card.transform, false);
                var bg = go.AddComponent<Image>();
                bg.sprite = UiArt.RoundedCard;
                bg.type = Image.Type.Sliced;
                bg.pixelsPerUnitMultiplier = 2f; // smaller corners on a small card
                bg.color = Palette.PanelEdge;
                var btn = go.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = bg;
                btn.onClick.AddListener(() => ShowSlotDetail(k));
                var edge = go.AddComponent<Outline>();
                edge.effectColor = new Color(0, 0, 0, 0);
                edge.effectDistance = new Vector2(1.5f, -1.5f);
                var slot = new Slot
                {
                    Rt = bg.rectTransform,
                    Bg = bg,
                    Edge = edge,
                    Glyph = SlotText(go.transform, 20, TextAnchor.MiddleCenter),
                    Name = SlotText(go.transform, 13, TextAnchor.MiddleLeft),
                    Effect = SlotText(go.transform, 11, TextAnchor.UpperLeft),
                };
                slot.Effect.fontStyle = FontStyle.Normal;
                _slots[i] = slot;
                go.SetActive(false);
            }

            // Full description, drawn over the shelf when a card is tapped.
            _detail = new GameObject("BuildDetail");
            _detail.transform.SetParent(card.transform, false);
            var dImg = _detail.AddComponent<Image>();
            dImg.sprite = UiArt.RoundedCard;
            dImg.type = Image.Type.Sliced;
            dImg.color = Palette.Felt;
            Stretch(dImg.rectTransform);
            var dBtn = _detail.AddComponent<Button>();
            dBtn.transition = Selectable.Transition.None;
            dBtn.targetGraphic = dImg;
            dBtn.onClick.AddListener(HideSlotDetail);
            _detailText = MakeText(_detail.transform, "", 15, Palette.Cream, TextAnchor.MiddleLeft, new Vector2(14, 6), new Vector2(w - 28, ShelfHeight - 12));
            _detailText.raycastTarget = false;
            _detailText.supportRichText = true;
            Fit(_detailText, 11);
            _detail.SetActive(false);
        }

        private Text SlotText(Transform parent, int size, TextAnchor anchor)
        {
            var t = MakeText(parent, "", size, Palette.Cream, anchor, Vector2.zero, new Vector2(10, 10), FontStyle.Bold);
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return t;
        }

        // ---- layout ----

        private static int TierFor(int n) { return n <= 3 ? 0 : (n <= 6 ? 1 : 2); }

        private void LayoutShelf(int n)
        {
            int tier = TierFor(n);
            if (tier == _shelfTier) return;
            _shelfTier = tier;
            const float pad = 6f, gap = 4f;
            int cols = tier == 2 ? 4 : 3;
            int rows = tier == 0 ? 1 : (tier == 1 ? 2 : 3);
            float innerW = _shelfW - pad * 2, innerH = ShelfHeight - pad * 2;
            float cw = (innerW - gap * (cols - 1)) / cols;
            float ch = (innerH - gap * (rows - 1)) / rows;
            for (int i = 0; i < ShelfMax; i++)
            {
                var s = _slots[i];
                int c = i % cols, r = i / cols;
                // Centre pivot so a fire punch scales around the middle.
                var rt = s.Rt;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(cw, ch);
                rt.anchoredPosition = new Vector2(pad + c * (cw + gap) + cw / 2f, -(pad + r * (ch + gap) + ch / 2f));

                if (tier == 0)
                {
                    SetBox(s.Glyph, 4, 4, 30, 28, 24);
                    SetBox(s.Name, 34, 4, cw - 38, 28, 14);
                    SetBox(s.Effect, 8, 34, cw - 14, ch - 38, 12);
                    s.Effect.gameObject.SetActive(true);
                }
                else if (tier == 1)
                {
                    SetBox(s.Glyph, 2, 1, 26, 20, 17);
                    SetBox(s.Name, 28, 1, cw - 31, 20, 12);
                    SetBox(s.Effect, 7, 20, cw - 11, ch - 20, 11);
                    s.Effect.gameObject.SetActive(true);
                }
                else
                {
                    SetBox(s.Glyph, 1, 0, 22, ch, 13);
                    SetBox(s.Name, 23, 0, cw - 25, ch, 11);
                    s.Effect.gameObject.SetActive(false);
                }
            }
        }

        private void SetBox(Text t, float x, float y, float w, float h, int size)
        {
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            t.fontSize = size;
            Fit(t, Mathf.Max(8, size - 3)); // long names shrink a little rather than clip
        }

        // ---- refresh (every frame from Refresh) ----

        private void RefreshShelf(GameSession s)
        {
            if (s == null || s.Run == null) return;
            var run = s.Run;
            if (!ReferenceEquals(run, _shelfRun))
            {
                _shelfRun = run;
                _shelfIds.Clear();
                _shelfKey = "";
                HideSlotDetail();
            }

            // Purchase order, KEPT first. A newly bought card lands at the end.
            bool changed = false;
            for (int i = _shelfIds.Count - 1; i >= 0; i--)
                if (!run.Has(_shelfIds[i])) { _shelfIds.RemoveAt(i); changed = true; }
            if (!string.IsNullOrEmpty(run.KeptIndicator) && !_shelfIds.Contains(run.KeptIndicator)) { _shelfIds.Insert(0, run.KeptIndicator); changed = true; }
            foreach (var d in GameData.Indicators) // stable order for the first fill
                if (run.Indicators.Contains(d.Id) && !_shelfIds.Contains(d.Id)) { _shelfIds.Add(d.Id); changed = true; }

            string key = string.Join(",", _shelfIds.ToArray()) + "|" + run.KeptIndicator + "|" + run.BagMult.ToString("0.00") + "|" + run.WhaleMult.ToString("0.00");
            if (changed || key != _shelfKey)
            {
                int before = CountShown();
                _shelfKey = key;
                int n = Mathf.Min(_shelfIds.Count, ShelfMax);
                LayoutShelf(n);
                for (int i = 0; i < ShelfMax; i++)
                {
                    var slot = _slots[i];
                    bool on = i < n;
                    slot.Rt.gameObject.SetActive(on);
                    if (!on) { slot.Id = null; continue; }
                    FillSlot(slot, _shelfIds[i], run);
                }
                _shelfEmpty.gameObject.SetActive(n == 0);
                // a card that just arrived lands with a punch
                if (before >= 0 && n > before && Juice != null) Juice.PunchScale(_slots[n - 1].Rt, 0.22f);
            }

            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < ShelfMax; i++)
            {
                var slot = _slots[i];
                if (slot.Id == null) continue;
                if (slot.Lit > 0) slot.Lit = Mathf.Max(0f, slot.Lit - dt / LitTime);
                // ease out: bright on the hit, settles back, no overshoot
                float k = slot.Lit * slot.Lit;
                slot.Bg.color = Color.Lerp(slot.Base, Palette.Cream, 0.55f * k);
            }

            if (_detailTimer > 0)
            {
                _detailTimer -= dt;
                if (_detailTimer <= 0) HideSlotDetail();
            }
        }

        private int _shownLast = -1;
        private int CountShown()
        {
            int was = _shownLast;
            _shownLast = Mathf.Min(_shelfIds.Count, ShelfMax);
            return was;
        }

        private void FillSlot(Slot slot, string id, RunState run)
        {
            var d = GameData.FindIndicator(id);
            slot.Id = id;
            bool kept = id == run.KeptIndicator;
            bool cursed = d != null && d.Cursed;
            slot.Base = kept ? Palette.Gold : Palette.PanelEdge;
            slot.Bg.color = slot.Base;
            slot.Edge.effectColor = cursed ? new Color(Palette.Down.r, Palette.Down.g, Palette.Down.b, 0.9f) : new Color(0, 0, 0, 0);
            Color main = kept ? Palette.Ink : (cursed ? Palette.Down : Palette.Cream);
            slot.Glyph.text = d != null ? d.Glyph : "?";
            slot.Glyph.color = kept ? Palette.Ink : (cursed ? Palette.Down : Palette.Gold);
            slot.Name.text = d != null ? d.Name.ToUpperInvariant() : id;
            slot.Name.color = main;
            string fx;
            if (!ShortEffect.TryGetValue(id, out fx)) fx = d != null ? d.Description : "";
            if (id == "bag" && run.BagMult > 0) fx = "now +" + run.BagMult.ToString("0.0#") + "x, grows";
            if (id == "whale" && run.WhaleMult > 0) fx = "now +" + run.WhaleMult.ToString("0.0#") + "x, grows";
            if (kept) fx += " \u00B7 KEPT";
            slot.Effect.text = fx;
            slot.Effect.color = kept ? Palette.Ink : Palette.Dim;
        }

        // ---- fire + detail ----

        // Light up and punch an owned card. Returns false if it isn't on the shelf.
        public bool FireSlot(string id)
        {
            for (int i = 0; i < ShelfMax; i++)
            {
                var slot = _slots[i];
                if (slot == null || slot.Id != id) continue;
                slot.Lit = 1f;
                if (Juice != null) Juice.PunchScale(slot.Rt, 0.16f);
                return true;
            }
            return false;
        }

        // Where an owned card sits on screen (for sparks), or null.
        public Vector3? SlotPosition(string id)
        {
            for (int i = 0; i < ShelfMax; i++)
                if (_slots[i] != null && _slots[i].Id == id) return _slots[i].Rt.position;
            return null;
        }

        private void ShowSlotDetail(int i)
        {
            var slot = _slots[i];
            if (slot == null || slot.Id == null) return;
            var d = GameData.FindIndicator(slot.Id);
            if (d == null) return;
            bool kept = _shelfRun != null && slot.Id == _shelfRun.KeptIndicator;
            string name = d.Glyph + "  " + d.Name.ToUpperInvariant() + (kept ? "  \u00B7  KEPT" : "") + (d.Cursed ? "  \u00B7  CURSED" : "");
            _detailText.text = "<b>" + name + "</b>\n" + d.Description;
            _detailText.color = d.Cursed ? Palette.Down : Palette.Cream;
            _detail.SetActive(true);
            _detailTimer = DetailTime;
        }

        private void HideSlotDetail()
        {
            if (_detail != null) _detail.SetActive(false);
            _detailTimer = 0;
        }
    }
}
