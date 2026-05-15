using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Tree/Tree Definition", fileName = "SkillTreeDefinition")]
public sealed class SkillTreeSO : ScriptableObject
{
    [SerializeField] private string _displayName;
    [SerializeField] private SkillTreeNodeSO _rootNode;
    [SerializeField] private SkillTreeNodeSO[] _nodes;

    public string DisplayName => _displayName;
    public SkillTreeNodeSO RootNode => _rootNode;
    public IReadOnlyList<SkillTreeNodeSO> Nodes => _nodes;
}
