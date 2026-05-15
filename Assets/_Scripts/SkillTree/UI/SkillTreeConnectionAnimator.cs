using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(SkillTreeConnectionRenderer))]
public class SkillTreeConnectionAnimator : MonoBehaviour
{
    [Header("Colors")]
    [SerializeField] private Color _lockedColor = new Color(0.35f, 0.35f, 0.4f, 0.35f);
    [SerializeField] private Color _availableColor = new Color(0.6f, 0.65f, 0.85f, 0.85f);
    [SerializeField] private Color _activeColor = new Color(0.95f, 0.92f, 0.6f, 1f);

    [Header("Pulse")]
    [SerializeField] private float _pulseMin = 0.35f;
    [SerializeField] private float _pulseMax = 0.95f;
    [SerializeField] private float _pulseDuration = 1.4f;

    [Header("State Crossfade")]
    [SerializeField] private float _stateFadeDuration = 0.25f;

    [Header("Energy Flow")]
    [SerializeField] private RectTransform _energyDot;
    [SerializeField] private float _energyDuration = 0.4f;
    [SerializeField] private float _reverseEnergyScale = 0.5f;
    [SerializeField] private float _flowBrightnessBoost = 1.35f;
    [SerializeField] private float _flowBrightnessDuration = 0.18f;

    private SkillTreeConnectionRenderer _renderer;
    private Image _image;
    private Tween _pulse;
    private SkillTreeNodeUI _fromNode;
    private SkillTreeNodeUI _toNode;
    private ConnectionState _state = ConnectionState.Locked;
    private bool _stateInitialized;

    public enum ConnectionState { Locked, Available, Active }

    public void Bind(SkillTreeNodeUI fromNode, SkillTreeNodeUI toNode)
    {
        _fromNode = fromNode;
        _toNode = toNode;
        EnsureCached();
        Refresh();
    }

    private void Awake() => EnsureCached();

    private void OnEnable()
    {
        SkillTreeEvents.StateChanged += Refresh;
        SkillTreeEvents.NodeRankUp += HandleRankUp;
        Refresh();
    }

    private void OnDisable()
    {
        SkillTreeEvents.StateChanged -= Refresh;
        SkillTreeEvents.NodeRankUp -= HandleRankUp;
        _pulse?.Kill();
        _pulse = null;
    }

    private void EnsureCached()
    {
        if (_renderer == null) _renderer = GetComponent<SkillTreeConnectionRenderer>();
        if (_image == null) _image = GetComponent<Image>();

        if (_energyDot != null)
        {
            _energyDot.gameObject.SetActive(false);
        }

        if (_image != null && !_stateInitialized)
        {
            _image.color = _lockedColor;
        }
    }

    private void Refresh()
    {
        if (_image == null || _fromNode == null || _toNode == null || SkillTreeManager.Instance == null)
            return;

        SkillTreeNodeState fromState = SkillTreeManager.Instance.GetState(_fromNode.NodeSo);
        SkillTreeNodeState toState = SkillTreeManager.Instance.GetState(_toNode.NodeSo);

        ConnectionState next = ConnectionState.Locked;
        if (fromState != null && fromState.IsPurchased)
        {
            next = (toState != null && toState.IsPurchased) ? ConnectionState.Active : ConnectionState.Available;
        }

        if (_stateInitialized && next == _state) return;
        _state = next;
        _stateInitialized = true;

        _pulse?.Kill();
        _pulse = null;
        DOTween.Kill(_image);

        switch (next)
        {
            case ConnectionState.Locked:
                _image.DOColor(_lockedColor, _stateFadeDuration).SetTarget(_image);
                break;
            case ConnectionState.Available:
                _image.DOColor(_availableColor, _stateFadeDuration).SetTarget(_image)
                    .OnComplete(StartAvailablePulse);
                break;
            case ConnectionState.Active:
                _image.DOColor(_activeColor, _stateFadeDuration).SetTarget(_image);
                break;
        }
    }

    private void StartAvailablePulse()
    {
        if (_image == null) return;
        _pulse?.Kill();
        _pulse = DOTween.To(
            () => _image.color.a,
            a => { Color c = _image.color; c.a = a; _image.color = c; },
            _pulseMin, _pulseDuration)
            .From(_pulseMax)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetTarget(this);
    }

    private void HandleRankUp(SkillTreeNodeSO node, int newRank)
    {
        if (_fromNode != null && node == _fromNode.NodeSo)
        {
            PlayEnergyFlow(reverse: false, scale: 1f);
            PlayBrightnessPulse();
        }
        else if (_toNode != null && node == _toNode.NodeSo)
        {
            PlayEnergyFlow(reverse: true, scale: _reverseEnergyScale);
            PlayBrightnessPulse();
        }
    }

    private void PlayBrightnessPulse()
    {
        if (_image == null) return;
        Color baseColor = _image.color;
        Color brightened = new Color(
            Mathf.Min(1f, baseColor.r * _flowBrightnessBoost),
            Mathf.Min(1f, baseColor.g * _flowBrightnessBoost),
            Mathf.Min(1f, baseColor.b * _flowBrightnessBoost),
            baseColor.a);
        Sequence seq = DOTween.Sequence().SetTarget(_image);
        seq.Append(_image.DOColor(brightened, _flowBrightnessDuration).SetEase(Ease.OutQuad));
        seq.Append(_image.DOColor(baseColor, _flowBrightnessDuration).SetEase(Ease.InQuad));
    }

    private void PlayEnergyFlow(bool reverse, float scale)
    {
        if (_energyDot == null || _renderer == null) return;
        if (_renderer.From == null || _renderer.To == null) return;

        _energyDot.gameObject.SetActive(true);
        _energyDot.SetParent(_renderer.transform.parent, true);

        Vector3 startWorld = reverse ? _renderer.To.position : _renderer.From.position;
        Vector3 endWorld = reverse ? _renderer.From.position : _renderer.To.position;

        _energyDot.position = startWorld;
        _energyDot.localScale = Vector3.one * scale;

        CanvasGroup cg = _energyDot.GetComponent<CanvasGroup>();
        if (cg != null) cg.alpha = reverse ? 0.5f : 1f;

        DOTween.Kill(_energyDot);

        _energyDot.DOMove(endWorld, _energyDuration)
            .SetEase(Ease.InOutQuad)
            .OnComplete(() =>
            {
                if (_energyDot != null)
                {
                    _energyDot.gameObject.SetActive(false);
                    _energyDot.localScale = Vector3.one;
                }
            })
            .SetTarget(_energyDot);
    }
}
