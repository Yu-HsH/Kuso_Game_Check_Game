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
        private FirstCaseTitle title;
        private WorkshopSave save;
        private FirstCaseStory story;
        private FirstCaseStory.Line[] lines;
        private M1Platformer platformer;
        private Scene inspectionScene;
        private Stage stage;
        private int lineIndex;
        private bool caseFinished;
        private FirstCaseOutcome outcome;

        private void Start()
        {
            story = JsonUtility.FromJson<FirstCaseStory>(dialogue.text);
            workshop = Instantiate(workshopPrefab);
            var layout = workshop.Initialize(Advance, OpenFirstAssignment, ShowTitle);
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
        {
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
            workshop.ShowDialogue(lines[lineIndex], heading,
                lineIndex == lines.Length - 1 ? lastAction : "다음", stage == Stage.Briefing);
        }

        private void Advance()
        {
            if (stage != Stage.Arrival && stage != Stage.Briefing && stage != Stage.Reaction)
                return;

            if (lineIndex + 1 < lines.Length)
            {
                lineIndex++;
                ShowLine();
                return;
            }

            if (stage == Stage.Briefing)
            {
                stage = Stage.Inspecting;
                workshop.gameObject.SetActive(false);
                StartCoroutine(LoadInspection());
            }
            else
            {
                if (stage == Stage.Reaction)
                    WriteCheckpoint(WorkshopCheckpoint.Finished, outcome);
                stage = Stage.Desk;
                workshop.ShowDesk(caseFinished);
            }
        }

        private void OpenFirstAssignment()
        {
            if (stage == Stage.Desk && !caseFinished)
            {
                WriteCheckpoint(WorkshopCheckpoint.BeforeInspection);
                BeginDialogue(Stage.Briefing, story.briefing);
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
            StartCoroutine(ReturnToWorkshop());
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
