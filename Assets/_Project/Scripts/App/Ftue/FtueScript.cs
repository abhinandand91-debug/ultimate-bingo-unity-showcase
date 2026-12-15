using System.Collections.Generic;
using Bingo.Core;

namespace Bingo.App
{
    /// <summary>
    /// The tutorial, written as a plain list of steps. Read it top to bottom: each entry is one thing the player sees.
    /// To change the lessons, edit this list (the card and ball order they rely on are in <see cref="FtueScenario"/>).
    /// </summary>
    public static class FtueScript
    {
        public static IReadOnlyList<FtueStep> Standard() => new List<FtueStep>
        {
            // ── The basics ───────────────────────────────────────────────
            new FtueStep
            {
                Title = "Welcome to Bingo!",
                Body = "Balls are called one at a time. Find each number on your card and tap it fast. Reach the goal before the clock runs out!"
            },
            new FtueStep
            {
                Title = "Your goal", Target = FtueTarget.Objective,
                Body = "Every level has a goal. This one reads LINE 0/1: complete 1 line. A line is any row, column or diagonal of 5 marked cells."
            },
            new FtueStep
            {
                Title = "Clock and score", Target = FtueTarget.HudTop,
                Body = "The clock (top left) counts down: reach your goal before it hits zero. Your score is in the middle. The purple button pauses the game."
            },
            new FtueStep
            {
                Title = "Your card", Target = FtueTarget.Board,
                Body = "Each letter has its own numbers: B 1-15, I 16-30, N 31-45, G 46-60, O 61-75. The green star is FREE: it counts as marked."
            },
            new FtueStep
            {
                Title = "The live ball", Target = FtueTarget.LiveBall,
                Body = "The big ball is the number being called right now. The ring around it is its countdown. Tap that number on your card before the ring empties for the most points."
            },

            // ── First taps ───────────────────────────────────────────────
            new FtueStep
            {
                Title = "Try it: tap 37", Target = FtueTarget.Cell, TargetNumber = 37,
                Body = "Find 37 on your card and tap it.",
                Advance = FtueAdvance.MarkNumber, Number = 37
            },
            new FtueStep
            {
                Title = "Nice!",
                Body = "Quick taps score more. Marking an older number still works but pays less. Careful: tapping a number that has NOT been called costs points and breaks your streak."
            },
            new FtueStep { Body = "Waiting for the next ball...", Advance = FtueAdvance.WaitForBall, Number = 12 },
            new FtueStep
            {
                Title = "Not on your card", Target = FtueTarget.LiveBall,
                Body = "12 is not on your card, so just let it pass. Not every ball helps you. The ring runs out and the next ball comes."
            },
            new FtueStep { Body = "Waiting for the next ball...", Advance = FtueAdvance.WaitForBall, Number = 36 },
            new FtueStep
            {
                Title = "Tap 36", Target = FtueTarget.Cell, TargetNumber = 36,
                Body = "This one is on your card. Tap it while it is live.",
                Advance = FtueAdvance.MarkNumber, Number = 36
            },
            new FtueStep
            {
                Title = "Streak and combo", Target = FtueTarget.Combo,
                Body = "Every live tap in a row grows your streak (x2, x3, ...) and your points per tap. Missing a ball or tapping a wrong number resets it."
            },
            new FtueStep { Body = "Waiting for the next ball...", Advance = FtueAdvance.WaitForBall, Number = 31 },
            new FtueStep
            {
                Title = "Tap 31", Target = FtueTarget.Cell, TargetNumber = 31,
                Body = "Another one for your card. Tap it!",
                Advance = FtueAdvance.MarkNumber, Number = 31
            },
            new FtueStep
            {
                Title = "One number away!", Target = FtueTarget.Cell, TargetNumber = 32,
                Body = "See the glowing cell? Column N now needs just one more number: 32. A glowing cell is one number from completing a line. When the live ball glows orange, that is the number you need!"
            },

            // ── Power-ups ────────────────────────────────────────────────
            new FtueStep
            {
                Title = "Power-ups", Target = FtueTarget.PowerUpBar,
                Body = "These buttons are power-ups. The badge shows how many charges you own and each use spends one. Clear levels to earn more, and pick which ones to bring on the screen before each level."
            },
            new FtueStep
            {
                Title = "Help with marking",
                Body = "Page 1 of 3",
                ListedPowerUps = new[] { PowerUpId.AutoMark, PowerUpId.FreeDaub, PowerUpId.GoldenBall }
            },
            new FtueStep
            {
                Title = "Time and safety",
                Body = "Page 2 of 3",
                ListedPowerUps = new[] { PowerUpId.Freeze, PowerUpId.ExtraTime, PowerUpId.Shield }
            },
            new FtueStep
            {
                Title = "Score and information",
                Body = "Page 3 of 3",
                ListedPowerUps = new[] { PowerUpId.Multiplier, PowerUpId.Compass, PowerUpId.RevealNext }
            },
            new FtueStep
            {
                Title = "Try Freeze", Target = FtueTarget.PowerUpButton, TargetPowerUp = PowerUpId.Freeze,
                Body = "Tap the snowflake. Freeze stops the ball countdown, so you get extra time to tap.",
                Advance = FtueAdvance.UsePowerUp, PowerUp = PowerUpId.Freeze
            },
            new FtueStep { Body = "Frozen! Watch the ring: it stands still.", Advance = FtueAdvance.WaitSeconds, Seconds = 3f },

            // ── Finishing the line ───────────────────────────────────────
            new FtueStep
            {
                Title = "Finish the line",
                Body = "Ball 32 is coming next. When it is called, tap 32 on your card to complete column N."
            },
            new FtueStep { Body = "Waiting for ball 32...", Advance = FtueAdvance.WaitForBall, Number = 32 },
            new FtueStep
            {
                Title = "Tap 32!", Target = FtueTarget.Cell, TargetNumber = 32,
                Body = "That is the one!",
                Advance = FtueAdvance.MarkNumber, Number = 32
            },
            new FtueStep
            {
                Title = "Line complete!",
                Body = "Level clear! Clearing a level earns 1-3 stars and a free power-up. New levels unlock as you win: corners, X shapes and even a full blackout. Good luck!",
                ContinueLabel = "LET'S PLAY"
            }
        };
    }
}
