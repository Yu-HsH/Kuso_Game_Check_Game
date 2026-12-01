using System.Collections;
using MangGameQA.Platformer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MangGameQA.Story
{
    public sealed class FirstCaseController : MonoBehaviour
    {
        private const string InspectionScenePath = "Assets/Scenes/M1Platformer.unity";
        private enum Stage { Arrival, Desk, Briefing, Inspecting, Returning, Reaction }

        [SerializeField] private FirstCaseView workshopPrefab;
        [SerializeField] private TextAsset dialogue;

        private FirstCaseView workshop;
        private FirstCaseStory story;
        private FirstCaseStory.Line[] lines;
        private M1Platformer platformer;
        private Scene inspectionScene;
        private Stage stage;
        private int lineIndex;
        private bool caseFinished;

        private void Start()
        {
            story = JsonUtility.FromJson<FirstCaseStory>(dialogue.text);
            workshop = Instantiate(workshopPrefab);
            workshop.Initialize(Advance, OpenFirstAssignment);
            BeginDialogue(Stage.Arrival, story.arrival);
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
                stage = Stage.Desk;
                workshop.ShowDesk(caseFinished);
            }
        }

        private void OpenFirstAssignment()
        {
            if (stage == Stage.Desk && !caseFinished)
                BeginDialogue(Stage.Briefing, story.briefing);
        }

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
            StartCoroutine(ReturnToWorkshop(FirstCaseEvidence.Evaluate(evidence)));
        }

        private IEnumerator ReturnToWorkshop(FirstCaseOutcome outcome)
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
