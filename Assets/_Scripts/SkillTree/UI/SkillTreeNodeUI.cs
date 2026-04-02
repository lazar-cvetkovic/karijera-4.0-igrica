using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Serialization;

public class SkillTreeNodeUI : MonoBehaviour
{
    [FormerlySerializedAs("_nodeDefinition")]
    [Header("Data")]
    [SerializeField] private SkillTreeNodeSO _nodeSo;

    [Header("UI References")]
    [SerializeField] private Image _iconImage;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private Button _button;
    [SerializeField] private Image _background;

    [Header("Colors")]
    [SerializeField] private Color _hiddenColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
    [SerializeField] private Color _revealedColor = new Color(0.4f, 0.4f, 0.6f, 1f);
    [SerializeField] private Color _purchasedColor = new Color(0.2f, 0.8f, 0.3f, 1f);

    public SkillTreeNodeSO NodeSo => _nodeSo;
    public RectTransform RectTransform => (RectTransform)transform;

    private void Start()
    {
        if (_nodeSo != null)
        {
            if (_iconImage != null) _iconImage.sprite = _nodeSo.Icon;
            if (_nameText != null) _nameText.text = _nodeSo.DisplayName;
        }

        if (_button != null)
        {
            _button.onClick.AddListener(OnClicked);
        }

        SkillTreeEvents.StateChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        SkillTreeEvents.StateChanged -= Refresh;
    }

    private void Refresh()
    {
        if (_nodeSo == null || SkillTreeManager.Instance == null)
            return;

        SkillTreeNodeState state = SkillTreeManager.Instance.GetState(_nodeSo);

        if (_background != null)
        {
            _background.color = state.IsPurchased ? _purchasedColor
                              : state.IsRevealed ? _revealedColor
                              : _hiddenColor;
        }

        if (_button != null)
        {
            _button.interactable = state.IsRevealed && !state.IsPurchased;
        }

        gameObject.SetActive(state.IsRevealed);
    }

    private void OnClicked()
    {
        if (_nodeSo == null)
            return;

        SkillTreeManager.Instance.TryPurchaseNode(_nodeSo);
    }
}
