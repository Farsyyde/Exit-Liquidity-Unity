// Exit Liquidity v2 — Unity layer.
// Local leaderboard (this device only), same shape as the web game's el_board_v1:
// top 5, sorted by layers desc then bank desc. Forgeable by design; the global
// verified board comes with the Steam build (Phase 4).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExitLiquidity.Unity
{
    [Serializable]
    public sealed class BoardEntry
    {
        public double bank;
        public int layers;
        public int trades;
        public double best;
        public uint seed;
        public bool won;
        public long date;
    }

    [Serializable]
    public sealed class BoardList
    {
        public List<BoardEntry> entries = new List<BoardEntry>();
    }

    public static class LocalBoard
    {
        private const string Key = "el_board_v1";

        public static List<BoardEntry> Read()
        {
            try
            {
                string json = PlayerPrefs.GetString(Key, "");
                if (string.IsNullOrEmpty(json)) return new List<BoardEntry>();
                var list = JsonUtility.FromJson<BoardList>(json);
                return list != null && list.entries != null ? list.entries : new List<BoardEntry>();
            }
            catch { return new List<BoardEntry>(); }
        }

        // Returns the rank (1..5) if the entry made the board, else 0.
        public static int Record(bool won, int layers, double bank, int trades, double best, uint seed)
        {
            var entry = new BoardEntry
            {
                bank = Math.Round(bank, 2),
                layers = layers,
                trades = trades,
                best = Math.Round(best, 2),
                seed = seed,
                won = won,
                date = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };
            var b = Read();
            b.Add(entry);
            b.Sort((x, y) => (y.layers != x.layers) ? y.layers - x.layers : y.bank.CompareTo(x.bank));
            if (b.Count > 5) b.RemoveRange(5, b.Count - 5);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new BoardList { entries = b }));
            PlayerPrefs.Save();
            int rank = b.IndexOf(entry) + 1;
            return rank >= 1 && rank <= 5 ? rank : 0;
        }
    }
}
