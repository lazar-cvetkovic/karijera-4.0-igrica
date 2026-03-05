using System;
using DG.Tweening;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class CurrencyFlyAnimation : Singleton<CurrencyFlyAnimation>
{
    [Header("References")]
    [SerializeField] private Canvas _canvas;
    [SerializeField] private Camera _worldCamera;
    [SerializeField] private RectTransform _currencyIconPrefab;

    [Header("UI Targets")]
    [SerializeField] private RectTransform _diamondTarget;
    [SerializeField] private RectTransform _amethystTarget;
    [SerializeField] private RectTransform _emeraldTarget;
    [SerializeField] private RectTransform _goldTarget;
    [SerializeField] private RectTransform _rubyTarget;
    [SerializeField] private RectTransform _silverTarget;

    [Header("Animation")]
    [SerializeField] private float _scatterRadius = 80f;
    [SerializeField] private float _popDuration = 0.2f;
    [SerializeField] private float _holdDuration = 0.3f;
    [SerializeField] private float _flyDuration = 0.45f;
    [SerializeField] private float _curveHeight = 60f;
    [SerializeField] private Ease _popEase = Ease.OutCubic;
    [SerializeField] private int _iconPoolSize = 32;

    private RectTransform _canvasRect;

    private void Awake()
    {
        base.Awake();
        
        _canvasRect = _canvas != null ? _canvas.GetComponent<RectTransform>() : null;

        if (_worldCamera == null)
        {
            _worldCamera = Camera.main;
        }
    }

    private void Start()
    {
        if (_currencyIconPrefab != null)
        {
            GameObjectPool.Instance.Prewarm(_currencyIconPrefab.gameObject, Mathf.Max(1, _iconPoolSize));
        }
    }

    public void Play(ResourceType resourceType, Vector3 worldStartPosition)
    {
        if (resourceType == ResourceType.None)
        {
            return;
        }

        if (_canvasRect == null || _currencyIconPrefab == null)
        {
            return;
        }

        RectTransform targetRect = GetTargetRect(resourceType);
        if (targetRect == null)
        {
            return;
        }

        RectTransform icon = GameObjectPool.Instance.Get(_currencyIconPrefab, _canvasRect);
        if (icon == null)
        {
            return;
        }

        DOTween.Kill(icon);
        icon.SetAsLastSibling();

        Vector2 startPos = WorldToCanvasPosition(worldStartPosition);
        Vector2 scatterPos = startPos + GetRandomCircleOffset(_scatterRadius);
        Vector2 endPos = RectToCanvasPosition(targetRect);
        Vector2 controlPos = CalculateControlPoint(scatterPos, endPos);

        icon.anchoredPosition = startPos;
        icon.localScale = Vector3.zero;

        Sequence sequence = DOTween.Sequence();
        sequence.Append(icon.DOAnchorPos(scatterPos, _popDuration).SetEase(_popEase));
        sequence.Join(icon.DOScale(1f, _popDuration).SetEase(_popEase));
        sequence.AppendInterval(_holdDuration);
        sequence.Append(
            DOTween.To(
                () => 0f,
                t => icon.anchoredPosition = EvaluateQuadraticBezier(scatterPos, controlPos, endPos, t),
                1f,
                _flyDuration
            ).SetEase(Ease.OutExpo)
        );
        sequence.OnComplete(() =>
        {
            if (icon != null)
            {
                GameObjectPool.Instance.Release(icon.gameObject);
            }
        });
    }

    private RectTransform GetTargetRect(ResourceType resourceType)
    {
        switch (resourceType)
        {
            case ResourceType.Diamond:
                return _diamondTarget;
            case ResourceType.Amethyst:
                return _amethystTarget;
            case ResourceType.Emerald:
                return _emeraldTarget;
            case ResourceType.Gold:
                return _goldTarget;
            case ResourceType.Ruby:
                return _rubyTarget;
            case ResourceType.Silver:
                return _silverTarget;
            default:
                return null;
        }
    }

    private Camera GetCanvasCamera()
    {
        if (_canvas == null || _canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            return null;
        }

        return _canvas.worldCamera;
    }

    private Vector2 WorldToCanvasPosition(Vector3 worldPosition)
    {
        Camera sourceCamera = _worldCamera != null ? _worldCamera : Camera.main;
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(sourceCamera, worldPosition);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvasRect,
            screenPoint,
            GetCanvasCamera(),
            out Vector2 localPoint
        );

        return localPoint;
    }

    private Vector2 RectToCanvasPosition(RectTransform rectTransform)
    {
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(GetCanvasCamera(), rectTransform.position);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvasRect,
            screenPoint,
            GetCanvasCamera(),
            out Vector2 localPoint
        );

        return localPoint;
    }

    private static Vector2 GetRandomCircleOffset(float radius)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
    }

    private Vector2 CalculateControlPoint(Vector2 start, Vector2 end)
    {
        Vector2 direction = end - start;
        if (direction.sqrMagnitude <= 0.0001f)
        {
            direction = Vector2.up;
        }

        Vector2 perpendicular = new Vector2(-direction.y, direction.x).normalized;
        float sign = Random.value > 0.5f ? 1f : -1f;
        Vector2 midpoint = (start + end) * 0.5f;

        return midpoint + perpendicular * (_curveHeight * sign);
    }

    private static Vector2 EvaluateQuadraticBezier(Vector2 a, Vector2 b, Vector2 c, float t)
    {
        float u = 1f - t;
        return (u * u * a) + (2f * u * t * b) + (t * t * c);
    }
}
