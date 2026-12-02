using System;
using System.Collections;
using MangGameQA.Story;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MangGameQA.Platformer
{
    public sealed class M1Platformer : MonoBehaviour
    {
        private enum Inspection { Active, Review, Submitted, Unconfirmed }

        [SerializeField] private bool accelerationBug = true;
        [SerializeField] private Font interfaceFont;
        [SerializeField, Tooltip("Temporary M1 playtest setting for the pending album restart rule.")]
        private bool keepPhotosOnRestart = true;
        [SerializeField] private CaptureFeedback.Art captureArt;
        [SerializeField] private M1StageView.EffectsArt effectsArt;
        [SerializeField] private Sprite albumPrimaryButton;
        [SerializeField] private Sprite albumSecondaryButton;

        private readonly M1EvidenceAlbum album = new M1EvidenceAlbum();
        private M1EvidenceAlbum.Moment[] submitted = Array.Empty<M1EvidenceAlbum.Moment>();
        private Inspection inspection;
        private M1Run run;
        private M1StageView view;
        private CaptureFeedback captureFeedback;
        private M1Hud hud;
        private M1Opening opening;
        private ScreenFade fade;
        private GameObject albumCanvas;
        private InspectionAlbumView<M1EvidenceAlbum.Moment> albumView;
        private int direction;
        private bool jumpQueued;
        private bool started;
        private bool capturePending;
        private float albumNoticeUntil;
        private float deathStartedAt = float.NegativeInfinity;
        private float respawnedAt = float.NegativeInfinity;
        private const float ReappearSeconds = 0.16f;

        private bool InDeathTransition => run.Phase == RunPhase.Respawning ||
            (run.Phase == RunPhase.GameOver && DeathProgress < 1f);
        private float DeathProgress => Mathf.Clamp01((Time.unscaledTime - deathStartedAt) / M1Run.RespawnDelaySeconds);

        internal event Action<M1EvidenceAlbum.Moment[]> InspectionFinished;

        private void Awake()
        {
            run = new M1Run(accelerationBug);
            view = new M1StageView(transform, run, effectsArt);
            captureFeedback = new CaptureFeedback(captureArt, interfaceFont);
            hud = new M1Hud(interfaceFont);
            fade = ScreenFade.GetOrCreate();
            opening = GetComponent<M1Opening>();
            opening.Initialize(StartRun);
            InitializeAlbum();
        }

        private void InitializeAlbum()
        {
            albumCanvas = new GameObject("M1 Album Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            albumCanvas.transform.SetParent(transform, false);
            albumCanvas.SetActive(false);
            albumCanvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = albumCanvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var input = new GameObject("M1 Album Input");
            input.transform.SetParent(albumCanvas.transform, false);
            input.AddComponent<EventSystem>().sendNavigationEvents = false;
            input.AddComponent<StandaloneInputModule>();

            var backing = FirstCaseView.Surface(albumCanvas.transform, "Album Backing", 0, 0, 0, 0,
                new Color32(37, 29, 44, 255));
            backing.anchorMin = Vector2.zero;
            backing.anchorMax = Vector2.one;
            backing.offsetMin = backing.offsetMax = Vector2.zero;
            var stage = FirstCaseView.Layer(albumCanvas.transform, "M1 Album Stage", 0, 0, 1600, 900);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.anchoredPosition = Vector2.zero;

            albumView = new InspectionAlbumView<M1EvidenceAlbum.Moment>(stage, "M1", album, opening.Font,
                albumPrimaryButton, albumSecondaryButton, () => fade.Busy,
                () => ApplyHudAction(M1Hud.Action.Resume),
                () => ApplyHudAction(M1Hud.Action.Submit),
                () => ApplyHudAction(M1Hud.Action.Unconfirmed));
        }

        private void Update()
        {
            if (fade.Busy)
            {
                direction = 0;
                jumpQueued = false;
                return;
            }

            if (!started)
                return;

            if (inspection == Inspection.Submitted || inspection == Inspection.Unconfirmed)
            {
                if (Input.GetKeyDown(KeyCode.R))
                    fade.Run(BeginNewInspection);
                return;
            }

            if (inspection != Inspection.Active)
                return;

            if (Input.GetKeyDown(KeyCode.R))
                Restart();

            if (run.Phase != RunPhase.Playing)
                return;

            direction = Axis();
            jumpQueued |= Input.GetKeyDown(KeyCode.Space);
            if (Input.GetKeyDown(KeyCode.C))
                StartCoroutine(Capture());
        }

        private void FixedUpdate()
        {
            if (!started || fade.Busy || inspection != Inspection.Active)
                return;

            int respawns = run.Respawns;
            int lives = run.Lives;
            bool acceptingMovement = run.Phase == RunPhase.Playing;
            run.Step(acceptingMovement ? direction : 0, acceptingMovement && jumpQueued);
            jumpQueued = false;
            if (run.Lives < lives)
            {
                deathStartedAt = Time.unscaledTime;
                direction = 0;
            }
            bool respawned = run.Respawns != respawns;
            if (respawned)
                respawnedAt = Time.unscaledTime;
            view.UpdateActors(run, direction, respawned);
        }

        private void LateUpdate()
        {
            view.Follow(run, Time.deltaTime);
            if (run.Phase == RunPhase.Respawning || run.Phase == RunPhase.GameOver)
                view.ShowDeath(DeathProgress);
            else
                view.ShowReappearance(Mathf.Clamp01((Time.unscaledTime - respawnedAt) / ReappearSeconds));
            view.ShowEffects(run, Time.unscaledTime - deathStartedAt, Time.unscaledTime - respawnedAt);
        }

        private void OnDestroy()
        {
            view?.Dispose();
            album.Dispose();
        }

        private void Restart()
        {
            direction = 0;
            jumpQueued = false;
            deathStartedAt = respawnedAt = float.NegativeInfinity;
            captureFeedback.Clear();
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
            if (capturePending || !CanCapture())
                yield break;

            // End-of-frame capture sees the already rendered screen. Clear the previous feedback before this frame draws.
            captureFeedback.Clear();
            if (album.Photos.Count >= M1EvidenceAlbum.Capacity)
            {
                albumNoticeUntil = Time.unscaledTime + 2f;
                yield break;
            }

            int attempt = run.Attempt;
            capturePending = true;
            try
            {
                yield return new WaitForEndOfFrame();
                if (!CanCapture() || run.Attempt != attempt ||
                    !EvidenceCapture.TryStore(album, new M1EvidenceAlbum.Moment(run)))
                    yield break;

                captureFeedback.PlaySaved(album.Photos.Count, M1EvidenceAlbum.Capacity);
#if UNITY_EDITOR
                Debug.Log($"[M1] Capture saved ({album.Photos.Count}/{M1EvidenceAlbum.Capacity}).");
#endif
            }
            finally
            {
                capturePending = false;
            }
        }

        private bool CanCapture() =>
            started && !fade.Busy && inspection == Inspection.Active && run.Phase == RunPhase.Playing;

        private void OnGUI()
        {
            if (run == null)
                return;

            if (started)
            {
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && !fade.Busy;
                try
                {
                    DrawScreen();
                    if (CanCapture())
                        captureFeedback.Draw();
                }
                finally
                {
                    GUI.enabled = enabled;
                }
            }
        }

        private void DrawScreen()
        {
            if (inspection == Inspection.Review)
                return;

            if (InDeathTransition)
            {
                hud.DrawLifeLost(run, DeathProgress);
                return;
            }

            M1Hud.Action action = inspection switch
            {
                Inspection.Submitted => hud.DrawConclusion(run, $"사진 {submitted.Length}장 제출"),
                Inspection.Unconfirmed => hud.DrawConclusion(run, "미확인으로 종료"),
                _ => hud.DrawPlaying(run, album.Photos.Count, Time.unscaledTime < albumNoticeUntil)
            };

            ApplyHudAction(action);
        }

        internal void ApplyHudAction(M1Hud.Action action)
        {
            if (!started || fade.Busy || InDeathTransition)
                return;

            switch (action)
            {
                case M1Hud.Action.OpenReview when inspection == Inspection.Active:
                    jumpQueued = false;
                    captureFeedback.Clear();
                    fade.Run(() =>
                    {
                        inspection = Inspection.Review;
                        albumCanvas.SetActive(true);
                        albumView.Open();
                    });
                    break;
                case M1Hud.Action.Resume when inspection == Inspection.Review:
                    fade.Run(ResumeInspection);
                    break;
                case M1Hud.Action.Submit when inspection == Inspection.Review && album.SelectedCount > 0:
                    FinishReview(Inspection.Submitted, album.Submit());
                    break;
                case M1Hud.Action.Unconfirmed when inspection == Inspection.Review:
                    FinishReview(Inspection.Unconfirmed, Array.Empty<M1EvidenceAlbum.Moment>());
                    break;
                case M1Hud.Action.RestartInspection when inspection is Inspection.Submitted or Inspection.Unconfirmed:
                    fade.Run(BeginNewInspection);
                    break;
            }
        }

        private void ResumeInspection()
        {
            albumCanvas.SetActive(false);
            album.ClearSelection();
            if (run.Phase == RunPhase.GameOver || run.Phase == RunPhase.Cleared)
                Restart();
            inspection = Inspection.Active;
        }

        private void FinishReview(Inspection result, M1EvidenceAlbum.Moment[] evidence)
        {
            if (InspectionFinished != null)
            {
                InspectionFinished.Invoke(evidence);
                return;
            }

            fade.Run(() =>
            {
                albumCanvas.SetActive(false);
                submitted = evidence;
                inspection = result;
            });
        }

        private void StartRun()
        {
            if (started)
                return;

            fade.Run(() =>
            {
                opening.Hide();
                started = true;
            });
        }

        private static int Axis()
        {
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            return (right ? 1 : 0) - (left ? 1 : 0);
        }
    }
}
