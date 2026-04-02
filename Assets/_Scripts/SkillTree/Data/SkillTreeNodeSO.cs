using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Tree/Node Definition", fileName = "SkillTreeNodeDefinition")]
public sealed class SkillTreeNodeSO : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string _displayName;
    [SerializeField] [TextArea] private string _description;
    [SerializeField] private Sprite _icon;

    [Header("Structure")]
    [SerializeField] private List<SkillTreeNodeSO> _childNodes = new();

    [Header("Costs")]
    [SerializeField] private SkillTreeCost[] _costs;

    [Header("Effects")]
    [SerializeField] private SkillEffectSO[] _effects;

    public string DisplayName => _displayName;
    public string Description => _description;
    public Sprite Icon => _icon;
    public IReadOnlyList<SkillTreeNodeSO> ChildNodes => _childNodes;
    public IReadOnlyList<SkillTreeCost> Costs => _costs;
    public IReadOnlyList<SkillEffectSO> Effects => _effects;
}
