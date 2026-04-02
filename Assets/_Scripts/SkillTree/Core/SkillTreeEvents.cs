using System;

public static class SkillTreeEvents
{
    public static event Action<SkillTreeNodeSO> NodeRevealed;
    public static event Action<SkillTreeNodeSO> NodePurchased;
    public static event Action StateChanged;

    public static void RaiseNodeRevealed(SkillTreeNodeSO node) => NodeRevealed?.Invoke(node);
    public static void RaiseNodePurchased(SkillTreeNodeSO node) => NodePurchased?.Invoke(node);
    public static void RaiseStateChanged() => StateChanged?.Invoke();
}
