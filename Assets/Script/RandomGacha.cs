using System.Threading;
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 아이템 뽑기와 아이템 목록(items). 상태창의 장착 칸 5개도 여기서 그린다.
/// 뽑은 아이템은 전부 보관함(GameManager.Run.ownedItems)에 들어가고, 장착 칸이 비어 있으면 바로 장착된다.
/// 같은 아이템은 두 번 나오지 않는다.
/// </summary>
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

    private Sprite _emptySlotSprite;
    private int _lastDrawn = -1;
    private bool _lastEquipped;
    private bool _exiting;

    /// <summary>빈 장착 칸에 보이는 그림.</summary>
    public Sprite EmptySlotSprite
    {
        get { return _emptySlotSprite; }
    }

    private void Awake()
    {
        _emptySlotSprite = passiveItem != null && passiveItem.Length > 0 && passiveItem[0] != null ? passiveItem[0].sprite : idleImage;

        // 설명 칸은 장착 칸에 마우스를 올렸을 때만 보인다
        if (skillExplanText != null) skillExplanText.gameObject.SetActive(false);

        // 뽑는 화면의 상자(아이템 그림 32점 x 9)와 글씨
        _showGachaItem.image.rectTransform.sizeDelta = new Vector2(288f, 288f);
        whiteImage.rectTransform.sizeDelta = new Vector2(288f, 288f);
        _exitButton.image.type = Image.Type.Simple;
        UiKit.SizeByDots(_exitButton.image, UiKit.BigDot);
        StyleText(_itemName, 42f);
        StyleText(_itemGrade, 42f);
        _itemName.rectTransform.sizeDelta = new Vector2(1100f, 170f);
    }

    private static void StyleText(TextMeshProUGUI text, float size)
    {
        UiKit.UseGameFont(text);
        text.enableAutoSizing = false;
        text.fontSize = size;
    }

    private void Start()
    {
        RefreshEquipped();
    }

    #region 아이템 정보
    /// <summary>아직 뽑지 않은 아이템 수.</summary>
    public int RemainingCount
    {
        get
        {
            RunData run = GameManager.Run;
            int remaining = 0;
            for (int i = 0; i < items.Count; i++)
            {
                if (!run.Owns(i)) remaining++;
            }
            return remaining;
        }
    }

    public string Describe(int item)
    {
        if (item < 0 || item >= items.Count) return "";
        return ItemInfo.Describe(item, items[item].itemText);
    }

    /// <summary>등급에 맞는 글자색 (위, 아래 왼쪽, 아래 오른쪽).</summary>
    public static void GradeColors(ItemRating rating, Color[] colors)
    {
        string top, bottomLeft, bottomRight;

        switch (rating)
        {
            case ItemRating.Silver: top = "#6A6A6AFF"; bottomLeft = "#484848FF"; bottomRight = "#1A1A1AFF"; break;
            case ItemRating.Gold: top = "#FFDA68FF"; bottomLeft = "#B08502FF"; bottomRight = "#F1C53EFF"; break;
            case ItemRating.Platinum: top = "#2AEBFFFF"; bottomLeft = "#11AD89FF"; bottomRight = "#40FF7FFF"; break;
            case ItemRating.Meng: top = "#FF5623FF"; bottomLeft = "#FF1B00FF"; bottomRight = "#FF4800FF"; break;
            default: top = "#4F2B15FF"; bottomLeft = "#BE6D2AFF"; bottomRight = "#713115FF"; break;
        }

        ColorUtility.TryParseHtmlString(top, out colors[0]);
        ColorUtility.TryParseHtmlString(bottomLeft, out colors[1]);
        ColorUtility.TryParseHtmlString(bottomRight, out colors[2]);
    }

    /// <summary>등급 이름을 글자로 쓸 때의 색 (어두운 바탕에서도 읽히는 밝기). TMP 색 태그에 넣을 수 있는 #RRGGBB.</summary>
    public static string GradeLabelColor(ItemRating rating)
    {
        switch (rating)
        {
            case ItemRating.Silver: return "#C8C8C8";
            case ItemRating.Gold: return "#FFDA68";
            case ItemRating.Platinum: return "#2AEBFF";
            case ItemRating.Meng: return "#FF5623";
            default: return "#C98A4B";
        }
    }

    /// <summary>상태창의 장착 칸 5개를 지금 장착 상태로 다시 그린다.</summary>
    public void RefreshEquipped()
    {
        RunData run = GameManager.Run;
        count = run.EquippedCount();

        for (int i = 0; i < passiveItem.Length && i < run.equipped.Length; i++)
        {
            int item = run.equipped[i];
            bool filled = item >= 0 && item < items.Count;

            passiveItem[i].sprite = filled ? items[item].passiveImage : _emptySlotSprite;
            if (i < passiveButtons.Length && passiveButtons[i] != null)
            {
                passiveButtons[i].itemIndex = filled ? item : -1;
                passiveButtons[i].itemData = filled ? items[item] : null;
            }
        }
    }
    #endregion

    #region 뽑기
    /// <summary>
    /// 뽑기를 시작한다. 무엇이 나올지는 여기서 바로 정해서 기록해 둔다.
    /// (연출 도중에 게임을 꺼도 값을 낸 아이템이 사라지지 않게)
    /// </summary>
    public void SetPassiveItem()
    {
        int item = StartGacha();
        if (item < 0)
        {
            GameManager._isGacha = false;
            return;
        }

        StartGachaEffect(destroyCancellationToken).Forget();
    }

    /// <summary>남은 아이템 중 하나를 가중치에 따라 뽑아 보관함에 넣는다. 남은 것이 없으면 -1.</summary>
    public int StartGacha()
    {
        RunData run = GameManager.Run;

        total = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (!run.Owns(i)) total += Mathf.Max(1, items[i].weight);
        }
        if (total == 0) return -1;

        int pick = Random.Range(0, total);
        int drawn = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (run.Owns(i)) continue;

            pick -= Mathf.Max(1, items[i].weight);
            if (pick < 0)
            {
                drawn = i;
                break;
            }
        }
        if (drawn < 0) return -1;

        run.ownedItems.Add(drawn);
        if (drawn == ItemInfo.Fate && run.fateStat < 0) run.fateStat = Random.Range(0, 3);

        int slot = run.FirstFreeSlot();
        _lastEquipped = slot >= 0;
        if (_lastEquipped) run.equipped[slot] = drawn;

        _lastDrawn = drawn;
        _name = items[drawn].skillName;
        _grade = items[drawn]._ItemRating.ToString().Trim();

        GameManager.Recalculate();
        RefreshEquipped();
        SaveGame.Save();
        return drawn;
    }

    private async UniTaskVoid StartGachaEffect(CancellationToken stop)
    {
        fadeImage.gameObject.SetActive(true);

        // 원본은 한 프레임에 0.02씩 올렸다. 주사율과 무관하게 60프레임 때의 속도로 진행한다.
        Color alphha = fadeImage.color;
        float wait = 0f;
        while (alphha.a <= 1)
        {
            alphha.a += 0.02f;
            fadeImage.color = alphha;
            wait += Pace.OneFrame;
            while (wait > Pace.Epsilon) { await Waits.Frame(stop); wait -= Time.deltaTime; }
        }

        await Waits.Seconds(1.2f, stop);

        _showGachaItem.image.sprite = idleImage;
        _showGachaItem.enabled = true;
        _showGachaItem.transform.DOLocalMoveY(0, 0.4f).SetLink(gameObject);
    }

    /// <summary>물음표 상자를 눌렀을 때: 등급에 맞는 연출 뒤에 아이템을 보여 준다. (씬의 버튼이 부른다)</summary>
    public void GachaEffect()
    {
        if (_lastDrawn < 0) return;

        RandomItemValue item = items[_lastDrawn];
        Color pal = whiteImage.color;
        Color whitecolor = Color.white;
        pal.a = 0;

        Sequence seq = DOTween.Sequence().SetLink(gameObject);
        _showGachaItem.enabled = false;

        WhiteImage(destroyCancellationToken).Forget();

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
            _showGachaItem.image.sprite = item.passiveImage;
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
            string where = _lastEquipped ? "바로 꼈다" : "낄 자리가 없어서 가방에 넣었다 (가방에서 바꿔 낄 수 있다)";
            _itemName.gameObject.SetActive(true);
            _itemName.text = $"{_name} \n<size=52%>{Describe(_lastDrawn)}\n<color=#BBBBBB>{where}</color></size>";
        });

        seq.AppendCallback(() =>
        {
            VertexGradient ver = _itemGrade.colorGradient;
            _itemGrade.gameObject.SetActive(true);

            GradeColors(item._ItemRating, textColor);

            ver.topLeft = textColor[0];
            ver.bottomLeft = textColor[1];
            ver.bottomRight = textColor[2];

            _itemGrade.colorGradient = ver;

            _itemGrade.text = _grade + " ";

            bool rare = _grade == "Gold" || _grade == "Platinum" || _grade == "Meng";
            SoundClips.Play(Sfx.ItemReveal, rare ? 1f : 0.7f, rare ? 1f : 0.8f);
        });

        seq.Append(_exitButton.transform.DOLocalMoveY(-403, 0.1f));
    }

    private async UniTaskVoid WhiteImage(CancellationToken stop)
    {
        // 원본은 한 프레임에 0.01씩 올렸다. 주사율과 무관하게 60프레임 때의 속도로 진행한다.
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
                await Waits.Frame(stop);
                wait -= Time.deltaTime;
                // 같은 이미지의 색을 DOTween도 움직이고 있다(등급 연출). 원본처럼 매 프레임 이 값으로 덮어쓴다.
                if (wait > Pace.Epsilon) whiteImage.color = alphaa;
            }
        }
    }

    /// <summary>뽑기 화면을 닫는다. (씬의 버튼이 부른다)</summary>
    public void GachaExitButton()
    {
        if (_exiting) return;
        Exit(destroyCancellationToken).Forget();
    }

    private async UniTaskVoid Exit(CancellationToken stop)
    {
        _exiting = true;
        _showGachaItem.transform.DOLocalMoveY(-830, 0.18f).SetLink(gameObject);
        _exitButton.transform.DOLocalMoveY(-760, 0.1f).SetLink(gameObject);

        await Waits.Seconds(1f, stop);
        SoundClips.instance.PlayStoreBgm();

        Color alphha = fadeImage.color;
        float wait = 0f;
        while (alphha.a >= 0)
        {
            alphha.a -= 0.02f;
            fadeImage.color = alphha;
            wait += Pace.OneFrame;
            while (wait > Pace.Epsilon) { await Waits.Frame(stop); wait -= Time.deltaTime; }
        }
        GameManager._isGacha = false;

        _itemName.text = " ";
        _itemGrade.text = " ";
        _showGachaItem.enabled = true;
        fadeImage.gameObject.SetActive(false);
        _lastDrawn = -1;
        _exiting = false;

        if (PlayerBehave.instance != null) PlayerBehave.instance.PassiveApply();
    }
    #endregion
}
