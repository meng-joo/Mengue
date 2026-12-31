using System.Collections;
using System.Collections.Generic;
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
    private bool _isBattle = true, _isStore = true;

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
        StartCoroutine(StartSound());
    }

    public void PlayStoreBgm()
    {
        StartCoroutine(SetStoreSound());
    }

    public void PlayBattleBgm()
    {
        StartCoroutine(SetBattleSound());
    }

    public void PlayBossBattleBgm()
    {
        StartCoroutine(SetBossBattleSound());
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
            _isBattle = false;
            _isStore = false;
        }
    }

    public void GahcaSound(int i)
    {
        _audioSource.Pause();
        if (i == 0) _audioSource.clip = _backgroundSound[4];
        else _audioSource.clip = _backgroundSound[5];
        _audioSource.Play();
    }

    IEnumerator SetBattleSound()
    {
        yield return Waits.Seconds(1f);

        _audioSource.Pause();
        _isBattle = true;
        _audioSource.clip = _fightingSound;
        _isStore = false;
        while (_isBattle)
        {
            _audioSource.clip = _fightingSound;
            _audioSource.Play();
            yield return Waits.Seconds(_fightingSound.length + 1);
        }
    }

    IEnumerator SetBossBattleSound()
    {
        yield return Waits.Seconds(1f);

        _audioSource.Pause();
        _isBattle = true;
        _audioSource.clip = _fightingBossSound;
        _isStore = false;
        while (_isBattle)
        {
            _audioSource.clip = _fightingBossSound;
            _audioSource.Play();
            yield return Waits.Seconds(_fightingBossSound.length + 1f);
        }
    }

    public IEnumerator SetStoreSound()
    {
        _audioSource.Pause();
        _isStore = true;
        _audioSource.clip = _StoreSound;
        _isBattle = false;
        while (_isStore)
        {
            _audioSource.Play();
            yield return Waits.Seconds(_StoreSound.length);
        }
    }

    public void EffectSound(int i)
    {
        _effectAudio.clip = _effectSound[i];

        _effectAudio.Play();
    }

    public void StopSound()
    {
        _audioSource.Pause();
    }

    public void MoveSound()
    {
        _moveAudio.Play();
    }
}
