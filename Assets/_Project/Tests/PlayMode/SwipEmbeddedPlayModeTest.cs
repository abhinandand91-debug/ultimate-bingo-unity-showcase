using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Bingo.UI;
using NUnit.Framework;
using Swip;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bingo.Tests
{
    /// <summary>The game as the Swip feed sees it: starts at once, reports itself, shows no game-over screen, restarts on request.</summary>
    public class SwipEmbeddedPlayModeTest
    {
        [UnityTest]
        public IEnumerator Embedded_StartsAtOnce_Reports_NoGameOverScreen_AndRestarts()
        {
            var posted = new List<string>();
            System.Action<string, int> listener = (type, score) => posted.Add(type);
            SwipBridge.Posted += listener;
            SwipBridge.EmbeddedOverride = true;
            try
            {
                yield return BootHelper.LoadGameplayThroughBoot(continuous: true);
#if UNITY_EDITOR
                PlayModeConfigGuard.Config.roundSeconds = 3f;
#endif
                // No menu: the board is already there and the feed was told the game started.
                yield return new WaitForSeconds(0.6f);
                Assert.AreEqual(25, Object.FindObjectsByType<CellView>(FindObjectsSortMode.None).Length, "the game should start at once");
                CollectionAssert.Contains(posted, "SWIP_STARTED");

                var hud = Object.FindFirstObjectByType<HudView>();
                var pause = hud.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name.ToLower().Contains("pause"));
                if (pause != null) Assert.IsFalse(pause.gameObject.activeInHierarchy, "the feed has its own pause");

                // The game runs out of time: the feed is told, and the game shows no game-over screen of its own.
                float waited = 0f;
                while (!posted.Contains("SWIP_GAME_OVER") && waited < 15f) { waited += Time.unscaledDeltaTime; yield return null; }
                CollectionAssert.Contains(posted, "SWIP_GAME_OVER");
                yield return new WaitForSeconds(2.0f);
                Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b => b.name == "PlayAgain" && b.gameObject.activeInHierarchy),
                    "no game-over dialog inside the feed");

                // The feed asks for a restart: a new game begins.
                int starts = posted.Count(p => p == "SWIP_STARTED");
                SwipBridge.SimulateRestart();
                yield return new WaitForSeconds(0.6f);
                Assert.Greater(posted.Count(p => p == "SWIP_STARTED"), starts, "a restart should start a new game");
            }
            finally
            {
                SwipBridge.Posted -= listener;
                SwipBridge.EmbeddedOverride = null;
            }
        }
    }
}
