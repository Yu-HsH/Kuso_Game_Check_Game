using System;
using UnityEngine;

namespace MangGameQA.Platformer
{
    public sealed class VnController : MonoBehaviour
    {
        private enum Stage { Title, Prologue, Intro, Choice, Reaction, Ending, Recap, Complete }
        private enum Choice { Accept, Decline }

        private const float SceneFadeHalfSeconds = 0.40f;
        private const float OpeningFadeHalfSeconds = 0.50f;
        private const float OpeningBlackHoldSeconds = 1f;
        private const float MemoryLineHoldSeconds = 6f;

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

        private VnView view;
        private ScreenFade fade;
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

        private void Start()
        {
            script = JsonUtility.FromJson<Script>(dialogue.text);
            // Skip the opening reunion narration and replay only the two existing questions.
            replayIntro = new[] { script.intro[1], script.intro[script.intro.Length - 1] };
            fade = ScreenFade.GetOrCreate();
            view = GetComponent<VnView>();
            view.Initialize(fade, StartNew, Advance, () => Select(Choice.Accept), () => Select(Choice.Decline),
                Replay, Finish);
            ShowTitle();
        }

        private void ShowTitle()
        {
            previousChoice = null;
            memoryEvent = false;
            stage = Stage.Title;
            view.ShowTitle();
        }

        private void StartNew()
        {
            if (stage == Stage.Title)
                FadeThroughBlack(() =>
                {
                    view.ShowCampus();
                    BeginDialogue(Stage.Prologue, script.prologue);
                });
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
            if (fade.Busy || view.IsAdvanceHeld || lastAdvanceFrame == Time.frameCount)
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
                FadeTo(ShowTitle);
        }

        private void FadeTo(Action change) => fade.Run(change, SceneFadeHalfSeconds);

        private void FadeThroughBlack(Action change) =>
            fade.Run(change, OpeningFadeHalfSeconds, OpeningBlackHoldSeconds);
    }
}
