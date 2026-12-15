using System.Collections;
using System.Linq;
using Bingo.Core;
using Bingo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bingo.Tests
{
    /// <summary>Fires every effect hook on the real Gameplay scene; none may log an error, and the prefab effects must really start.</summary>
    public class EffectsPlayModeTest
    {
        [UnityTest]
        public IEnumerator EveryEffect_Plays_WithoutErrors()
        {
            yield return BootHelper.LoadGameplayThroughBoot();
            yield return BootHelper.StartFirstLevel();
            yield return new WaitForSeconds(0.6f);

            var effects = Object.FindFirstObjectByType<EffectsView>();
            Assert.IsNotNull(effects, "EffectsView missing");
            var player = effects.GetComponent<PrefabFxPlayer>();
            Assert.IsNotNull(player, "PrefabFxPlayer missing");
            Assert.IsTrue(player.HasLibrary, "FxLibrary not assigned");
            foreach (FxId id in System.Enum.GetValues(typeof(FxId)))
                Assert.IsTrue(player.Has(id), $"no prefab effect mapped for {id}");

            effects.CellMarked(0, 100, true, false);
            effects.CellMarked(1, 50, false, false);
            effects.CellMarked(2, 0, false, true);
            effects.CellRejected(3);
            effects.ShieldBlocked(4);
            effects.LineCompleted(new[] { 0, 1, 2, 3, 4 }, false);
            effects.LineCompleted(Enumerable.Range(0, 25).ToArray(), true);
            effects.GoldenBallCalled();
            effects.StreakMilestone(5);
            foreach (PowerUpId id in System.Enum.GetValues(typeof(PowerUpId))) effects.PowerUpUsed(id);
            effects.SetTimePressure(true);

            yield return new WaitForSeconds(0.4f);
            var pool = GameObject.Find("FxPool");
            Assert.IsNotNull(pool, "FxPool missing");
            int active = pool.transform.Cast<Transform>().Count(t => t.gameObject.activeSelf);
            Assert.Greater(active, 10, "prefab effects did not start");

            // Everything must clean itself up and be reusable.
            yield return new WaitForSeconds(7f);
            effects.CellMarked(0, 100, true, false);
            yield return new WaitForSeconds(0.2f);
            effects.Clear();
        }
    }
}
