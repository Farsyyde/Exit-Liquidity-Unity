// Exit Liquidity v2 — pure core (no UnityEngine dependency).
// Prediction mode: Kalshi/Polymarket-style event markets. Ten rounds per
// session from a shuffled bank of 24 markets (12 NEWS + 12 SPORTS, 8 planted
// = 33%). Each round posts one market with a 6-second call window (60 ticks)
// and a ~3-second resolution beat (30 ticks). The player buys YES or NO, or
// calls FAKE if the sim planted the market. Ported from the web game; every
// rule and every market line is traceable to index (1).html.
//
// Scoring (unchanged in shape): right call +100 x multiplier, right FAKE on
// a planted market +150 x multiplier, wrong call -50 and streak reset, no
// call resets the streak with no penalty. Multiplier is 1 + streak x 0.1.
// Score never goes below 0. The market chart ticks behind as flavor.
//
// Security: calls are validated to the Yes/No/Fake enum, outcomes to
// yes/no, the bank is checked to hold at least 10 markets, and the score
// math is clamped. Results are client-side and never authoritative (see
// RunReceipt); the Unity layer must not trust a prediction score for
// rewards or leaderboards without a server-side replay.
using System;
using System.Collections.Generic;

namespace ExitLiquidity.Core
{
    public sealed class PredictionMarket
    {
        public string Category;   // "NEWS" | "SPORTS"
        public string Question;
        public string Outcome;    // "yes" | "no"
        public bool Planted;
        public string Resolution; // line shown after it resolves
    }

    public enum PredictionCall { Yes, No, Fake }

    public struct PredictionResolveResult
    {
        public int Points;
        public bool Correct;
        public bool Fakes;
        public bool ResetStreak;
    }

    // The 24-market bank, verbatim from the web game. No real people, no
    // real teams. Planted markets only pay on FAKE.
    public static class PredictionData
    {
        public static readonly List<PredictionMarket> Markets = new List<PredictionMarket>
        {
            // NEWS (12, 4 planted)
            new PredictionMarket { Category = "NEWS", Question = "Layer 6 news anchor rugs live on air?", Outcome = "yes", Planted = false, Resolution = "The anchor rugged mid-sentence. Viewers up 400 percent." },
            new PredictionMarket { Category = "NEWS", Question = "Dev of $RUGDAO doxxes himself by accident?", Outcome = "yes", Planted = true, Resolution = "PLANTED. The doxx was a stock photo of a handshake. The dev is still a stock photo." },
            new PredictionMarket { Category = "NEWS", Question = "Sim weather service calls for a 90 percent chance of rugs?", Outcome = "yes", Planted = false, Resolution = "It rugged. The forecast was the only honest thing in the sim." },
            new PredictionMarket { Category = "NEWS", Question = "Layer 3 local paper prints \"number go up\" as the whole front page?", Outcome = "yes", Planted = false, Resolution = "One headline, 72 point font. Pulitzer pending." },
            new PredictionMarket { Category = "NEWS", Question = "The sim finance minister buys the top of $HOPIUM?", Outcome = "yes", Planted = true, Resolution = "PLANTED. The minister is a cardboard cutout. The sim wanted your YES." },
            new PredictionMarket { Category = "NEWS", Question = "Breaking: the Market Maker files for unemployment?", Outcome = "no", Planted = false, Resolution = "He is still employed. He is still hunting your stop loss." },
            new PredictionMarket { Category = "NEWS", Question = "Grandma of $GRANDMA fame launches her own casserole coin?", Outcome = "no", Planted = true, Resolution = "PLANTED. Grandma never left the kitchen. The casserole coin was a decoy." },
            new PredictionMarket { Category = "NEWS", Question = "Sim traffic report: exit ramp to Layer 0 closed again?", Outcome = "yes", Planted = false, Resolution = "Closed. Again. The detour is eight more layers of memecoins." },
            new PredictionMarket { Category = "NEWS", Question = "Influencer with 9,000 bots admits he was paid in the coin he shilled?", Outcome = "yes", Planted = false, Resolution = "He admitted it. He was paid in $HOPIUM. He is still coping." },
            new PredictionMarket { Category = "NEWS", Question = "Layer 8 midnight news: the chart is sentient and it is tired?", Outcome = "no", Planted = false, Resolution = "The chart is not sentient. It is just down 40 percent and resting." },
            new PredictionMarket { Category = "NEWS", Question = "Sim census counts more bots than humans for the first time?", Outcome = "yes", Planted = true, Resolution = "PLANTED. The census was run by the bots. They counted themselves twice." },
            new PredictionMarket { Category = "NEWS", Question = "Dev promises \"this is the last coin\" for the fifth time this week?", Outcome = "yes", Planted = false, Resolution = "He promised. It is his fifth last coin this week. Bags packed." },
            // SPORTS (12, 4 planted)
            new PredictionMarket { Category = "SPORTS", Question = "Sim League final: $WAGMI Bulls beat the $RUG Bears?", Outcome = "no", Planted = false, Resolution = "Bulls lost 0-3. The mascot is still missing." },
            new PredictionMarket { Category = "SPORTS", Question = "Halftime show interrupted by a rug pull on the jumbotron?", Outcome = "yes", Planted = false, Resolution = "The jumbotron rugged mid-chorus. The crowd cheered anyway." },
            new PredictionMarket { Category = "SPORTS", Question = "Star striker of the $COPE Comets signs a contract paid in $COPE?", Outcome = "yes", Planted = true, Resolution = "PLANTED. The striker does not exist. The contract is a screenshot." },
            new PredictionMarket { Category = "SPORTS", Question = "Sim League ref calls a foul on the Market Maker?", Outcome = "no", Planted = false, Resolution = "No foul. The ref works for the Market Maker. Everyone knows it." },
            new PredictionMarket { Category = "SPORTS", Question = "Underdog $LASTONE Llamas win their first game in 40 layers?", Outcome = "yes", Planted = false, Resolution = "They won. The whole sim celebrated for exactly nine seconds." },
            new PredictionMarket { Category = "SPORTS", Question = "Mascot race ends with the $RUG Bear mascot still missing?", Outcome = "yes", Planted = false, Resolution = "Still missing. Last seen near the liquidity pool. Coincidence." },
            new PredictionMarket { Category = "SPORTS", Question = "Sim League announces a new team, the Layer 0 Ghosts?", Outcome = "no", Planted = true, Resolution = "PLANTED. There is no Layer 0 team. Nobody has ever escaped to coach them." },
            new PredictionMarket { Category = "SPORTS", Question = "The $HOPIUM Hoopers score 100 points and still lose?", Outcome = "yes", Planted = false, Resolution = "They scored 100. The other team scored in a different currency." },
            new PredictionMarket { Category = "SPORTS", Question = "Goalkeeper of the $GRANDMA Grannies saves a penalty blindfolded?", Outcome = "no", Planted = true, Resolution = "PLANTED. The goalkeeper is a mannequin. The penalty was a screensaver." },
            new PredictionMarket { Category = "SPORTS", Question = "Sim League MVP trophy rugged before the ceremony?", Outcome = "yes", Planted = true, Resolution = "PLANTED. The trophy was a render. The ceremony was a render. You were the only real attendee." },
            new PredictionMarket { Category = "SPORTS", Question = "Overtime in the Sim League lasts longer than a $REAL bear market?", Outcome = "no", Planted = false, Resolution = "Overtime ended. The $REAL bear market is still going. It has been going for eight layers." },
            new PredictionMarket { Category = "SPORTS", Question = "Fans storm the pitch after the $WAGMI Bulls finally score?", Outcome = "yes", Planted = false, Resolution = "They stormed it. One fan. He was the mascot. He was found." },
        };
    }

    public static class PredictionScoring
    {
        public static PredictionResolveResult Resolve(PredictionMarket m, PredictionCall? call)
        {
            Guard.NotNull(m, "market");
            Guard.Outcome(m.Outcome, "market.Outcome");
            if (call == null) return new PredictionResolveResult { Points = 0, Correct = false, Fakes = false, ResetStreak = true };
            Guard.DefinedEnum(call.Value, "call");
            if (m.Planted)
            {
                if (call.Value == PredictionCall.Fake) return new PredictionResolveResult { Points = 150, Correct = true, Fakes = true, ResetStreak = false };
                return new PredictionResolveResult { Points = -50, Correct = false, Fakes = false, ResetStreak = true };
            }
            bool right = (call.Value == PredictionCall.Yes && m.Outcome == "yes") || (call.Value == PredictionCall.No && m.Outcome == "no");
            if (right) return new PredictionResolveResult { Points = 100, Correct = true, Fakes = false, ResetStreak = false };
            return new PredictionResolveResult { Points = -50, Correct = false, Fakes = false, ResetStreak = true };
        }
    }

    public sealed class PredictionRoundEvent
    {
        public int Round;            // 1-based
        public PredictionMarket Market;
        public PredictionCall? Called;
        public int Points;
        public int Score;
        public int Streak;
        public string Result;        // "NO CALL" | "YOU WERE RIGHT +n" | "WRONG -50"
    }

    public sealed class PredictionEndedEvent
    {
        public int Played;
        public int Correct;
        public int Fakes;
        public int BestStreak;
        public int Score;
        public int AccuracyPercent;
        public uint Seed;
    }

    public sealed class PredictionSession
    {
        public const int CallTicks = 60;   // 6 seconds at 100ms/tick
        public const int BeatTicks = 30;   // ~3 second resolution beat
        public const int Rounds = 10;

        public RunState Run;
        public MarketSim Market;
        public LevelSession Level;
        public List<PredictionMarket> Queue = new List<PredictionMarket>();
        public int Played;
        public int Correct;
        public int Fakes;
        public int Streak;
        public int BestStreak;
        public int Score;
        public PredictionMarket PendingMarket;
        public int PendingDeadline;        // market tick at which the call window closes
        public PredictionCall? PendingCall;
        public int? NextAt;                // market tick at which the next market posts
        public string LastResolution;
        public string LastResult;
        public bool Ended;
        public SessionMode Mode = SessionMode.Paused;

        public int TicksLeftInCall
        {
            get { return PendingMarket != null ? Math.Max(0, PendingDeadline - Market.T) : CallTicks; }
        }

        public event Action<PredictionRoundEvent> OnResolved;
        public event Action<PredictionEndedEvent> OnEnded;

        // Fisher-Yates with the run's shop RNG, exactly as the web game's
        // shuffled() (which also draws from S.shopRng). First 10 win.
        public static List<PredictionMarket> ShuffleQueue(IList<PredictionMarket> source, SeededRandom rng)
        {
            Guard.NotNull(source, "source");
            Guard.NotNull(rng, "rng");
            if (source.Count < Rounds) throw new ArgumentException("Prediction bank must hold at least " + Rounds + " markets.");
            var a = new List<PredictionMarket>(source);
            for (int k = a.Count - 1; k > 0; k--)
            {
                int j = (int)(rng.NextDouble() * (k + 1));
                if (j < 0 || j > k) throw new InvalidOperationException("Shuffle index out of range.");
                var t = a[k]; a[k] = a[j]; a[j] = t;
            }
            return a.GetRange(0, Rounds);
        }

        public void Start(uint seed)
        {
            Run = RunState.NewRun(seed);
            Queue = ShuffleQueue(PredictionData.Markets, Run.ShopRng);
            Played = 0;
            Correct = 0;
            Fakes = 0;
            Streak = 0;
            BestStreak = 0;
            Score = 0;
            PendingMarket = null;
            PendingCall = null;
            NextAt = null;
            LastResolution = null;
            LastResult = null;
            Ended = false;

            // The market ticks behind as flavor: level 0 market, same warmup
            // as a classic level. No trading happens in prediction mode.
            var L = GameData.Levels[0];
            Guard.LevelDefSane(L, "level");
            Market = MarketSim.Create(L, Run.Rng);
            Level = new LevelSession
            {
                Def = L,
                Start = Run.Bank,
                Target = 0,
                Cash = Run.Bank,
                Debt = 0,
                DurationTicks = 0,
                PumpTick = -999,
            };
            for (int k = 0; k < GameSession.WarmupCandles * GameSession.TicksPerCandle; k++)
            {
                Market.Step(0, 12);
                Level.PushTick(Market.Price, Market.FairValue);
            }
            Market.NextEventTick = Market.T + 12;
            Level.StartTick = Market.T;
            Level.High = Market.Price;

            Mode = SessionMode.Playing;
            NextMarket();
        }

        private void NextMarket()
        {
            if (Played >= Rounds) return;
            var m = Queue[Played];
            Guard.NotNull(m, "queued market");
            Guard.Outcome(m.Outcome, "queued market.Outcome");
            PendingMarket = m;
            PendingDeadline = Market.T + CallTicks;
            PendingCall = null;
            LastResolution = null;
            LastResult = null;
        }

        public void Call(PredictionCall call)
        {
            Guard.DefinedEnum(call, "call");
            if (Mode != SessionMode.Playing) return;
            if (PendingMarket == null || PendingCall != null) return;
            PendingCall = call;
        }

        public void Tick()
        {
            if (Mode != SessionMode.Playing) return;

            var fresh = Market.Step(0, 12);
            Level.PushTick(Market.Price, Market.FairValue);
            if (Market.Price > Level.High) Level.High = Market.Price;
            Guard.Finite(Market.Price, "Market.Price");

            if (fresh != null)
            {
                string text = GameData.HeadlineText(fresh.Type.ToString().ToLowerInvariant(), fresh.Variant, Level.Def.Ticker);
                Level.Feed.Insert(0, new FeedItem { Text = text, Fake = fresh.Fake, Mine = false });
                if (Level.Feed.Count > 2) Level.Feed.RemoveAt(2);
            }

            if (PendingMarket != null)
            {
                if (Market.T < PendingDeadline) return;
                var m = PendingMarket;
                PendingMarket = null;
                Played++;
                var r = PredictionScoring.Resolve(m, PendingCall);
                double mult = 1 + Streak * 0.1;
                // AwayFromZero matches JS Math.round for positive values.
                int pts = r.Points > 0 ? (int)Math.Round(r.Points * mult, MidpointRounding.AwayFromZero) : r.Points;
                if (r.ResetStreak) Streak = 0;
                else { Streak++; if (Streak > BestStreak) BestStreak = Streak; }
                if (r.Correct) Correct++;
                if (r.Fakes) Fakes++;
                Score = Math.Max(0, Score + pts);
                LastResolution = m.Resolution;
                LastResult = PendingCall == null ? "NO CALL"
                    : (m.Planted && r.Correct ? "YOU WERE RIGHT +" + pts
                    : r.Correct ? "YOU WERE RIGHT +" + pts : "WRONG -50");
                if (OnResolved != null) OnResolved(new PredictionRoundEvent
                {
                    Round = Played,
                    Market = m,
                    Called = PendingCall,
                    Points = pts,
                    Score = Score,
                    Streak = Streak,
                    Result = LastResult,
                });
                if (Played >= Rounds)
                {
                    Ended = true;
                    Mode = SessionMode.Ended;
                    if (OnEnded != null) OnEnded(new PredictionEndedEvent
                    {
                        Played = Played,
                        Correct = Correct,
                        Fakes = Fakes,
                        BestStreak = BestStreak,
                        Score = Score,
                        AccuracyPercent = Played > 0 ? (int)Math.Round(100.0 * Correct / Played, MidpointRounding.AwayFromZero) : 0,
                        Seed = Run.Seed,
                    });
                    return;
                }
                NextAt = Market.T + BeatTicks;
                return;
            }
            if (NextAt != null && Market.T >= NextAt.Value)
            {
                NextAt = null;
                NextMarket();
            }
        }
    }
}
