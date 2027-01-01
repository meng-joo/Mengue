using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
public class GoHome : MonoBehaviour
{
    public void OnClickGoHome()
    {
        // 바탕화면이 물어보고 저장한 뒤 돌아간다
        if (RetroDesktop.Instance != null && RetroDesktop.Instance.IsRunning) RetroDesktop.Instance.LeaveGame();
        else SceneManager.LoadScene("Start");
    }
}
