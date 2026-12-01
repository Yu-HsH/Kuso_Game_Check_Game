using System;
using MangGameQA.Platformer;

void Check(bool condition, string name)
{
    if (!condition)
        throw new InvalidOperationException(name);
}

void AdvanceUntil(M1Run run, Func<bool> stop, int limit, int direction)
{
    for (int i = 0; i < limit && !stop(); i++)
        run.Step(direction, false);
    Check(stop(), $"Timed out at x={run.X:F2} in {run.Phase}");
}

void DriveCourse(M1Run run, bool jumpFirstPit = true)
{
    float[] edges = jumpFirstPit ? new[] { 23f, 78f, 85f, 96f, 141f } : new[] { 23f };
    for (int i = 0; i < 4000 && run.Phase == RunPhase.Playing; i++)
    {
        bool jump = false;
        if (run.Grounded)
        {
            float pace = M1Run.BaseSpeed * run.SpeedMultiplier;
            for (int enemy = 0; enemy < M1Course.Enemies.Length; enemy++)
            {
                float distance = run.EnemyX(enemy) - run.X;
                jump |= distance > 0f && distance <= pace * 0.33f + 0.04f;
            }

            foreach (float edge in edges)
                jump |= run.X >= edge - (0.35f + pace * 0.02f) && run.X < edge;
        }

        run.Step(1, jump);
    }

    RunPhase expected = jumpFirstPit ? RunPhase.Cleared : RunPhase.Respawning;
    Check(run.Phase == expected, $"Route stopped at x={run.X:F2}, y={run.Y:F2}, {run.Phase}");
}

void HitRedEnemy(M1Run run)
{
    for (int i = 0; i < 800 && run.Phase == RunPhase.Playing; i++)
    {
        bool jump = run.Grounded && run.X >= 23f - (0.35f + M1Run.BaseSpeed * run.SpeedMultiplier * 0.02f)
            && run.X < 23f;
        run.Step(1, jump);
    }

    Check(run.Phase == RunPhase.Respawning || run.Phase == RunPhase.GameOver, "Contact with the pursuing red enemy");
    Check(run.X >= 39f && run.X < 53f, "Enemy contact before the first pit");
}

var normal = new M1Run(false);
normal.Step(-1, false);
Check(normal.X < M1Course.StartX, "Left movement");
normal.Step(0, true);
float firstJump = normal.Y;
for (int i = 0; i < 50; i++)
    normal.Step(0, i == 2);
Check(firstJump > 0f && normal.Grounded && normal.Y == 0f, "Jump and landing");
normal.Restart();
DriveCourse(normal);
Check(normal.Lives == 3 && normal.SpeedMultiplier == 1 && normal.CoinCount > 0, "Deathless route");
Console.WriteLine($"PASS 1x deathless route, {normal.ElapsedTicks * M1Run.StepSeconds:F2} s of scripted input, {normal.CoinCount} coins");

var accelerated = new M1Run(true);
for (int death = 1; death <= 2; death++)
{
    HitRedEnemy(accelerated);
    Check(accelerated.Lives == 3 - death && accelerated.SpeedMultiplier == 2 * death - 1, "Speed only changes on respawn");
    AdvanceUntil(accelerated, () => accelerated.Phase == RunPhase.Playing, 31, 0);
    Check(accelerated.X == M1Course.StartX && accelerated.Y == 0f, "Respawn at safe start");
    Check(accelerated.SpeedMultiplier == 1 + 2 * death && accelerated.GhostCount == (death == 1 ? 2 : 5),
        "Approved speed and ghost count");
    accelerated.Step(1, false);
    Check(Math.Abs(accelerated.HorizontalSpeed - M1Run.BaseSpeed * accelerated.SpeedMultiplier) < 0.01f, "Measured horizontal speed");
}
DriveCourse(accelerated);
Check(accelerated.Lives == 1 && accelerated.SpeedMultiplier == 5, "5x course and gate");
Console.WriteLine("PASS 3x/5x actual displacement, 2/5 ghosts, 5x obstacle route and gate");

accelerated.Restart();
for (int death = 1; death <= 3; death++)
{
    HitRedEnemy(accelerated);
    if (death < 3)
        AdvanceUntil(accelerated, () => accelerated.Phase == RunPhase.Playing, 31, 0);
}
Check(accelerated.Phase == RunPhase.GameOver && accelerated.Lives == 0, "Third contact ends run");
float endedX = accelerated.X;
accelerated.Step(1, true);
Check(accelerated.X == endedX, "No movement after game over");
accelerated.Restart();
Check(accelerated.Lives == 3 && accelerated.X == 4f && accelerated.Respawns == 0 &&
    accelerated.GhostCount == 0 && accelerated.SpeedMultiplier == 1 && accelerated.CoinCount == 0 &&
    accelerated.EnemyX(0) == M1Course.Enemies[0].X, "Complete restart");
Console.WriteLine("PASS enemy contact at all speeds, third death, terminal input lock, and R reset");

var reference = new M1Run(false);
HitRedEnemy(reference);
AdvanceUntil(reference, () => reference.Phase == RunPhase.Playing, 31, 0);
Check(reference.SpeedMultiplier == 1 && reference.GhostCount == 0, "Bug-off baseline");
Console.WriteLine("PASS bug-off baseline after respawn");

var pitFall = new M1Run(true);
DriveCourse(pitFall, jumpFirstPit: false);
Check(pitFall.X > 78f && pitFall.X < 80f && pitFall.Y <= -4f && pitFall.Lives == 2,
    "A floor gap causes one death without crossing into the solid wall");
AdvanceUntil(pitFall, () => pitFall.Phase == RunPhase.Playing, 31, 0);
Check(pitFall.X == M1Course.StartX && pitFall.SpeedMultiplier == 3, "Pit death respawns at 3x");
Console.WriteLine("PASS first pit fall, no wall tunneling, and respawn");
