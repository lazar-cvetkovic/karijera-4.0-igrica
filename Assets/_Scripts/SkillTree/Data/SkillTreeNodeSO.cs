using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Tree/Node Definition", fileName = "SkillTreeNodeDefinition")]
public sealed class SkillTreeNodeSO : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string _displayName;
    [SerializeField] [TextArea] private string _description;
    [SerializeField] private Sprite _icon;
    [SerializeField, HideInInspector] private string _nodeId;

    [Header("Structure")]
    [SerializeField] private List<SkillTreeNodeSO> _childNodes = new();
    [SerializeField] private List<SkillTreeNodeSO> _additionalRequiredNodes = new();
    [SerializeField] private SkillTreeBranch _branch = SkillTreeBranch.None;
    [SerializeField] private Color _accentColorOverride = new Color(0f, 0f, 0f, 0f);

    [Header("Progression")]
    [SerializeField, Min(1)] private int _maxRank = 1;
    [SerializeField, Min(1f)] private float _costGrowth = 1f;

    [Header("Costs")]
    [SerializeField] private SkillTreeCost[] _costs;

    [Header("Effects")]
    [SerializeField] private SkillEffectSO[] _effects;

    public string DisplayName => _displayName;
    public string Description => _description;
    public Sprite Icon => _icon;
    public string NodeId => string.IsNullOrEmpty(_nodeId) ? name : _nodeId;
    public IReadOnlyList<SkillTreeNodeSO> ChildNodes => _childNodes;
    public IReadOnlyList<SkillTreeNodeSO> AdditionalRequiredNodes => _additionalRequiredNodes;
    public SkillTreeBranch Branch => _branch;
    public bool HasAccentOverride => _accentColorOverride.a > 0f;
    public Color AccentColorOverride => _accentColorOverride;
    public int MaxRank => Mathf.Max(1, _maxRank);
    public float CostGrowth => Mathf.Max(1f, _costGrowth);
    public IReadOnlyList<SkillTreeCost> Costs => _costs;
    public IReadOnlyList<SkillEffectSO> Effects => _effects;

    public IReadOnlyList<SkillTreeCost> GetCostsForRank(int targetRank)
    {
        if (_costs == null || _costs.Length == 0)
            return System.Array.Empty<SkillTreeCost>();

        SkillTreeCost[] scaled = new SkillTreeCost[_costs.Length];
        for (int i = 0; i < _costs.Length; i++)
        {
            scaled[i] = new SkillTreeCost
            {
                CurrencyType = _costs[i].CurrencyType,
                Amount = SkillTreeCost.Scale(_costs[i].Amount, CostGrowth, targetRank),
            };
        }
        return scaled;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(_nodeId))
        {
            _nodeId = System.Guid.NewGuid().ToString("N");
            UnityEditor.EditorUtility.SetDirty(this);
        }
    }
#endif
}
