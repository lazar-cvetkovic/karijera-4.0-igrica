using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Wiring: keep this on an always-active child of the Canvas (NOT inside a panel that gets toggled).
// _root should reference the visible tooltip panel — its parent rect becomes the positioning space.
public class SkillTreeTooltipUI : MonoBehaviour
{
    private static SkillTreeTooltipUI _instance;
    public static SkillTreeTooltipUI Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<SkillTreeTooltipUI>(FindObjectsInactive.Include);
                if (_instance != null) _instance.EnsureInitialized();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("References")]
    [SerializeField] private RectTransform _root;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private TextMeshProUGUI _titleText;
    [SerializeField] private TextMeshProUGUI _descriptionText;
    [SerializeField] private TextMeshProUGUI _effectsText;
    [SerializeField] private TextMeshProUGUI _costText; // Used now as the MAX label only when chip row is wired; falls back to legacy rich-text path when chip row is missing.
    [SerializeField] private RectTransform _costRow;
    [SerializeField] private SkillTreeCostChipUI _costChipPrefab;
    [SerializeField] private TextMeshProUGUI _rankText;
    [SerializeField] private TextMeshProUGUI _prereqText;
    [SerializeField] private Image _rankProgressFill;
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
    [SerializeField] private float _slideIn = 8f;

    private Canvas _canvas;
    private Camera _canvasCamera;
    private RectTransform _parentRect;
    private float _delayTimer;
    private bool _pendingShow;
    private bool _initialized;
    private bool _warnedRoot;
    private SkillTreeNodeSO _pendingNode;
    private RectTransform _pendingAnchor;
    private Sequence _appearSeq;
    private readonly List<SkillTreeCostChipUI> _chips = new();
    private bool _warnedCostRow;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        EnsureInitialized();
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;

        if (_canvasGroup != null) _canvasGroup.alpha = 0f;
        if (_root != null) _root.gameObject.SetActive(false);

        _canvas = GetComponentInParent<Canvas>(includeInactive: true);
        if (_canvas != null)
        {
            Canvas rootCanvas = _canvas.rootCanvas != null ? _canvas.rootCanvas : _canvas;
            _canvasCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
        }

        _parentRect = _root != null ? _root.parent as RectTransform : null;
        _initialized = true;
    }

    public void RequestShow(SkillTreeNodeSO node, RectTransform anchor)
    {
        EnsureInitialized();
        if (_root == null)
        {
            if (!_warnedRoot)
            {
                Debug.LogWarning("[SkillTreeTooltipUI] _root not assigned in inspector — tooltip will not render.");
                _warnedRoot = true;
            }
            return;
        }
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

        _appearSeq?.Kill();
        _appearSeq = null;
        DOTween.Kill(_canvasGroup);
        _canvasGroup.DOFade(0f, _fadeDuration).OnComplete(() =>
        {
            if (_root != null) _root.gameObject.SetActive(false);
        });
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
            UpdatePosition(animateSlide: false);
    }

    private void ShowNow(SkillTreeNodeSO node, RectTransform anchor)
    {
        if (node == null || _root == null) return;
        Populate(node);

        _root.gameObject.SetActive(true);
        UpdatePosition(animateSlide: true);

        _appearSeq?.Kill();
        DOTween.Kill(_canvasGroup);
        _canvasGroup.alpha = 0f;
        _root.localScale = Vector3.one * 0.95f;

        _appearSeq = DOTween.Sequence().SetTarget(this);
        _appearSeq.Join(_canvasGroup.DOFade(1f, _fadeDuration));
        _appearSeq.Join(_root.DOScale(1f, _fadeDuration).SetEase(Ease.OutBack));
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
            if (node.HasAccentOverride)
            {
                titleColor = node.AccentColorOverride;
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

        if (_rankProgressFill != null)
        {
            float frac = node.MaxRank > 0 ? (float)currentRank / node.MaxRank : 0f;
            _rankProgressFill.fillAmount = Mathf.Clamp01(frac);
            Color fillColor = node.HasAccentOverride ? node.AccentColorOverride : new Color(1f, 0.9f, 0.55f, 1f);
            _rankProgressFill.color = fillColor;
        }

        BuildCostRow(node, maxed, mgr, nextRank);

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

    private void BuildCostRow(SkillTreeNodeSO node, bool maxed, SkillTreeManager mgr, int nextRank)
    {
        // Fallback: if the chip row isn't wired, render the legacy rich-text path into _costText.
        if (_costRow == null || _costChipPrefab == null)
        {
            if (!_warnedCostRow)
            {
                Debug.LogWarning("[SkillTreeTooltipUI] _costRow or _costChipPrefab not assigned — falling back to legacy text rendering.");
                _warnedCostRow = true;
            }
            BuildCostRowLegacy(node, maxed, mgr, nextRank);
            return;
        }

        if (maxed)
        {
            HideAllChips();
            _costRow.gameObject.SetActive(false);
            if (_costText != null)
            {
                _costText.gameObject.SetActive(true);
                _costText.text = "<color=#9be39b>MAX</color>";
            }
            return;
        }

        if (_costText != null) _costText.gameObject.SetActive(false);
        _costRow.gameObject.SetActive(true);

        IReadOnlyList<SkillTreeCost> costs = mgr != null ? mgr.GetNextRankCosts(node) : node.GetCostsForRank(nextRank);
        int needed = costs != null ? costs.Count : 0;

        for (int i = 0; i < needed; i++)
        {
            SkillTreeCost cost = costs[i];
            SkillTreeCostChipUI chip = GetOrCreateChip(i);
            bool affordable = ResourceManager.Instance == null
                || ResourceManager.Instance.GetBalance(cost.CurrencyType) >= cost.Amount;
            chip.Set(GetSprite(cost.CurrencyType), cost.Amount, affordable);
            chip.gameObject.SetActive(true);
        }

        // Hide any leftover pooled chips.
        for (int i = needed; i < _chips.Count; i++)
        {
            if (_chips[i] != null) _chips[i].gameObject.SetActive(false);
        }
    }

    private SkillTreeCostChipUI GetOrCreateChip(int index)
    {
        while (_chips.Count <= index)
        {
            SkillTreeCostChipUI inst = Instantiate(_costChipPrefab, _costRow);
            inst.transform.localScale = Vector3.one;
            _chips.Add(inst);
        }
        return _chips[index];
    }

    private void HideAllChips()
    {
        for (int i = 0; i < _chips.Count; i++)
        {
            if (_chips[i] != null) _chips[i].gameObject.SetActive(false);
        }
    }

    private void BuildCostRowLegacy(SkillTreeNodeSO node, bool maxed, SkillTreeManager mgr, int nextRank)
    {
        if (_costText == null) return;
        _costText.gameObject.SetActive(true);

        if (maxed)
        {
            _costText.text = "<color=#9be39b>MAX</color>";
            return;
        }

        StringBuilder sb = new();
        IReadOnlyList<SkillTreeCost> costs = mgr != null ? mgr.GetNextRankCosts(node) : node.GetCostsForRank(nextRank);
        for (int i = 0; i < costs.Count; i++)
        {
            SkillTreeCost cost = costs[i];
            if (i > 0) sb.Append("   ");
            bool affordable = ResourceManager.Instance == null
                || ResourceManager.Instance.GetBalance(cost.CurrencyType) >= cost.Amount;
            string color = affordable ? "#ffffff" : "#e07070";
            sb.Append("<sprite name=\"").Append(cost.CurrencyType).Append("\">");
            sb.Append("<color=").Append(color).Append(">").Append(cost.Amount).Append("</color>");
        }
        _costText.text = sb.ToString();
    }

    private void UpdatePosition(bool animateSlide)
    {
        if (_root == null || _pendingAnchor == null) return;
        if (_parentRect == null) _parentRect = _root.parent as RectTransform;
        if (_parentRect == null) return;

        // World → screen via the canvas camera, then screen → tooltip's parent local space.
        // Robust under Screen Space – Camera at any reference resolution / scale factor.
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(_canvasCamera, _pendingAnchor.position);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_parentRect, screen, _canvasCamera, out Vector2 anchorLocal))
            return;

        Rect clampRect = ResolveClampRect();
        Vector2 size = _root.rect.size;
        Vector2 pivot = _root.pivot;

        Vector2 anchored = anchorLocal + _offset;

        // If placing to the right would overflow, mirror to the left of the anchor.
        float rightEdge = anchored.x + (1f - pivot.x) * size.x;
        if (rightEdge > clampRect.xMax)
            anchored.x = anchorLocal.x - _offset.x - (1f - pivot.x) * size.x;

        // Push back inside the clamp on each axis using the actual edges implied by pivot.
        float leftEdge = anchored.x - pivot.x * size.x;
        rightEdge = anchored.x + (1f - pivot.x) * size.x;
        if (leftEdge < clampRect.xMin) anchored.x += clampRect.xMin - leftEdge;
        else if (rightEdge > clampRect.xMax) anchored.x -= rightEdge - clampRect.xMax;

        float bottomEdge = anchored.y - pivot.y * size.y;
        float topEdge = anchored.y + (1f - pivot.y) * size.y;
        if (bottomEdge < clampRect.yMin) anchored.y += clampRect.yMin - bottomEdge;
        else if (topEdge > clampRect.yMax) anchored.y -= topEdge - clampRect.yMax;

        if (animateSlide && _slideIn > 0f)
        {
            _root.anchoredPosition = anchored + new Vector2(-_slideIn, 0f);
            _root.DOAnchorPos(anchored, _fadeDuration).SetEase(Ease.OutCubic).SetTarget(_root);
        }
        else
        {
            _root.anchoredPosition = anchored;
        }
    }

    private Rect ResolveClampRect()
    {
        RectTransform clamp = _viewportClamp != null ? _viewportClamp : _parentRect;
        if (clamp == _parentRect) return _parentRect.rect;

        Vector3[] worldCorners = new Vector3[4];
        clamp.GetWorldCorners(worldCorners);
        Vector2 min = _parentRect.InverseTransformPoint(worldCorners[0]);
        Vector2 max = _parentRect.InverseTransformPoint(worldCorners[2]);
        return new Rect(min, max - min);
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
