using System;

[Serializable]
public sealed class SkillTreeNodeState
{
    public int CurrentRank;
    public bool IsRevealed;
    public bool IsSelected;

    public bool IsPurchased => CurrentRank >= 1;
    public bool IsMaxed(int maxRank) => CurrentRank >= maxRank;
}
