#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using Bingo.App;

namespace Bingo.Tests
{
    /// <summary>
    /// Some tests flip game-config switches (continuous play, round length). The config is a project asset, so whatever the
    /// tests changed is put back when the whole PlayMode run ends, and can never be saved by accident.
    /// </summary>
    [SetUpFixture]
    public class PlayModeConfigGuard
    {
        const string ConfigPath = "Assets/_Project/Data/GameConfig.asset";
        bool _continuous;
        float _roundSeconds;

        public static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);

        [OneTimeSetUp]
        public void Remember()
        {
            var config = Config;
            _continuous = config.continuousPlay;
            _roundSeconds = config.roundSeconds;
        }

        [OneTimeTearDown]
        public void Restore()
        {
            var config = Config;
            config.continuousPlay = _continuous;
            config.roundSeconds = _roundSeconds;
        }
    }
}
#endif
