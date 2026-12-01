using System.Collections;
using MangGameQA.Platformer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MangGameQA.Story
{
    public sealed class FirstCaseController : MonoBehaviour
    {
        private const string InspectionScenePath = "Assets/Scenes/M1Platformer.unity";
        private enum Stage { Title, Arrival, Desk, Briefing, Inspecting, Returning, Reaction }

        [SerializeField] private FirstCaseView workshopPrefab;
        [SerializeField] private TextAsset dialogue;

        private FirstCaseView workshop;
        private ScreenFade fade;
        private FirstCaseTitle title;
        private WorkshopSave save;
        private FirstCaseStory story;
        private FirstCaseStory.Line[] lines;
        private M1Platformer platformer;
        private Scene inspectionScene;
        private Stage stage;
        private int lineIndex;
        private int lastAdvanceFrame = -1;
        private bool showingThought;
        private bool caseFinished;
        private FirstCaseOutcome outcome;

        private void Start()
        {
            story = JsonUtility.FromJson<FirstCaseStory>(dialogue.text);
            fade = ScreenFade.GetOrCreate();
            workshop = Instantiate(workshopPrefab);
            var layout = workshop.Initialize(fade, Advance, OpenFirstAssignment, () => fade.Run(ShowTitle));
            save = new WorkshopSave(Application.persistentDataPath);
            var display = new WorkshopDisplay();
            display.Apply();
            title = new FirstCaseTitle(workshop, layout, save, display, StartAt);
            ShowTitle();
        }

        private void ShowTitle()
        {
            stage = Stage.Title;
            workshop.ShowTitle();
            title.Show();
        }

        private void StartAt(WorkshopProgress progress)
            => fade.Run(() => OpenCheckpoint(progress));

        private void OpenCheckpoint(WorkshopProgress progress)
        {
            title.Hide();
            workshop.ShowSaveError(false);
            caseFinished = progress.checkpoint == WorkshopCheckpoint.Finished;
            switch (progress.checkpoint)
            {
                case WorkshopCheckpoint.BeforeInspection:
                    BeginDialogue(Stage.Briefing, story.briefing);
                    break;
                case WorkshopCheckpoint.Finished:
                    stage = Stage.Desk;
                    workshop.ShowDesk(true);
                    break;
                default:
                    BeginDialogue(Stage.Arrival, story.arrival);
                    break;
            }
        }

        private void BeginDialogue(Stage next, FirstCaseStory.Line[] sequence)
        {
            stage = next;
            lines = sequence;
            lineIndex = 0;
            showingThought = false;
            ShowLine();
        }

        private void ShowLine()
        {
            var lastAction = stage switch
            {
                Stage.Arrival => "의뢰 확인",
                Stage.Briefing => "검수 시작",
                _ => "작업실 돌아가기"
            };
            var heading = stage switch
            {
                Stage.Arrival => "첫 출근",
                Stage.Briefing => "첫 의뢰",
                _ => "검수 결과"
            };
            FirstCaseStory.Line line = lines[lineIndex];
            bool isLast = lineIndex == lines.Length - 1 && (showingThought || string.IsNullOrEmpty(line.thought));
            workshop.ShowDialogue(line, showingThought, heading, isLast ? lastAction : "다음", stage == Stage.Briefing);
        }

        private void Advance()
        {
            if (fade.Busy || lastAdvanceFrame == Time.frameCount ||
                (stage != Stage.Arrival && stage != Stage.Briefing && stage != Stage.Reaction))
                return;

            lastAdvanceFrame = Time.frameCount;
            if (workshop.CompleteTyping())
                return;

            if (!showingThought && !string.IsNullOrEmpty(lines[lineIndex].thought))
            {
                showingThought = true;
                ShowLine();
                return;
            }

            if (lineIndex + 1 < lines.Length)
            {
                lineIndex++;
                showingThought = false;
                ShowLine();
                return;
            }

            if (stage == Stage.Briefing)
            {
                stage = Stage.Inspecting;
                fade.Run(LoadInspection());
            }
            else
            {
                fade.Run(ShowDesk);
            }
        }

        private void ShowDesk()
        {
            if (stage == Stage.Reaction)
                WriteCheckpoint(WorkshopCheckpoint.Finished, outcome);
            stage = Stage.Desk;
            workshop.ShowDesk(caseFinished);
        }

        private void OpenFirstAssignment()
        {
            if (stage == Stage.Desk && !caseFinished)
            {
                fade.Run(() =>
                {
                    WriteCheckpoint(WorkshopCheckpoint.BeforeInspection);
                    BeginDialogue(Stage.Briefing, story.briefing);
                });
            }
        }

        private void WriteCheckpoint(WorkshopCheckpoint checkpoint, FirstCaseOutcome? result = null) =>
            workshop.ShowSaveError(!save.Write(WorkshopProgress.At(checkpoint, result)));

        private IEnumerator LoadInspection()
        {
            if (!Application.CanStreamedLevelBeLoaded(InspectionScenePath))
            {
                RestoreBriefing("버섯 검수 씬을 불러올 수 없습니다.");
                yield break;
            }

            workshop.gameObject.SetActive(false);
            yield return SceneManager.LoadSceneAsync(InspectionScenePath, LoadSceneMode.Additive);
            inspectionScene = SceneManager.GetSceneByPath(InspectionScenePath);
            if (inspectionScene.IsValid())
            {
                foreach (var root in inspectionScene.GetRootGameObjects())
                {
                    platformer = root.GetComponentInChildren<M1Platformer>();
                    if (platformer != null)
                        break;
                }
            }

            if (platformer == null)
            {
                if (inspectionScene.IsValid() && inspectionScene.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(inspectionScene);
                RestoreBriefing("버섯 검수를 시작할 수 없습니다.");
                yield break;
            }

            SceneManager.SetActiveScene(inspectionScene);
            platformer.InspectionFinished += FinishInspection;
        }

        private void RestoreBriefing(string message)
        {
            Debug.LogError(message);
            stage = Stage.Briefing;
            workshop.gameObject.SetActive(true);
            ShowLine();
            workshop.ShowNotice(message);
        }

        private void FinishInspection(M1EvidenceAlbum.Moment[] evidence)
        {
            if (stage != Stage.Inspecting)
                return;

            stage = Stage.Returning;
            platformer.InspectionFinished -= FinishInspection;
            outcome = FirstCaseEvidence.Evaluate(evidence);
            fade.Run(ReturnToWorkshop());
        }

        private IEnumerator ReturnToWorkshop()
        {
            SceneManager.SetActiveScene(gameObject.scene);
            // Wait until the M1 OnGUI event and all textures owned by its album are gone.
            yield return SceneManager.UnloadSceneAsync(inspectionScene);
            platformer = null;
            caseFinished = true;
            workshop.gameObject.SetActive(true);
            BeginDialogue(Stage.Reaction, story.Reaction(outcome));
        }

        private void OnDestroy()
        {
            if (platformer != null)
                platformer.InspectionFinished -= FinishInspection;
        }
    }
}
