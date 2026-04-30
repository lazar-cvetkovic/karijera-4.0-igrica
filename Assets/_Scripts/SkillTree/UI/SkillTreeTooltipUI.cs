using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Single pooled tooltip panel under TooltipLayer. Show/Hide is driven by node UI hover.
/// </summary>
public class SkillTreeTooltipUI : MonoBehaviour
{
    public static SkillTreeTooltipUI Instance { get; private set; }

    [Header("References")]
    [SerializeField] private RectTransform _root;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private TextMeshProUGUI _titleText;
    [SerializeField] private TextMeshProUGUI _descriptionText;
    [SerializeField] private TextMeshProUGUI _effectsText;
    [SerializeField] private TextMeshProUGUI _costText;
    [SerializeField] private TextMeshProUGUI _rankText;
    [SerializeField] private TextMeshProUGUI _prereqText;
    [SerializeField] private RectTransform _viewportClamp;

    [Header("Currency Sprites")]
    [SerializeField] private Sprite _diamondSprite;
    [SerializeField] private Sprite _amethystSprite;
    [SerializeField] private Sprite _emeraldSprite;
    [SerializeField] private Sprite _goldSprite;
    [SerializeField] private Sprite _rubySprite;
    [SerializeField] private Sprite _silverSprite;

    [Header("Behavior")]
    [SerializeField] private float _showDelay = 0.12f;
    [SerializeField] private float _fadeDuration = 0.18f;
    [SerializeField] private Vector2 _offset = new Vector2(24f, 0f);

    private Camera _canvasCamera;
    private RectTransform _parentRect;
    private float _delayTimer;
    private bool _pendingShow;
    private SkillTreeNodeSO _pendingNode;
    private RectTransform _pendingAnchor;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (_canvasGroup != null) _canvasGroup.alpha = 0f;
        if (_root != null) _root.gameObject.SetActive(false);

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            _canvasCamera = canvas.worldCamera;

        _parentRect = _root != null ? _root.parent as RectTransform : null;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void RequestShow(SkillTreeNodeSO node, RectTransform anchor)
    {
        _pendingNode = node;
        _pendingAnchor = anchor;
        _pendingShow = true;
        _delayTimer = 0f;
    }

    public void Hide()
    {
        _pendingShow = false;
        _pendingNode = null;
        _pendingAnchor = null;
        if (_canvasGroup == null || _root == null) return;
        DOTween.Kill(_canvasGroup);
        _canvasGroup.DOFade(0f, _fadeDuration).OnComplete(() => _root.gameObject.SetActive(false));
    }

    private void Update()
    {
        if (_pendingShow)
        {
            _delayTimer += Time.unscaledDeltaTime;
            if (_delayTimer >= _showDelay)
            {
                ShowNow(_pendingNode, _pendingAnchor);
                _pendingShow = false;
            }
        }

        if (_root != null && _root.gameObject.activeSelf && _pendingAnchor != null)
            UpdatePosition();
    }

    private void ShowNow(SkillTreeNodeSO node, RectTransform anchor)
    {
        if (node == null || _root == null) return;
        Populate(node);

        _root.gameObject.SetActive(true);
        UpdatePosition();

        DOTween.Kill(_canvasGroup);
        _canvasGroup.alpha = 0f;
        _canvasGroup.DOFade(1f, _fadeDuration).SetTarget(_canvasGroup);
        _root.localScale = Vector3.one * 0.95f;
        _root.DOScale(1f, _fadeDuration).SetEase(Ease.OutBack).SetTarget(_root);
    }

    private void Populate(SkillTreeNodeSO node)
    {
        SkillTreeManager mgr = SkillTreeManager.Instance;
        SkillTreeNodeState state = mgr != null ? mgr.GetState(node) : null;
        int currentRank = state != null ? state.CurrentRank : 0;
        int nextRank = currentRank + 1;
        bool maxed = state != null && state.IsMaxed(node.MaxRank);

        if (_titleText != null)
        {
            Color titleColor = Color.white;
            if (mgr != null && mgr.TreeSo != null)
            {
                var branch = mgr.TreeSo.GetBranch(node.Branch);
                if (branch != null) titleColor = branch.Color;
            }
            _titleText.color = titleColor;
            _titleText.text = node.DisplayName;
        }

        if (_descriptionText != null)
            _descriptionText.text = node.Description;

        if (_effectsText != null)
        {
            StringBuilder sb = new();
            var effects = node.Effects;
            if (effects != null)
            {
                for (int i = 0; i < effects.Count; i++)
                {
                    var eff = effects[i];
                    if (eff == null) continue;
                    if (sb.Length > 0) sb.Append('\n');

                    if (maxed)
                    {
                        sb.Append("<color=#9be39b>").Append(eff.FormatPreview(currentRank)).Append("</color>");
                    }
                    else if (currentRank == 0)
                    {
                        sb.Append(eff.FormatPreview(nextRank));
                    }
                    else
                    {
                        sb.Append(eff.FormatPreview(currentRank))
                          .Append("  <color=#cccccc>→</color>  <color=#ffe88a>")
                          .Append(eff.FormatPreview(nextRank))
                          .Append("</color>");
                    }
                }
            }
            _effectsText.text = sb.ToString();
        }

        if (_rankText != null)
            _rankText.text = $"Rank {currentRank} / {node.MaxRank}";

        if (_costText != null)
        {
            if (maxed)
            {
                _costText.text = "<color=#9be39b>MAX</color>";
            }
            else
            {
                StringBuilder sb = new();
                var costs = mgr != null ? mgr.GetNextRankCosts(node) : node.GetCostsForRank(nextRank);
                for (int i = 0; i < costs.Count; i++)
                {
                    var cost = costs[i];
                    if (i > 0) sb.Append("   ");
                    Sprite sprite = GetSprite(cost.CurrencyType);
                    bool affordable = ResourceManager.Instance == null
                        || ResourceManager.Instance.GetBalance(cost.CurrencyType) >= cost.Amount;
                    string color = affordable ? "#ffffff" : "#e07070";
                    if (sprite != null)
                    {
                        sb.Append("<sprite name=\"").Append(cost.CurrencyType).Append("\">");
                    }
                    sb.Append("<color=").Append(color).Append(">").Append(cost.Amount).Append(" ").Append(cost.CurrencyType).Append("</color>");
                }
                _costText.text = sb.ToString();
            }
        }

        if (_prereqText != null)
        {
            var required = node.AdditionalRequiredNodes;
            if (required == null || required.Count == 0)
            {
                _prereqText.gameObject.SetActive(false);
            }
            else
            {
                _prereqText.gameObject.SetActive(true);
                StringBuilder sb = new();
                sb.Append("Requires:\n");
                for (int i = 0; i < required.Count; i++)
                {
                    var req = required[i];
                    if (req == null) continue;
                    bool met = mgr != null
                        && mgr.GetState(req) != null
                        && mgr.GetState(req).IsPurchased;
                    string mark = met ? "<color=#9be39b>✓</color>" : "<color=#e07070>✗</color>";
                    sb.Append("  ").Append(mark).Append(" ").Append(req.DisplayName).Append('\n');
                }
                _prereqText.text = sb.ToString().TrimEnd('\n');
            }
        }
    }

    private void UpdatePosition()
    {
        if (_root == null || _pendingAnchor == null || _parentRect == null) return;

        Vector2 anchorScreen = RectTransformUtility.WorldToScreenPoint(_canvasCamera, _pendingAnchor.position);
        Vector2 offsetScreen = _offset;

        // Convert anchor screen point into parent local
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_parentRect, anchorScreen, _canvasCamera, out Vector2 local))
        {
            Vector2 desired = local + offsetScreen;
            Vector2 size = _root.rect.size;

            // Clamp to viewport
            RectTransform clamp = _viewportClamp != null ? _viewportClamp : _parentRect;
            Rect clampRect = clamp.rect;

            // Convert clamp rect to parent space
            Vector2 clampMin = clamp.TransformPoint(clampRect.min);
            Vector2 clampMax = clamp.TransformPoint(clampRect.max);
            Vector2 minLocal = _parentRect.InverseTransformPoint(clampMin);
            Vector2 maxLocal = _parentRect.InverseTransformPoint(clampMax);

            // If the tooltip would overflow the right edge, mirror to the left of the anchor.
            if (desired.x + size.x * 0.5f > maxLocal.x)
                desired.x = local.x - _offset.x - size.x;

            desired.y = Mathf.Clamp(desired.y, minLocal.y + size.y * 0.5f, maxLocal.y - size.y * 0.5f);
            _root.anchoredPosition = desired;
        }
    }

    private Sprite GetSprite(ResourceType t)
    {
        switch (t)
        {
            case ResourceType.Diamond: return _diamondSprite;
            case ResourceType.Amethyst: return _amethystSprite;
            case ResourceType.Emerald: return _emeraldSprite;
            case ResourceType.Gold: return _goldSprite;
            case ResourceType.Ruby: return _rubySprite;
            case ResourceType.Silver: return _silverSprite;
            default: return null;
        }
    }
}
