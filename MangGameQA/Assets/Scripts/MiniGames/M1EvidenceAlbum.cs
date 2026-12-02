using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace MangGameQA.Platformer
{
    internal sealed class M1EvidenceAlbum : EvidenceAlbum<M1EvidenceAlbum.Moment>
    {
        // A measurement and the preceding respawn event, independent of any future scoring window.
        internal readonly struct Moment
        {
            public Moment(M1Run run)
            {
                Attempt = run.Attempt;
                CaptureTick = run.ElapsedTicks;
                RespawnTick = run.LastRespawnTick;
                Respawns = run.Respawns;
                SpeedMultiplier = run.SpeedMultiplier;
                HorizontalSpeed = run.HorizontalSpeed;
                WorldPosition = new Vector2(run.X, run.Y);
            }

            public int Attempt { get; }
            public int CaptureTick { get; }
            public int RespawnTick { get; }
            public int Respawns { get; }
            public int SpeedMultiplier { get; }
            public float HorizontalSpeed { get; }
            public Vector2 WorldPosition { get; }
        }
    }
}
