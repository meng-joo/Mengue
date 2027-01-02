using System.Threading;
using Cysharp.Threading.Tasks;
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
    private readonly TaskSlot _intro = new TaskSlot();
    private Button _continueButton;   // 저장된 진행 상황이 있을 때만 만들어진다 (씬에는 없다)

    private void Update()
    {
        if (_introRunning && GameInput.TakeEscape()) SkipIntro();
    }

    public void StartGame()
    {
        gameObject.SetActive(true);
        transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutQuart).SetLink(gameObject);
        ActiveUI(_intro.Begin(this)).Forget();
    }

    public void ExitGame()
    {
        _intro.Stop();
        _introRunning = false;
        _mengue.text = "";
        transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.OutQuart).SetLink(gameObject);
        consoleImage.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }

    private async UniTaskVoid ActiveUI(CancellationToken stop)
    {
        _introRunning = true;
        consoleImage.gameObject.SetActive(true);

        await Waits.Seconds(0.5f, stop);

        for (int i = 0; i < _mengueText.Length; i++)
        {
            _mengue.text = _mengueText.Substring(0, i);
            _audio.Play();
            await Waits.Seconds(0.4f, stop);
        }

        _startbutton.gameObject.SetActive(true);
        ShowContinueButton();
        await Waits.Seconds(0.1f, stop);
        _exitbutton.gameObject.SetActive(true);
        _introRunning = false;
        _intro.End(stop);
    }

    /// <summary>창이 열리고 글자가 찍히는 연출을 끝까지 본 것과 같은 상태로 바로 넘긴다.</summary>
    public void SkipIntro()
    {
        if (!_introRunning) return;

        _intro.Stop();
        _introRunning = false;

        transform.DOKill();
        transform.localScale = Vector3.one;
        consoleImage.gameObject.SetActive(true);
        _mengue.text = _mengueText.Substring(0, _mengueText.Length - 1);
        _startbutton.gameObject.SetActive(true);
        ShowContinueButton();
        _exitbutton.gameObject.SetActive(true);
    }

    public void ClickStart()
    {
        SaveGame.Suspended = false;
        SceneManager.LoadScene("MainGame");
    }

    #region 이어하기
    public void ClickContinue()
    {
        if (GameSystem.Instance != null) GameSystem.Instance.ContinueGame();
        else ClickStart();
    }

    // 저장된 진행 상황이 있으면 Start와 Exit 사이에 Continue 버튼을 보여 준다
    private void ShowContinueButton()
    {
        if (!SaveGame.HasSave)
        {
            if (_continueButton != null) _continueButton.gameObject.SetActive(false);
            return;
        }

        if (_continueButton == null) _continueButton = CreateContinueButton();
        _continueButton.gameObject.SetActive(true);
    }

    // 씬 파일을 고치지 않으려고 Start 버튼을 복제해서 만든다
    private Button CreateContinueButton()
    {
        Button button = Instantiate(_startbutton, _startbutton.transform.parent);
        button.name = "ContinueButton";
        button.transform.SetSiblingIndex(_startbutton.transform.GetSiblingIndex() + 1);

        RectTransform start = (RectTransform)_startbutton.transform;
        RectTransform exit = (RectTransform)_exitbutton.transform;
        ((RectTransform)button.transform).anchoredPosition = (start.anchoredPosition + exit.anchoredPosition) * 0.5f;

        Text label = button.GetComponentInChildren<Text>(true);
        if (label != null) label.text = "Continue";

        // 복제하면 Start 버튼의 클릭 동작도 딸려 오므로 새 것으로 바꾼다
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(ClickContinue);
        return button;
    }
    #endregion
}
