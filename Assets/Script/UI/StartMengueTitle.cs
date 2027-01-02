using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using DG.Tweening;
using TMPro;

public class StartMengueTitle : MonoBehaviour
{
    public TextMeshProUGUI[] titleText;
    public GameClient _gameClient;

    public AudioSource _audio;

    public GameObject windowPanel;
    float _isWindowOpen = 3f;

    #region 타이틀 연출 건너뛰기
    private Vector3[] _titleScale;   // 글자들의 원래 크기 (흔들리는 도중에 건너뛰어도 되돌릴 수 있게)
    private bool _titleRunning;
    private readonly TaskSlot _title = new TaskSlot();
    private bool _clientStarted;
    #endregion

    private void Start()
    {
        _titleScale = new Vector3[titleText.Length];
        for (int i = 0; i < titleText.Length; i++)
        {
            titleText[i] = transform.GetChild(i).GetComponent<TextMeshProUGUI>();
            _titleScale[i] = titleText[i].transform.localScale;
        }
    }

    private void Update()
    {
        if (_titleRunning && GameInput.TakeEscape()) SkipTitle();
    }

    public void InputEndButton()
    {
        Application.Quit();
    }

    public void InputWindowButton()
    {
        windowPanel.transform.DOMoveY(-5 + _isWindowOpen, 0.4f).SetLink(gameObject);
        _isWindowOpen *= -1;
    }

    public void StartGame()
    {
        SetMengTitle(_title.Begin(this)).Forget();
    }

    private async UniTaskVoid SetMengTitle(CancellationToken stop)
    {
        // 주의: 이 시퀀스는 아래 0.7초 대기 중에 (빈 채로) 끝나 버리므로, 뒤의 seq.Append는 트윈을 묶지 못한다.
        // 그 결과 글자마다 '떨어지기'와 '흔들리기'가 동시에 재생되는 것이 원본 연출이라 그대로 둔다.
        Sequence seq = DOTween.Sequence();
        _titleRunning = true;
        _clientStarted = false;

        await Waits.Seconds(0.7f, stop);

        for (int i = 0; i < titleText.Length; i++)
        {
            titleText[i].gameObject.SetActive(true);
            seq.Append(titleText[i].transform.DOMoveY(0, 0.7f).SetLink(gameObject)).SetEase(Ease.InCirc);
            seq.Append(titleText[i].transform.DOShakeScale(1f, 0.26f).SetLink(gameObject));

            await Waits.Seconds(0.3f, stop);
            _audio.Play();
        }

        await Waits.Seconds(1f, stop);

        for (int i = 0; i < titleText.Length; i++)
        {
            titleText[i].gameObject.SetActive(false);
            await Waits.Seconds(0.05f, stop);
        }

        await Waits.Seconds(0.7f, stop);

        _clientStarted = true;
        _gameClient.StartGame();

        for (int i = 0; i < titleText.Length; i++)
        {
            titleText[i].transform.position += new Vector3(0, 7, 0);
            await Waits.Seconds(0.05f, stop);
        }
        _titleRunning = false;
        _title.End(stop);
    }

    /// <summary>
    /// 타이틀 연출을 끝까지 본 것과 같은 상태로 바로 넘긴다.
    /// (글자는 꺼진 채 위쪽 제자리로, 게임 창은 버튼까지 다 나온 상태로)
    /// </summary>
    public void SkipTitle()
    {
        if (!_titleRunning) return;

        _title.Stop();
        _titleRunning = false;

        for (int i = 0; i < titleText.Length; i++)
        {
            Transform letter = titleText[i].transform;
            letter.DOKill();

            // 끝까지 봤을 때의 위치: 0까지 떨어진 뒤 7만큼 올라간 자리
            Vector3 position = letter.position;
            position.y = 7f;
            letter.position = position;
            letter.localScale = _titleScale[i];
            titleText[i].gameObject.SetActive(false);
        }

        if (!_clientStarted) _gameClient.StartGame();
        _gameClient.SkipIntro();
    }
}
