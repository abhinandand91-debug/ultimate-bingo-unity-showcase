using Bingo.App;
using Bingo.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    public class LevelDefinitionTests
    {
        [Test]
        public void Stars_NoneWhenFailed_OneForObjective_MoreForScore()
        {
            var level = new LevelDefinition { secondStarScore = 500, thirdStarScore = 1000 };
            Assert.AreEqual(0, level.StarsFor(false, 99999));
            Assert.AreEqual(1, level.StarsFor(true, 100));
            Assert.AreEqual(2, level.StarsFor(true, 500));
            Assert.AreEqual(3, level.StarsFor(true, 1000));
        }

        [Test]
        public void ObjectiveText_IsReadable()
        {
            Assert.AreEqual("Complete 1 line", ObjectiveText.Full(new LevelObjective(ObjectiveKind.Lines, 1)));
            Assert.AreEqual("Complete 3 lines", ObjectiveText.Full(new LevelObjective(ObjectiveKind.Lines, 3)));
            Assert.AreEqual("LINES 1/3", ObjectiveText.Progress(new LevelObjective(ObjectiveKind.Lines, 3), 1, 3));
            Assert.AreEqual("CORNERS 2/4", ObjectiveText.Progress(new LevelObjective(ObjectiveKind.Corners), 2, 4));
        }
    }
}
