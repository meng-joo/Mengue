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

    private void Awake()
    {
        subCam = GetComponent<Camera>();
        subCam.depth = 20;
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
