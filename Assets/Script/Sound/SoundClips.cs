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
