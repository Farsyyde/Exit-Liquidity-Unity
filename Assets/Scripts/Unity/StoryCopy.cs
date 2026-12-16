// Exit Liquidity v2 — Unity layer.
// Story scene cards between layers (Balatro-feel brief, item 3).
//
// DRAFT COPY. Written by Claude for Dom to approve or rewrite before it
// ships. It uses only the layer names and what each layer already does in
// play (rugs, fake news, the Market Maker); no new lore. Edit the lines
// here, one per cleared layer; nothing else needs to change.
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
            "One floor up: THE BAGHOLDERS' FLOOR.\nEveryone here is still holding.",
            // cleared Layer 7, next Layer 6
            "THE CARPET DISTRICT.\nWatch your step. Some floors get pulled.",
            // cleared Layer 6, next Layer 5
            "THE ECHO CHAMBER.\nEvery headline sounds true in here.",
            // cleared Layer 5, next Layer 4
            "THE ACCIDENT.\nThe walls flicker. The simulation is thinning.",
            // cleared Layer 4, next Layer 3
            "TRUST ME BRO.\nHalf of what you read up here is painted on.",
            // cleared Layer 3, next Layer 2
            "THE LAST COIN.\nThe simulation is paper-thin. You can hear reality.",
            // cleared Layer 2, next Layer 1
            "THE MARKET MAKER.\nOne layer left. He already knows you're coming.",
        };

        public static string For(int clearedIndex)
        {
            return clearedIndex >= 0 && clearedIndex < Between.Length ? Between[clearedIndex] : "";
        }
    }
}
