using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class BattleCamera : MonoBehaviour
{
    private Camera subCam = null;
    public GameObject target = null;
    public Image hitSprite = null;

    public PlayerBehave _playerBehave;

    [Tooltip("전투 화면의 배경 하늘 (Assets/Mat/SkyBox). 비어 있으면 어두운 단색으로 채운다")]
    public Material battleSkybox;

    private Material _skyMaterial;
    private float _skySpin;
    private float _skyAngle;

    private static readonly int _exposureId = Shader.PropertyToID("_Exposure");
    private static readonly int _tintId = Shader.PropertyToID("_Tint");
    private static readonly int _rotationId = Shader.PropertyToID("_Rotation");

    private void Awake()
    {
        subCam = GetComponent<Camera>();
        subCam.depth = 20;

        if (battleSkybox != null)
        {
            // 이 카메라에만 하늘을 씌운다 (필드 화면과 조명 설정은 그대로)
            _skyMaterial = new Material(battleSkybox);
            Skybox sky = gameObject.GetComponent<Skybox>();
            if (sky == null) sky = gameObject.AddComponent<Skybox>();
            sky.material = _skyMaterial;
            subCam.clearFlags = CameraClearFlags.Skybox;
        }
        else
        {
            subCam.clearFlags = CameraClearFlags.SolidColor;
        }
        SetBackdrop(false);
    }

    private void OnDestroy()
    {
        if (_skyMaterial != null) Destroy(_skyMaterial);
    }

    private void Update()
    {
        if (_skyMaterial == null) return;
        _skyAngle = Mathf.Repeat(_skyAngle + _skySpin * Time.deltaTime, 360f);
        _skyMaterial.SetFloat(_rotationId, _skyAngle);
    }

    /// <summary>전투 배경의 분위기를 정한다. 보스전은 더 붉고 밝게, 하늘이 더 빨리 돈다.</summary>
    public void SetBackdrop(bool boss)
    {
        if (subCam == null) subCam = GetComponent<Camera>();
        subCam.backgroundColor = boss ? new Color(0.13f, 0.015f, 0.025f, 1f) : new Color(0.03f, 0.028f, 0.045f, 1f);
        if (_skyMaterial == null) return;

        _skyMaterial.SetFloat(_exposureId, boss ? 0.95f : 0.5f);
        _skyMaterial.SetColor(_tintId, boss ? new Color(0.62f, 0.3f, 0.3f, 1f) : new Color(0.42f, 0.4f, 0.5f, 1f));
        _skySpin = boss ? 2.4f : 0.8f;
    }

    private void OnEnable()
    {
        SetCamera();
    }

    public void BossHeal()
    {
        Sequence seq = DOTween.Sequence().SetLink(gameObject);

        seq.Append(subCam.transform.DOMove(target.transform.position + new Vector3(-1,2,-1), 0.3f));
        seq.Append(transform.DOLookAt(target.transform.position + new Vector3(1, 0, 1), 0.1f));
        seq.AppendCallback(() => subCam.fieldOfView = 100);
        seq.AppendInterval(2f);
        seq.AppendCallback(() => StartCoroutine(ChangeFieldOfView()));
        seq.Join(subCam.transform.DOShakePosition(1.5f, 0.05f, 90));

        seq.AppendInterval(0.8f);
        seq.AppendCallback(() => SetCamera());
    }

    public void EnemyAttack()
    {
        Sequence seq = DOTween.Sequence().SetLink(gameObject);

        seq.Append(subCam.transform.DOMove(target.transform.position + new Vector3(-1, 2, -1), 0.3f));
        seq.Append(transform.DOLookAt(target.transform.position + new Vector3(1, 0, 1), 0.1f));
        seq.AppendCallback(() => subCam.fieldOfView = 120);
        seq.AppendInterval(2f);
        seq.AppendCallback(() => hitSprite.gameObject.SetActive(true));
        seq.AppendCallback(() => StartCoroutine(FadeHitImage())).OnComplete(() => hitSprite.gameObject.SetActive(false));
        seq.Join(subCam.transform.DOShakePosition(0.5f, 2, 30));


        seq.AppendInterval(0.8f);
        seq.AppendCallback(() => subCam.fieldOfView = 93.8f);
        seq.AppendCallback(() => SetCamera());
    }

    IEnumerator FadeHitImage()
    {
        Color c = hitSprite.color;
        float wait = 0f;

        while (c.a <= 1)
        {
            c.a += 0.1f;
            hitSprite.color = c;
            wait += Pace.TwoFrames;
            while (wait > Pace.Epsilon) { yield return null; wait -= Time.deltaTime; }
        }

        while (c.a >= 0)
        {
            c.a -= 0.1f;
            hitSprite.color = c;
            wait += Pace.TwoFrames;
            while (wait > Pace.Epsilon) { yield return null; wait -= Time.deltaTime; }
        }
    }

    IEnumerator ChangeFieldOfView()
    {
        float a = subCam.fieldOfView;
        float wait = 0f;

        while (a >= 45.3f)
        {
            a -= 2f;
            subCam.fieldOfView = a;
            wait += Pace.TwoFrames;
            while (wait > Pace.Epsilon) { yield return null; wait -= Time.deltaTime; }
        }

        while (a <= 93.8f)
        {
            a += 4.5f;
            subCam.fieldOfView = a;
            wait += Pace.OneFrame;
            while (wait > Pace.Epsilon) { yield return null; wait -= Time.deltaTime; }
        }
    }

    private void SetCamera()
    {
        Sequence seq = DOTween.Sequence().SetLink(gameObject);

        Vector3 targetPos = target.transform.position;
        seq.Append(transform.DOMove(new Vector3(targetPos.x - 0.3f, targetPos.y + 2.4f, targetPos.z - 5.3f), 0.2f));
        seq.Append(transform.DOLookAt(targetPos, 0.12f));
    }
}
