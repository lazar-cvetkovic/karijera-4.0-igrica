using System.Collections.Generic;
using UnityEngine;

public class SkillTreeManager : SingletonPersistent<SkillTreeManager>
{
    [SerializeField] private SkillTreeSO _treeSo;
    [SerializeField] private bool _enablePersistence = true;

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

        bool loaded = _enablePersistence && SkillTreeSaveService.Load(_runtimeState);
        Initialize(loaded);
    }

    private void Initialize(bool loadedFromSave)
    {
        SkillTreeNodeSO root = _treeSo.RootNode;
        if (root == null) return;

        // Always ensure root is revealed.
        SkillTreeNodeState rootState = _runtimeState.GetState(root);
        if (!rootState.IsRevealed)
        {
            rootState.IsRevealed = true;
            SkillTreeEvents.RaiseNodeRevealed(root);
        }

        if (loadedFromSave)
        {
            // After save load, walk the graph and re-reveal children of any
            // purchased node (in case the save didn't store reveal flags consistently).
            foreach (var kvp in _runtimeState.GetAll())
            {
                if (kvp.Value.IsPurchased)
                    RevealChildren(kvp.Key);
            }
        }

        SkillTreeEvents.RaiseStateChanged();
    }

    public SkillTreeNodeState GetState(SkillTreeNodeSO node)
    {
        return _runtimeState.GetState(node);
    }

    public bool IsNodePurchasable(SkillTreeNodeSO node)
    {
        if (_runtimeState == null) return false;
        if (!_runtimeState.TryGetState(node, out SkillTreeNodeState state)) return false;
        if (!state.IsRevealed) return false;
        if (state.IsMaxed(node.MaxRank)) return false;
        if (!ArePrerequisitesMet(node)) return false;
        return true;
    }

    public bool ArePrerequisitesMet(SkillTreeNodeSO node)
    {
        if (node.AdditionalRequiredNodes == null) return true;

        for (int i = 0; i < node.AdditionalRequiredNodes.Count; i++)
        {
            SkillTreeNodeSO required = node.AdditionalRequiredNodes[i];
            if (required == null) continue;
            if (!_runtimeState.TryGetState(required, out SkillTreeNodeState s) || !s.IsPurchased)
                return false;
        }
        return true;
    }

    public bool CanAfford(SkillTreeNodeSO node)
    {
        if (_runtimeState == null) return false;
        if (!_runtimeState.TryGetState(node, out SkillTreeNodeState state)) return false;
        if (state.IsMaxed(node.MaxRank)) return false;

        IReadOnlyList<SkillTreeCost> costs = node.GetCostsForRank(state.CurrentRank + 1);
        for (int i = 0; i < costs.Count; i++)
        {
            SkillTreeCost cost = costs[i];
            if (ResourceManager.Instance.GetBalance(cost.CurrencyType) < cost.Amount)
                return false;
        }
        return true;
    }

    public bool CanPurchaseNode(SkillTreeNodeSO node)
    {
        return IsNodePurchasable(node) && CanAfford(node);
    }

    public IReadOnlyList<SkillTreeCost> GetNextRankCosts(SkillTreeNodeSO node)
    {
        if (!_runtimeState.TryGetState(node, out SkillTreeNodeState state))
            return System.Array.Empty<SkillTreeCost>();
        if (state.IsMaxed(node.MaxRank))
            return System.Array.Empty<SkillTreeCost>();
        return node.GetCostsForRank(state.CurrentRank + 1);
    }

    public bool TryPurchaseNode(SkillTreeNodeSO node)
    {
        if (!CanPurchaseNode(node))
        {
            SkillTreeEvents.RaiseNodePurchaseFailed(node);
            return false;
        }

        SkillTreeNodeState state = _runtimeState.GetState(node);
        int newRank = state.CurrentRank + 1;

        IReadOnlyList<SkillTreeCost> costs = node.GetCostsForRank(newRank);
        for (int i = 0; i < costs.Count; i++)
        {
            SkillTreeCost cost = costs[i];
            ResourceManager.Instance.Spend(cost.CurrencyType, cost.Amount);
        }

        bool wasFirstPurchase = state.CurrentRank == 0;
        state.CurrentRank = newRank;

        IReadOnlyList<SkillEffectSO> effects = node.Effects;
        if (effects != null)
        {
            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i] != null)
                    effects[i].ApplyRank(newRank);
            }
        }

        if (wasFirstPurchase)
        {
            SkillTreeEvents.RaiseNodePurchased(node);
            RevealChildren(node);
        }

        SkillTreeEvents.RaiseNodeRankUp(node, newRank);

        if (state.IsMaxed(node.MaxRank))
            SkillTreeEvents.RaiseNodeMaxed(node);

        SkillTreeEvents.RaiseStateChanged();

        if (_enablePersistence)
            SkillTreeSaveService.Save(_runtimeState);

        return true;
    }

    public void SelectNode(SkillTreeNodeSO node)
    {
        if (_runtimeState == null) return;

        foreach (SkillTreeNodeState s in _runtimeState.GetAllStates())
            s.IsSelected = false;

        _runtimeState.GetState(node).IsSelected = true;
        SkillTreeEvents.RaiseStateChanged();
    }

    public void ClearSelection()
    {
        if (_runtimeState == null) return;

        foreach (SkillTreeNodeState s in _runtimeState.GetAllStates())
            s.IsSelected = false;

        SkillTreeEvents.RaiseStateChanged();
    }

    public void Save()
    {
        if (_enablePersistence && _runtimeState != null)
            SkillTreeSaveService.Save(_runtimeState);
    }

    private void RevealChildren(SkillTreeNodeSO node)
    {
        IReadOnlyList<SkillTreeNodeSO> children = node.ChildNodes;
        if (children == null) return;

        for (int i = 0; i < children.Count; i++)
        {
            SkillTreeNodeSO child = children[i];
            if (child == null) continue;

            SkillTreeNodeState childState = _runtimeState.GetState(child);
            if (!childState.IsRevealed)
            {
                childState.IsRevealed = true;
                SkillTreeEvents.RaiseNodeRevealed(child);
            }
        }
    }
}
