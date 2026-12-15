using System;
using System.Collections.Generic;

namespace Bingo.App
{
    /// <summary>
    /// Ordered start-up steps. A failing step stops the sequence with an error; <see cref="Step"/> again retries
    /// that same step, so "Retry" never repeats work that already succeeded.
    /// </summary>
    public sealed class BootSequence
    {
        readonly List<KeyValuePair<string, Action>> _steps = new List<KeyValuePair<string, Action>>();
        int _next;

        public string Error { get; private set; }
        public bool IsComplete => _next >= _steps.Count;
        public float Progress01 => _steps.Count == 0 ? 1f : (float)_next / _steps.Count;
        public string CurrentLabel => IsComplete ? "Ready" : _steps[_next].Key;

        public BootSequence Add(string label, Action run)
        {
            _steps.Add(new KeyValuePair<string, Action>(label, run));
            return this;
        }

        /// <returns>False if the step threw (see <see cref="Error"/>).</returns>
        public bool Step()
        {
            if (IsComplete) return true;
            Error = null;
            try
            {
                _steps[_next].Value();
            }
            catch (Exception e)
            {
                Error = e.Message;
                return false;
            }
            _next++;
            return true;
        }
    }
}
