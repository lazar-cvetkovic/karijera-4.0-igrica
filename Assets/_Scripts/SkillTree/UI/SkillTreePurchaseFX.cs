using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Spawns a small radial spark burst on top of a node when it ranks up.
/// Uses pooled UI Images + DOTween — no ParticleSystem so it lives on canvas.
/// </summary>
public class SkillTreePurchaseFX : MonoBehaviour
{
    [SerializeField] private RectTransform _layer;
    [SerializeField] private Image _sparkPrefab;
    [SerializeField] private int _poolSize = 32;
    [SerializeField] private int _sparksPerBurst = 10;
    [SerializeField] private float _radius = 80f;
    [SerializeField] private float _duration = 0.55f;

    private readonly System.Collections.Generic.Stack<Image> _pool = new();

    private void Awake()
    {
        if (_sparkPrefab == null || _layer == null) return;
        for (int i = 0; i < _poolSize; i++)
        {
            Image s = Instantiate(_sparkPrefab, _layer);
            s.gameObject.SetActive(false);
            _pool.Push(s);
        }
    }

    public void Burst(RectTransform around, Color tint)
    {
        if (around == null || _layer == null || _sparkPrefab == null) return;

        Vector3 worldCenter = around.position;
        for (int i = 0; i < _sparksPerBurst; i++)
        {
            Image spark = Get();
            if (spark == null) continue;

            spark.transform.SetParent(_layer, true);
            spark.transform.position = worldCenter;
            spark.color = tint;

            RectTransform rt = (RectTransform)spark.transform;
            rt.localScale = Vector3.one * Random.Range(0.7f, 1.2f);
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(_radius * 0.4f, _radius);
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * dist;

            spark.gameObject.SetActive(true);

            Sequence seq = DOTween.Sequence().SetTarget(spark);
            seq.Append(rt.DOLocalMove(rt.localPosition + dir, _duration).SetEase(Ease.OutCubic));
            seq.Join(rt.DOScale(0f, _duration).SetEase(Ease.InCubic));
            seq.Join(spark.DOFade(0f, _duration).SetEase(Ease.InQuad));
            seq.OnComplete(() => Release(spark));
        }
    }

    private Image Get()
    {
        if (_pool.Count > 0) return _pool.Pop();
        if (_sparkPrefab == null || _layer == null) return null;
        return Instantiate(_sparkPrefab, _layer);
    }

    private void Release(Image img)
    {
        if (img == null) return;
        img.gameObject.SetActive(false);
        Color c = img.color; c.a = 1f; img.color = c;
        img.transform.localScale = Vector3.one;
        _pool.Push(img);
    }
}
