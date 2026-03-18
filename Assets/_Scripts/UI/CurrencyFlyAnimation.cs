using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public sealed class CurrencyFlyAnimation : Singleton<CurrencyFlyAnimation>
{
    [Header("References")]
    [SerializeField] private Canvas _canvas;
    [SerializeField] private RectTransform _iconPrefab;

    [Header("Resource Icons")]
    [SerializeField] private Sprite _diamondSprite;
    [SerializeField] private Sprite _amethystSprite;
    [SerializeField] private Sprite _emeraldSprite;
    [SerializeField] private Sprite _goldSprite;
    [SerializeField] private Sprite _rubySprite;
    [SerializeField] private Sprite _silverSprite;

    [Header("UI Targets")]
    [SerializeField] private RectTransform _diamondTarget;
    [SerializeField] private RectTransform _amethystTarget;
    [SerializeField] private RectTransform _emeraldTarget;
    [SerializeField] private RectTransform _goldTarget;
    [SerializeField] private RectTransform _rubyTarget;
    [SerializeField] private RectTransform _silverTarget;

    [Header("Animation")]
    [SerializeField] private int _iconCount = 5;
    [SerializeField] private float _startingScale = 0.6f;
    [SerializeField] private float _spawnStagger = 0.04f;
    [SerializeField] private float _scatterRadius = 80f;
    [SerializeField] private float _popDuration = 0.25f;
    [SerializeField] private float _holdDuration = 0.2f;
    [SerializeField] private float _flyDuration = 0.5f;
    [SerializeField] private float _curveHeight = 80f;
    [SerializeField] private int _iconPoolSize = 32;

    private RectTransform _canvasRect;
    private Camera _worldCamera;

    protected override void Awake()
    {
        base.Awake();

        _worldCamera = Camera.main;
        _canvasRect = _canvas != null ? _canvas.GetComponent<RectTransform>() : null;
    }

    private void Start()
    {
        if (_iconPrefab != null)
            GameObjectPool.Instance.Prewarm(_iconPrefab.gameObject, Mathf.Max(1, _iconPoolSize));
    }

    public void Play(ResourceType resourceType, Vector3 worldStartPosition)
    {
        if (resourceType == ResourceType.None || _canvasRect == null || _iconPrefab == null)
            return;

        RectTransform targetRect = GetTargetRect(resourceType);
        if (targetRect == null)
            return;

        Sprite sprite = GetSprite(resourceType);

        Vector2 startPos = WorldToCanvasLocal(worldStartPosition);
        Vector2 endPos = RectToCanvasLocal(targetRect);
        float scale = GetCanvasScaleFactor();

        for (int i = 0; i < _iconCount; i++)
        {
            float delay = i * _spawnStagger;
            SpawnIcon(sprite, startPos, endPos, targetRect, delay, scale);
        }
    }

    private void SpawnIcon(Sprite sprite, Vector2 startPos, Vector2 endPos, RectTransform targetRect, float delay, float scaleFactor)
    {
        RectTransform icon = GameObjectPool.Instance.Get(_iconPrefab, _canvasRect);
        if (icon == null)
            return;

        DOTween.Kill(icon);
        icon.SetAsLastSibling();

        // Force reset local transform — the pool sets world position before parenting,
        // which produces garbage local coords in a Screen Space - Camera canvas.
        icon.localPosition = Vector3.zero;
        icon.localRotation = Quaternion.identity;
        icon.localScale = Vector3.zero;

        // Reset anchors to center so anchoredPosition == localPosition
        icon.anchorMin = new Vector2(0.5f, 0.5f);
        icon.anchorMax = new Vector2(0.5f, 0.5f);
        icon.pivot = new Vector2(0.5f, 0.5f);

        Image image = icon.GetComponent<Image>();
        if (image != null && sprite != null)
            image.sprite = sprite;

        CanvasGroup canvasGroup = icon.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = icon.gameObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 1f;
        icon.anchoredPosition = startPos;

        // Scale scatter and curve by canvas factor so values work in any canvas mode
        float scatter = _scatterRadius * scaleFactor;
        float curve = _curveHeight * scaleFactor;

        Vector2 scatterPos = startPos + GetRandomCircleOffset(scatter);
        Vector2 controlPos = CalculateControlPoint(scatterPos, endPos, curve);

        Sequence sequence = DOTween.Sequence();
        sequence.SetTarget(icon);
        sequence.AppendInterval(delay);

        // Pop out: scale up and scatter
        sequence.Append(icon.DOScale( _startingScale, _popDuration).SetEase(Ease.OutBack));
        sequence.Join(icon.DOAnchorPos(scatterPos, _popDuration).SetEase(Ease.OutCubic));

        // Brief hold
        sequence.AppendInterval(_holdDuration);

        // Fly to target along bezier curve
        sequence.Append(
            DOTween.To(
                () => 0f,
                t => icon.anchoredPosition = EvaluateQuadraticBezier(scatterPos, controlPos, endPos, t),
                1f,
                _flyDuration
            ).SetEase(Ease.InOutCubic).SetTarget(icon)
        );

        // Scale down as it approaches
        sequence.Insert(
            delay + _popDuration + _holdDuration + _flyDuration * 0.5f,
            icon.DOScale(0.4f, _flyDuration * 0.5f).SetEase(Ease.InCubic)
        );

        sequence.OnComplete(() =>
        {
            if (targetRect != null)
            {
                DOTween.Kill(targetRect, true);
                targetRect.DOPunchScale(Vector3.one * 0.15f, 0.2f, 6, 0.5f);
            }

            if (icon != null)
                GameObjectPool.Instance.Release(icon.gameObject);
        });
    }

    /// <summary>
    /// Returns a scale factor so that serialized pixel values (designed for Overlay)
    /// produce equivalent visual sizes in any canvas render mode.
    /// For Overlay: returns 1. For Camera/WorldSpace: returns canvasLocalUnit/pixel ratio.
    /// </summary>
    private float GetCanvasScaleFactor()
    {
        if (_canvas == null)
            return 1f;

        float factor = _canvas.scaleFactor;
        if (factor < 0.0001f)
            return 1f;

        // In Overlay mode scaleFactor is pixels-per-canvas-unit (usually 1).
        // In Camera mode the canvas rect size in local units differs from screen pixels.
        // We want: how many canvas local units == 1 screen pixel.
        if (_canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return 1f;

        // For Camera / World: canvas local width / screen width
        float canvasWidth = _canvasRect.rect.width;
        float screenWidth = Screen.width;
        return canvasWidth / screenWidth;
    }

    private Vector2 WorldToCanvasLocal(Vector3 worldPosition)
    {
        Camera cam = _worldCamera != null ? _worldCamera : Camera.main;
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, worldPosition);

        Camera canvasCam = GetCanvasCamera();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvasRect, screenPoint, canvasCam, out Vector2 localPoint
        );

        return localPoint;
    }

    private Vector2 RectToCanvasLocal(RectTransform rectTransform)
    {
        // Convert the target's world position to the canvas's local space directly
        Vector3 worldPos = rectTransform.position;
        Vector3 localPos = _canvasRect.InverseTransformPoint(worldPos);
        return new Vector2(localPos.x, localPos.y);
    }

    private Camera GetCanvasCamera()
    {
        if (_canvas == null || _canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        return _canvas.worldCamera;
    }

    private RectTransform GetTargetRect(ResourceType resourceType)
    {
        switch (resourceType)
        {
            case ResourceType.Diamond:  return _diamondTarget;
            case ResourceType.Amethyst: return _amethystTarget;
            case ResourceType.Emerald:  return _emeraldTarget;
            case ResourceType.Gold:     return _goldTarget;
            case ResourceType.Ruby:     return _rubyTarget;
            case ResourceType.Silver:   return _silverTarget;
            default: return null;
        }
    }

    private Sprite GetSprite(ResourceType resourceType)
    {
        switch (resourceType)
        {
            case ResourceType.Diamond:  return _diamondSprite;
            case ResourceType.Amethyst: return _amethystSprite;
            case ResourceType.Emerald:  return _emeraldSprite;
            case ResourceType.Gold:     return _goldSprite;
            case ResourceType.Ruby:     return _rubySprite;
            case ResourceType.Silver:   return _silverSprite;
            default: return null;
        }
    }

    private static Vector2 GetRandomCircleOffset(float radius)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(radius * 0.4f, radius);
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist;
    }

    private static Vector2 CalculateControlPoint(Vector2 start, Vector2 end, float curveHeight)
    {
        Vector2 direction = end - start;
        if (direction.sqrMagnitude <= 0.0001f)
            direction = Vector2.up;

        Vector2 perpendicular = new Vector2(-direction.y, direction.x).normalized;
        float sign = Random.value > 0.5f ? 1f : -1f;
        Vector2 midpoint = Vector2.Lerp(start, end, 0.35f);

        return midpoint + perpendicular * (curveHeight * sign * Random.Range(0.6f, 1f));
    }

    private static Vector2 EvaluateQuadraticBezier(Vector2 a, Vector2 b, Vector2 c, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * b + t * t * c;
    }
}
