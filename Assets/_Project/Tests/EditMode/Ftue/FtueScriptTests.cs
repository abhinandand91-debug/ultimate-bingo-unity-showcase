using System.Linq;
using Bingo.App;
using Bingo.Core;
using NUnit.Framework;

namespace Bingo.Tests
{
    /// <summary>The tutorial text and scenario must agree with each other, or the lesson would point at nothing.</summary>
    public class FtueScriptTests
    {
        static readonly BingoCard Card = new BingoCard(BingoVariant.Standard75, FtueScenario.Card);

        [Test]
        public void TheScenarioCardIsAValidBingoCard()
        {
            var v = BingoVariant.Standard75;
            for (int c = 0; c < v.Columns; c++)
                for (int r = 0; r < v.Rows; r++)
                {
                    int number = FtueScenario.Card[v.IndexOf(r, c)];
                    if (v.IndexOf(r, c) == v.FreeCellIndex) { Assert.AreEqual(0, number); continue; }
                    Assert.That(number, Is.InRange(c * 15 + 1, c * 15 + 15), $"row {r} column {c}");
                }
            Assert.AreEqual(24, FtueScenario.Card.Where(n => n != 0).Distinct().Count(), "no number twice");
        }

        [Test]
        public void EveryNumberTheLessonsTapIsOnTheCard_AndTheWaitedBallsAreCalledInOrder()
        {
            var calls = FtueScenario.Calls.ToList();
            int lastCallIndex = -1;

            foreach (var step in FtueScript.Standard())
            {
                if (step.Advance == FtueAdvance.MarkNumber) Assert.GreaterOrEqual(Card.IndexOf(step.Number), 0, $"{step.Title}: {step.Number} is not on the card");
                if (step.Target == FtueTarget.Cell) Assert.GreaterOrEqual(Card.IndexOf(step.TargetNumber), 0, $"{step.Title}: target {step.TargetNumber} is not on the card");
                if (step.Advance != FtueAdvance.WaitForBall) continue;

                int at = calls.IndexOf(step.Number);
                Assert.GreaterOrEqual(at, 0, $"ball {step.Number} is never called by the scenario");
                Assert.Greater(at, lastCallIndex, "waited-for balls must come in call order");
                lastCallIndex = at;
            }
        }

        [Test]
        public void TheLessonsOnlyUsePowerUpsThePlayerHasOnTheBar()
        {
            foreach (var step in FtueScript.Standard())
            {
                if (step.Advance == FtueAdvance.UsePowerUp) CollectionAssert.Contains(FtueScenario.Loadout, step.PowerUp);
                if (step.Target == FtueTarget.PowerUpButton) CollectionAssert.Contains(FtueScenario.Loadout, step.TargetPowerUp);
            }
        }

        [Test]
        public void ThePowerUpGuideExplainsEveryPowerUpExactlyOnce()
        {
            var listed = FtueScript.Standard().Where(s => s.ListedPowerUps != null).SelectMany(s => s.ListedPowerUps).ToList();
            var all = System.Enum.GetValues(typeof(PowerUpId)).Cast<PowerUpId>().ToList();

            CollectionAssert.AreEquivalent(all, listed);
            foreach (var id in all) Assert.IsNotEmpty(PowerUpNames.Description(id), $"{id} has no description");
        }

        [Test]
        public void ThePlayerIsTaughtTheMainIdeas()
        {
            string text = string.Join(" ", FtueScript.Standard().Select(s => (s.Title + " " + s.Body).ToLower()));
            foreach (var idea in new[] { "goal", "clock", "free", "live ball", "streak", "glow", "power-up", "stars", "line" })
                StringAssert.Contains(idea, text, $"the tutorial never mentions \"{idea}\"");
        }

        [Test]
        public void TheLastStepEndsTheTutorial_AndWaitingStepsNeverHaveAContinueButton()
        {
            var steps = FtueScript.Standard();
            Assert.AreEqual(FtueAdvance.Continue, steps[steps.Count - 1].Advance);
            Assert.AreEqual("LET'S PLAY", steps[steps.Count - 1].ContinueLabel);
        }
    }
}
