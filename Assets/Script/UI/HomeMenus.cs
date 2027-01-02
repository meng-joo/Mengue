using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// 집의 건물에서 하는 일: 훈련장(막기 연습과 시험), 대장간(낀 아이템을 두드린다), 오락실(높을까 낮을까).
/// 고르는 창은 모두 <see cref="ListPanel"/> 하나를 쓴다. 도감은 <see cref="BookPanel"/>, 대자보는 <see cref="QuestPanel"/> 이다.
/// 씬에는 없고 <see cref="SpecialTiles"/> 가 실행 중에 붙인다. 수치는 GameBalance 의 "집의 건물" 구역.
/// </summary>
public class HomeMenus : MonoBehaviour
{
    // 안 된다는 소리를 내고 까닭을 보여 준다
    private static string Refuse(string why)
    {
        SoundClips.Play(Sfx.Denied);
        return why;
    }

    #region 훈련장
    private const int LessonSteady = 0;
    private const int LessonMixed = 1;
    private const int LessonExam = 2;

    private const float DummyFar = 1.75f;       // 허수아비가 서 있는 곳 (나에게서 떨어진 칸)
    private const float DummyBack = 2.15f;      // 덤비기 전에 물러나는 곳
    private const float DummyHit = 0.8f;
    private const float DummyStrike = 0.16f;    // 달려드는 시간

    private GameObject _dummy;
    private Material _dummyMaterial;

    /// <summary>연습이나 시험을 하는 중인지.</summary>
    public bool IsTraining { get; private set; }

    /// <summary>훈련장의 창을 연다. word: 방금 한 연습이나 시험의 결과 (없으면 고른 줄의 설명).</summary>
    public void OpenTraining(PlayerBehave player, int selected = 0, string word = null)
    {
        int picked = -1;
        ListPanel.Instance.Open("훈련장", LessonRows, index =>
        {
            if (index == LessonExam && !ExamReady) return Refuse(LessonHint(index));
            picked = index;
            return null;
        },
        selected, word ?? LessonHint(selected), () =>
        {
            if (picked >= 0) Train(player, picked, destroyCancellationToken).Forget();
        }, false, LessonHint);
    }

    private static bool ExamPassedAll
    {
        get { return GameManager.Run.training >= GameBalance.ExamCount; }
    }

    // 연습은 처음부터 할 수 있고, 시험은 적을 어느 만큼 잡아야 열린다
    private static bool ExamOpen
    {
        get { return Buildings.IsOpen(Buildings.Training); }
    }

    // 시험은 한 번 보면 동굴에서 적을 잡고 와야 다시 볼 수 있다
    private static bool ExamReady
    {
        get { return ExamOpen && !ExamPassedAll && GameManager.Run.kills > GameManager.Run.examKills; }
    }

    private static string RewardName(int stage)
    {
        switch (GameBalance.ExamReward(stage))
        {
            case GameBalance.UpgradeAttack: return $"공격력 +{GameBalance.AttackPerLevel}";
            case GameBalance.UpgradeHealth: return $"체력 +{GameBalance.HealthPerLevel}";
            case GameBalance.UpgradeDefence: return $"방어력 +{GameBalance.DefencePerLevel}";
        }
        return $"이속 +{GameBalance.SpeedPerLevel}";
    }

    private static List<ListPanel.Row> LessonRows()
    {
        int stage = GameManager.Run.training;
        return new List<ListPanel.Row>
        {
            new ListPanel.Row { text = "연습: 똑같은 빠르기", right = $"{GameBalance.PracticeRings}번" },
            new ListPanel.Row { text = "연습: 제멋대로", right = $"{GameBalance.PracticeRings}번" },
            !ExamOpen ? new ListPanel.Row { text = "시험", right = Buildings.Condition(Buildings.Training), off = true }
                : ExamPassedAll ? new ListPanel.Row { text = "시험을 모두 통과했다", off = true }
                : new ListPanel.Row { text = $"시험 {stage + 1}단계", right = RewardName(stage), off = !ExamReady },
        };
    }

    private static string LessonHint(int lesson)
    {
        switch (lesson)
        {
            case LessonSteady: return "줄어드는 고리가 가운데 고리와 겹칠 때 누른다.\n다치지 않으니 마음껏 틀려도 된다. (Esc 그만하기)";
            case LessonMixed: return "고리가 멈칫하기도 하고 갑자기 빨라지기도 한다.\n동굴의 적은 이렇게 덤빈다. (Esc 그만하기)";
        }
        if (!ExamOpen) return $"통과할 때마다 강해지는 시험이다.\n적을 {GameBalance.OpenTrainingKills}마리 잡으면 볼 수 있다.";
        if (ExamPassedAll) return "더 배울 것이 없다!";
        string need = $"{GameBalance.ExamRings}번 중 {GameBalance.ExamNeed(GameManager.Run.training)}번을 완벽하게 막으면 강해진다.";
        return ExamReady ? need + "\n한 번 보면 동굴에서 적을 잡고 와야 다시 볼 수 있다." : need + "\n동굴에서 적을 잡고 오면 다시 볼 수 있다.";
    }

    private static ParryRing RingFor(int lesson)
    {
        if (lesson == LessonExam) return ParryRing.Roll(GameBalance.ExamLevel(GameManager.Run.training), GameBalance.ExamLikeBoss(GameManager.Run.training));
        float time = Random.Range(GameBalance.ParryRingTimeMin, GameBalance.ParryRingTimeMax);
        ParryRing.Move move = lesson == LessonSteady ? ParryRing.Move.Steady : (ParryRing.Move)Random.Range(0, 3);
        return ParryRing.Make(move, time, Random.Range(GameBalance.ParryPauseMin, GameBalance.ParryPauseMax));
    }

    // 허수아비가 덤비고, 나는 고리에 맞춰 막는다. 전투와 같은 고리이고 같은 시간에 눌러야 한다. 놓쳐도 다치지 않는다
    private async UniTaskVoid Train(PlayerBehave player, int lesson, CancellationToken stop)
    {
        PlayerBehave._playerState = PlayerBehave.PlayerState.INEVENT;
        IsTraining = true;
        bool exam = lesson == LessonExam;
        if (exam)
        {
            GameManager.Run.examKills = GameManager.Run.kills;
            SaveGame.Save();        // 시험을 보다가 꺼도 본 것이다
        }

        Vector3 me = new Vector3(player.GridX, 0f, player.GridZ);
        float side = player.GridX > 0 ? -1f : 1f;       // 집 안쪽에서 덤빈다
        ShowDummy(me, side, DummyFar);
        Fx.Play(Fx.Clip.Poof, _dummy.transform.position + Vector3.up * 0.3f, Color.white, 1.2f);
        SoundClips.Play(Sfx.Encounter, 0.7f);
        bool quit = await QuitWithin(0.7f, stop);

        int total = exam ? GameBalance.ExamRings : GameBalance.PracticeRings, perfect = 0, good = 0, done = 0;
        ParryUI parry = ParryUI.Instance;
        while (done < total && !quit)
        {
            ParryRing ring = RingFor(lesson);
            parry.Begin(ring, () => me, GameBalance.ParryPerfectWindow, GameBalance.ParryGoodWindow, GameBalance.ParryLateGrace, $"{done + 1}/{total}");
            SoundClips.Play(Sfx.Windup);

            bool swung = false;
            while (!parry.Finished && !quit)
            {
                float left = parry.Remaining;
                if (!swung && left <= DummyStrike)
                {
                    swung = true;
                    SoundClips.Play(Sfx.Swing);
                }
                // 천천히 물러났다가, 고리가 겹치는 순간에 닿게 달려든다
                float back = Mathf.Clamp01(1f - (left - DummyStrike) / Mathf.Max(0.1f, ring.duration - DummyStrike));
                ShowDummy(me, side, left > DummyStrike ? Mathf.Lerp(DummyFar, DummyBack, back) : Mathf.Lerp(DummyHit, DummyBack, Mathf.Clamp01(left / DummyStrike)));
                await Waits.Frame(stop);
                quit = WantsQuit;
            }
            if (quit)
            {
                parry.Cancel();
                break;
            }

            done++;
            Vector3 hit = me + new Vector3(side * 0.5f, 0.5f, 0f);
            if (parry.Outcome == ParryUI.Result.Perfect)
            {
                perfect++;
                parry.ShowResult("완벽!");
                Fx.Play(Fx.Clip.Sparkle, hit, Color.white, 1.5f);
                Fx.Chips(hit, Color.white, 6, 4f, 0.16f, 0.4f, new Vector3(side, 0f, 0f), 60f);
                SoundClips.Play(Sfx.Parry);
            }
            else if (parry.Outcome == ParryUI.Result.Good)
            {
                good++;
                parry.ShowResult("막았다!");
                Fx.Chips(hit, Color.white, 4, 3f, 0.14f, 0.35f, new Vector3(side, 0f, 0f), 60f);
                SoundClips.Play(Sfx.Guard);
            }
            else
            {
                FloatingText.Spawn(me + new Vector3(0f, 0.8f, 0.9f), "놓쳤다!", 5f, 0.3f, 0.6f);
                Fx.Play(Fx.Clip.Burst, me + Vector3.up * 0.5f, new Color(1f, 0.75f, 0.35f, 1f), 1.3f);
                SoundClips.Play(Sfx.Hurt, 0.7f);
            }

            // 막으면 튕겨 나가고, 놓치면 천천히 돌아간다
            float from = parry.Outcome == ParryUI.Result.Perfect ? DummyBack + 0.3f : DummyHit;
            for (float time = 0f; time < 0.3f && !quit; time += Time.deltaTime)
            {
                ShowDummy(me, side, Mathf.Lerp(from, DummyFar, time / 0.3f));
                await Waits.Frame(stop);
                quit = WantsQuit;
            }
            if (!quit) quit = await QuitWithin(0.2f, stop);
        }

        Fx.Play(Fx.Clip.Poof, _dummy.transform.position + Vector3.up * 0.3f, Color.white, 1.2f);
        _dummy.SetActive(false);
        await Waits.Seconds(0.25f, stop);

        string word = exam ? Grade(player, perfect) : done == 0 ? null : $"완벽 막기 {perfect}번, 막기 {good}번, 놓침 {done - perfect - good}번.\n{Advice(perfect, done)}";
        IsTraining = false;
        PlayerBehave._playerState = PlayerBehave.PlayerState.IDLE;
        OpenTraining(player, lesson, word);
    }

    private static bool WantsQuit
    {
        get { return !PauseMenu.IsOpen && GameInput.TakeEscape(); }
    }

    // 그만큼 기다린다. 그 사이에 Esc 를 누르면 바로 true (그만하기)
    private static async UniTask<bool> QuitWithin(float seconds, CancellationToken stop)
    {
        for (float time = 0f; time < seconds; time += Time.deltaTime)
        {
            await Waits.Frame(stop);
            if (WantsQuit) return true;
        }
        return false;
    }

    private static string Advice(int perfect, int done)
    {
        if (perfect * 2 >= done) return "이 정도면 어떤 적도 무섭지 않다!";
        if (perfect > 0) return "조금씩 늘고 있다.";
        return "두 고리가 딱 겹치는 순간에 눌러 보자.";
    }

    // 시험의 결과. 통과하면 상점에서 한 단계 올린 것과 똑같이 강해진다
    private static string Grade(PlayerBehave player, int perfect)
    {
        RunData run = GameManager.Run;
        int need = GameBalance.ExamNeed(run.training);
        if (perfect < need)
        {
            SaveGame.Save();
            SoundClips.Play(Sfx.Lose);
            return $"떨어졌다... 완벽 막기 {perfect}번 ({need}번이 필요하다).\n동굴에서 적을 잡고 오면 다시 볼 수 있다.";
        }

        int attack = GameManager.Attack, health = GameManager.MaxHealth, defence = GameManager.Defence, speed = GameManager.Speed;
        run.training++;
        player.PassiveApply();
        GameManager.Heal(GameManager.MaxHealth - health);       // 상점의 체력 강화처럼 오른 만큼 체력도 찬다
        player._stateUI.UpdateStateText();
        SaveGame.Save();
        SoundClips.Play(Sfx.Upgrade);

        string grown = GameManager.Attack != attack ? $"공격력 {attack} → {GameManager.Attack}"
            : GameManager.MaxHealth != health ? $"체력 {health} → {GameManager.MaxHealth}"
            : GameManager.Defence != defence ? $"방어력 {defence} → {GameManager.Defence}" : $"이속 {speed} → {GameManager.Speed}";
        return $"합격! 완벽 막기 {perfect}번!\n{grown}";
    }

    private void ShowDummy(Vector3 me, float side, float distance)
    {
        if (_dummy == null)
        {
            Sprite sprite = PixelArt.Dummy;
            _dummyMaterial = Fx.NewBlended(sprite.texture, "Training_Dummy");
            _dummy = SpecialTiles.NewQuad("TrainingDummy", transform, _dummyMaterial, 0f, new Vector3(1.05f * sprite.texture.width / sprite.texture.height, 1.05f, 1f)).gameObject;
        }
        _dummy.transform.position = me + new Vector3(side * distance, 0.35f, 0.1f);
        _dummy.SetActive(true);
    }
    #endregion

    #region 대장간
    /// <summary>대장간의 창을 연다: 낀 아이템 셋 중 하나를 두드린다.</summary>
    public void OpenForge(PlayerBehave player)
    {
        int first = 0;
        while (first < Gear.SlotCount - 1 && !Gear.CanForge(GameManager.Run.gearWorn[first])) first++;
        ListPanel.Instance.Open("대장간", ForgeRows, slot => Hammer(player, slot), first, ForgeHint(first), null, true, ForgeHint);
    }

    private static int ForgeCost(int code)
    {
        return GameManager.Discount(Gear.ForgePrice(code));
    }

    private static List<ListPanel.Row> ForgeRows()
    {
        RunData run = GameManager.Run;
        List<ListPanel.Row> rows = new List<ListPanel.Row>();
        for (int slot = 0; slot < Gear.SlotCount; slot++)
        {
            int code = run.gearWorn[slot];
            GearInfo info = Gear.Info(code);
            if (info == null)
            {
                rows.Add(new ListPanel.Row { text = Gear.SlotName(slot), right = "끼지 않았다", off = true });
                continue;
            }

            bool more = Gear.CanForge(code);
            rows.Add(new ListPanel.Row
            {
                icon = GearArt.Icon(info.shape), tint = Gear.Tint(code), text = Gear.Name(code),
                right = more ? $"${ForgeCost(code):N0}" : "다 두드렸다", off = !more || run.money < ForgeCost(code),
            });
        }
        return rows;
    }

    // 그 아이템을 두드리면 어떻게 되는지
    private static string ForgeHint(int slot)
    {
        int code = GameManager.Run.gearWorn[slot];
        if (Gear.Info(code) == null) return $"끼고 있는 {Josa.Attach(Gear.SlotName(slot), "이", "가")} 없다.\n낀 것만 두드릴 수 있다.";
        if (!Gear.CanForge(code)) return $"{Gear.StatText(code)}\n더는 두드릴 수 없다.";
        return $"지금   {Gear.StatText(code)}\n다음   {Gear.StatText(code + 1)}";
    }

    private static string Hammer(PlayerBehave player, int slot)
    {
        RunData run = GameManager.Run;
        int code = run.gearWorn[slot];
        if (!Gear.CanForge(code)) return Refuse(ForgeHint(slot));
        int price = ForgeCost(code);
        if (run.money < price) return Refuse("돈이 모자란다.");

        GameManager.AddMoney(-price);
        Gear.Forge(run, slot);
        player.PassiveApply();
        SaveGame.Save();
        SoundClips.Play(Sfx.Upgrade);
        ListPanel.Instance.Bump(slot);
        return $"깡! 깡! 깡! {Josa.Attach(Gear.Name(run.gearWorn[slot]), "이", "가")} 되었다!\n{ForgeHint(slot).Split('\n')[0]}";
    }
    #endregion

    #region 오락실 (높을까 낮을까)
    private const float CardWidth = 96f;
    private const float CardHeight = 126f;
    private const float CardGap = 15f;

    private int _pot;                                       // 걸린 돈. 0 이면 아직 하고 있지 않다
    private readonly List<int> _cards = new List<int>();    // 지금까지 나온 카드
    private InkButton[] _cardFrames;                        // 창 위쪽에 늘어놓은 카드 (처음 한 장 + 맞힐 수 있는 횟수)
    private TextMeshProUGUI[] _cardTexts;

    /// <summary>오락실의 창을 연다. 카드 한 장을 보고 다음 카드가 더 높을지 낮을지 맞힌다.</summary>
    public void OpenArcade(PlayerBehave player)
    {
        _pot = 0;
        _cards.Clear();
        ShowCards(false);
        ListPanel.Instance.Open("높을까 낮을까", CardRows, PlayCard, 0, CardRule(), () =>
        {
            // 하다가 창을 닫으면 그때까지 딴 돈을 받는다
            if (_pot > 0) Cash();
            player._stateUI.UpdateStateText();
            SaveGame.Save();
            if (GameManager.ReachedGoal) player.PlayerWin();
        }, true, null, CardHeight + 22f);
    }

    // 나온 카드를 차례로 늘어놓는다. 마지막 것이 흰색이고, 틀린 카드는 점선이다
    private void ShowCards(bool lost)
    {
        if (_cardFrames == null) BuildCards();

        for (int i = 0; i < _cardFrames.Length; i++)
        {
            bool last = i == _cards.Count - 1;
            _cardTexts[i].text = i < _cards.Count ? _cards[i].ToString() : i == _cards.Count && _pot > 0 ? "?" : "";
            _cardFrames[i].Off = i >= _cards.Count || (last && lost);
            _cardFrames[i].Picked = last && !lost;
        }
        if (_cards.Count == 0) return;

        // 새 카드는 뒤집히며 나온다
        Transform card = _cardFrames[_cards.Count - 1].transform;
        card.DOKill();
        card.localScale = new Vector3(0f, 1.1f, 1f);
        card.DOScale(1f, 0.16f).SetEase(Ease.OutBack).SetLink(card.gameObject);
    }

    private void BuildCards()
    {
        int count = GameBalance.ArcadeRounds + 1;
        _cardFrames = new InkButton[count];
        _cardTexts = new TextMeshProUGUI[count];
        RectTransform shelf = ListPanel.Instance.Shelf;
        for (int i = 0; i < count; i++)
        {
            RectTransform inside;
            UnityEngine.UI.Image frame = UiKit.NewFrame("Card" + i, shelf, UiArt.Instance.frame, Color.white, out inside);
            RectTransform rect = frame.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(CardWidth, CardHeight);
            rect.anchoredPosition = new Vector2((i - (count - 1) * 0.5f) * (CardWidth + CardGap), 0f);
            _cardTexts[i] = UiKit.NewText("Number", inside, "", 60f, Color.white, TextAlignmentOptions.Center);
            UiKit.Stretch(_cardTexts[i].rectTransform);
            _cardFrames[i] = InkButton.Attach(frame);
        }
    }

    // 적을 잡고 올 때마다 다시 세 판을 할 수 있다 (집에서 카드만 하지 않게)
    private static int PlaysLeft
    {
        get { return GameManager.Run.kills > GameManager.Run.arcadeKills ? GameBalance.ArcadePlays : Mathf.Max(0, GameBalance.ArcadePlays - GameManager.Run.arcadePlays); }
    }

    private static int Stake(int index)
    {
        return GameBalance.RewardMoney(GameManager.RewardUnit, GameBalance.ArcadeStakes[index]);
    }

    private List<ListPanel.Row> CardRows()
    {
        List<ListPanel.Row> rows = new List<ListPanel.Row>();
        if (_pot == 0)
        {
            for (int i = 0; i < GameBalance.ArcadeStakes.Length; i++)
            {
                rows.Add(new ListPanel.Row { text = $"${Stake(i):N0} 걸기", off = PlaysLeft == 0 || GameManager.Run.money < Stake(i) });
            }
            return rows;
        }

        int card = _cards[_cards.Count - 1];
        float high = GameBalance.ArcadeTimes(card, true), low = GameBalance.ArcadeTimes(card, false);
        rows.Add(new ListPanel.Row { text = "▲ 높다", right = high > 0f ? $"맞히면 ${Mathf.RoundToInt(_pot * high):N0}" : "", off = high <= 0f });
        rows.Add(new ListPanel.Row { text = "▼ 낮다", right = low > 0f ? $"맞히면 ${Mathf.RoundToInt(_pot * low):N0}" : "", off = low <= 0f });
        rows.Add(new ListPanel.Row { text = "그만하고 받는다", right = $"${_pot:N0}" });
        return rows;
    }

    private static string CardRule()
    {
        return PlaysLeft > 0 ? $"카드는 1부터 {GameBalance.ArcadeCards}까지. 다음 카드가 높을지 낮을지 맞힌다.\n같은 숫자가 나오면 진다. (남은 판 {PlaysLeft})"
            : "기계가 쉬고 있다.\n동굴에서 적을 잡고 오면 다시 할 수 있다.";
    }

    private static int NewCard()
    {
        return Random.Range(1, GameBalance.ArcadeCards + 1);
    }

    private string PlayCard(int index)
    {
        RunData run = GameManager.Run;
        if (_pot == 0)
        {
            if (PlaysLeft == 0) return Refuse(CardRule());
            if (run.money < Stake(index)) return Refuse("돈이 모자란다.");

            if (run.kills > run.arcadeKills)
            {
                run.arcadeKills = run.kills;
                run.arcadePlays = 0;
            }
            run.arcadePlays++;
            _pot = Stake(index);
            GameManager.AddMoney(-_pot);
            _cards.Clear();
            _cards.Add(NewCard());
            SoundClips.Play(Sfx.Card);
            ShowCards(false);
            return "다음 카드는 이것보다 높을까, 낮을까?";
        }

        if (index == 2)
        {
            string taken = $"+${Cash():N0}\n남은 판 {PlaysLeft}";
            ShowCards(false);
            return taken;
        }

        int card = _cards[_cards.Count - 1];
        float times = GameBalance.ArcadeTimes(card, index == 0);
        if (times <= 0f) return ListPanel.Denied;

        int next = NewCard();
        _cards.Add(next);
        if (index == 0 ? next <= card : next >= card)
        {
            int lost = _pot;
            _pot = 0;
            SoundClips.Play(Sfx.Lose);
            ShowCards(true);
            return $"{(next == card ? "같은 숫자다..." : "틀렸다...")} -${lost:N0}\n남은 판 {PlaysLeft}";
        }

        _pot = Mathf.RoundToInt(_pot * times);
        string word = "맞혔다! 더 해 볼까?";
        if (_cards.Count > GameBalance.ArcadeRounds) word = $"{GameBalance.ArcadeRounds}번을 다 맞혔다! +${Cash():N0}\n남은 판 {PlaysLeft}";
        else SoundClips.Play(Sfx.Card);
        ShowCards(false);
        return word;
    }

    private int Cash()
    {
        int money = _pot;
        _pot = 0;
        GameManager.AddMoney(money);
        SoundClips.Play(Sfx.Money);
        return money;
    }
    #endregion
}
