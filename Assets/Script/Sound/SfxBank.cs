using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 효과음 표. 소리 이름(Sfx)마다 클립과 크기·높이를 정해 둔다. 에셋은 Assets/Resources/SfxBank.asset 하나이고,
/// 인스펙터에서 들어 보고 다른 소리로 바꿔 끼울 수 있다 (SfxBankEditor. 플레이하는 동안 바꿔도 바로 적용되고 남는다).
/// </summary>
public class SfxBank : ScriptableObject
{
    public const string ResourceName = "SfxBank";

    [Serializable]
    public class Entry
    {
        public string note;
        public Sfx sound;
        public AudioClip clip;
        [Range(0f, 4f)] public float volume = 1f;
        [Range(0.3f, 3f)] public float pitch = 1f;
        [Tooltip("낼 때마다 높이를 이만큼 위아래로 흔든다 (자주 나는 소리가 지루하지 않게)")]
        [Range(0f, 0.3f)] public float spread;
        [Tooltip("클립의 앞을 이만큼(초) 건너뛴다. 천천히 시작하는 소리를 타격에 맞출 때 쓴다")]
        [Range(0f, 1f)] public float start;

        /// <summary>source 로 이 소리를 낸다. volume 과 pitch 는 표의 값에 곱한다.</summary>
        public void PlayOn(AudioSource source, float volumeScale, float pitchScale)
        {
            source.clip = clip;
            source.volume = volume * volumeScale;
            source.pitch = pitch * pitchScale * (1f + UnityEngine.Random.Range(-spread, spread));
            source.time = Mathf.Min(start, clip.length * 0.9f);
            source.Play();
        }
    }

    public List<Entry> entries = new List<Entry>();

    private static SfxBank _bank;
    private static Dictionary<Sfx, Entry> _map;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _bank = null;
        _map = null;
    }

    /// <summary>그 소리의 줄. 표에 없거나 클립이 비어 있으면 null (소리를 내지 않는다).</summary>
    public static Entry Find(Sfx sound)
    {
        if (_map == null)
        {
            _map = new Dictionary<Sfx, Entry>();
            _bank = Resources.Load<SfxBank>(ResourceName);
            if (_bank == null) Debug.LogWarning("[Mengue] 효과음 표(Resources/SfxBank)가 없습니다. 에디터 메뉴 \"Mengue/효과음 표를 기본값으로\" 를 누르세요.");
            else foreach (Entry entry in _bank.entries) _map[entry.sound] = entry;
        }

        Entry found;
        return _map.TryGetValue(sound, out found) && found.clip != null ? found : null;
    }

    /// <summary>쉬고 있는 목소리 하나. 모두 소리를 내고 있으면 가장 오래된 것을 끊고 쓴다.</summary>
    public static AudioSource FreeVoice(AudioSource[] voices, ref int next)
    {
        for (int i = 0; i < voices.Length; i++)
        {
            int at = (next + i) % voices.Length;
            if (voices[at].isPlaying) continue;
            next = at;
            break;
        }

        AudioSource voice = voices[next];
        next = (next + 1) % voices.Length;
        return voice;
    }
}
