using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투에 들어갈 때의 화면 전환. 띠 두 개가 양쪽에서 들어와 화면을 덮고, 그 위에 두 얼굴과 VS 가 부딪힌 뒤 걷힌다.
/// 화면이 다 덮인 순간(onCovered)에 필드 화면을 전투 화면으로 바꾸므로 바뀌는 순간이 보이지 않는다.
/// 2022년의 5초짜리 VS 연출을 같은 그림으로 1초가 안 되게 줄인 것이다.
/// </summary>
public class BattleEffect : MonoBehaviour
{
    public GameObject[] _battleEffectPanel;
    public TextMeshProUGUI[] _vs;
    public Image[] _profileImage;
    public Sprite[] _enemyprofile;

    private const float CoverTime = 0.18f;      // 띠가 들어와 화면을 덮는 시간
    private const float SlamTime = 0.14f;       // 얼굴과 VS 가 들어오는 시간
    private const float HoldTime = 0.26f;       // 부딪힌 뒤 머무는 시간
    private const float LeaveTime = 0.2f;      // 걷히는 시간

    /// <summary>화면이 덮인 뒤 띠가 걷히기 시작할 때까지의 시간. 전투 카메라가 이만큼 기다렸다가 움직이기 시작한다.</summary>
    public const float CoveredTime = SlamTime + HoldTime;

    private Sequence _sequence;
    private bool _skipping;

    private Vector3[] _panelHome;
    private Vector3[] _profileHome;
    private Vector3[] _vsHome;
    private Sprite _myPicture;      // 씬에 있는 내 얼굴 (맹그)

    private void Awake()
    {
        RememberHome();
    }

    // 씬에 놓인 자리(화면 밖)를 기억해 두고, 연출이 끝나면 그 자리로 돌려놓는다
    private void RememberHome()
    {
        if (_panelHome != null) return;

        _myPicture = _profileImage[0].sprite;
        _panelHome = new Vector3[_battleEffectPanel.Length];
        _profileHome = new Vector3[_profileImage.Length];
        _vsHome = new Vector3[_vs.Length];
        for (int i = 0; i < _battleEffectPanel.Length; i++) _panelHome[i] = _battleEffectPanel[i].transform.localPosition;
        for (int i = 0; i < _profileImage.Length; i++)
        {
            _profileHome[i] = _profileImage[i].transform.localPosition;
            _profileImage[i].rectTransform.sizeDelta = new Vector2(384f, 384f);      // 얼굴 16점 x 24
        }
        for (int i = 0; i < _vs.Length; i++) _vsHome[i] = _vs[i].transform.localPosition;
    }

    /// <summary>
    /// 전환을 시작한다. i: 0 일반 적, 1 보스 (얼굴 그림).
    /// onCovered: 화면이 다 덮였을 때 한 번. onDone: 띠가 다 걷혔을 때 한 번. 건너뛰어도(Skip) 둘 다 불린다.
    /// </summary>
    public void Play(Enemy enemy, Action onCovered, Action onDone)
    {
        RememberHome();
        if (_sequence != null && _sequence.IsActive()) _sequence.Kill();

        // 내 얼굴: 맹그는 씬에 있는 그림 그대로, 나머지는 고른 캐릭터의 얼굴
        _profileImage[0].sprite = Characters.Current == GameBalance.CharMeng ? _myPicture : PixelArt.Face(Characters.Current);
        // 상대의 얼굴: 흐헹헹과 뽀스는 씬에 연결된 그림, 나머지는 종류의 얼굴
        int i = enemy.IsBoss ? 1 : 0;
        bool scene = enemy.Kind.original && _enemyprofile != null && i < _enemyprofile.Length;
        _profileImage[1].sprite = scene ? _enemyprofile[i] : EnemyArt.Face(enemy.Kind);
        _profileImage[1].color = scene ? Color.white : EnemyArt.Tint(enemy.Kind);
        ResetToHome();
        SetShown(true);

        Transform left = _battleEffectPanel[0].transform;
        Transform right = _battleEffectPanel[1].transform;
        Transform me = _profileImage[0].transform;
        Transform foe = _profileImage[1].transform;
        Transform v = _vs[0].transform;
        Transform s = _vs[1].transform;

        Sequence seq = DOTween.Sequence().SetLink(gameObject);
        _sequence = seq;

        // 띠가 양쪽에서 들어와 화면을 덮는다
        seq.Append(left.DOLocalMoveX(120f, CoverTime).SetEase(Ease.OutCubic));
        seq.Join(right.DOLocalMoveX(120f, CoverTime).SetEase(Ease.OutCubic));
        seq.AppendCallback(() => { if (onCovered != null) onCovered(); });

        // 두 얼굴과 VS 가 부딪힌다
        seq.Append(me.DOLocalMoveX(-638f, SlamTime).SetEase(Ease.OutBack));
        seq.Join(foe.DOLocalMoveX(638f, SlamTime).SetEase(Ease.OutBack));
        seq.Join(v.DOLocalMoveX(-50f, SlamTime).SetEase(Ease.OutBack));
        seq.Join(s.DOLocalMoveX(73f, SlamTime).SetEase(Ease.OutBack));
        seq.AppendCallback(() => { if (!_skipping) SoundClips.Play(Sfx.VsClash); });
        seq.Append(me.DOShakePosition(0.18f, 40f, 60));
        seq.Join(foe.DOShakePosition(0.18f, 40f, 60));
        seq.Join(v.DOShakePosition(0.18f, 60f, 60));
        seq.Join(s.DOShakePosition(0.18f, 60f, 60));
        seq.AppendInterval(HoldTime - 0.18f);

        // 걷힌다
        seq.Append(left.DOLocalMoveX(2643.6f, LeaveTime).SetEase(Ease.InQuart));
        seq.Join(right.DOLocalMoveX(-2643.6f, LeaveTime).SetEase(Ease.InQuart));
        seq.Join(me.DOLocalMoveX(-1700f, LeaveTime).SetEase(Ease.InQuad));
        seq.Join(foe.DOLocalMoveX(1700f, LeaveTime).SetEase(Ease.InQuad));
        seq.Join(v.DOLocalMoveX(-1700f, LeaveTime).SetEase(Ease.InQuad));
        seq.Join(s.DOLocalMoveX(1700f, LeaveTime).SetEase(Ease.InQuad));

        seq.AppendCallback(() =>
        {
            ResetToHome();
            SetShown(false);
            if (onDone != null) onDone();
        });
    }

    private void ResetToHome()
    {
        for (int i = 0; i < _battleEffectPanel.Length; i++) _battleEffectPanel[i].transform.localPosition = _panelHome[i];
        for (int i = 0; i < _profileImage.Length; i++) _profileImage[i].transform.localPosition = _profileHome[i];
        for (int i = 0; i < _vs.Length; i++) _vs[i].transform.localPosition = _vsHome[i];
    }

    private void SetShown(bool shown)
    {
        for (int i = 0; i < _battleEffectPanel.Length; i++) _battleEffectPanel[i].SetActive(shown);
        for (int i = 0; i < _profileImage.Length; i++) _profileImage[i].gameObject.SetActive(shown);
    }

    /// <summary>
    /// 재생 중인 전환을 끝 상태로 넘긴다. 아직 불리지 않은 onCovered·onDone 은 그대로 불리고,
    /// 아직 나지 않은 효과음만 내지 않는다.
    /// </summary>
    public void Skip()
    {
        if (_sequence == null || !_sequence.IsActive()) return;

        _skipping = true;
        _sequence.Complete(true);
        _skipping = false;
    }
}
