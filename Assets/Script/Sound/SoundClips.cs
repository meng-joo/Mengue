using System.Collections;
using UnityEngine;

public class SoundClips : MonoBehaviour
{
    public static SoundClips instance;

    [SerializeField] public AudioClip[] _backgroundSound;
    [SerializeField] public AudioClip _fightingSound;
    [SerializeField] public AudioClip _fightingBossSound;
    [SerializeField] public AudioClip _StoreSound;

    [SerializeField] public AudioClip[] _effectSound;

    [Tooltip("추가 효과음 (MengueSetup 이 연결한다). 0: 점프, 1: 딸깍, 2: 삑. 비어 있으면 _effectSound 로 대신한다")]
    [SerializeField] public AudioClip[] _extraSound;

    private AudioSource _audioSource;

    // 지금 배경음을 맡고 있는 코루틴. 다른 배경음으로 바꿀 때 앞의 것을 반드시 멈춘다.
    // (예전에는 멈추지 않아 반복 코루틴이 계속 쌓였고, 오래된 코루틴이 나중에 깨어나 전투·상점 중에
    //  필드 음악으로 바꾸거나 재생 중인 곡을 처음부터 다시 틀곤 했다)
    private Coroutine _bgmRoutine;

    [SerializeField] public AudioSource _effectAudio;
    [SerializeField] public AudioSource _moveAudio;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance()
    {
        instance = null;
    }

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        _audioSource = GetComponent<AudioSource>();
        PlayFieldBgm();
    }

    #region 배경음 전환 (다른 스크립트는 문자열 코루틴 대신 이 메서드들을 부른다)
    public void PlayFieldBgm()
    {
        ChangeBgm(StartSound());
    }

    public void PlayStoreBgm()
    {
        ChangeBgm(SetStoreSound());
    }

    public void PlayBattleBgm()
    {
        ChangeBgm(SetBattleSound(_fightingSound, 1));
    }

    public void PlayBossBattleBgm()
    {
        ChangeBgm(SetBattleSound(_fightingBossSound, 1f));
    }

    private void ChangeBgm(IEnumerator next)
    {
        CancelBgm();
        _bgmRoutine = StartCoroutine(next);
    }

    private void CancelBgm()
    {
        if (_bgmRoutine != null)
        {
            StopCoroutine(_bgmRoutine);
            _bgmRoutine = null;
        }
    }
    #endregion

    IEnumerator StartSound()
    {
        _audioSource.Pause();

        while (true)
        {
            int _random = Random.Range(0, _backgroundSound.Length - 2);
            _audioSource.clip = _backgroundSound[_random];
            _audioSource.Play();
            yield return Waits.Seconds(_backgroundSound[_random].length + 20);
        }
    }

    public void GahcaSound(int i)
    {
        CancelBgm();
        _audioSource.Pause();
        if (i == 0) _audioSource.clip = _backgroundSound[4];
        else _audioSource.clip = _backgroundSound[5];
        _audioSource.Play();
    }

    // 일반 전투와 보스 전투가 곡만 다르고 흐름이 같아 하나로 합쳤다
    IEnumerator SetBattleSound(AudioClip clip, float gap)
    {
        yield return Waits.Seconds(1f);

        _audioSource.Pause();
        WaitForSeconds wait = Waits.Seconds(clip.length + gap);
        while (true)
        {
            _audioSource.clip = clip;
            _audioSource.Play();
            yield return wait;
        }
    }

    IEnumerator SetStoreSound()
    {
        _audioSource.Pause();
        _audioSource.clip = _StoreSound;
        WaitForSeconds wait = Waits.Seconds(_StoreSound.length);
        while (true)
        {
            _audioSource.Play();
            yield return wait;
        }
    }

    public void EffectSound(int i)
    {
        _effectAudio.clip = _effectSound[i];

        _effectAudio.Play();
    }

    #region 겹쳐서 나는 효과음
    // EffectSound 는 소리 하나를 바꿔 끼우는 방식이라 앞의 소리가 끊긴다.
    // 타격·패링처럼 잇달아 나는 소리는 아래 메서드로 겹쳐서 낸다 (높낮이와 크기도 조절할 수 있다).
    private const int VoiceCount = 4;
    private AudioSource[] _voices;
    private int _nextVoice;

    /// <summary>_effectSound[i] 를 다른 소리를 끊지 않고 낸다.</summary>
    public void PlayEffect(int i, float volume = 1f, float pitch = 1f)
    {
        if (_effectSound == null || i < 0 || i >= _effectSound.Length) return;
        PlayClip(_effectSound[i], volume, pitch);
    }

    /// <summary>_extraSound[i] 를 낸다. 연결돼 있지 않으면 대신 _effectSound[fallback] 을 낸다.</summary>
    public void PlayExtra(int i, int fallback, float volume = 1f, float pitch = 1f)
    {
        if (_extraSound != null && i >= 0 && i < _extraSound.Length && _extraSound[i] != null) PlayClip(_extraSound[i], volume, pitch);
        else PlayEffect(fallback, volume, pitch);
    }

    private void PlayClip(AudioClip clip, float volume, float pitch)
    {
        if (clip == null || _effectAudio == null) return;

        if (_voices == null)
        {
            _voices = new AudioSource[VoiceCount];
            for (int v = 0; v < VoiceCount; v++)
            {
                AudioSource voice = _effectAudio.gameObject.AddComponent<AudioSource>();
                voice.outputAudioMixerGroup = _effectAudio.outputAudioMixerGroup;
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                _voices[v] = voice;
            }
        }

        AudioSource source = _voices[_nextVoice];
        _nextVoice = (_nextVoice + 1) % VoiceCount;
        source.pitch = pitch;
        source.volume = _effectAudio.volume * volume;
        source.clip = clip;
        source.Play();
    }

    /// <summary>적이 플레이어를 발견했을 때.</summary>
    public void EnemyNoticeSound()
    {
        PlayEffect(6, 0.8f, 1.25f);
    }

    /// <summary>버튼 위에 마우스를 올렸을 때.</summary>
    public void HoverSound()
    {
        PlayExtra(2, 1, 0.25f, 1.5f);
    }
    #endregion

    public void StopSound()
    {
        CancelBgm();
        _audioSource.Pause();
    }

    public void MoveSound()
    {
        _moveAudio.Play();
    }
}
