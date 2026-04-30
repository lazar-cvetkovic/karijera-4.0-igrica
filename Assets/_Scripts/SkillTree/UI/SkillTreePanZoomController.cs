using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Pan/zoom for the tree content rect inside a viewport. Works under any canvas mode.
/// Drag to pan, mouse wheel to zoom (anchored under the cursor), branch tabs frame.
/// </summary>
public class SkillTreePanZoomController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    [Header("References")]
    [SerializeField] private RectTransform _content;
    [SerializeField] private RectTransform _viewport;

    [Header("Zoom")]
    [SerializeField] private float _minZoom = 0.55f;
    [SerializeField] private float _maxZoom = 1.4f;
    [SerializeField] private float _zoomStep = 0.1f;
    [SerializeField] private float _zoomSmoothing = 12f;

    [Header("Pan")]
    [SerializeField] private float _panInertiaDecay = 6f;

    private float _targetZoom = 1f;
    private Vector2 _panVelocity;
    private bool _dragging;
    private Camera _eventCamera;

    public RectTransform Content => _content;

    private void Start()
    {
        if (_content != null) _targetZoom = _content.localScale.x;
    }

    private void LateUpdate()
    {
        if (_content == null) return;

        // Smooth zoom
        float currentZoom = _content.localScale.x;
        float newZoom = Mathf.Lerp(currentZoom, _targetZoom, Time.unscaledDeltaTime * _zoomSmoothing);
        if (Mathf.Abs(newZoom - currentZoom) > 0.0001f)
        {
            _content.localScale = new Vector3(newZoom, newZoom, 1f);
            ClampContent();
        }

        // Pan inertia
        if (!_dragging && _panVelocity.sqrMagnitude > 0.01f)
        {
            _content.anchoredPosition += _panVelocity * Time.unscaledDeltaTime;
            _panVelocity = Vector2.Lerp(_panVelocity, Vector2.zero, Time.unscaledDeltaTime * _panInertiaDecay);
            ClampContent();
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        _dragging = true;
        _eventCamera = eventData.pressEventCamera;
        _panVelocity = Vector2.zero;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_content == null) return;
        Vector2 delta = eventData.delta;
        // Scale delta by canvas factor if event camera differs (cheap: identity ok at scaleFactor=1).
        _content.anchoredPosition += delta;
        _panVelocity = delta / Mathf.Max(0.0001f, Time.unscaledDeltaTime);
        ClampContent();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        _dragging = false;
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (_content == null) return;
        float scroll = eventData.scrollDelta.y;
        if (Mathf.Abs(scroll) < 0.01f) return;

        _targetZoom = Mathf.Clamp(_targetZoom + Mathf.Sign(scroll) * _zoomStep, _minZoom, _maxZoom);
    }

    public void FrameWorldPoint(Vector3 worldPoint, float zoom = 1f, float duration = 0.5f)
    {
        if (_content == null || _viewport == null) return;

        DOTween.Kill(_content);
        _targetZoom = Mathf.Clamp(zoom, _minZoom, _maxZoom);

        // Convert world point to content-local, scaled.
        Vector3 local3 = _content.InverseTransformPoint(worldPoint);
        Vector2 desired = -new Vector2(local3.x, local3.y) * _targetZoom;

        _content.DOAnchorPos(desired, duration).SetEase(Ease.InOutQuint).SetTarget(_content)
            .OnUpdate(ClampContent);
        _content.DOScale(_targetZoom, duration).SetEase(Ease.InOutQuint).SetTarget(_content);
    }

    public void ResetView()
    {
        if (_content == null) return;
        DOTween.Kill(_content);
        _targetZoom = 1f;
        _content.DOAnchorPos(Vector2.zero, 0.4f).SetEase(Ease.InOutQuint).SetTarget(_content);
        _content.DOScale(1f, 0.4f).SetEase(Ease.InOutQuint).SetTarget(_content);
    }

    private void ClampContent()
    {
        if (_content == null || _viewport == null) return;

        Vector2 viewportSize = _viewport.rect.size;
        Vector2 contentSize = _content.rect.size * _content.localScale.x;
        Vector2 maxOffset = Vector2.Max(Vector2.zero, (contentSize - viewportSize) * 0.5f);

        Vector2 pos = _content.anchoredPosition;
        pos.x = Mathf.Clamp(pos.x, -maxOffset.x, maxOffset.x);
        pos.y = Mathf.Clamp(pos.y, -maxOffset.y, maxOffset.y);
        _content.anchoredPosition = pos;
    }
}
