using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RandomGacha : MonoBehaviour
{
    public TextMeshProUGUI skillExplanText;
    public PassiveButton[] passiveButtons;

    public PassiveData _playerPassiveData;

    public List<RandomItemValue> items = new List<RandomItemValue>();
    public int total = 0;

    public Image fadeImage;
    public Image[] passiveItem;
    public int count = 0;
    public Image screenWhite;

    public Button _showGachaItem;

    public Button _exitButton;
    
    public Sprite idleImage;
    public Image whiteImage;

    public string _name, _grade;

    public TextMeshProUGUI _itemName;
    public TextMeshProUGUI _itemGrade;

    private Color[] textColor = new Color[3];

    #region 저장·이어하기
    // 뽑은 아이템의 번호(items 기준)를 뽑은 순서대로 적어 둔다
    private readonly List<int> _acquiredItems = new List<int>();
    public IReadOnlyList<int> AcquiredItems { get { return _acquiredItems; } }

    /// <summary>뽑기 값을 낸 뒤 아이템이 정해지기 전까지 true. (이 사이에는 저장하지 않는다)</summary>
    public bool IsDrawPending { get; private set; }
    #endregion

    private void Start()
    {
        for (int i = 0; i < items.Count; i++)
        {
            total += items[i].weight;
            _playerPassiveData.activeItem.Add(items[i]);
        }
    }

    public void SetPassiveItem()
    {
        IsDrawPending = true;
        StartCoroutine(StartGachaEffect());
    }

    IEnumerator StartGachaEffect()
    {
        fadeImage.gameObject.SetActive(true);

        Color alphha = fadeImage.color;
        float wait = 0f;
        while (alphha.a <= 1)
        {
            alphha.a += 0.02f;
            fadeImage.color = alphha;
            wait += Pace.OneFrame;
            while (wait > Pace.Epsilon) { yield return null; wait -= Time.deltaTime; }
        }

        yield return Waits.Seconds(1.2f);

        RandomItemValue temp = StartGacha();

        passiveButtons[count].itemData = temp;
        
        passiveItem[count].sprite = temp.passiveImage;
        _name = temp.skillName;
        _grade = temp._ItemRating.ToString().Trim();
        
        count++;
        IsDrawPending = false;

        _showGachaItem.image.sprite = idleImage;
        _showGachaItem.transform.DOLocalMoveY(0, 0.4f).SetLink(gameObject);
    }

    public RandomItemValue StartGacha()
    {
        int weight = 0;
        int selectNum = 0;

        selectNum = Mathf.RoundToInt(total * Random.Range(0, 1f));

        for (int i = 0; i < items.Count; i++)
        {
            weight += Mathf.Max(items[i].weight, 0);

            if (selectNum <= weight)
            {
                RandomItemValue temp = new RandomItemValue(items[i]);
                _playerPassiveData.activeItem[i].isactive = true;
                total -= items[i].weight;
                items[i].weight = -1;
                _acquiredItems.Add(i);
                return temp;
            }
        }
        return null;
    }

    /// <summary>
    /// 이어하기: 저장돼 있던 아이템 하나를 연출 없이 뽑은 상태로 되돌린다. (StartGacha·StartGachaEffect가 하는 일과 같다)
    /// Start가 끝난 뒤에 불러야 한다.
    /// </summary>
    public void RestoreItem(int index)
    {
        if (index < 0 || index >= items.Count || items[index].weight < 0 || count >= passiveButtons.Length) return;

        RandomItemValue temp = new RandomItemValue(items[index]);
        _playerPassiveData.activeItem[index].isactive = true;
        total -= items[index].weight;
        items[index].weight = -1;
        _acquiredItems.Add(index);

        passiveButtons[count].itemData = temp;
        passiveItem[count].sprite = temp.passiveImage;
        count++;
    }

    public void GachaEffect()
    {
        Color pal = whiteImage.color;
        Color whitecolor = Color.white;
        pal.a = 0;

        Sequence seq = DOTween.Sequence().SetLink(gameObject);
        _showGachaItem.enabled = false;

        StartCoroutine(WhiteImage());

        if (_grade == "Gold" || _grade == "Platinum" || _grade == "Meng")
        {
            SoundClips.instance.GahcaSound(0);
            seq.Append(whiteImage.DOColor(whitecolor, 1.5f));
            seq.Join(_showGachaItem.transform.DOShakePosition(3.4f, 35, 50)); 
            seq.Join(_showGachaItem.transform.DOScale(1.8f, 2.7f));
            screenWhite.gameObject.SetActive(true);
            if (_grade == "Gold")
            {
                whitecolor.b -= 1;
                whitecolor.a = 1;
                seq.Insert(1.5f, whiteImage.DOColor(whitecolor, 2));
            }
            else if (_grade == "Platinum")
            {
                whitecolor.r -= 1;
                whitecolor.a = 1;
                seq.Insert(1.5f, whiteImage.DOColor(whitecolor, 2));
            }
            else if (_grade == "Meng")
            {
                whitecolor.b -= 1;
                whitecolor.g -= 0.7f;
                whitecolor.a = 1;
                seq.Insert(1.5f, whiteImage.DOColor(whitecolor, 2));
            }
            seq.Append(screenWhite.DOFade(1, 0.08f));
        }
        else { SoundClips.instance.GahcaSound(1); seq.Append(_showGachaItem.transform.DOShakePosition(2.3f, 30, 30)); seq.Join(_showGachaItem.transform.DOScale(1.4f, 2)); }

        seq.AppendCallback(() =>
        {
            _showGachaItem.image.sprite = passiveItem[count - 1].sprite;
            whiteImage.color = pal;

            whiteImage.gameObject.SetActive(false);
        });
        
        seq.Append(_showGachaItem.transform.DOScale(1, 0.1f));
        seq.Join(screenWhite.DOFade(0, 0.8f));
        seq.AppendCallback(() => screenWhite.gameObject.SetActive(false));

        seq.AppendInterval(1f);
        seq.Append(_showGachaItem.transform.DOLocalMoveY(170, 0.3f));
        seq.AppendCallback(() => 
        {
            _itemName.gameObject.SetActive(true);
            _itemName.text = _name + " ";
        });

        seq.AppendCallback(() =>
        {
            VertexGradient ver = _itemGrade.colorGradient;
            _itemGrade.gameObject.SetActive(true);

            if (_grade == "Bronze") 
            {
                ColorUtility.TryParseHtmlString("#4F2B15FF", out textColor[0]);
                ColorUtility.TryParseHtmlString("#BE6D2AFF", out textColor[1]);
                ColorUtility.TryParseHtmlString("#713115FF", out textColor[2]);
            }

            else if(_grade == "Silver")
            {
                ColorUtility.TryParseHtmlString("#6A6A6AFF", out textColor[0]);
                ColorUtility.TryParseHtmlString("#484848FF", out textColor[1]);
                ColorUtility.TryParseHtmlString("#1A1A1AFF", out textColor[2]);
            }

            else if(_grade == "Gold")
            {
                ColorUtility.TryParseHtmlString("#FFDA68FF", out textColor[0]);
                ColorUtility.TryParseHtmlString("#B08502FF", out textColor[1]);
                ColorUtility.TryParseHtmlString("#F1C53EFF", out textColor[2]);
            }

            else if(_grade == "Platinum")
            {
                ColorUtility.TryParseHtmlString("#2AEBFFFF", out textColor[0]);
                ColorUtility.TryParseHtmlString("#11AD89FF", out textColor[1]);
                ColorUtility.TryParseHtmlString("#40FF7FFF", out textColor[2]);
            }

            else if (_grade == "Meng")
            {
                ColorUtility.TryParseHtmlString("#FF5623FF", out textColor[0]);
                ColorUtility.TryParseHtmlString("#FF1B00FF", out textColor[1]);
                ColorUtility.TryParseHtmlString("#FF4800FF", out textColor[2]);
            }

            ver.topLeft = textColor[0];
            ver.bottomLeft = textColor[1];
            ver.bottomRight = textColor[2];

            _itemGrade.colorGradient = ver;

            _itemGrade.text = _grade + " ";
        });
        
        seq.Append(_exitButton.transform.DOLocalMoveY(-403, 0.1f));
    }

    IEnumerator WhiteImage()
    {
        Color alphaa = whiteImage.color;
        whiteImage.gameObject.SetActive(true);
        float wait = 0f;
        while (alphaa.a <= 1)
        {
            alphaa.a += 0.01f;
            whiteImage.color = alphaa;
            wait += Pace.OneFrame;
            while (wait > Pace.Epsilon)
            {
                yield return null;
                wait -= Time.deltaTime;
                // 높은 등급은 같은 이미지에 색 트윈이 함께 돌고 있다. 쉬는 프레임에도 원본처럼 이 값이 보이게 다시 덮는다.
                if (wait > Pace.Epsilon) whiteImage.color = alphaa;
            }
        }
    }

    public void GachaExitButton()
    {
        StartCoroutine(Exit());
    }

    IEnumerator Exit()
    {
        _showGachaItem.transform.DOLocalMoveY(-830, 0.18f).SetLink(gameObject);
        _exitButton.transform.DOLocalMoveY(-760, 0.1f).SetLink(gameObject);

        yield return Waits.Seconds(1f);
        SoundClips.instance.PlayStoreBgm();

        PlayerBehave.instance._storeUI.UpdatePriceText();

        Color alphha = fadeImage.color;
        float wait = 0f;
        while (alphha.a >= 0)
        {
            alphha.a -= 0.02f;
            fadeImage.color = alphha;
            wait += Pace.OneFrame;
            while (wait > Pace.Epsilon) { yield return null; wait -= Time.deltaTime; }
        }
        Moving._isGacha = false;

        _itemName.text = " ";
        _itemGrade.text = " ";
        _showGachaItem.enabled = true;
        fadeImage.gameObject.SetActive(false);
    }
}
