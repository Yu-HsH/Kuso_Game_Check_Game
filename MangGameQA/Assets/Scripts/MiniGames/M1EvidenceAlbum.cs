using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace MangGameQA.Platformer
{
    internal sealed class M1EvidenceAlbum : IDisposable
    {
        public const int Capacity = 5;
        public const int SubmissionLimit = 2;

        private readonly List<Photo> photos = new List<Photo>(Capacity);
        public IReadOnlyList<Photo> Photos => photos;
        public int SelectedCount { get; private set; }

        public bool TryAdd(Texture2D image, Moment evidence)
        {
            if (photos.Count >= Capacity)
                return false;

            photos.Add(new Photo(image, evidence));
            return true;
        }

        public void ToggleSelection(int index)
        {
            Photo photo = photos[index];
            if (!photo.Selected && SelectedCount == SubmissionLimit)
                return;

            photo.Selected = !photo.Selected;
            SelectedCount += photo.Selected ? 1 : -1;
        }

        public void Delete(int index)
        {
            Photo photo = photos[index];
            if (photo.Selected)
                SelectedCount--;
            Release(photo.Image);
            photos.RemoveAt(index);
        }

        public void ClearSelection()
        {
            foreach (Photo photo in photos)
                photo.Selected = false;
            SelectedCount = 0;
        }

        public Moment[] Submit()
        {
            var evidence = new Moment[SelectedCount];
            int write = 0;
            foreach (Photo photo in photos)
            {
                if (photo.Selected)
                    evidence[write++] = photo.Evidence;
            }

            return evidence;
        }

        public void Dispose()
        {
            foreach (Photo photo in photos)
                Release(photo.Image);
            photos.Clear();
            SelectedCount = 0;
        }

        private static void Release(Texture2D image)
        {
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(image);
            else
                UnityEngine.Object.DestroyImmediate(image);
        }

        internal sealed class Photo
        {
            public Photo(Texture2D image, Moment evidence) => (Image, Evidence) = (image, evidence);
            public Texture2D Image { get; }
            public Moment Evidence { get; }
            public bool Selected { get; set; }
        }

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
