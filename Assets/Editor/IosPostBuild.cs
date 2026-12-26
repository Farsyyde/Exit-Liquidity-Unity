// Exit Liquidity v2 — iOS build step.
// Marks the app as using no non-exempt encryption in Info.plist, so App Store
// Connect stops asking the export compliance question on every upload. The
// game makes no network calls and uses no encryption of its own. If that
// changes (logins, a server, Privy), revisit this before the next upload.
#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace ExitLiquidity.Editor
{
    public static class IosPostBuild
    {
        [PostProcessBuild(100)]
        public static void OnPostBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(plistPath);
        }
    }
}
#endif
