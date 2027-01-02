using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// 특수 칸(상점, 설정, 계단, 집의 건물, 동굴의 상자·행운·이벤트·보스 칸) 위에 이름표를 띄운다. 플레이어가 그 칸에 서면 "[E] ..." 안내로 바뀐다.
/// 칸은 밟는 것만으로는 열리지 않고 E 를 눌러야 한다 (PlayerBehave.Interact).
/// 씬에는 없고 PlayerBehave 가 실행 중에 만든다. 맵이 바뀌거나 칸이 생기고 없어질 때마다 Rebuild 로 다시 만든다.
/// </summary>
public class InteractPrompt : MonoBehaviour
{
    private class Label
    {
        public BlockInformation block;
        public Transform root;
        public TextMeshPro text;
        public string name;
        public string action;
        public bool standing;
        public string note;         // 지금 글자에 들어가 있는 덧붙임 (BlockInformation.note)
        public float lift;          // 두 줄이면 칸의 그림을 가리지 않게 이만큼 위로
    }

    private const float NameSize = 4.2f;      // 칸 이름
    private const float PromptSize = 5f;      // 그 칸에 섰을 때의 "[E] ..." 안내

    private readonly List<Label> _labels = new List<Label>();
    private bool _cave;
    private float _time;

    public static InteractPrompt Create()
    {
        GameObject go = new GameObject("__InteractPrompt");
        return go.AddComponent<InteractPrompt>();
    }

    /// <summary>지금 맵의 특수 칸에 맞춰 이름표를 다시 만든다.</summary>
    public void Rebuild(bool cave)
    {
        _cave = cave;

        for (int i = 0; i < _labels.Count; i++)
        {
            if (_labels[i].root != null) Destroy(_labels[i].root.gameObject);
        }
        _labels.Clear();

        List<BlockInformation> blocks = GameManager.instance.blockInfo;
        for (int i = 0; i < blocks.Count; i++)
        {
            BlockInformation block = blocks[i];
            if (block.isStore) Add(block, "상점", "들어가기");
            else if (block.is_Setting) Add(block, "설정", "열기");
            else if (block.is_Stair) Add(block, cave ? "집으로" : "동굴로", cave ? "돌아가기" : "내려가기");
            else if (block.is_Chest) Add(block, "상자", "열기");
            else if (block.is_Luck) Add(block, "행운", "돌려 보기");
            else if (block.is_Event) Add(block, "?", "살펴보기");
            else if (block.is_Boss) Add(block, "보스", "도전하기");
            else if (block.tile >= 0)
            {
                string action;
                string name = SpecialTiles.NameOf((SpecialTiles.Kind)block.tile, out action);
                Add(block, name, action);
            }
        }
    }

    private void Add(BlockInformation block, string name, string action)
    {
        GameObject go = new GameObject("Label_" + name);
        go.transform.SetParent(transform, false);
        // 필드 카메라는 바로 위에서 내려다본다. 글자도 위를 보게 눕혀서 칸의 위쪽(화면에서)에 둔다
        go.transform.position = new Vector3(block._x, 0.9f, block._z + 0.78f);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        Label label = new Label();
        label.block = block;
        label.name = name;
        label.action = action;
        label.text = FloatingText.NewWorldText(go, name, NameSize);
        Write(label);
        label.root = label.text.transform;      // 글자를 붙이면 Transform 이 RectTransform 으로 바뀐다. 그 뒤의 것을 잡아 둔다
        _labels.Add(label);
    }

    /// <summary>플레이어가 서 있는 칸이 바뀌었을 때.</summary>
    public void OnPlayerMoved(int x, int z)
    {
        for (int i = 0; i < _labels.Count; i++)
        {
            Label label = _labels[i];
            bool standing = label.block._x == x && label.block._z == z;
            if (standing == label.standing) continue;

            label.standing = standing;
            Write(label);
            label.text.fontSize = standing ? PromptSize : NameSize;

            label.root.DOKill();
            label.root.localScale = Vector3.one;
            if (standing) label.root.DOPunchScale(Vector3.one * 0.25f, 0.3f, 6, 0.6f).SetLink(label.root.gameObject);
        }
    }

    private static void Write(Label label)
    {
        label.note = label.block.note;
        string note = string.IsNullOrEmpty(label.note) ? "" : " " + label.note;
        if (label.block.locked != null) label.text.text = label.standing ? $"{label.name}: {label.block.locked}" : label.name + " (잠김)";
        else label.text.text = label.standing ? $"[E] {label.name} {label.action}{note}" : label.name + note;
        label.lift = note.IndexOf('\n') >= 0 ? 0.28f : 0f;
    }

    /// <summary>전투나 맵 전환 중에는 숨긴다.</summary>
    public void SetVisible(bool visible)
    {
        if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
    }

    private void Update()
    {
        // 서 있는 칸의 안내는 한 점씩 오르내려서 눈에 띄게 한다
        _time += Time.deltaTime;
        for (int i = 0; i < _labels.Count; i++)
        {
            Label label = _labels[i];
            if (label.note != label.block.note) Write(label);       // 보스 칸의 남은 시간과 "너무 세다"

            // 행운 칸의 글자가 도는 동안에는 서 있는 칸의 안내가 그 글자를 가리지 않게 숨긴다
            bool busy = label.standing && PlayerBehave._playerState == PlayerBehave.PlayerState.INEVENT;
            if (label.text.enabled == busy) label.text.enabled = !busy;

            Vector3 place = label.root.position;
            place.z = label.block._z + 0.78f + label.lift + (label.standing && Mathf.Repeat(_time, 0.7f) < 0.35f ? 0.08f : 0f);
            label.root.position = place;
        }
    }
}
