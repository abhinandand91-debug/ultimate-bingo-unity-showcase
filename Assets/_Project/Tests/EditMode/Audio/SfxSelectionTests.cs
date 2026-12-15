using Bingo.App;
using Bingo.Infrastructure;
using UnityEngine;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class SfxSelectionTests
    {
        static AudioLibrary.Entry Entry(string name, bool layered = false)
        {
            var clip = AudioClip.Create(name, 100, 1, 44100, false);
            return new AudioLibrary.Entry { id = SfxId.ButtonClick, clip = clip, volume = 1f, layered = layered };
        }

        [Test]
        public void SingleEntry_AlwaysPlays()
        {
            var picked = SfxSelection.Pick(new[] { Entry("a") }, n => 0);
            Assert.AreEqual(1, picked.Count);
        }

        [Test]
        public void Alternatives_PickExactlyOne_ChosenByTheRandomFunction()
        {
            var entries = new[] { Entry("a"), Entry("b"), Entry("c") };

            Assert.AreEqual("a", SfxSelection.Pick(entries, n => 0)[0].clip.name);
            Assert.AreEqual("c", SfxSelection.Pick(entries, n => n - 1)[0].clip.name);
            Assert.AreEqual(1, SfxSelection.Pick(entries, n => 1).Count);
        }

        [Test]
        public void LayeredEntries_AlwaysPlay_AlongsideOneAlternative()
        {
            var entries = new[] { Entry("main"), Entry("alt"), Entry("layer", layered: true) };

            var picked = SfxSelection.Pick(entries, n => 0);
            Assert.AreEqual(2, picked.Count);
            CollectionAssert.AreEquivalent(new[] { "layer", "main" }, new[] { picked[0].clip.name, picked[1].clip.name });
        }

        [Test]
        public void OnlyLayered_PlaysAllOfThem()
        {
            var picked = SfxSelection.Pick(new[] { Entry("x", true), Entry("y", true) }, n => 0);
            Assert.AreEqual(2, picked.Count);
        }

        [Test]
        public void MissingClips_AreSkipped()
        {
            var missing = new AudioLibrary.Entry { id = SfxId.ButtonClick, clip = null, volume = 1f };
            Assert.IsEmpty(SfxSelection.Pick(new[] { missing }, n => 0));
        }
    }
}
