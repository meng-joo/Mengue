using System.Collections;
using DG.Tweening;
using UnityEngine;

public class SoundClips : MonoBehaviour
{
    public static SoundClips instance;

    [Tooltip("집에서 나오는 음악. 여러 곡이면 한 곡씩 골라 튼다")]
    [SerializeField] public AudioClip[] _homeSound;
    [Tooltip("동굴에서 나오는 음악. 여러 곡이면 한 곡씩 골라 튼다")]
    [SerializeField] public AudioClip[] _caveSound;

    [Tooltip("4: 좋은 등급의 뽑기, 5: 보통 등급의 뽑기 (두구두구). 0~3 은 2022년의 음악으로, 위의 둘이 비어 있을 때만 쓴다 (0·1 동굴, 2·3 집)")]
    [SerializeField] public AudioClip[] _backgroundSound;
    [SerializeField] public AudioClip _fightingSound;
    [SerializeField] public AudioClip _fightingBossSound;
    [SerializeField] public AudioClip _StoreSound;

    [Tooltip("2022년의 효과음. 지금은 쓰지 않는다 (효과음은 Assets/Resources/SfxBank 의 표에서 고른다)")]
    [SerializeField] public AudioClip[] _effectSound;

    private AudioSource _audioSource;

    // 지금 배경음을 맡고 있는 코루틴. 다른 배경음으로 바꿀 때 앞의 것을 반드시 멈춘다.
    // (예전에는 멈추지 않아 반복 코루틴이 계속 쌓였고, 오래된 코루틴이 나중에 깨어나 전투·상점 중에
    //  필드 음악으로 바꾸거나 재생 중인 곡을 처음부터 다시 틀곤 했다)
    private Coroutine _bgmRoutine;

    private bool _inCave;
    private float _bgmVolume;                   // 씬에서 정해 둔 크기. 잦아든 뒤에 이 값으로 되돌린다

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
        _bgmVolume = _audioSource.volume;
        PlayFieldBgm();
    }

    #region 배경음 전환 (다른 스크립트는 문자열 코루틴 대신 이 메서드들을 부른다)
    /// <summary>지금 있는 곳(집이나 동굴)의 음악을 튼다. 전투가 끝났을 때, 상점에서 나올 때.</summary>
    public void PlayFieldBgm()
    {
        AudioClip[] songs = _inCave ? _caveSound : _homeSound;
        if (songs == null || songs.Length == 0)
        {
            int first = _inCave ? 0 : 2;
            songs = new[] { _backgroundSound[first], _backgroundSound[first + 1] };
        }
        ChangeBgm(StartSound(songs));
    }

    /// <summary>집이나 동굴에 도착했다. 있던 곳과 다르면 그곳의 음악으로 바꾼다.</summary>
    public void EnterField(bool cave)
    {
        if (_inCave == cave) return;

        _inCave = cave;
        PlayFieldBgm();
    }

    /// <summary>계단을 쓴 순간: 듣던 음악이 잦아든다. 도착하면 EnterField 가 새 음악을 튼다.</summary>
    public void FadeOutBgm(float time)
    {
        CancelBgm();
        _audioSource.DOFade(0f, time).SetEase(Ease.InQuad).SetLink(gameObject).OnComplete(_audioSource.Pause);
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

        // 잦아들던 중이면 그만두고 크기를 되돌린다
        _audioSource.DOKill();
        _audioSource.volume = _bgmVolume;
    }
    #endregion

    IEnumerator StartSound(AudioClip[] songs)
    {
        _audioSource.Pause();

        int count = songs.Length;
        int song = Random.Range(0, count);
        while (true)
        {
            _audioSource.clip = songs[song];
            _audioSource.Play();
            yield return Waits.Seconds(songs[song].length + 20);
            if (count > 1) song = (song + Random.Range(1, count)) % count;      // 방금 나온 곡은 잇달아 나오지 않는다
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

    #region 효과음
    private const int VoiceCount = 8;       // 한꺼번에 겹쳐 날 수 있는 소리의 수
    private AudioSource[] _voices;
    private int _nextVoice;

    /// <summary>
    /// 효과음을 낸다. 앞의 소리를 끊지 않고 겹쳐서 난다. 무슨 소리가 얼마나 크게 나는지는 효과음 표(SfxBank)에 있고,
    /// volume 과 pitch 는 그 값에 곱한다. 게임 씬이 아니면 아무 일도 하지 않는다 (바탕화면의 소리는 RetroDesktop 이 낸다).
    /// </summary>
    public static void Play(Sfx sound, float volume = 1f, float pitch = 1f)
    {
        if (instance != null) instance.PlaySfx(sound, volume, pitch);
    }

    private void PlaySfx(Sfx sound, float volume, float pitch)
    {
        if (_effectAudio == null) return;
        if (AudioListener.pause) return;        // 멈춘 동안 낸 소리는 메뉴를 닫는 순간 한꺼번에 난다

        SfxBank.Entry entry = SfxBank.Find(sound);
        if (entry == null) return;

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

        entry.PlayOn(SfxBank.FreeVoice(_voices, ref _nextVoice), _effectAudio.volume * volume, pitch);
    }

    /// <summary>씬의 단추가 부른다 (번호는 2022년 것이고 모두 1: 딸깍).</summary>
    public void EffectSound(int i)
    {
        Play(Sfx.Click);
    }
    #endregion

    #region 소리 크기를 바꿀 때 들려주는 소리 (일시정지 메뉴)
    private const float SampleDelay = 0.05f;
    private const float MusicSampleTime = 2.5f;
    private const float SampleFade = 0.4f;
    private AudioSource _sample;
    private Coroutine _sampleRoutine;

    /// <summary>
    /// 바꾼 크기로 잠깐 들려준다. 배경음은 듣고 있던 음악을 멈춘 자리부터, 효과음은 코인을 줍는 소리.
    /// 메뉴가 열려 있는 동안에는 모든 소리가 멈춰 있어서(AudioListener.pause) 멈추지 않는 소리를 따로 쓴다.
    /// </summary>
    public void PlaySample(int kind)
    {
        if (_audioSource == null || _effectAudio == null) return;
        if (_sample == null)
        {
            _sample = _effectAudio.gameObject.AddComponent<AudioSource>();
            _sample.playOnAwake = false;
            _sample.ignoreListenerPause = true;
        }

        if (_sampleRoutine != null) StopCoroutine(_sampleRoutine);
        _sampleRoutine = StartCoroutine(Sample(kind == SoundSettings.Bgm));
    }

    public void StopSample()
    {
        if (_sampleRoutine != null) StopCoroutine(_sampleRoutine);
        _sampleRoutine = null;
        if (_sample != null) _sample.Stop();
    }

    private IEnumerator Sample(bool music)
    {
        // 믹서에 넣은 크기는 조금 늦게 적용된다. 바로 내면 소리의 첫머리가 예전 크기로 나온다
        yield return new WaitForSecondsRealtime(SampleDelay);

        AudioSource from = music ? _audioSource : _effectAudio;
        SfxBank.Entry coin = music ? null : SfxBank.Find(Sfx.Coin);
        AudioClip clip = music ? _audioSource.clip : (coin != null ? coin.clip : null);
        _sample.volume = from.volume * (coin != null ? coin.volume : 1f);

        // 음악은 들려주던 중이면 처음부터 다시 틀지 않는다 (크기만 달라진다)
        if (!music || !_sample.isPlaying || _sample.clip != clip)
        {
            _sample.Stop();
            _sample.outputAudioMixerGroup = from.outputAudioMixerGroup;
            _sample.spatialBlend = from.spatialBlend;       // 배경음은 씬에서 반쯤 먼 곳의 소리다. 맞추지 않으면 진짜보다 크게 들린다
            _sample.clip = clip;
            _sample.loop = music;       // 곡이 끝나 가던 참이어도 끊기지 않게
            _sample.timeSamples = music ? _audioSource.timeSamples : 0;
            _sample.Play();
        }

        if (music)
        {
            yield return new WaitForSecondsRealtime(MusicSampleTime);
            for (float left = SampleFade; left > 0f; left -= Time.unscaledDeltaTime)
            {
                _sample.volume = from.volume * left / SampleFade;
                yield return null;
            }
            _sample.Stop();
        }
        _sampleRoutine = null;
    }
    #endregion

    public void StopSound()
    {
        CancelBgm();
        _audioSource.Pause();
    }
}
