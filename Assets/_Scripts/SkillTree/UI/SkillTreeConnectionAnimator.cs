using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(SkillTreeConnectionRenderer))]
public class SkillTreeConnectionAnimator : MonoBehaviour
{
    [Header("Colors")]
    [SerializeField] private Color _lockedColor = new Color(0.25f, 0.25f, 0.3f, 0.5f);
    [SerializeField] private Color _availableColor = new Color(0.6f, 0.65f, 0.85f, 0.8f);
    [SerializeField] private Color _activeColor = new Color(0.95f, 0.92f, 0.6f, 1f);

    [Header("Pulse")]
    [SerializeField] private float _pulseMin = 0.45f;
    [SerializeField] private float _pulseMax = 0.85f;
    [SerializeField] private float _pulseDuration = 1.4f;

    [Header("Energy Flow")]
    [SerializeField] private RectTransform _energyDot;
    [SerializeField] private float _energyDuration = 0.4f;

    private SkillTreeConnectionRenderer _renderer;
    private Image _image;
    private Tween _pulse;
    private SkillTreeNodeUI _fromNode;
    private SkillTreeNodeUI _toNode;
    private ConnectionState _state = ConnectionState.Locked;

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

        if (next == _state) return;
        _state = next;

        _pulse?.Kill();
        _pulse = null;

        switch (next)
        {
            case ConnectionState.Locked:
                _image.color = _lockedColor;
                break;
            case ConnectionState.Available:
                _image.color = _availableColor;
                _pulse = DOTween.To(
                    () => _image.color.a,
                    a => { Color c = _image.color; c.a = a; _image.color = c; },
                    _pulseMin, _pulseDuration)
                    .From(_pulseMax)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetTarget(this);
                break;
            case ConnectionState.Active:
                _image.color = _activeColor;
                break;
        }
    }

    private void HandleRankUp(SkillTreeNodeSO node, int newRank)
    {
        if (newRank == 1 && _fromNode != null && node == _fromNode.NodeSo)
            PlayEnergyFlow();
    }

    private void PlayEnergyFlow()
    {
        if (_energyDot == null || _renderer == null) return;
        if (_renderer.From == null || _renderer.To == null) return;

        _energyDot.gameObject.SetActive(true);
        _energyDot.SetParent(_renderer.transform.parent, true);

        Vector3 startWorld = _renderer.From.position;
        Vector3 endWorld = _renderer.To.position;

        _energyDot.position = startWorld;
        DOTween.Kill(_energyDot);

        _energyDot.DOMove(endWorld, _energyDuration)
            .SetEase(Ease.InOutQuad)
            .OnComplete(() => { if (_energyDot != null) _energyDot.gameObject.SetActive(false); })
            .SetTarget(_energyDot);
    }
}
