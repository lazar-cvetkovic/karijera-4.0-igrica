using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class SkillTreeNodeUI : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler,
    IPointerClickHandler
{
    [Header("Data")]
    [SerializeField] private SkillTreeNodeSO _nodeSo;

    [Header("UI References")]
    [SerializeField] private Image _iconImage;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private Image _background;
    [SerializeField] private Image _accentBar;
    [SerializeField] private GameObject _lockIcon;
    [SerializeField] private GameObject _maxedCheckmark;
    [SerializeField] private SkillTreeRankPipsUI _rankPips;
    [SerializeField] private SkillTreeNodeAnimator _animator;

    [Header("State Colors")]
    [SerializeField] private Color _hiddenColor = new Color(0.18f, 0.18f, 0.22f, 0.9f);
    [SerializeField] private Color _lockedColor = new Color(0.25f, 0.25f, 0.3f, 1f);
    [SerializeField] private Color _affordableColor = new Color(0.35f, 0.42f, 0.55f, 1f);
    [SerializeField] private Color _unaffordableColor = new Color(0.3f, 0.3f, 0.32f, 1f);
    [SerializeField] private Color _maxedColor = new Color(0.95f, 0.85f, 0.35f, 1f);

    public SkillTreeNodeSO NodeSo => _nodeSo;
    public RectTransform RectTransform => (RectTransform)transform;

    private SkillTreeUI _treeUI;
    private bool _wasRevealed;

    public void Bind(SkillTreeUI treeUI)
    {
        _treeUI = treeUI;
    }

    private void Start()
    {
        if (_nodeSo != null)
        {
            if (_iconImage != null && _nodeSo.Icon != null) _iconImage.sprite = _nodeSo.Icon;
            if (_nameText != null) _nameText.text = _nodeSo.DisplayName;

            if (_accentBar != null)
            {
                Color accent = ResolveAccent();
                _accentBar.color = accent;
            }

            if (_rankPips != null)
                _rankPips.Initialize(_nodeSo.MaxRank);
        }

        SkillTreeEvents.StateChanged += Refresh;
        SkillTreeEvents.NodeRankUp += HandleRankUp;
        SkillTreeEvents.NodePurchaseFailed += HandlePurchaseFailed;
        SkillTreeEvents.NodeRevealed += HandleNodeRevealed;
        Refresh();
    }

    private void OnDestroy()
    {
        SkillTreeEvents.StateChanged -= Refresh;
        SkillTreeEvents.NodeRankUp -= HandleRankUp;
        SkillTreeEvents.NodePurchaseFailed -= HandlePurchaseFailed;
        SkillTreeEvents.NodeRevealed -= HandleNodeRevealed;
    }

    private Color ResolveAccent()
    {
        if (_nodeSo == null) return Color.white;
        if (_nodeSo.HasAccentOverride) return _nodeSo.AccentColorOverride;
        return Color.white;
    }

    private void Refresh()
    {
        if (_nodeSo == null || SkillTreeManager.Instance == null) return;

        SkillTreeNodeState state = SkillTreeManager.Instance.GetState(_nodeSo);

        if (!state.IsRevealed)
        {
            gameObject.SetActive(false);
            _wasRevealed = false;
            return;
        }

        gameObject.SetActive(true);

        bool prereqsMet = SkillTreeManager.Instance.ArePrerequisitesMet(_nodeSo);
        bool affordable = SkillTreeManager.Instance.CanAfford(_nodeSo);
        bool maxed = state.IsMaxed(_nodeSo.MaxRank);

        Color bg;
        if (maxed) bg = _maxedColor;
        else if (!prereqsMet) bg = _lockedColor;
        else if (affordable) bg = _affordableColor;
        else bg = _unaffordableColor;

        if (_background != null) _background.color = bg;
        if (_lockIcon != null) _lockIcon.SetActive(!prereqsMet && !maxed);
        if (_maxedCheckmark != null) _maxedCheckmark.SetActive(maxed);
        if (_rankPips != null) _rankPips.SetCurrentRank(state.CurrentRank);
        if (_animator != null) _animator.SetGlow(prereqsMet && affordable && !maxed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // TODO: SFX node_hover
        if (_animator != null) _animator.OnHoverEnter();
        if (SkillTreeTooltipUI.Instance != null && _nodeSo != null)
            SkillTreeTooltipUI.Instance.RequestShow(_nodeSo, RectTransform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_animator != null) _animator.OnHoverExit();
        if (SkillTreeTooltipUI.Instance != null)
            SkillTreeTooltipUI.Instance.Hide();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_animator != null) _animator.OnPress();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (_animator != null) _animator.OnRelease();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.dragging) return;
        if (_nodeSo == null || SkillTreeManager.Instance == null) return;

        // Always attempt — manager raises NodePurchaseFailed if not allowed.
        SkillTreeManager.Instance.TryPurchaseNode(_nodeSo);
    }

    private void HandleRankUp(SkillTreeNodeSO node, int newRank)
    {
        if (node != _nodeSo || _animator == null) return;

        // TODO: SFX node_purchase (use maxed variant if maxed)
        bool maxed = newRank >= _nodeSo.MaxRank;
        Color accent = ResolveAccent();
        _animator.PlayPurchase(maxed, accent);

        if (_treeUI != null)
            _treeUI.PlayPurchaseFX(this, accent);

        if (_rankPips != null)
            _rankPips.PunchRank(newRank - 1);
    }

    private void HandlePurchaseFailed(SkillTreeNodeSO node)
    {
        if (node != _nodeSo || _animator == null) return;
        // TODO: SFX node_fail
        _animator.PlayFail();
    }

    public void PlayRevealWithDelay(float delay)
    {
        if (_animator == null) return;
        if (_nodeSo == null || SkillTreeManager.Instance == null) return;

        SkillTreeNodeState state = SkillTreeManager.Instance.GetState(_nodeSo);
        if (state == null || !state.IsRevealed) return;

        _animator.PlayReveal(delay);
        _wasRevealed = true;
    }

    private void HandleNodeRevealed(SkillTreeNodeSO node)
    {
        if (node != _nodeSo) return;

        if (!_wasRevealed && _animator != null)
            _animator.PlayReveal();

        _wasRevealed = true;
    }
}
