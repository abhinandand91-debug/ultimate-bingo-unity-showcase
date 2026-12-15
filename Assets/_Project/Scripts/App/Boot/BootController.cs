using Bingo.App.Views;

namespace Bingo.App
{
    /// <summary>
    /// Drives the Boot scene: runs the start-up steps, preloads the gameplay scene in the background, then waits
    /// for the player to press Play before switching. Plain C#; the Boot view is optional (null object).
    /// </summary>
    public sealed class BootController : ITickable
    {
        enum Phase { Idle, Steps, Failed, Preloading, Ready, Done }

        readonly BootSequence _sequence;
        readonly ISceneLoader _loader;
        readonly IBootView _view;
        readonly IAudioService _audio;
        readonly string _targetScene;
        readonly bool _requireConsent;
        readonly float _minSeconds;
        float _elapsed;
        Phase _phase;

        public bool IsDone => _phase == Phase.Done;
        public bool IsReady => _phase == Phase.Ready;
        public bool HasFailed => _phase == Phase.Failed;

        public BootController(BootSequence sequence, ISceneLoader loader, IBootView view, IAudioService audio,
            string targetScene, bool requireConsent = true, float minSeconds = 0f)
        {
            _sequence = sequence;
            _loader = loader;
            _view = view ?? new NullBootView();
            _audio = audio ?? new NullAudioService();
            _targetScene = targetScene;
            _requireConsent = requireConsent;
            _minSeconds = minSeconds;
        }

        public void Start()
        {
            _view.PlayClicked += OnPlay;
            _view.RetryClicked += OnRetry;
            _view.SetProgress(0f, _sequence.CurrentLabel);
            _phase = Phase.Steps;
        }

        public void Stop()
        {
            _view.PlayClicked -= OnPlay;
            _view.RetryClicked -= OnRetry;
        }

        public void Tick(float deltaTime)
        {
            if (_phase == Phase.Steps || _phase == Phase.Preloading) _elapsed += deltaTime;
            float timeShown = _minSeconds <= 0f ? 1f : System.Math.Min(1f, _elapsed / _minSeconds);

            switch (_phase)
            {
                case Phase.Steps:
                    if (!_sequence.Step())
                    {
                        _phase = Phase.Failed;
                        _view.ShowError(_sequence.Error);
                        return;
                    }
                    _view.SetProgress(System.Math.Min(_sequence.Progress01 * 0.5f, timeShown), _sequence.CurrentLabel);
                    if (_sequence.IsComplete)
                    {
                        _loader.Preload(_targetScene);
                        _phase = Phase.Preloading;
                    }
                    break;

                case Phase.Preloading:
                    // The bar never runs ahead of the minimum display time, so a fast load still reads as loading.
                    _view.SetProgress(System.Math.Min(0.5f + 0.5f * _loader.Progress, timeShown), "Loading");
                    if (!_loader.IsReady || timeShown < 1f) return;
                    _view.SetProgress(1f, "Ready");
                    if (_requireConsent)
                    {
                        _phase = Phase.Ready;
                        _view.ShowReady();
                    }
                    else Enter();
                    break;
            }
        }

        void OnRetry()
        {
            if (_phase != Phase.Failed) return;
            _view.HideError();
            _phase = Phase.Steps;
        }

        void OnPlay()
        {
            if (_phase != Phase.Ready) return;
            _audio.Play(SfxId.ButtonClick);
            Enter();
        }

        void Enter()
        {
            _phase = Phase.Done;
            _loader.Activate();
        }
    }
}
