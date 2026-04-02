using System.Collections.Generic;
using UnityEngine;

public class SkillTreeManager : SingletonPersistent<SkillTreeManager>
{
    [SerializeField] private SkillTreeSO _treeSo;

    private SkillTreeRuntimeState _runtimeState;

    public SkillTreeSO TreeSo => _treeSo;

    protected override void Awake()
    {
        base.Awake();

        if (_treeSo == null)
        {
            Debug.LogError("[SkillTreeManager] No tree definition assigned.");
            return;
        }

        if (!SkillTreeValidator.Validate(_treeSo, out string error))
        {
            Debug.LogError($"[SkillTreeManager] Validation failed: {error}");
            return;
        }

        _runtimeState = new SkillTreeRuntimeState(_treeSo);
        Initialize();
    }

    private void Initialize()
    {
        SkillTreeNodeSO root = _treeSo.RootNode;
        if (root == null)
            return;

        SkillTreeNodeState rootState = _runtimeState.GetState(root);
        if (!rootState.IsRevealed)
        {
            rootState.IsRevealed = true;
            SkillTreeEvents.RaiseNodeRevealed(root);
            SkillTreeEvents.RaiseStateChanged();
        }
    }

    public SkillTreeNodeState GetState(SkillTreeNodeSO node)
    {
        return _runtimeState.GetState(node);
    }

    public bool CanPurchaseNode(SkillTreeNodeSO node)
    {
        if (_runtimeState == null)
            return false;

        if (!_runtimeState.TryGetState(node, out SkillTreeNodeState state))
            return false;

        if (!state.IsRevealed || state.IsPurchased)
            return false;

        IReadOnlyList<SkillTreeCost> costs = node.Costs;
        for (int i = 0; i < costs.Count; i++)
        {
            SkillTreeCost cost = costs[i];
            if (ResourceManager.Instance.GetBalance(cost.CurrencyType) < cost.Amount)
                return false;
        }

        return true;
    }

    public bool TryPurchaseNode(SkillTreeNodeSO node)
    {
        if (!CanPurchaseNode(node))
            return false;

        IReadOnlyList<SkillTreeCost> costs = node.Costs;
        for (int i = 0; i < costs.Count; i++)
        {
            SkillTreeCost cost = costs[i];
            ResourceManager.Instance.Spend(cost.CurrencyType, cost.Amount);
        }

        SkillTreeNodeState state = _runtimeState.GetState(node);
        state.IsPurchased = true;

        IReadOnlyList<SkillEffectSO> effects = node.Effects;
        for (int i = 0; i < effects.Count; i++)
        {
            effects[i].Apply();
        }

        SkillTreeEvents.RaiseNodePurchased(node);

        RevealChildren(node);

        SkillTreeEvents.RaiseStateChanged();
        return true;
    }

    public void SelectNode(SkillTreeNodeSO node)
    {
        if (_runtimeState == null)
            return;

        foreach (SkillTreeNodeState s in _runtimeState.GetAllStates())
        {
            s.IsSelected = false;
        }

        _runtimeState.GetState(node).IsSelected = true;
        SkillTreeEvents.RaiseStateChanged();
    }

    public void ClearSelection()
    {
        if (_runtimeState == null)
            return;

        foreach (SkillTreeNodeState s in _runtimeState.GetAllStates())
        {
            s.IsSelected = false;
        }

        SkillTreeEvents.RaiseStateChanged();
    }

    private void RevealChildren(SkillTreeNodeSO node)
    {
        IReadOnlyList<SkillTreeNodeSO> children = node.ChildNodes;
        for (int i = 0; i < children.Count; i++)
        {
            SkillTreeNodeSO child = children[i];
            SkillTreeNodeState childState = _runtimeState.GetState(child);

            if (!childState.IsRevealed)
            {
                childState.IsRevealed = true;
                SkillTreeEvents.RaiseNodeRevealed(child);
            }
        }
    }
}
