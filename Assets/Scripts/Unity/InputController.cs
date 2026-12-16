// Exit Liquidity v2 — Unity layer.
// Keyboard input: B buy / S sell / L lock in (same as the web game),
// Space / Enter / Escape for the story cards.
// Buttons work by tap/click; this file is keyboard only.
using UnityEngine;

namespace ExitLiquidity.Unity
{
    public sealed class InputController : MonoBehaviour
    {
        private GameManager _gm;

        void Awake()
        {
            _gm = GetComponent<GameManager>();
        }

        void Update()
        {
            if (_gm == null) return;
            if (Input.GetKeyDown(KeyCode.B)) _gm.KeyBuy();
            if (Input.GetKeyDown(KeyCode.S)) _gm.KeySell();
            if (Input.GetKeyDown(KeyCode.L)) _gm.KeyLock();
            // Story cards: Space or Enter advances, Escape skips.
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) _gm.OnAdvanceStory();
            if (Input.GetKeyDown(KeyCode.Escape)) _gm.OnSkipStory();
        }
    }
}
