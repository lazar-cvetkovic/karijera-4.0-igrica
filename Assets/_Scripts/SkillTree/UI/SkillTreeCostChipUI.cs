using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillTreeCostChipUI : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TextMeshProUGUI _amount;
    [SerializeField] private CanvasGroup _group;

    [Header("State")]
    [SerializeField] private Color _affordableColor = Color.white;
    [SerializeField] private Color _unaffordableColor = new Color(0.88f, 0.44f, 0.44f, 1f);
    [SerializeField] private float _unaffordableAlpha = 0.5f;

    public RectTransform RectTransform => (RectTransform)transform;

    public void Set(Sprite icon, int amount, bool affordable)
    {
        if (_icon != null)
        {
            _icon.sprite = icon;
            _icon.enabled = icon != null;
        }
        if (_amount != null)
        {
            _amount.text = amount.ToString();
            _amount.color = affordable ? _affordableColor : _unaffordableColor;
        }
        if (_group != null) _group.alpha = affordable ? 1f : _unaffordableAlpha;
    }
}
