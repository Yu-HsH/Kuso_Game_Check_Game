using UnityEngine;
using UnityEngine.SceneManagement;

public class WorkshopStart : MonoBehaviour
{
    public void OnClickStart()
    {
        Debug.Log("검수 시작 버튼 클릭");
        SceneManager.LoadScene("PlanningScene");
    }
}
