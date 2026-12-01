namespace MangGameQA.Platformer
{
    internal static class M1Course
    {
        public const float StartX = 4f;
        public const float Length = 180f;
        public const float GateStart = 174f;
        public const float GateHeight = 4f;
        private const float LedgeHeight = 1f;
        private const float CoinClearance = 0.7f;

        public static readonly Surface[] Solids =
        {
            new Surface(0f, 78f, 0f, -6f),
            new Surface(79.4f, 96f, 0f, -6f),
            new Surface(97.6f, 141f, 0f, -6f),
            new Surface(142.6f, Length, 0f, -6f),
            new Surface(23f, 27f, LedgeHeight, 0f),
            new Surface(85f, 90f, LedgeHeight, 0f)
        };

        public static readonly EnemyStart[] Enemies =
        {
            new EnemyStart(48f, 40f, 60f),
            new EnemyStart(125f, 115f, 135f)
        };

        public static readonly Coin[] Coins =
        {
            new Coin(12f), new Coin(26f, LedgeHeight + CoinClearance), new Coin(70f),
            new Coin(87f, LedgeHeight + CoinClearance), new Coin(107f), new Coin(135f),
            new Coin(155f), new Coin(167f)
        };

        public readonly struct Surface
        {
            public Surface(float left, float right, float top, float bottom)
                => (Left, Right, Top, Bottom) = (left, right, top, bottom);

            public float Left { get; }
            public float Right { get; }
            public float Top { get; }
            public float Bottom { get; }
        }

        public readonly struct EnemyStart
        {
            public EnemyStart(float x, float minX, float maxX)
                => (X, MinX, MaxX) = (x, minX, maxX);

            public float X { get; }
            public float MinX { get; }
            public float MaxX { get; }
        }

        public readonly struct Coin
        {
            public Coin(float x, float y = CoinClearance) => (X, Y) = (x, y);

            public float X { get; }
            public float Y { get; }
        }
    }
}
