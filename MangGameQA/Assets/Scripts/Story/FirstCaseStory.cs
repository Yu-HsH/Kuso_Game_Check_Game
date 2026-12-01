using System;
using System.Collections.Generic;
using MangGameQA.Platformer;
using UnityEngine;

namespace MangGameQA.Story
{
    internal enum FirstCaseOutcome { Success, None, Wrong }

    [Serializable]
    internal sealed class FirstCaseStory
    {
        [Serializable]
        internal sealed class Line
        {
            public string speaker;
            public string text;
            public string thought;
        }

        public Line[] arrival;
        public Line[] briefing;
        public Line[] success;
        public Line[] none;
        public Line[] wrong;

        public Line[] Reaction(FirstCaseOutcome outcome)
        {
            return outcome switch
            {
                FirstCaseOutcome.Success => success,
                FirstCaseOutcome.None => none,
                FirstCaseOutcome.Wrong => wrong,
                _ => throw new ArgumentOutOfRangeException(nameof(outcome))
            };
        }
    }

    internal static class FirstCaseEvidence
    {
        public static FirstCaseOutcome Evaluate(IReadOnlyList<M1EvidenceAlbum.Moment> photos)
        {
            if (photos.Count == 0)
                return FirstCaseOutcome.None;

            foreach (var photo in photos)
            {
                // Match evidence of acceleration in the captured frame. No scoring or look-back window.
                float speed = Mathf.Abs(photo.HorizontalSpeed);
                if (photo.RespawnTick >= 0 && photo.CaptureTick >= photo.RespawnTick &&
                    photo.SpeedMultiplier > 1 && speed > M1Run.BaseSpeed &&
                    !Mathf.Approximately(speed, M1Run.BaseSpeed))
                    return FirstCaseOutcome.Success;
            }

            return FirstCaseOutcome.Wrong;
        }
    }
}
