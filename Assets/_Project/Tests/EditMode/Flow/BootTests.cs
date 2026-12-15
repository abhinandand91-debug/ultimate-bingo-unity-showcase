using System;
using Bingo.App;
using Bingo.App.Views;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class BootTests
    {
        sealed class FakeLoader : ISceneLoader
        {
            public float Progress { get; set; }
            public bool IsReady { get; set; }
            public string Preloaded;
            public bool Activated;
            public void Preload(string sceneName) => Preloaded = sceneName;
            public void Activate() => Activated = true;
        }

        sealed class FakeBootView : IBootView
        {
            public event Action PlayClicked;
            public event Action RetryClicked;
            public bool Ready;
            public string Error;
            public float Progress;
            public void SetProgress(float normalized, string label) => Progress = normalized;
            public void ShowReady() => Ready = true;
            public void ShowError(string message) => Error = message;
            public void HideError() => Error = null;
            public void Play() => PlayClicked?.Invoke();
            public void Retry() => RetryClicked?.Invoke();
        }

        static void Pump(BootController c, int n = 10) { for (int i = 0; i < n; i++) c.Tick(0.016f); }

        [Test]
        public void Sequence_RunsStepsInOrder_AndStopsOnFailure()
        {
            var log = "";
            bool fail = true;
            var seq = new BootSequence()
                .Add("a", () => log += "a")
                .Add("b", () => { if (fail) throw new InvalidOperationException("boom"); log += "b"; })
                .Add("c", () => log += "c");

            Assert.IsTrue(seq.Step());
            Assert.IsFalse(seq.Step());
            Assert.AreEqual("boom", seq.Error);
            Assert.AreEqual("a", log);

            fail = false;                       // retry resumes at the failed step, "a" is not repeated
            Assert.IsTrue(seq.Step());
            Assert.IsTrue(seq.Step());
            Assert.IsTrue(seq.IsComplete);
            Assert.AreEqual("abc", log);
        }

        [Test]
        public void Controller_WaitsForPlayerConsent_BeforeSwitchingScene()
        {
            var loader = new FakeLoader();
            var view = new FakeBootView();
            var c = new BootController(new BootSequence().Add("x", () => { }), loader, view, null, SceneNames.Gameplay);
            c.Start();

            Pump(c);
            Assert.AreEqual(SceneNames.Gameplay, loader.Preloaded);
            Assert.IsFalse(view.Ready, "must not be ready before the scene is loaded");

            loader.IsReady = true;
            Pump(c);
            Assert.IsTrue(view.Ready);
            Assert.IsFalse(loader.Activated, "scene must not switch without the player's consent");

            view.Play();
            Assert.IsTrue(loader.Activated);
            Assert.IsTrue(c.IsDone);
        }

        [Test]
        public void Controller_ShowsError_AndRetryContinues()
        {
            bool fail = true;
            var loader = new FakeLoader { IsReady = true };
            var view = new FakeBootView();
            var c = new BootController(new BootSequence().Add("x", () => { if (fail) throw new Exception("no disk"); }),
                loader, view, null, SceneNames.Gameplay);
            c.Start();

            Pump(c);
            Assert.IsTrue(c.HasFailed);
            Assert.AreEqual("no disk", view.Error);
            Assert.IsNull(loader.Preloaded);

            fail = false;
            view.Retry();
            Pump(c);
            Assert.IsNull(view.Error);
            Assert.AreEqual(SceneNames.Gameplay, loader.Preloaded);
        }

        [Test]
        public void Controller_WorksWithNoView_AndWithoutConsent()
        {
            var loader = new FakeLoader { IsReady = true };
            var c = new BootController(new BootSequence(), loader, null, null, SceneNames.Gameplay, requireConsent: false);
            c.Start();
            Assert.DoesNotThrow(() => Pump(c));
            Assert.IsTrue(loader.Activated);
        }

        [Test]
        public void PlayClickedBeforeReady_IsIgnored()
        {
            var loader = new FakeLoader();
            var view = new FakeBootView();
            var c = new BootController(new BootSequence().Add("x", () => { }), loader, view, null, SceneNames.Gameplay);
            c.Start();
            view.Play();
            Assert.IsFalse(loader.Activated);
        }
    
        [Test]
        public void Controller_KeepsTheLoadingScreenForTheMinimumTime()
        {
            var loader = new FakeLoader { IsReady = true, Progress = 1f };
            var view = new FakeBootView();
            var c = new BootController(new BootSequence().Add("x", () => { }), loader, view, null,
                SceneNames.Gameplay, requireConsent: false, minSeconds: 2f);
            c.Start();

            for (int i = 0; i < 100; i++) c.Tick(0.016f);   // ~1.6 s: everything is ready but too early
            Assert.IsFalse(loader.Activated);
            Assert.Less(view.Progress, 1f);

            for (int i = 0; i < 40; i++) c.Tick(0.016f);    // past 2 s
            Assert.IsTrue(loader.Activated);
        }
    }
}
