using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillTreeBranchTabUI : MonoBehaviour
{
    [SerializeField] private SkillTreeBranch _branch;
    [SerializeField] private Image _icon;
    [SerializeField] private Image _accent;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _progressText;
    [SerializeField] private Image _fill;
    [SerializeField] private Button _button;
    [SerializeField] private CanvasGroup _group;

    public SkillTreeBranch Branch => _branch;

    private SkillTreeBranchHeaderUI _header;
    private bool _selected;

    public void Bind(SkillTreeBranchHeaderUI header, SkillTreeBranchSO branchSo)
    {
        _header = header;
        if (branchSo != null)
        {
            if (_icon != null) _icon.sprite = branchSo.Icon;
            if (_accent != null) _accent.color = branchSo.Color;
            if (_nameText != null) _nameText.text = branchSo.DisplayName;
        }

        if (_button != null)
        {
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(OnClick);
        }
    }

    public void SetProgress(int purchasedRanks, int totalRanks)
    {
        if (_progressText != null)
            _progressText.text = $"{purchasedRanks} / {totalRanks}";

        if (_fill != null)
            _fill.fillAmount = totalRanks > 0 ? (float)purchasedRanks / totalRanks : 0f;
    }

    public void SetSelected(bool selected)
    {
        if (_selected == selected) return;
        _selected = selected;

        if (_group != null)
            _group.DOFade(selected ? 1f : 0.6f, 0.18f).SetTarget(_group);

        if (selected)
            transform.DOPunchScale(Vector3.one * 0.08f, 0.3f, 6, 0.6f).SetTarget(transform);
    }

    private void OnClick()
    {
        if (_header != null) _header.OnTabClicked(this);
    }
}
