// Exit Liquidity v2: Unity layer.
// Story scene cards between layers (Balatro-feel brief, item 3).
//
// DRAFT COPY. Written by Claude for Dom to approve or rewrite before it
// ships. Voice per the Dec 16 vision addendum: the captor talking, short,
// cold, funny, escalating as the simulation thins toward Layer 0. The
// captor is never seen or named. Uses only the layer names, what each layer
// already does in play (rugs, fake news, the Market Maker) and the captor's
// gifts (cigarettes, whiskey, energy drinks); no new lore beyond that.
// The Echo Chamber and Market Maker lines are the two captor meta lines
// from the parody headline pack in HANDOFF.
// Edit the lines here, one per cleared layer; nothing else needs to change.
//
// Between[i] shows on the layer-cleared card after clearing level index i
// (Layer 8 - i), and points at the layer the player climbs into next.
// Keep each line short enough to read in under 3 seconds.
namespace ExitLiquidity.Unity
{
    public static class StoryCopy
    {
        public static readonly string[] Between =
        {
            // cleared Layer 8 THE BOTTOM, next Layer 7
            "Good. You can count.\nNext: THE BAGHOLDERS' FLOOR. Don't make friends.",
            // cleared Layer 7, next Layer 6
            "THE CARPET DISTRICT.\nThe floor gets pulled sometimes. My favourite part.",
            // cleared Layer 6, next Layer 5
            "THE ECHO CHAMBER.\nHalf these headlines are mine. The other half might as well be.",
            // cleared Layer 5, next Layer 4
            "THE ACCIDENT.\nThe walls flicker up here. Have a drink. Keep trading.",
            // cleared Layer 4, next Layer 3
            "TRUST ME BRO.\nHalf the news is fake. I won't say which half.",
            // cleared Layer 3, next Layer 2
            "THE LAST COIN.\nYou can hear it now, can't you? Reality. Keep paying.",
            // cleared Layer 2, next Layer 1
            "THE MARKET MAKER.\nYou are not trading the coin. You are trading each other.",
        };

        public static string For(int clearedIndex)
        {
            return clearedIndex >= 0 && clearedIndex < Between.Length ? Between[clearedIndex] : "";
        }
    }
}
