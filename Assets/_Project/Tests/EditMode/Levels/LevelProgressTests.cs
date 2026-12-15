using Bingo.Infrastructure;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    public class LevelProgressTests
    {
        PlayerPrefsProgressService _progress;

        [SetUp]
        public void SetUp()
        {
            _progress = new PlayerPrefsProgressService("bingo.test." + System.Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown() => _progress.Wipe();

        [Test]
        public void OnlyTheFirstLevelIsUnlockedAtFirst() => Assert.AreEqual(1, _progress.UnlockedLevelCount);

        [Test]
        public void WinningALevel_UnlocksTheNext_AndKeepsTheBestStars()
        {
            _progress.RecordLevel(0, 2);
            Assert.AreEqual(2, _progress.UnlockedLevelCount);
            Assert.AreEqual(2, _progress.StarsFor(0));

            _progress.RecordLevel(0, 1);                 // a worse replay must not lower the stars
            Assert.AreEqual(2, _progress.StarsFor(0));
            _progress.RecordLevel(0, 3);
            Assert.AreEqual(3, _progress.StarsFor(0));
            Assert.AreEqual(2, _progress.UnlockedLevelCount, "replaying must not unlock further");
        }

        [Test]
        public void ALostLevel_ChangesNothing()
        {
            _progress.RecordLevel(0, 0);
            Assert.AreEqual(1, _progress.UnlockedLevelCount);
            Assert.AreEqual(0, _progress.StarsFor(0));
        }
    }
}
