using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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
    [SerializeField] private float _edgeBounceMagnitude = 14f;
    [SerializeField] private float _edgeBounceDuration = 0.28f;
    [SerializeField] private float _edgeBounceVelocityThreshold = 200f;

    private float _targetZoom = 1f;
    private Vector2 _panVelocity;
    private bool _dragging;
    private bool _bounceArmed = true;
    private Camera _eventCamera;

    public RectTransform Content => _content;

    private void Awake()
    {
        EnsureRaycastSurface();
    }

    private void Start()
    {
        if (_content != null) _targetZoom = _content.localScale.x;
    }

    // Drag and scroll only fire over a GameObject the EventSystem can raycast.
    // Without a Graphic here, empty space inside the panel eats input — the user
    // sees "drag does nothing" and "scroll needs several tries before it kicks in".
    private void EnsureRaycastSurface()
    {
        Graphic g = GetComponent<Graphic>();
        if (g == null)
        {
            Image img = gameObject.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;
        }
        else if (!g.raycastTarget)
        {
            g.raycastTarget = true;
        }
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
        _bounceArmed = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_content == null) return;
        Vector2 delta = eventData.delta;
        Vector2 before = _content.anchoredPosition;
        _content.anchoredPosition += delta;
        _panVelocity = delta / Mathf.Max(0.0001f, Time.unscaledDeltaTime);
        Vector2 prior = _content.anchoredPosition;
        ClampContent();
        Vector2 clampedDelta = prior - _content.anchoredPosition;
        TryEdgeBounce(clampedDelta);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        _dragging = false;
        _bounceArmed = true;
    }

    private void TryEdgeBounce(Vector2 clampedAway)
    {
        if (!_bounceArmed || _content == null) return;
        if (_panVelocity.sqrMagnitude < _edgeBounceVelocityThreshold * _edgeBounceVelocityThreshold) return;

        Vector2 punch = Vector2.zero;
        if (Mathf.Abs(clampedAway.x) > 0.5f) punch.x = -Mathf.Sign(_panVelocity.x) * _edgeBounceMagnitude;
        if (Mathf.Abs(clampedAway.y) > 0.5f) punch.y = -Mathf.Sign(_panVelocity.y) * _edgeBounceMagnitude;
        if (punch == Vector2.zero) return;

        _bounceArmed = false;
        _content.DOPunchAnchorPos(punch, _edgeBounceDuration, 4, 0.7f).SetTarget(_content);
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
