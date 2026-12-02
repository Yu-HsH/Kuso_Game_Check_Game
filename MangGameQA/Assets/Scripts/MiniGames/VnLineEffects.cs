using UnityEngine;

namespace MangGameQA.Platformer
{
    internal enum OriyuExpression { Normal, BrightSmile, Surprised, Awkward, Shy, MemoryBlank }
    internal enum OriyuReaction { None, BounceBright, SurprisePop, AwkwardWiggle, ShyTilt }
    internal enum VnLineTransition { None, PortraitEntrance, PhotoPop, PhotoFade }

    internal readonly struct VnLineCue
    {
        public readonly OriyuExpression Expression;
        public readonly OriyuReaction Reaction;
        public readonly VnLineTransition Transition;

        private VnLineCue(OriyuExpression expression, OriyuReaction reaction = OriyuReaction.None,
            VnLineTransition transition = VnLineTransition.None)
            => (Expression, Reaction, Transition) = (expression, reaction, transition);

        public static VnLineCue For(string lineId, bool memoryBlank, bool normalAcceptance)
        {
            if (memoryBlank)
                return new VnLineCue(OriyuExpression.MemoryBlank);
            if (normalAcceptance)
                return new VnLineCue(OriyuExpression.BrightSmile, OriyuReaction.BounceBright);

            return lineId switch
            {
                "VN-P00-03" => new VnLineCue(OriyuExpression.Normal, transition: VnLineTransition.PortraitEntrance),
                "VN-P01-01" => new VnLineCue(OriyuExpression.BrightSmile, OriyuReaction.BounceBright),
                "VN-P01-05" or "VN-P02-04" or "VN-P03-02" => new VnLineCue(OriyuExpression.BrightSmile),
                "VN-P03-05" => new VnLineCue(OriyuExpression.Surprised, OriyuReaction.SurprisePop, VnLineTransition.PhotoPop),
                "VN-P03-06" => new VnLineCue(OriyuExpression.Awkward, OriyuReaction.AwkwardWiggle),
                "VN-P03-08" => new VnLineCue(OriyuExpression.BrightSmile, transition: VnLineTransition.PhotoFade),
                "VN-P04-03" => new VnLineCue(OriyuExpression.Shy, OriyuReaction.ShyTilt),
                "VN-P04-05" => new VnLineCue(OriyuExpression.Shy),
                _ => default
            };
        }
    }

    // Art's REACTION_CURVES.json uses 1080p positions measured from the top left.
    internal sealed class OriyuPortraitMotion
    {
        private const float CanvasScale = 900f / 1080f;
        private static readonly Key Neutral = new Key(0f, 0f, 0f, 1f, 0f);
        private static readonly Key[] Bounce =
        {
            Neutral, new Key(0.055f, 0f, -10f, 1.02f, 0f), new Key(0.11f, 0f, -7f, 1.016f, 0f),
            new Key(0.18f, 0f, 2f, 0.995f, 0f), new Key(0.24f, 0f, 0f, 1f, 0f)
        };
        private static readonly Key[] Surprise =
        {
            Neutral, new Key(0.055f, -4f, -4f, 1.032f, -0.6f), new Key(0.12f, 2f, -2f, 1.018f, 0.4f),
            new Key(0.19f, 0f, 0f, 1f, 0f), new Key(0.24f, 0f, 0f, 1f, 0f)
        };
        private static readonly Key[] Awkward =
        {
            Neutral, new Key(0.06f, -7f, 0f, 1f, -1.1f), new Key(0.12f, 6f, 0f, 1f, 1f),
            new Key(0.18f, -4f, 0f, 1f, -0.65f), new Key(0.24f, 2f, 0f, 1f, 0.4f),
            new Key(0.30f, 0f, 0f, 1f, 0f)
        };
        private static readonly Key[] Shy =
        {
            Neutral, new Key(0.08f, 0f, 3f, 1f, -0.95f), new Key(0.16f, 0f, 5f, 1f, -1.8f),
            new Key(0.26f, 0f, 4f, 1f, -1.4f), new Key(0.38f, 0f, 0f, 1f, 0f)
        };

        private readonly RectTransform target;
        private Key[] keys;
        private float elapsed;

        public OriyuPortraitMotion(RectTransform target) => this.target = target;

        public void Play(OriyuReaction reaction)
        {
            Reset();
            keys = reaction switch
            {
                OriyuReaction.BounceBright => Bounce,
                OriyuReaction.SurprisePop => Surprise,
                OriyuReaction.AwkwardWiggle => Awkward,
                OriyuReaction.ShyTilt => Shy,
                _ => null
            };
        }

        public void Tick(float delta)
        {
            if (keys == null)
                return;
            elapsed += delta;
            if (elapsed >= keys[^1].Time)
            {
                Reset();
                return;
            }

            int next = 1;
            while (keys[next].Time < elapsed)
                next++;
            Key start = keys[next - 1];
            Key end = keys[next];
            float blend = Mathf.InverseLerp(start.Time, end.Time, elapsed);
            target.anchoredPosition = Vector2.Lerp(start.Offset, end.Offset, blend);
            target.localScale = Vector3.one * Mathf.Lerp(start.Scale, end.Scale, blend);
            target.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(start.Angle, end.Angle, blend));
        }

        public void Reset()
        {
            keys = null;
            elapsed = 0f;
            target.anchoredPosition = Vector2.zero;
            target.localScale = Vector3.one;
            target.localRotation = Quaternion.identity;
        }

        private readonly struct Key
        {
            public readonly float Time;
            public readonly Vector2 Offset;
            public readonly float Scale;
            public readonly float Angle;

            public Key(float time, float x, float y, float scale, float angle)
                => (Time, Offset, Scale, Angle) = (time, new Vector2(x, -y) * CanvasScale, scale, angle);
        }
    }
}
