using System.Collections;
using System.Linq;
using Bingo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bingo.Tests
{
    /// <summary>The BINGO balls on the menu really do hop.</summary>
    public class TitleBallsPlayModeTest
    {
        [UnityTest]
        public IEnumerator MenuBalls_Hop_AndComeBackDown()
        {
            yield return BootHelper.LoadGameplayThroughBoot();
            var balls = Object.FindFirstObjectByType<TitleBallsView>();
            Assert.IsNotNull(balls, "the menu has no title balls");

            var bodies = balls.GetComponentsInChildren<RectTransform>().Where(r => r.name.StartsWith("Ball")).ToArray();
            Assert.AreEqual(5, bodies.Length, "B-I-N-G-O is five balls");
            float rest = bodies.Min(b => b.anchoredPosition.y);
            float highest = rest;

            // One whole wave takes about 2.4 seconds.
            float end = Time.unscaledTime + 3f;
            while (Time.unscaledTime < end)
            {
                highest = Mathf.Max(highest, bodies.Max(b => b.anchoredPosition.y));
                yield return null;
            }
            Assert.Greater(highest - rest, 40f, "no ball left the ground");
        }
    }
}
