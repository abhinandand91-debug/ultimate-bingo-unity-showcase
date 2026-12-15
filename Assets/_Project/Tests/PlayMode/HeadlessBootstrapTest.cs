using System.Collections;
using Bingo.Bootstrap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bingo.Tests
{
    /// <summary>The Gameplay composition root with nothing assigned (no views, no config, no audio, no dialogs) must still run.</summary>
    public class HeadlessBootstrapTest
    {
        [UnityTest]
        public IEnumerator GameplayInstaller_WithoutAnyUi_Runs_WithoutErrors()
        {
            // A scene opened on its own: no Boot, no shared services. Earlier tests may have run Boot, so put it back afterwards.
            var saved = Bingo.App.AppContext.Save();
            Bingo.App.AppContext.Reset();
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("no GameConfig available"));
            var go = new GameObject("HeadlessBootstrap");
            go.AddComponent<GameplayInstaller>();
            yield return new WaitForSeconds(0.5f);
            Object.Destroy(go);
            yield return null;
            Bingo.App.AppContext.Restore(saved);
        }
    }
}
