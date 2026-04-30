using System;

public static class SkillTreeEvents
{
    public static event Action<SkillTreeNodeSO> NodeRevealed;
    public static event Action<SkillTreeNodeSO> NodePurchased;
    public static event Action<SkillTreeNodeSO, int> NodeRankUp;
    public static event Action<SkillTreeNodeSO> NodeMaxed;
    public static event Action<SkillTreeNodeSO> NodePurchaseFailed;
    public static event Action StateChanged;

    public static void RaiseNodeRevealed(SkillTreeNodeSO node) => NodeRevealed?.Invoke(node);
    public static void RaiseNodePurchased(SkillTreeNodeSO node) => NodePurchased?.Invoke(node);
    public static void RaiseNodeRankUp(SkillTreeNodeSO node, int newRank) => NodeRankUp?.Invoke(node, newRank);
    public static void RaiseNodeMaxed(SkillTreeNodeSO node) => NodeMaxed?.Invoke(node);
    public static void RaiseNodePurchaseFailed(SkillTreeNodeSO node) => NodePurchaseFailed?.Invoke(node);
    public static void RaiseStateChanged() => StateChanged?.Invoke();
}
