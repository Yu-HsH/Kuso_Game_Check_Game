using System;

namespace MangGameQA.Platformer
{
    internal enum RunPhase { Playing, Respawning, GameOver, Cleared }

    // Runs at a fixed step so controls, impacts and the bug rule are testable without rendering.
    internal sealed class M1Run
    {
        public const int StartingLives = 3;
        public const float StepSeconds = 0.02f;
        public const float BaseSpeed = 3.5f;
        public const float HalfWidth = 0.4f;
        public const float Height = 1f;
        public const float EnemyHalfWidth = 0.24f;
        public const float EnemyHeight = 0.76f;

        // Tuned with the 20 ms step for a 2.62 u rise and 0.68 s on level ground.
        private const float JumpSpeed = 16.1f;
        private const float Gravity = 46.6f;
        private const float FallingDeathY = -4f;
        private const float EnemySpeed = 1.2f;
        private const float ChaseRange = 12f;
        private const float GroundTolerance = 0.001f;
        private const int RespawnDelayTicks = 30;
        public const float RespawnDelaySeconds = RespawnDelayTicks * StepSeconds;

        private readonly bool accelerationBug;
        private readonly float[] enemyPositions = new float[M1Course.Enemies.Length];
        private readonly bool[] collected = new bool[M1Course.Coins.Length];
        private int respawnTicks;

        public M1Run(bool accelerationBug)
        {
            this.accelerationBug = accelerationBug;
            Restart();
        }

        public RunPhase Phase { get; private set; }
        public int Lives { get; private set; }
        public int Respawns { get; private set; }
        public int ElapsedTicks { get; private set; }
        public int LastRespawnTick { get; private set; }
        public int Attempt { get; private set; }
        public int CoinCount { get; private set; }
        public float X { get; private set; }
        public float Y { get; private set; }
        public float VerticalSpeed { get; private set; }
        public float HorizontalSpeed { get; private set; }
        public bool Grounded { get; private set; }
        public int SpeedMultiplier => accelerationBug ? 1 + 2 * Respawns : 1;
        public int GhostCount => accelerationBug && Phase == RunPhase.Playing
            ? Respawns == 2 ? 5 : 2 * Respawns
            : 0;

        public float EnemyX(int index) => enemyPositions[index];
        public bool HasCoin(int index) => collected[index];

        public void Restart()
        {
            Attempt++;
            Lives = StartingLives;
            Respawns = 0;
            ElapsedTicks = 0;
            LastRespawnTick = -1;
            CoinCount = 0;
            Array.Clear(collected, 0, collected.Length);
            for (int i = 0; i < enemyPositions.Length; i++)
                enemyPositions[i] = M1Course.Enemies[i].X;

            Spawn();
        }

        private void Spawn()
        {
            X = M1Course.StartX;
            Y = 0f;
            HorizontalSpeed = 0f;
            VerticalSpeed = 0f;
            Grounded = true;
            Phase = RunPhase.Playing;
        }

        public void Step(int direction, bool jump)
        {
            if (Phase == RunPhase.GameOver || Phase == RunPhase.Cleared)
                return;

            ElapsedTicks++;
            if (Phase == RunPhase.Respawning)
            {
                if (--respawnTicks == 0)
                {
                    Respawns++;
                    LastRespawnTick = ElapsedTicks;
                    Spawn();
                }

                return;
            }

            float fromX = X;
            float fromY = Y;
            if (jump && Grounded)
                VerticalSpeed = JumpSpeed;

            MoveHorizontally(Math.Sign(direction) * BaseSpeed * SpeedMultiplier * StepSeconds);
            MoveVertically();
            HorizontalSpeed = (X - fromX) / StepSeconds;

            if (TouchedEnemy(fromX, fromY) || Y <= FallingDeathY)
            {
                Lives--;
                HorizontalSpeed = 0f;
                VerticalSpeed = 0f;
                respawnTicks = RespawnDelayTicks;
                Phase = Lives == 0 ? RunPhase.GameOver : RunPhase.Respawning;
                return;
            }

            for (int i = 0; i < collected.Length; i++)
            {
                var coin = M1Course.Coins[i];
                if (collected[i] || !SweptOverlap(fromX, fromY, X, Y,
                    coin.X - 0.23f, coin.X + 0.23f, coin.Y - 0.23f, coin.Y + 0.23f))
                    continue;

                collected[i] = true;
                CoinCount++;
            }

            if (SweptOverlap(fromX, fromY, X, Y, M1Course.GateStart, M1Course.Length, 0, M1Course.GateHeight))
            {
                Phase = RunPhase.Cleared;
                HorizontalSpeed = 0f;
            }
        }

        private void MoveHorizontally(float distance)
        {
            float target = Math.Max(HalfWidth, Math.Min(M1Course.Length - HalfWidth, X + distance));
            foreach (var rectangle in M1Course.Solids)
            {
                if (Y >= rectangle.Top - GroundTolerance || Y + Height <= rectangle.Bottom)
                    continue;

                if (distance > 0f && X + HalfWidth <= rectangle.Left + GroundTolerance)
                    target = Math.Min(target, rectangle.Left - HalfWidth);
                if (distance < 0f && X - HalfWidth >= rectangle.Right - GroundTolerance)
                    target = Math.Max(target, rectangle.Right + HalfWidth);
            }

            X = target;
        }

        private void MoveVertically()
        {
            VerticalSpeed -= Gravity * StepSeconds;
            float target = Y + VerticalSpeed * StepSeconds;
            Grounded = false;
            if (VerticalSpeed <= 0f)
            {
                foreach (var rectangle in M1Course.Solids)
                {
                    if (X + HalfWidth <= rectangle.Left || X - HalfWidth >= rectangle.Right ||
                        Y < rectangle.Top - GroundTolerance || target > rectangle.Top)
                        continue;

                    target = rectangle.Top;
                    Grounded = true;
                }
            }

            Y = target;
            if (Grounded)
                VerticalSpeed = 0f;
        }

        private bool TouchedEnemy(float fromX, float fromY)
        {
            for (int i = 0; i < enemyPositions.Length; i++)
            {
                float enemyBefore = enemyPositions[i];
                var zone = M1Course.Enemies[i];
                float distance = X - enemyBefore;
                if (Math.Abs(distance) <= ChaseRange && Y >= -0.1f && Y <= 0.18f)
                {
                    float advance = Math.Sign(distance) * Math.Min(Math.Abs(distance), EnemySpeed * StepSeconds);
                    enemyPositions[i] = Math.Max(zone.MinX, Math.Min(zone.MaxX, enemyBefore + advance));
                }

                // Sweep in the moving enemy's coordinate frame so running fast cannot skip contact.
                if (SweptOverlap(fromX - enemyBefore, fromY, X - enemyPositions[i], Y,
                    -EnemyHalfWidth, EnemyHalfWidth, 0f, EnemyHeight))
                    return true;
            }

            return false;
        }

        private static bool SweptOverlap(float startX, float startY, float endX, float endY,
            float left, float right, float bottom, float top)
        {
            float enter = 0f;
            float exit = 1f;
            return ClipAxis(startX, endX, left - HalfWidth, right + HalfWidth, ref enter, ref exit)
                && ClipAxis(startY, endY, bottom - Height, top, ref enter, ref exit);
        }

        private static bool ClipAxis(float start, float end, float min, float max, ref float enter, ref float exit)
        {
            float distance = end - start;
            if (distance == 0f)
                return start >= min && start <= max;

            float a = (min - start) / distance;
            float b = (max - start) / distance;
            enter = Math.Max(enter, Math.Min(a, b));
            exit = Math.Min(exit, Math.Max(a, b));
            return enter <= exit;
        }
    }
}
