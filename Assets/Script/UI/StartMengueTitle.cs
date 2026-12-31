using System.Collections;
using System.Collections.Generic;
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

    private void Start()
    {
        for (int i = 0; i < titleText.Length; i++)
        {
            titleText[i] = transform.GetChild(i).GetComponent<TextMeshProUGUI>();
        }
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
        StartCoroutine(SetMengTitle());
    }

    IEnumerator SetMengTitle()
    {
        // 주의: 이 시퀀스는 아래 0.7초 대기 중에 (빈 채로) 끝나 버리므로, 뒤의 seq.Append는 트윈을 묶지 못한다.
        // 그 결과 글자마다 '떨어지기'와 '흔들리기'가 동시에 재생되는 것이 원본 연출이라 그대로 둔다.
        Sequence seq = DOTween.Sequence();

        yield return Waits.Seconds(0.7f);

        for (int i = 0; i < titleText.Length; i++)
        {
            titleText[i].gameObject.SetActive(true);
            seq.Append(titleText[i].transform.DOMoveY(0, 0.7f).SetLink(gameObject)).SetEase(Ease.InCirc);
            seq.Append(titleText[i].transform.DOShakeScale(1f, 0.26f).SetLink(gameObject));

            yield return Waits.Seconds(0.3f);
            _audio.Play();
        }

        yield return Waits.Seconds(1f);

        for (int i = 0; i < titleText.Length; i++)
        {
            titleText[i].gameObject.SetActive(false);
            yield return Waits.Seconds(0.05f);
        }

        yield return Waits.Seconds(0.7f);

        _gameClient.StartGame();

        for (int i = 0; i < titleText.Length; i++)
        {
            titleText[i].transform.position += new Vector3(0, 7, 0);
            yield return Waits.Seconds(0.05f);
        }
    }
}
