using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Strip of pip icons. Configurable max — fills as ranks accrue.
/// Uses a single prefab template that gets duplicated to match max rank.
/// </summary>
public class SkillTreeRankPipsUI : MonoBehaviour
{
    [SerializeField] private RectTransform _container;
    [SerializeField] private Image _pipTemplate;
    [SerializeField] private Color _filledColor = new Color(0.95f, 0.92f, 0.6f, 1f);
    [SerializeField] private Color _emptyColor = new Color(0.3f, 0.3f, 0.35f, 0.6f);

    private readonly System.Collections.Generic.List<Image> _pips = new();
    private int _currentRank;

    public void Initialize(int maxRank)
    {
        _pips.Clear();
        if (_container == null || _pipTemplate == null) return;

        // Hide template, leave it in hierarchy for instantiation reference.
        _pipTemplate.gameObject.SetActive(false);

        // Clear any existing children that aren't the template.
        for (int i = _container.childCount - 1; i >= 0; i--)
        {
            Transform t = _container.GetChild(i);
            if (t != _pipTemplate.transform)
                Destroy(t.gameObject);
        }

        for (int i = 0; i < maxRank; i++)
        {
            Image p = Instantiate(_pipTemplate, _container);
            p.gameObject.SetActive(true);
            p.color = _emptyColor;
            _pips.Add(p);
        }
    }

    public void SetCurrentRank(int rank)
    {
        _currentRank = rank;
        for (int i = 0; i < _pips.Count; i++)
            _pips[i].color = i < rank ? _filledColor : _emptyColor;
    }

    public void PunchRank(int index)
    {
        if (index < 0 || index >= _pips.Count) return;
        Image pip = _pips[index];
        if (pip == null) return;

        pip.color = _filledColor;
        DOTween.Kill(pip.transform);
        pip.transform.localScale = Vector3.one;
        pip.transform.DOPunchScale(Vector3.one * 0.6f, 0.4f, 8, 0.5f).SetTarget(pip.transform);
    }
}
