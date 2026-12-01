using System;
using System.Collections;
using UnityEngine;

namespace MangGameQA.Platformer
{
    public sealed class M1Platformer : MonoBehaviour
    {
        private enum Inspection { Active, Review, Submitted, Unconfirmed }

        [SerializeField] private bool accelerationBug = true;
        [SerializeField] private Font interfaceFont;
        [SerializeField, Tooltip("Temporary M1 playtest setting for the pending album restart rule.")]
        private bool keepPhotosOnRestart = true;

        private readonly M1EvidenceAlbum album = new M1EvidenceAlbum();
        private M1EvidenceAlbum.Moment[] submitted = Array.Empty<M1EvidenceAlbum.Moment>();
        private Inspection inspection;
        private M1Run run;
        private M1StageView view;
        private M1Hud hud;
        private int direction;
        private bool jumpQueued;
        private bool capturePending;
        private float albumNoticeUntil;

        internal event Action<M1EvidenceAlbum.Moment[]> InspectionFinished;

        private void Awake()
        {
            run = new M1Run(accelerationBug);
            view = new M1StageView(transform, run);
            hud = new M1Hud(interfaceFont);
        }

        private void Update()
        {
            if (inspection == Inspection.Submitted || inspection == Inspection.Unconfirmed)
            {
                if (Input.GetKeyDown(KeyCode.R))
                    BeginNewInspection();
                return;
            }

            if (inspection != Inspection.Active)
                return;

            if (Input.GetKeyDown(KeyCode.R))
                Restart();

            direction = Axis();
            jumpQueued |= Input.GetKeyDown(KeyCode.Space);
            if (Input.GetKeyDown(KeyCode.C) && run.Phase == RunPhase.Playing && !capturePending)
            {
                if (album.Photos.Count == M1EvidenceAlbum.Capacity)
                    albumNoticeUntil = Time.unscaledTime + 2f;
                else
                    StartCoroutine(Capture());
            }
        }

        private void FixedUpdate()
        {
            if (inspection != Inspection.Active)
                return;

            int respawns = run.Respawns;
            run.Step(direction, jumpQueued);
            jumpQueued = false;
            view.UpdateActors(run, direction, run.Respawns != respawns);
        }

        private void LateUpdate() => view.Follow(run, Time.deltaTime);

        private void OnDestroy() => album.Dispose();

        private void Restart()
        {
            jumpQueued = false;
            if (!keepPhotosOnRestart)
                album.Dispose();
            run.Restart();
            view.UpdateActors(run, 0, true);
        }

        private void BeginNewInspection()
        {
            album.Dispose();
            submitted = Array.Empty<M1EvidenceAlbum.Moment>();
            inspection = Inspection.Active;
            Restart();
        }

        private IEnumerator Capture()
        {
            capturePending = true;
            yield return new WaitForEndOfFrame();
            try
            {
                if (inspection != Inspection.Active || run.Phase != RunPhase.Playing)
                    yield break;

                Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
                if (frame == null)
                    yield break;

                Texture2D thumbnail = MakeThumbnail(frame);
                if (!album.TryAdd(thumbnail, new M1EvidenceAlbum.Moment(run)))
                    Destroy(thumbnail);
#if UNITY_EDITOR
                else
                    Debug.Log($"[M1] Capture saved ({album.Photos.Count}/{M1EvidenceAlbum.Capacity}).");
#endif
            }
            finally
            {
                capturePending = false;
            }
        }

        private static Texture2D MakeThumbnail(Texture2D frame)
        {
            const int maxSide = 640;
            float scale = Mathf.Min(1f, (float)maxSide / Mathf.Max(frame.width, frame.height));
            if (scale == 1f)
                return frame;

            int width = Mathf.Max(1, Mathf.RoundToInt(frame.width * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(frame.height * scale));
            RenderTexture previous = RenderTexture.active;
            RenderTexture buffer = RenderTexture.GetTemporary(width, height, 0);
            try
            {
                Graphics.Blit(frame, buffer);
                RenderTexture.active = buffer;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply(false, true);
                return image;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(buffer);
                Destroy(frame);
            }
        }

        private void OnGUI()
        {
            if (run == null)
                return;

            M1Hud.Action action = inspection switch
            {
                Inspection.Review => hud.DrawAlbum(run, album),
                Inspection.Submitted => hud.DrawConclusion(run, $"사진 {submitted.Length}장 제출"),
                Inspection.Unconfirmed => hud.DrawConclusion(run, "미확인으로 종료"),
                _ => hud.DrawPlaying(run, album.Photos.Count, Time.unscaledTime < albumNoticeUntil)
            };

            ApplyHudAction(action);
        }

        internal void ApplyHudAction(M1Hud.Action action)
        {
            switch (action)
            {
                case M1Hud.Action.OpenReview:
                    jumpQueued = false;
                    inspection = Inspection.Review;
                    break;
                case M1Hud.Action.Resume:
                    album.ClearSelection();
                    if (run.Phase == RunPhase.GameOver || run.Phase == RunPhase.Cleared)
                        Restart();
                    inspection = Inspection.Active;
                    break;
                case M1Hud.Action.Submit:
                    if (inspection == Inspection.Review && album.SelectedCount > 0)
                    {
                        submitted = album.Submit();
                        inspection = Inspection.Submitted;
                        InspectionFinished?.Invoke(submitted);
                    }
                    break;
                case M1Hud.Action.Unconfirmed:
                    if (inspection == Inspection.Review)
                    {
                        inspection = Inspection.Unconfirmed;
                        InspectionFinished?.Invoke(Array.Empty<M1EvidenceAlbum.Moment>());
                    }
                    break;
                case M1Hud.Action.RestartInspection:
                    BeginNewInspection();
                    break;
            }
        }

        private static int Axis()
        {
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            return (right ? 1 : 0) - (left ? 1 : 0);
        }
    }
}
