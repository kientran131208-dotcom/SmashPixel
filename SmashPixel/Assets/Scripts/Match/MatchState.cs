using System;
using UnityEngine;

namespace SmashPixel
{
    public enum MatchPhase { Preview, Playing, Results }

    public sealed class MatchState : MonoBehaviour
    {
        [field: SerializeField] public MatchPhase Phase { get; private set; } = MatchPhase.Preview;
        public event Action<MatchPhase> Changed;

        public bool StartMatch()
        {
            if (Phase != MatchPhase.Preview) return false;
            Change(MatchPhase.Playing);
            return true;
        }

        public bool EndMatch()
        {
            if (Phase != MatchPhase.Playing) return false;
            Change(MatchPhase.Results);
            return true;
        }

        public void ResetToPreview() => Change(MatchPhase.Preview);
        private void Change(MatchPhase phase)
        {
            if (phase == Phase) return;
            Phase = phase;
            Changed?.Invoke(phase);
        }
    }
}
