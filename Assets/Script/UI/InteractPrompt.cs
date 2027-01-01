using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// 특수 칸(상점, 설정, 계단) 위에 이름표를 띄운다. 플레이어가 그 칸에 서면 "[E] ..." 안내로 바뀐다.
/// 칸은 밟는 것만으로는 열리지 않고 E 를 눌러야 한다 (PlayerBehave.Interact).
/// 씬에는 없고 PlayerBehave 가 실행 중에 만든다. 맵이 바뀔 때마다 Rebuild 로 다시 만든다.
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
        public Color color;
        public bool standing;
    }

    private static readonly Color _storeColor = new Color(1f, 0.78f, 0.25f, 1f);
    private static readonly Color _settingColor = new Color(0.55f, 1f, 0.35f, 1f);
    private static readonly Color _stairColor = new Color(0.55f, 0.85f, 1f, 1f);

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
            if (block.isStore) Add(block, "상점", "들어가기", _storeColor);
            else if (block.is_Setting) Add(block, "설정", "열기", _settingColor);
            else if (block.is_Stair) Add(block, cave ? "집으로" : "동굴로", cave ? "돌아가기" : "내려가기", _stairColor);
        }
    }

    private void Add(BlockInformation block, string name, string action, Color color)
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
        label.color = color;
        label.text = FloatingText.NewWorldText(go, name, color, NameSize);
        label.root = label.text.transform;      // 글자를 붙이면 Transform 이 RectTransform 으로 바뀐다. 그 뒤의 것을 잡아 둔다
        label.text.outlineWidth = 0.2f;
        label.text.outlineColor = new Color32(0, 0, 0, 200);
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
            label.text.text = standing ? $"<color=#FFFFFF>[E]</color> {label.name} {label.action}" : label.name;
            label.text.fontSize = standing ? PromptSize : NameSize;

            label.root.DOKill();
            label.root.localScale = Vector3.one;
            if (standing) label.root.DOPunchScale(Vector3.one * 0.25f, 0.3f, 6, 0.6f).SetLink(label.root.gameObject);
        }
    }

    /// <summary>전투나 맵 전환 중에는 숨긴다.</summary>
    public void SetVisible(bool visible)
    {
        if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
    }

    private void Update()
    {
        // 서 있는 칸의 안내는 천천히 깜빡여서 눈에 띄게 한다
        _time += Time.deltaTime;
        for (int i = 0; i < _labels.Count; i++)
        {
            Label label = _labels[i];
            Color color = label.color;
            color.a = label.standing ? Mathf.Lerp(0.75f, 1f, 0.5f + 0.5f * Mathf.Sin(_time * 6f)) : 0.95f;
            label.text.color = color;
        }
    }
}
