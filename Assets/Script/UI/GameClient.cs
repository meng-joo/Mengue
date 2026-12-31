using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class GameClient : MonoBehaviour
{
    public AudioSource _audio;
    public TextMeshProUGUI _mengue;
    public Image consoleImage;
    public Button _startbutton;
    public Button _exitbutton;
    string _mengueText = "MENGUE ";

    private bool _introRunning;

    private void Update()
    {
        if (_introRunning && GameInput.TakeEscape()) SkipIntro();
    }

    public void StartGame()
    {
        gameObject.SetActive(true);
        transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutQuart).SetLink(gameObject);
        StartCoroutine(ActiveUI());
    }

    public void ExitGame()
    {
        _introRunning = false;
        _mengue.text = "";
        transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.OutQuart).SetLink(gameObject);
        consoleImage.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }

    IEnumerator ActiveUI()
    {
        _introRunning = true;
        consoleImage.gameObject.SetActive(true);

        yield return Waits.Seconds(0.5f);

        for (int i = 0; i < _mengueText.Length; i++)
        {
            _mengue.text = _mengueText.Substring(0, i);
            _audio.Play();
            yield return Waits.Seconds(0.4f);
        }

        _startbutton.gameObject.SetActive(true);
        yield return Waits.Seconds(0.1f);
        _exitbutton.gameObject.SetActive(true);
        _introRunning = false;
    }

    /// <summary>창이 열리고 글자가 찍히는 연출을 끝까지 본 것과 같은 상태로 바로 넘긴다.</summary>
    public void SkipIntro()
    {
        if (!_introRunning) return;

        StopAllCoroutines();
        _introRunning = false;

        transform.DOKill();
        transform.localScale = Vector3.one;
        consoleImage.gameObject.SetActive(true);
        _mengue.text = _mengueText.Substring(0, _mengueText.Length - 1);
        _startbutton.gameObject.SetActive(true);
        _exitbutton.gameObject.SetActive(true);
    }

    public void ClickStart()
    {
        SceneManager.LoadScene("MainGame");
    }
}
