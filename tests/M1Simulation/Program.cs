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

void DriveCourse(M1Run run, bool jumpFirstPit = true, bool requireLedgeLandings = false)
{
    float[] edges = jumpFirstPit ? new[] { 23f, 78f, 85f, 96f, 141f } : new[] { 23f };
    var ledges = Array.FindAll(M1Course.Solids, surface => surface.Top > 0f);
    int landedLedges = 0;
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

        int direction = 1;
        if (requireLedgeLandings && landedLedges < ledges.Length)
        {
            var ledge = ledges[landedLedges];
            if (run.X >= ledge.Left && run.X < ledge.Right)
            {
                if (run.Grounded && run.Y > 0f)
                {
                    Check(Math.Abs(run.Y - 1f) < 0.001f, $"Ledge at x={ledge.Left:F1} must land at 1u");
                    landedLedges++;
                }
                else if (!run.Grounded && run.X >= ledge.Left + 1f)
                {
                    direction = 0;
                }
            }
        }

        run.Step(direction, jump);
    }

    RunPhase expected = jumpFirstPit ? RunPhase.Cleared : RunPhase.Respawning;
    Check(run.Phase == expected, $"Route stopped at x={run.X:F2}, y={run.Y:F2}, {run.Phase}");
    if (requireLedgeLandings)
        Check(landedLedges == 2, $"Landed on {landedLedges} ledges at {run.SpeedMultiplier}x");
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

void VerifyFlatJump(M1Run run)
{
    float startX = run.X;
    int tick = run.ElapsedTicks;
    run.Step(1, true);
    float peak = run.Y;
    while (!run.Grounded && run.ElapsedTicks - tick < 60)
    {
        run.Step(1, run.ElapsedTicks - tick == 3);
        peak = Math.Max(peak, run.Y);
    }

    float airtime = (run.ElapsedTicks - tick) * M1Run.StepSeconds;
    float travel = run.X - startX;
    Console.WriteLine($"{run.SpeedMultiplier}x jump: {peak:F4}u peak, {airtime:F2}s airtime, {travel:F2}u travel");
    Check(run.Grounded && run.Y == 0f && Math.Abs(peak - 2.62f) < 0.03f, "Flat jump apex and landing");
    Check(Math.Abs(airtime - 0.68f) < 0.001f, "Flat jump airtime");
    Check(Math.Abs(travel - 3.5f * run.SpeedMultiplier * 0.68f) < 0.005f, "Flat jump horizontal distance");
}

var normal = new M1Run(false);
normal.Step(-1, false);
Check(normal.X < M1Course.StartX, "Left movement");
VerifyFlatJump(normal);
normal.Restart();
DriveCourse(normal);
Check(normal.Lives == 3 && normal.SpeedMultiplier == 1 && normal.CoinCount > 0, "Deathless route");
Console.WriteLine($"PASS 1x deathless route, {normal.ElapsedTicks * M1Run.StepSeconds:F2} s of scripted input, {normal.CoinCount} coins");
normal.Restart();
DriveCourse(normal, requireLedgeLandings: true);
Check(normal.Lives == 3 && normal.HasCoin(1) && normal.HasCoin(3), "1x landing and collecting both ledge coins");
Console.WriteLine("PASS 1x landing on both 1u ledges and collecting their coins");

var onceRespawned = new M1Run(true);
HitRedEnemy(onceRespawned);
AdvanceUntil(onceRespawned, () => onceRespawned.Phase == RunPhase.Playing, 31, 0);
VerifyFlatJump(onceRespawned);
DriveCourse(onceRespawned, requireLedgeLandings: true);
Check(onceRespawned.Lives == 2 && onceRespawned.SpeedMultiplier == 3, "3x course and gate");
Console.WriteLine("PASS 3x both ledge landings, gaps and gate");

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
VerifyFlatJump(accelerated);
DriveCourse(accelerated, requireLedgeLandings: true);
Check(accelerated.Lives == 1 && accelerated.SpeedMultiplier == 5, "5x course and gate");
Console.WriteLine("PASS 3x/5x actual displacement, 2/5 ghosts, 5x both ledge landings, gaps and gate");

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
