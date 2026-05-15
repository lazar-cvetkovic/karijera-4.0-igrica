using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Card-feel animations for a single node UI: idle drift, hover tilt, press,
/// purchase punch + flash, max flare, fail shake, and reveal pop-in.
/// All tweens are tagged to this component so they are killed cleanly.
/// </summary>
public class SkillTreeNodeAnimator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform _card;
    [SerializeField] private CanvasGroup _glow;
    [SerializeField] private Image _flashOverlay;
    [SerializeField] private CanvasGroup _selfGroup;

    [Header("Idle")]
    [SerializeField] private float _idleTiltDegrees = 1.6f;
    [SerializeField] private float _idleScaleAmplitude = 0.018f;
    [SerializeField] private float _idleDuration = 5.2f;

    [Header("Hover")]
    [SerializeField] private float _hoverScale = 1.08f;
    [SerializeField] private float _hoverDuration = 0.18f;
    [SerializeField] private float _hoverTiltStrength = 8f;
    [SerializeField] private float _hoverFollowStrength = 4f;

    [Header("Press")]
    [SerializeField] private float _pressScale = 0.96f;
    [SerializeField] private float _pressDuration = 0.08f;

    [Header("Purchase")]
    [SerializeField] private float _purchasePunch = 0.22f;
    [SerializeField] private float _purchaseDuration = 0.4f;
    [SerializeField] private Color _flashColor = new Color(1f, 1f, 1f, 1f);

    [Header("Reveal")]
    [SerializeField] private float _revealDuration = 0.4f;
    [SerializeField] private float _revealOffset = -24f;

    private Vector3 _baseScale = Vector3.one;
    private Quaternion _baseRotation = Quaternion.identity;
    private Vector2 _baseAnchoredPos;
    private bool _hovered;
    private bool _glowOn;
    private bool _initialized;

    private RectTransform Card
    {
        get
        {
            if (_card == null) _card = (RectTransform)transform;
            return _card;
        }
    }

    private void Awake()
    {
        EnsureInitialized();
    }

    private void OnEnable()
    {
        EnsureInitialized();
        StartIdleLoop();
    }

    private void OnDisable()
    {
        DOTween.Kill(this);
        DOTween.Kill(Card);
        DOTween.Kill(GlowId);
        if (_glow != null) DOTween.Kill(_glow);
        if (_flashOverlay != null) DOTween.Kill(_flashOverlay);
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _baseScale = Card.localScale;
        _baseRotation = Card.localRotation;
        _baseAnchoredPos = Card.anchoredPosition;
        if (_glow != null) _glow.alpha = 0f;
        if (_flashOverlay != null)
        {
            Color c = _flashOverlay.color; c.a = 0f; _flashOverlay.color = c;
        }
        _initialized = true;
    }

    private void StartIdleLoop()
    {
        DOTween.Kill(Card);

        float phase = Random.value;
        Card.DOLocalRotate(new Vector3(0f, 0f, _idleTiltDegrees), _idleDuration)
            .From(new Vector3(0f, 0f, -_idleTiltDegrees))
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetDelay(_idleDuration * phase)
            .SetTarget(Card);

        Card.DOScale(_baseScale * (1f + _idleScaleAmplitude), _idleDuration * 0.85f)
            .From(_baseScale * (1f - _idleScaleAmplitude))
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetDelay(_idleDuration * phase * 0.5f)
            .SetTarget(Card);
    }

    public void OnHoverEnter()
    {
        _hovered = true;
        DOTween.Kill(Card);

        Card.DOScale(_baseScale * _hoverScale, _hoverDuration)
            .SetEase(Ease.OutBack)
            .SetTarget(Card);

        if (_glow != null)
        {
            DOTween.Kill(GlowId);
            _glow.DOFade(1f, _hoverDuration).SetId(GlowId);
        }
    }

    public void OnHoverExit()
    {
        _hovered = false;
        DOTween.Kill(Card);

        Card.DOScale(_baseScale, _hoverDuration).SetEase(Ease.OutCubic).SetTarget(Card);
        Card.DOLocalRotateQuaternion(_baseRotation, _hoverDuration).SetTarget(Card);
        Card.DOAnchorPos(_baseAnchoredPos, _hoverDuration).SetTarget(Card);

        if (_glow != null)
        {
            DOTween.Kill(GlowId);
            // Restore the resting glow state for this node (breathing if affordable, off otherwise).
            ApplyGlowState();
        }

        StartIdleLoop();
    }

    private void Update()
    {
        if (!_hovered) return;
        Camera cam = GetEventCamera();

        Vector2 screenPoint = Input.mousePosition;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(Card, screenPoint, cam, out Vector2 localPoint))
        {
            // Tilt towards the cursor.
            Vector2 normalized = new Vector2(
                Mathf.Clamp(localPoint.x / Mathf.Max(1f, Card.rect.width * 0.5f), -1f, 1f),
                Mathf.Clamp(localPoint.y / Mathf.Max(1f, Card.rect.height * 0.5f), -1f, 1f)
            );
            float tilt = -normalized.x * _hoverTiltStrength;
            Card.localRotation = Quaternion.Slerp(Card.localRotation, Quaternion.Euler(0f, 0f, tilt), Time.unscaledDeltaTime * 12f);

            Vector2 targetOffset = _baseAnchoredPos + normalized * _hoverFollowStrength;
            Card.anchoredPosition = Vector2.Lerp(Card.anchoredPosition, targetOffset, Time.unscaledDeltaTime * 12f);
        }
    }

    public void OnPress()
    {
        DOTween.Kill(Card);
        Card.DOScale(_baseScale * _pressScale, _pressDuration).SetEase(Ease.OutQuad).SetTarget(Card);
    }

    public void OnRelease()
    {
        DOTween.Kill(Card);
        Card.DOScale(_baseScale * (_hovered ? _hoverScale : 1f), _hoverDuration).SetEase(Ease.OutBack).SetTarget(Card);
    }

    public void PlayPurchase(bool maxed, Color branchColor)
    {
        DOTween.Kill(Card);
        Card.DOPunchScale(Vector3.one * _purchasePunch, _purchaseDuration, 8, 0.6f).SetTarget(Card);

        if (_flashOverlay != null)
        {
            DOTween.Kill(_flashOverlay);
            _flashOverlay.color = _flashColor;
            _flashOverlay.DOFade(0f, _purchaseDuration).SetEase(Ease.OutQuad).SetTarget(_flashOverlay);
        }

        if (maxed && _glow != null)
        {
            Image glowImage = _glow.GetComponent<Image>();
            if (glowImage != null) glowImage.color = branchColor;
            DOTween.Kill(GlowId);
            _glow.DOFade(1f, 0.1f)
                .OnComplete(() =>
                {
                    if (_hovered) _glow.DOFade(1f, 0.3f).SetId(GlowId);
                    else ApplyGlowState();
                })
                .SetId(GlowId);
        }
    }

    public void PlayFail()
    {
        DOTween.Kill(Card);
        Card.DOShakePosition(0.25f, new Vector3(8f, 0f, 0f), 18, 90f).SetTarget(Card);

        if (_flashOverlay != null)
        {
            DOTween.Kill(_flashOverlay);
            Color red = new Color(1f, 0.3f, 0.3f, 0.5f);
            _flashOverlay.color = red;
            _flashOverlay.DOFade(0f, 0.25f).SetTarget(_flashOverlay);
        }
    }

    public void PlayReveal() => PlayReveal(0f);

    public void PlayReveal(float delay)
    {
        DOTween.Kill(Card);
        Card.localScale = Vector3.zero;
        Card.anchoredPosition = _baseAnchoredPos + Vector2.up * _revealOffset;

        if (_selfGroup != null) _selfGroup.alpha = 0f;

        Sequence seq = DOTween.Sequence().SetTarget(Card);
        if (delay > 0f) seq.AppendInterval(delay);

        if (_selfGroup != null)
            seq.AppendCallback(() => _selfGroup.DOFade(1f, _revealDuration).SetTarget(_selfGroup));

        seq.Append(Card.DOScale(_baseScale, _revealDuration).SetEase(Ease.OutBack));
        seq.Join(Card.DOAnchorPos(_baseAnchoredPos, _revealDuration).SetEase(Ease.OutCubic));
        seq.OnComplete(StartIdleLoop);
    }

    private string GlowId => "stnode_glow_" + GetInstanceID();

    public void SetGlow(bool enabled)
    {
        _glowOn = enabled;
        if (_hovered) return; // Hover is the dominant state; don't fight its fade.
        ApplyGlowState();
    }

    private void ApplyGlowState()
    {
        if (_glow == null) return;
        DOTween.Kill(GlowId);

        if (_glowOn)
        {
            // Random starting alpha so a wall of affordable nodes doesn't pulse in lockstep.
            _glow.alpha = Random.Range(0.55f, 1f);
            DOTween.To(() => _glow.alpha, v => _glow.alpha = v, 0.55f, 1.6f)
                .From(1f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetId(GlowId);
        }
        else
        {
            _glow.DOFade(0f, 0.2f).SetId(GlowId);
        }
    }

    private Camera GetEventCamera()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return null;
        return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
    }
}
