// Exit Liquidity v2 — store screenshots straight from the Game view.
//
// Menu: Exit Liquidity > Capture Store Screenshot (or F12), in Play Mode.
// Saves a PNG at the Game view's exact resolution to Screenshots/ in the
// project folder (gitignored). Set the Game view to a store size first:
//   App Store, iPhone with Dynamic Island: 1206 x 2622 or 1179 x 2556
//   Google Play phone:          1080 x 1920 (portrait)
// No UI is hidden or faked: what is on screen is what gets saved.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ExitLiquidity.Editor
{
    public static class StoreScreenshots
    {
        private const string Folder = "Screenshots";

        [MenuItem("Exit Liquidity/Capture Store Screenshot _F12")]
        public static void Capture()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[ExitLiquidity] Enter Play Mode first, then capture.");
                return;
            }
            Directory.CreateDirectory(Folder);
            string name = "store-" + Screen.width + "x" + Screen.height + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png";
            string path = Path.Combine(Folder, name);
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[ExitLiquidity] Screenshot saved to " + path + " (" + Screen.width + "x" + Screen.height + ")");
        }
    }
}
