// Exit Liquidity v2: Unity layer.
// Roguelite shop between layers (HANDOFF addendum Dec 16, item zero).
// UI only, wired to existing Core state: offers come from GameData.Indicators,
// rolled with the run's own ShopRng; buying spends Run.Credits (alpha) and adds
// the id to Run.Indicators, which the Core already honours through Run.Has.
// No Core math changes.
//
// Shop: three tactile cards on the layer-cleared overlay. Tap a card you can
// afford to buy it. Owned and KEPT indicators are never offered.
// The owned build on the HUD lives in UiBootstrapper.Shelf.cs.
//
// Not in this pass: consumables. The Core has their data (GameData.Consumables,
// Run.Consumables) but no code that uses one yet, so selling them would be a
// button that does nothing. Also no slot cap: the Core has none to enforce,
// so Sticky Note Seed (whose upside is "+2 indicator slots") is held out of
// the offer pool until slots exist; offered now it would be all downside.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ExitLiquidity.Core;

namespace ExitLiquidity.Unity
{
    public sealed partial class UiBootstrapper
    {
        private const int Offers = 3;

        public System.Action<IndicatorDef, Vector3> OnIndicatorBought; // juice + sound, set by GameManager

        private GameSession _shopSession;
        private readonly IndicatorDef[] _offer = new IndicatorDef[Offers];
        private readonly bool[] _bought = new bool[Offers];
        private readonly Button[] _shopBtn = new Button[Offers];
        private readonly Text[] _shopGlyph = new Text[Offers], _shopName = new Text[Offers], _shopDesc = new Text[Offers], _shopCost = new Text[Offers];
        private Text _shopHeader;

        // ---- build ----

        private void BuildShop(Transform overlay, float yTop)
        {
            _shopHeader = MakeText(overlay, "", 18, Palette.Gold, TextAnchor.MiddleCenter, new Vector2(0, yTop), new Vector2(480, 26), FontStyle.Bold);
            _shopHeader.raycastTarget = false;
            Lift(_shopHeader);
            for (int i = 0; i < Offers; i++)
            {
                int k = i;
                var btn = MakeButton(overlay, "", new Vector2(20 + i * 150, yTop + 34), new Vector2(140, 212), Palette.PanelEdge, () => BuyOffer(k));
                var face = btn.transform.GetChild(0); // the key's face: texts ride it when pressed
                _shopBtn[i] = btn;
                _shopGlyph[i] = ShopText(face, 36, Palette.Gold, new Vector2(0, 10), new Vector2(140, 44));
                _shopName[i] = ShopText(face, 17, Palette.Cream, new Vector2(6, 56), new Vector2(128, 44));
                _shopDesc[i] = ShopText(face, 13, Palette.Dim, new Vector2(8, 102), new Vector2(124, 68));
                _shopDesc[i].fontStyle = FontStyle.Normal;
                _shopCost[i] = ShopText(face, 18, Palette.Gold, new Vector2(0, 172), new Vector2(140, 26));
            }
        }

        private Text ShopText(Transform face, int size, Color color, Vector2 pos, Vector2 box)
        {
            var t = MakeText(face, "", size, color, TextAnchor.MiddleCenter, pos, box, FontStyle.Bold);
            t.raycastTarget = false;
            return t;
        }

        // ---- shop ----

        // Roll three offers for the layer just cleared. Called once per clear.
        public void RollShop(GameSession s)
        {
            _shopSession = s;
            var pool = new List<IndicatorDef>();
            foreach (var d in GameData.Indicators)
                if (!s.Run.Has(d.Id) && d.Id != "sticky") pool.Add(d);
            for (int i = 0; i < Offers; i++)
            {
                _bought[i] = false;
                if (pool.Count == 0) { _offer[i] = null; continue; }
                int pick = s.Run.ShopRng.NextInt(pool.Count);
                _offer[i] = pool[pick];
                pool.RemoveAt(pick);
            }
            RefreshShop();
        }

        private void BuyOffer(int i)
        {
            var s = _shopSession;
            var d = _offer[i];
            if (s == null || d == null || _bought[i] || s.Run.Credits < d.Cost || s.Run.Has(d.Id)) return;
            s.Run.Credits -= d.Cost;
            s.Run.Indicators.Add(d.Id);
            _bought[i] = true;
            RefreshShop();
            if (OnIndicatorBought != null) OnIndicatorBought(d, _shopBtn[i].transform.position);
        }

        private void RefreshShop()
        {
            var s = _shopSession;
            int credits = s != null ? s.Run.Credits : 0;
            _shopHeader.text = "SPEND ALPHA \u00B7 " + credits + " LEFT";
            for (int i = 0; i < Offers; i++)
            {
                var d = _offer[i];
                bool has = d != null;
                _shopBtn[i].gameObject.SetActive(has);
                if (!has) continue;
                bool afford = credits >= d.Cost;
                _shopBtn[i].interactable = !_bought[i] && afford;
                float a = _bought[i] || afford ? 1f : 0.45f;
                _shopGlyph[i].text = d.Glyph;
                _shopName[i].text = d.Name.ToUpperInvariant();
                _shopDesc[i].text = (d.Cursed ? "CURSED. " : "") + d.Description;
                _shopCost[i].text = _bought[i] ? "OWNED" : d.Cost + " ALPHA";
                _shopGlyph[i].color = Fade(d.Cursed ? Palette.Down : Palette.Gold, a);
                _shopName[i].color = Fade(d.Cursed ? Palette.Down : Palette.Cream, a);
                _shopDesc[i].color = Fade(Palette.Dim, a);
                _shopCost[i].color = Fade(_bought[i] ? Palette.Up : Palette.Gold, a);
            }
        }

        private static Color Fade(Color c, float a) { return new Color(c.r, c.g, c.b, a); }
    }
}
