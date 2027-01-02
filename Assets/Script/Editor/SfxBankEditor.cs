using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 효과음 표(SfxBank)의 기본값과 인스펙터. 소리마다 한 줄이고, ▶ 를 누르면 들린다.
/// 기본값은 Dustyroom 의 FREE Casual Game SFX Pack(CC0)에서 골랐다. 크기는 귀에 들리는 세기(A 가중)를 재서 맞췄다.
/// </summary>
[CustomEditor(typeof(SfxBank))]
public class SfxBankEditor : Editor
{
    private const string BankPath = "Assets/Resources/" + SfxBank.ResourceName + ".asset";
    private const string Pack = "Assets/Casual Game Sounds U6/CasualGameSounds/";
    private const string Old = "Assets/Sound/Effect/";

    private struct Row
    {
        public readonly Sfx sound;
        public readonly string note, path;
        public readonly float volume, pitch, spread, start;

        public Row(Sfx sound, string note, string path, float volume, float pitch, float spread, float start)
        {
            this.sound = sound;
            this.note = note;
            this.path = path;
            this.volume = volume;
            this.pitch = pitch;
            this.spread = spread;
            this.start = start;
        }
    }

    #region 기본값
    // 이름, 언제 나는지, 클립, 크기, 높이, 높이의 흔들림, 앞에서 건너뛸 시간(초)
    private static readonly Row[] Defaults =
    {
        // 단추와 창
        new Row(Sfx.Hover, "단추에 마우스를 올림, 선택지를 옮김", Pack + "DM-CGS-40.wav", 0.9f, 1f, 0f, 0f),
        new Row(Sfx.Click, "단추를 누름", Pack + "DM-CGS-21.wav", 0.9f, 1f, 0f, 0f),
        new Row(Sfx.Open, "창이 열림 (정보창, 인벤토리, 상점)", Pack + "DM-CGS-07.wav", 0.5f, 1f, 0f, 0f),
        new Row(Sfx.Close, "창이 닫힘", Pack + "DM-CGS-16.wav", 1f, 1f, 0f, 0f),
        new Row(Sfx.Denied, "안 된다 (돈 부족, 잠김, 가득 참)", Pack + "DM-CGS-36.wav", 0.9f, 1f, 0f, 0.03f),
        new Row(Sfx.Card, "캐릭터 카드를 넘김", Pack + "DM-CGS-20.wav", 1.05f, 1f, 0.05f, 0f),

        // 상점과 아이템
        new Row(Sfx.Buy, "스킬·회복약을 삼", Pack + "DM-CGS-28.wav", 1.2f, 1f, 0f, 0f),
        new Row(Sfx.Upgrade, "강화를 삼", Pack + "DM-CGS-26.wav", 0.6f, 1f, 0f, 0f),
        new Row(Sfx.Equip, "아이템을 낌", Pack + "DM-CGS-42.wav", 1f, 1f, 0f, 0.1f),
        new Row(Sfx.Unequip, "아이템을 뺌", Pack + "DM-CGS-22.wav", 0.75f, 1f, 0f, 0f),
        new Row(Sfx.Pick, "아이템을 집음, 바꿀 것을 고름", Pack + "DM-CGS-32.wav", 0.6f, 1.15f, 0f, 0f),
        new Row(Sfx.ItemReveal, "뽑은 아이템의 이름이 나옴", Pack + "DM-CGS-45.wav", 0.65f, 1f, 0f, 0f),

        // 동굴과 집
        new Row(Sfx.Step, "한 칸 걸음", Pack + "DM-CGS-32.wav", 0.35f, 1f, 0.1f, 0f),
        new Row(Sfx.Coin, "코인을 주움", Old + "pickupCoin (1).wav", 0.85f, 1f, 0f, 0f),
        new Row(Sfx.CoinAppear, "코인이 나타남 (짤랑)", Pack + "DM-CGS-34.wav", 0.8f, 1f, 0.04f, 0f),
        new Row(Sfx.Notice, "적이 나를 발견함 (!)", Pack + "DM-CGS-35.wav", 0.75f, 1.45f, 0f, 0f),
        new Row(Sfx.Stairs, "집과 동굴을 오감", Pack + "DM-CGS-11.wav", 0.45f, 1f, 0f, 0f),
        new Row(Sfx.Encounter, "적과 맞닥뜨림", Pack + "DM-CGS-43.wav", 1.75f, 1f, 0f, 0f),
        new Row(Sfx.Chest, "상자를 엶", Pack + "DM-CGS-22.wav", 0.95f, 0.8f, 0f, 0f),
        new Row(Sfx.Roulette, "행운 칸의 글자가 돎", Pack + "DM-CGS-44.wav", 0.6f, 1f, 0f, 0f),
        new Row(Sfx.Jackpot, "대박", Pack + "DM-CGS-45.wav", 0.9f, 1.1f, 0f, 0f),
        new Row(Sfx.Nothing, "꽝, 반격을 놓침", Pack + "DM-CGS-30.wav", 0.75f, 0.9f, 0f, 0f),
        new Row(Sfx.Lose, "돈을 잃음", Pack + "DM-CGS-25.wav", 1.05f, 1f, 0f, 0f),
        new Row(Sfx.Trap, "전투 밖에서 다침", Pack + "DM-CGS-29.wav", 1.75f, 1.1f, 0f, 0.08f),
        new Row(Sfx.EventOpen, "이벤트 칸, 퀘스트 게시판이 열림", Pack + "DM-CGS-02.wav", 0.85f, 1f, 0f, 0f),
        new Row(Sfx.BossAppear, "보스 칸이 나타남", Pack + "DM-CGS-09.wav", 2.4f, 1f, 0f, 0f),
        new Row(Sfx.QuestDone, "퀘스트의 조건을 채움", Pack + "DM-CGS-23.wav", 1.15f, 1f, 0f, 0f),
        new Row(Sfx.QuestReward, "퀘스트의 보상을 받음", Pack + "DM-CGS-45.wav", 0.8f, 1f, 0f, 0f),
        new Row(Sfx.Unlock, "새 캐릭터·새 커맨드가 열림", Pack + "DM-CGS-08.wav", 0.7f, 1f, 0f, 0f),
        new Row(Sfx.Money, "돈을 얻음 (상자, 행운, 이벤트)", Pack + "DM-CGS-28.wav", 1.3f, 1.05f, 0f, 0f),
        new Row(Sfx.SkillGain, "스킬을 얻음", Pack + "DM-CGS-26.wav", 0.65f, 1.1f, 0f, 0f),

        // 전투
        new Row(Sfx.VsClash, "VS 화면에서 부딪침", Pack + "DM-CGS-50.wav", 1.65f, 1f, 0f, 0f),
        new Row(Sfx.Turn, "내 차례가 됨", Pack + "DM-CGS-31.wav", 0.65f, 1.2f, 0f, 0f),
        new Row(Sfx.Jump, "뛰어오름, 튀어 나감", Pack + "DM-CGS-46.wav", 0.55f, 1f, 0.04f, 0.06f),
        new Row(Sfx.Slam, "내려찍음", Pack + "DM-CGS-49.wav", 2.05f, 1f, 0f, 0f),
        new Row(Sfx.Hit, "내가 때림", Pack + "DM-CGS-39.wav", 2.5f, 1f, 0.06f, 0.05f),
        new Row(Sfx.Critical, "치명타·강한 커맨드 (때리는 소리와 함께)", Pack + "DM-CGS-48.wav", 2.15f, 1.25f, 0f, 0f),
        new Row(Sfx.Heal, "회복", Pack + "DM-CGS-18.wav", 0.7f, 1f, 0f, 0f),
        new Row(Sfx.Wall, "철벽 자세", Pack + "DM-CGS-42.wav", 1.15f, 0.75f, 0f, 0.1f),
        new Row(Sfx.Power, "분노·폭주", Pack + "DM-CGS-08.wav", 0.7f, 0.8f, 0f, 0f),
        new Row(Sfx.Windup, "적이 공격을 준비함", Pack + "DM-CGS-41.wav", 0.35f, 0.6f, 0f, 0f),
        new Row(Sfx.Swing, "적이 달려듦", Pack + "DM-CGS-47.wav", 0.6f, 1f, 0.05f, 0.05f),
        new Row(Sfx.Parry, "완벽한 패링, 철벽으로 받아 냄", Pack + "DM-CGS-33.wav", 0.95f, 1f, 0f, 0.09f),
        new Row(Sfx.Guard, "막음", Pack + "DM-CGS-22.wav", 1.25f, 1.35f, 0f, 0f),
        new Row(Sfx.Hurt, "그대로 맞음", Pack + "DM-CGS-29.wav", 2.1f, 1f, 0.05f, 0.08f),
        new Row(Sfx.BossHurt, "보스에게 그대로 맞음", Pack + "DM-CGS-48.wav", 2.45f, 1f, 0f, 0f),
        new Row(Sfx.Dodge, "피함", Pack + "DM-CGS-46.wav", 0.6f, 1.35f, 0f, 0.06f),
        new Row(Sfx.Bubble, "비눗방울이 터짐", Pack + "DM-CGS-07.wav", 0.8f, 1.5f, 0f, 0f),
        new Row(Sfx.Revive, "신은 죽지 않는다", Pack + "DM-CGS-11.wav", 0.9f, 0.85f, 0f, 0f),
        new Row(Sfx.Thorns, "가시에 찔림", Pack + "DM-CGS-13.wav", 0.9f, 1.2f, 0f, 0f),
        new Row(Sfx.Poison, "적이 독에 걸림 (맥이 풀림)", Pack + "DM-CGS-16.wav", 1.3f, 0.7f, 0f, 0f),
        new Row(Sfx.EnemyDown, "적이 쓰러짐 (휘잉 쿵)", Pack + "DM-CGS-06.wav", 0.55f, 1f, 0f, 0.4f),
        new Row(Sfx.BossDown, "보스가 쓰러짐 (적이 쓰러지는 소리와 함께)", Pack + "DM-CGS-48.wav", 2.5f, 0.8f, 0f, 0f),
        new Row(Sfx.Victory, "이겨서 돈을 받음", Pack + "DM-CGS-28.wav", 1.35f, 1f, 0f, 0f),
        new Row(Sfx.Flee, "도망침", Pack + "DM-CGS-46.wav", 0.65f, 0.85f, 0f, 0.05f),
        new Row(Sfx.PlayerDown, "내가 쓰러짐", Pack + "DM-CGS-06.wav", 0.6f, 0.9f, 0f, 0f),
        new Row(Sfx.GameOver, "모든 것을 잃음", Pack + "DM-CGS-25.wav", 1.4f, 0.8f, 0f, 0f),

        // 바탕화면 (MENGUE.exe 밖)
        new Row(Sfx.DeskClick, "바탕화면: 딸깍", Pack + "DM-CGS-44.wav", 0.7f, 1f, 0f, 0f),
        new Row(Sfx.DeskTick, "바탕화면: 부팅 글자가 찍힘, 줄을 옮김", Pack + "DM-CGS-01.wav", 0.85f, 1f, 0f, 0f),
        new Row(Sfx.DeskBeep, "바탕화면: 부팅 삑", Pack + "DM-CGS-03.wav", 0.75f, 2f, 0f, 0f),
        new Row(Sfx.DeskStartup, "바탕화면: 운영체제가 뜸", Pack + "DM-CGS-12.wav", 0.6f, 1f, 0f, 0f),
        new Row(Sfx.DeskIcon, "바탕화면: 아이콘이 놓임, 제목 글자가 찍힘", Pack + "DM-CGS-32.wav", 0.6f, 1f, 0f, 0f),
        new Row(Sfx.WindowOpen, "바탕화면: 창이 열림", Pack + "DM-CGS-07.wav", 0.4f, 1f, 0f, 0f),
        new Row(Sfx.WindowClose, "바탕화면: 창이 닫힘", Pack + "DM-CGS-16.wav", 0.8f, 1f, 0f, 0f),
        new Row(Sfx.WindowSize, "바탕화면: 창을 키우거나 줄임", Pack + "DM-CGS-47.wav", 0.6f, 1f, 0f, 0.05f),
        new Row(Sfx.Launch, "바탕화면: 게임을 시작함", Pack + "DM-CGS-31.wav", 1.4f, 1f, 0f, 0f),
        new Row(Sfx.Confirm, "바탕화면: 캐릭터를 골라 시작함", Pack + "DM-CGS-31.wav", 1f, 1.15f, 0f, 0f),
    };

    [MenuItem("Mengue/효과음 표를 기본값으로")]
    private static void ResetMenu()
    {
        if (!EditorUtility.DisplayDialog("효과음 표", "효과음 표를 처음 값으로 되돌릴까요?\n직접 바꿔 끼운 소리와 크기가 모두 사라집니다.", "되돌리기", "취소")) return;
        Fill(true);
    }

    /// <summary>표에 없는 소리를 기본값으로 채운다. overwrite 면 있는 것도 기본값으로 되돌린다.</summary>
    public static void Fill(bool overwrite)
    {
        SfxBank bank = AssetDatabase.LoadAssetAtPath<SfxBank>(BankPath);
        if (bank == null)
        {
            bank = CreateInstance<SfxBank>();
            AssetDatabase.CreateAsset(bank, BankPath);
        }

        List<SfxBank.Entry> filled = new List<SfxBank.Entry>();
        int missing = 0;
        for (int i = 0; i < Defaults.Length; i++)
        {
            Row row = Defaults[i];
            SfxBank.Entry entry = bank.entries.Find(e => e.sound == row.sound);
            if (entry == null || overwrite)
            {
                entry = new SfxBank.Entry
                {
                    sound = row.sound,
                    clip = AssetDatabase.LoadAssetAtPath<AudioClip>(row.path),
                    volume = row.volume,
                    pitch = row.pitch,
                    spread = row.spread,
                    start = row.start,
                };
            }
            entry.note = row.note;
            if (entry.clip == null) missing++;
            filled.Add(entry);
        }

        bank.entries = filled;
        EditorUtility.SetDirty(bank);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Mengue] 효과음 표: {filled.Count}개 (소리가 빈 것 {missing}개)");
    }
    #endregion

    #region 인스펙터
    private static readonly GUIContent PlayLabel = new GUIContent("▶", "들어 보기. 플레이하지 않을 때는 클립 그대로 들린다 (크기와 높이는 플레이 중에 확인)");

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("소리마다 한 줄입니다. ▶ 로 들어 보고, 마음에 들지 않으면 클립 칸에 다른 소리를 끌어다 놓으세요.\n" +
                                "플레이하는 동안 바꿔도 바로 적용되고, 그만둔 뒤에도 남습니다.", MessageType.Info);

        serializedObject.Update();
        SerializedProperty entries = serializedObject.FindProperty("entries");
        string section = null;
        for (int i = 0; i < entries.arraySize; i++)
        {
            SerializedProperty entry = entries.GetArrayElementAtIndex(i);
            SerializedProperty clip = entry.FindPropertyRelative("clip");
            Sfx sound = (Sfx)entry.FindPropertyRelative("sound").intValue;

            string now = SectionOf((int)sound);
            if (now != section)
            {
                section = now;
                EditorGUILayout.Space(8f);
                EditorGUILayout.LabelField(section, EditorStyles.boldLabel);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(clip.objectReferenceValue == null))
                {
                    if (GUILayout.Button(PlayLabel, GUILayout.Width(26f))) Listen(sound, (AudioClip)clip.objectReferenceValue, entry.FindPropertyRelative("start").floatValue);
                }
                entry.isExpanded = EditorGUILayout.Foldout(entry.isExpanded, entry.FindPropertyRelative("note").stringValue, true);
                EditorGUILayout.PropertyField(clip, GUIContent.none, GUILayout.Width(150f));
            }

            if (!entry.isExpanded) continue;
            using (new EditorGUI.IndentLevelScope(2))
            {
                EditorGUILayout.PropertyField(entry.FindPropertyRelative("volume"), new GUIContent("크기"));
                EditorGUILayout.PropertyField(entry.FindPropertyRelative("pitch"), new GUIContent("높이"));
                EditorGUILayout.PropertyField(entry.FindPropertyRelative("spread"), new GUIContent("높이 흔들림"));
                EditorGUILayout.PropertyField(entry.FindPropertyRelative("start"), new GUIContent("앞을 건너뛰기 (초)"));
            }
        }
        serializedObject.ApplyModifiedProperties();
    }

    private static string SectionOf(int number)
    {
        if (number < 10) return "단추와 창";
        if (number < 20) return "상점과 아이템";
        if (number < 50) return "동굴과 집";
        if (number < 90) return "전투";
        return "바탕화면 (MENGUE.exe 밖)";
    }

    // 플레이 중에는 게임에서 나는 그대로, 아니면 에디터의 미리 듣기로 낸다 (공개된 방법이 없어서 이름으로 찾아 부른다)
    private static void Listen(Sfx sound, AudioClip clip, float start)
    {
        if (Application.isPlaying)
        {
            bool desktop = sound >= Sfx.DeskClick;
            if (desktop && RetroDesktop.Instance != null) { RetroDesktop.Instance.PlaySound(sound); return; }
            if (!desktop && SoundClips.instance != null && !AudioListener.pause) { SoundClips.Play(sound); return; }
        }

        MethodInfo stop = Preview("StopAllPreviewClips"), play = Preview("PlayPreviewClip", typeof(AudioClip), typeof(int), typeof(bool));
        if (play == null)
        {
            EditorGUIUtility.PingObject(clip);
            return;
        }
        if (stop != null) stop.Invoke(null, null);
        play.Invoke(null, new object[] { clip, Mathf.RoundToInt(start * clip.frequency), false });
    }

    private static MethodInfo Preview(string method, params System.Type[] arguments)
    {
        System.Type audio = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
        return audio == null ? null : audio.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, arguments, null);
    }
    #endregion
}
