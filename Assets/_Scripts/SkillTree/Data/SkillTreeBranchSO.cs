using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Tree/Branch Definition", fileName = "SkillTreeBranchDefinition")]
public sealed class SkillTreeBranchSO : ScriptableObject
{
    [SerializeField] private SkillTreeBranch _branch = SkillTreeBranch.None;
    [SerializeField] private string _displayName;
    [SerializeField] private Color _color = Color.white;
    [SerializeField] private Sprite _icon;

    public SkillTreeBranch Branch => _branch;
    public string DisplayName => _displayName;
    public Color Color => _color;
    public Sprite Icon => _icon;
}
