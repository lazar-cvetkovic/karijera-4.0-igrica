using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Tree/Tree Definition", fileName = "SkillTreeDefinition")]
public sealed class SkillTreeSO : ScriptableObject
{
    [SerializeField] private string _displayName;
    [SerializeField] private SkillTreeNodeSO _rootNode;
    [SerializeField] private SkillTreeNodeSO[] _nodes;
    [SerializeField] private SkillTreeBranchSO[] _branches;

    public string DisplayName => _displayName;
    public SkillTreeNodeSO RootNode => _rootNode;
    public IReadOnlyList<SkillTreeNodeSO> Nodes => _nodes;
    public IReadOnlyList<SkillTreeBranchSO> Branches => _branches;

    public SkillTreeBranchSO GetBranch(SkillTreeBranch branch)
    {
        if (_branches == null) return null;
        for (int i = 0; i < _branches.Length; i++)
        {
            if (_branches[i] != null && _branches[i].Branch == branch)
                return _branches[i];
        }
        return null;
    }
}
