using System;
using System.Collections;
using UnityEngine;

namespace MangGameQA.Platformer
{
    public sealed class VnController : MonoBehaviour
    {
        private enum Stage { Title, Prologue, Intro, Choice, Reaction, Ending, Recap, Complete, Review, Result }
        private enum Choice { Accept, Decline }
        internal enum ReviewResult { Success, Wrong, Unconfirmed }

        private const float SceneFadeHalfSeconds = 0.40f;
        private const float OpeningFadeHalfSeconds = 0.50f;
        private const float OpeningBlackHoldSeconds = 1f;
        private const float MemoryLineHoldSeconds = 6f;

        internal readonly struct CaptureMoment
        {
            public CaptureMoment(string lineId, string previousChoice, string currentChoice, bool bugFired,
                bool lineFullyVisible)
            {
                VisibleLineId = lineId;
                PreviousChoice = previousChoice;
                CurrentChoice = currentChoice;
                BugFired = bugFired;
                LineFullyVisible = lineFullyVisible;
            }

            public string SceneId => "ComputingClubVn";
            public string BugId => "BUG-VN-001";
            public string VisibleLineId { get; }
            public string PreviousChoice { get; }
            public string CurrentChoice { get; }
            public bool BugFired { get; }
            public bool LineFullyVisible { get; }
            public bool IsValidEvidence => BugFired && LineFullyVisible;
        }

        [Serializable]
        private sealed class Dialogue
        {
            public string id;
            public string speaker;
            public string text;
            public string visual;
            public bool flash;
            public bool hidePortrait;
        }

        [Serializable]
        private sealed class Ending
        {
            public Dialogue[] normal;
            public Dialogue[] remembered;
            public Dialogue[] cg;
            public string recap;
        }

        [Serializable]
        private sealed class Script
        {
            public Dialogue[] prologue;
            public Dialogue[] intro;
            public Ending accept;
            public Ending decline;
        }

        [SerializeField] private TextAsset dialogue;
        [SerializeField] private bool memoryBugEnabled = true;
        [SerializeField] private CaptureFeedback.Art captureArt;
        [SerializeField] private Font captureFont;

        private readonly EvidenceAlbum<CaptureMoment> album = new EvidenceAlbum<CaptureMoment>();
        private CaptureFeedback captureFeedback;
        private CaptureMoment[] submitted = Array.Empty<CaptureMoment>();
        private bool capturePending;
        private VnView view;
        private ScreenFade fade;
        private ScreenFade workshopFade;
        private Action<ReviewResult> workshopFinished;
        private Script script;
        private Stage stage;
        private Choice? previousChoice;
        private Choice currentChoice;
        private Dialogue[] sequence;
        private Dialogue[] replayIntro;
        private int lineIndex;
        private bool memoryEvent;
        private int lastAdvanceFrame = -1;

        private Ending CurrentEnding => currentChoice == Choice.Accept ? script.accept : script.decline;
        private bool WorkshopFading => workshopFade != null && workshopFade.Busy;

        internal void JoinWorkshop(ScreenFade transition, Action<ReviewResult> finish)
        {
            workshopFade = transition;
            workshopFinished = finish;
        }

        private void Start()
        {
            script = JsonUtility.FromJson<Script>(dialogue.text);
            // Skip the opening reunion narration and replay only the two existing questions.
            replayIntro = new[] { script.intro[1], script.intro[script.intro.Length - 1] };
            captureFeedback = new CaptureFeedback(captureArt, captureFont);
            view = GetComponent<VnView>();
            fade = view.Initialize(StartNew, Advance, () => Select(Choice.Accept), () => Select(Choice.Decline),
                Replay, Finish, () => WorkshopFading);
            view.InitializeReview(album, ResumeInspection, SubmitReview, SubmitUnconfirmed, ReturnToTitle);
            ShowTitle();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.C))
                RequestCapture();
        }

        private void OnGUI()
        {
            if (CanCapture())
                captureFeedback.Draw();
        }

        private void OnDestroy() => album.Dispose();

        private void ShowTitle()
        {
            previousChoice = null;
            memoryEvent = false;
            captureFeedback.Clear();
            album.Dispose();
            submitted = Array.Empty<CaptureMoment>();
            view.UpdateCaptureCount(0);
            stage = Stage.Title;
            view.ShowTitle();
        }

        private void StartNew()
        {
            if (stage == Stage.Title)
                FadeThroughBlack(BeginFirstVisit);
        }

        private void BeginFirstVisit()
        {
            previousChoice = null;
            memoryEvent = false;
            view.ShowCampus();
            BeginDialogue(Stage.Prologue, script.prologue);
        }

        private void ShowReplayIntro()
        {
            memoryEvent = false;
            view.ShowCampus();
            BeginDialogue(Stage.Intro, replayIntro);
        }

        private void Select(Choice choice)
        {
            if (stage != Stage.Choice)
                return;

            currentChoice = choice;
            memoryEvent = memoryBugEnabled && previousChoice.HasValue && previousChoice.Value != choice;
            BeginDialogue(Stage.Reaction, memoryEvent ? CurrentEnding.remembered : CurrentEnding.normal);
        }

        private void Advance()
        {
            if (fade.Busy || WorkshopFading || view.IsAdvanceHeld || lastAdvanceFrame == Time.frameCount)
                return;
            lastAdvanceFrame = Time.frameCount;
            if (view.CompleteTyping())
                return;

            if (stage == Stage.Recap)
            {
                FadeTo(() =>
                {
                    stage = Stage.Complete;
                    view.ShowComplete();
                });
                return;
            }
            if (stage != Stage.Prologue && stage != Stage.Intro && stage != Stage.Reaction && stage != Stage.Ending)
                return;

            if (++lineIndex < sequence.Length)
            {
                ShowLine();
                return;
            }

            switch (stage)
            {
                case Stage.Prologue:
                    FadeThroughBlack(() => BeginDialogue(Stage.Intro, script.intro));
                    break;
                case Stage.Intro:
                    stage = Stage.Choice;
                    view.ShowChoices();
                    break;
                case Stage.Reaction:
                    FadeTo(() =>
                    {
                        view.ShowEnding(currentChoice == Choice.Accept);
                        BeginDialogue(Stage.Ending, CurrentEnding.cg);
                    });
                    break;
                case Stage.Ending:
                    FadeTo(() =>
                    {
                        stage = Stage.Recap;
                        view.ShowRecap(CurrentEnding.recap);
                    });
                    break;
            }
        }

        private void BeginDialogue(Stage next, Dialogue[] lines)
        {
            stage = next;
            sequence = lines;
            lineIndex = 0;
            ShowLine();
        }

        private void ShowLine()
        {
            bool frozen = stage == Stage.Reaction && memoryEvent && lineIndex == 0;
            bool normalAcceptance = stage == Stage.Reaction && !memoryEvent && currentChoice == Choice.Accept &&
                lineIndex == 0;
            var line = sequence[lineIndex];
            bool heroinePresent = !line.hidePortrait && stage != Stage.Ending &&
                (stage != Stage.Prologue || lineIndex >= 2);
            var cue = VnLineCue.For(line.id, frozen, normalAcceptance);
            view.ShowLine(line.speaker, line.text, heroinePresent, cue, line.visual, line.flash,
                frozen ? MemoryLineHoldSeconds : 0f);
        }

        private void Replay()
        {
            if (stage != Stage.Complete)
                return;
            // Only replay inside the VN retains the immediately preceding completed choice.
            previousChoice = memoryBugEnabled ? currentChoice : null;
            FadeTo(ShowReplayIntro);
        }

        private void Finish()
        {
            if (stage == Stage.Complete)
                FadeTo(() =>
                {
                    stage = Stage.Review;
                    view.ShowAlbum();
                });
        }

        private void ResumeInspection()
        {
            if (stage != Stage.Review)
                return;

            album.ClearSelection();
            view.UpdateCaptureCount(album.Photos.Count);
            FadeTo(BeginFirstVisit);
        }

        private void SubmitReview()
        {
            if (stage != Stage.Review || album.SelectedCount == 0)
                return;

            submitted = album.Submit();
            bool hasEvidence = Array.Exists(submitted, photo => photo.IsValidEvidence);
            ShowResult(hasEvidence ? ReviewResult.Success : ReviewResult.Wrong);
        }

        private void SubmitUnconfirmed()
        {
            if (stage == Stage.Review)
                ShowResult(ReviewResult.Unconfirmed);
        }

        private void ShowResult(ReviewResult result)
        {
            if (workshopFinished != null)
            {
                stage = Stage.Result;
                captureFeedback.Clear();
                workshopFinished(result);
                return;
            }

            FadeTo(() =>
            {
                stage = Stage.Result;
                view.ShowReviewResult(result, submitted.Length);
            });
        }

        private void ReturnToTitle()
        {
            if (stage == Stage.Result)
                FadeTo(ShowTitle);
        }

        private bool CanCapture() => fade != null && !fade.Busy && !WorkshopFading &&
            stage is Stage.Prologue or Stage.Intro or Stage.Choice or Stage.Reaction or Stage.Ending or Stage.Recap;

        internal void RequestCapture()
        {
            if (capturePending || !CanCapture() || album.Photos.Count == EvidenceAlbum<CaptureMoment>.Capacity)
                return;

            StartCoroutine(Capture(stage, lineIndex));
        }

        private IEnumerator Capture(Stage captureStage, int captureLine)
        {
            capturePending = true;
            captureFeedback.Clear();
            try
            {
                var frameEnd = new WaitForEndOfFrame();
                do
                {
                    yield return frameEnd;
                    if (!CanCapture() || stage != captureStage || lineIndex != captureLine)
                        yield break;
                } while (view.HasStoryFlash);

                bool bugFired = stage == Stage.Reaction && memoryEvent && lineIndex == 0;
                bool hasChoice = stage is Stage.Reaction or Stage.Ending or Stage.Recap;
                var moment = new CaptureMoment(VisibleLineId(), previousChoice?.ToString(),
                    hasChoice ? currentChoice.ToString() : null, bugFired, view.IsLineFullyVisible);
                if (!EvidenceCapture.TryStore(album, moment))
                    yield break;

                view.UpdateCaptureCount(album.Photos.Count);
                captureFeedback.PlaySaved(album.Photos.Count, EvidenceAlbum<CaptureMoment>.Capacity);
            }
            finally
            {
                capturePending = false;
            }
        }

        private string VisibleLineId()
        {
            if (stage == Stage.Recap)
                return $"Recap.{currentChoice}";

            int index = Mathf.Min(lineIndex, sequence.Length - 1);
            var line = sequence[index];
            if (!string.IsNullOrEmpty(line.id))
                return line.id;

            return stage switch
            {
                Stage.Intro or Stage.Choice => $"Intro.{Array.IndexOf(script.intro, line) + 1}",
                Stage.Reaction => $"{stage}.{currentChoice}.{(memoryEvent ? "Remembered" : "Normal")}.{index + 1}",
                Stage.Ending => $"{stage}.{currentChoice}.{index + 1}",
                _ => $"{stage}.{index + 1}"
            };
        }

        private void FadeTo(Action change) => fade.Run(change, SceneFadeHalfSeconds);

        private void FadeThroughBlack(Action change) =>
            fade.Run(change, OpeningFadeHalfSeconds, OpeningBlackHoldSeconds);
    }
}
