using System.Collections;
using MangGameQA.Platformer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MangGameQA.Story
{
    public sealed class FirstCaseController : MonoBehaviour
    {
        internal const string M1ScenePath = "Assets/Scenes/M1Platformer.unity";
        internal const string VnScenePath = "Assets/Scenes/ComputingClubVn.unity";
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
        private WorkshopAssignment assignment;
        private FirstCaseOutcome? firstResult;
        private FirstCaseOutcome? secondResult;

        private bool IsSecondAssignment => assignment == WorkshopAssignment.Second;

        private void Start()
        {
            story = JsonUtility.FromJson<FirstCaseStory>(dialogue.text);
            fade = ScreenFade.GetOrCreate();
            workshop = Instantiate(workshopPrefab);
            var layout = workshop.Initialize(fade, Advance,
                () => OpenAssignment(WorkshopAssignment.First), () => OpenAssignment(WorkshopAssignment.Second),
                () => fade.Run(ShowTitle));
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
            assignment = progress.assignment;
            firstResult = progress.FirstResult;
            secondResult = progress.SecondResult;
            switch (progress.checkpoint)
            {
                case WorkshopCheckpoint.BeforeInspection:
                    BeginDialogue(Stage.Briefing, story.Briefing(assignment));
                    break;
                case WorkshopCheckpoint.Finished:
                    ShowDesk();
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
                Stage.Briefing => IsSecondAssignment ? "두 번째 의뢰" : "첫 의뢰",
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
                WriteCheckpoint(WorkshopCheckpoint.Finished);
            stage = Stage.Desk;
            workshop.ShowDesk(firstResult, secondResult);
        }

        private void OpenAssignment(WorkshopAssignment next)
        {
            bool available = next == WorkshopAssignment.First
                ? !firstResult.HasValue
                : firstResult.HasValue && !secondResult.HasValue;
            if (stage != Stage.Desk || !available)
                return;

            fade.Run(() =>
            {
                assignment = next;
                WriteCheckpoint(WorkshopCheckpoint.BeforeInspection);
                BeginDialogue(Stage.Briefing, story.Briefing(assignment));
            });
        }

        private void WriteCheckpoint(WorkshopCheckpoint checkpoint) =>
            workshop.ShowSaveError(!save.Write(WorkshopProgress.At(checkpoint, firstResult, assignment, secondResult)));

        private IEnumerator LoadInspection()
        {
            string path = IsSecondAssignment ? VnScenePath : M1ScenePath;
            string inspectionName = IsSecondAssignment ? "미연시 검수" : "버섯 검수";
            if (!Application.CanStreamedLevelBeLoaded(path))
            {
                RestoreBriefing(inspectionName + " 씬을 불러올 수 없습니다.");
                yield break;
            }

            workshop.gameObject.SetActive(false);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            inspectionScene = SceneManager.GetSceneByPath(path);
            if (inspectionScene.IsValid() && inspectionScene.isLoaded)
            {
                if (IsSecondAssignment)
                {
                    var vn = FindInspectionController<VnController>();
                    if (vn != null)
                    {
                        SceneManager.SetActiveScene(inspectionScene);
                        vn.JoinWorkshop(fade, FinishVnInspection);
                        yield break;
                    }
                }
                else
                {
                    platformer = FindInspectionController<M1Platformer>();
                    if (platformer != null)
                    {
                        SceneManager.SetActiveScene(inspectionScene);
                        platformer.InspectionFinished += FinishInspection;
                        yield break;
                    }
                }
                yield return SceneManager.UnloadSceneAsync(inspectionScene);
            }

            RestoreBriefing(inspectionName + "를 시작할 수 없습니다.");
        }

        private T FindInspectionController<T>() where T : Component
        {
            foreach (var root in inspectionScene.GetRootGameObjects())
            {
                var controller = root.GetComponentInChildren<T>();
                if (controller != null)
                    return controller;
            }
            return null;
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
            if (stage != Stage.Inspecting || IsSecondAssignment)
                return;

            platformer.InspectionFinished -= FinishInspection;
            firstResult = FirstCaseEvidence.Evaluate(evidence);
            BeginReturn();
        }

        private void FinishVnInspection(VnController.ReviewResult result)
        {
            if (stage != Stage.Inspecting || !IsSecondAssignment)
                return;

            secondResult = result switch
            {
                VnController.ReviewResult.Success => FirstCaseOutcome.Success,
                VnController.ReviewResult.Wrong => FirstCaseOutcome.Wrong,
                _ => FirstCaseOutcome.None
            };
            BeginReturn();
        }

        private void BeginReturn()
        {
            stage = Stage.Returning;
            fade.Run(ReturnToWorkshop());
        }

        private IEnumerator ReturnToWorkshop()
        {
            SceneManager.SetActiveScene(gameObject.scene);
            // Dispose this assignment's scene and album before displaying the company dialogue.
            yield return SceneManager.UnloadSceneAsync(inspectionScene);
            platformer = null;
            workshop.gameObject.SetActive(true);
            var result = IsSecondAssignment ? secondResult.Value : firstResult.Value;
            BeginDialogue(Stage.Reaction, story.Reaction(assignment, result));
        }

        private void OnDestroy()
        {
            if (platformer != null)
                platformer.InspectionFinished -= FinishInspection;
        }
    }
}
