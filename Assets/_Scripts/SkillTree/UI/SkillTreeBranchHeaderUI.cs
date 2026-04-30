using System.Collections.Generic;
using UnityEngine;

public class SkillTreeBranchHeaderUI : MonoBehaviour
{
    [SerializeField] private SkillTreePanZoomController _panZoom;
    [SerializeField] private SkillTreeBranchTabUI[] _tabs;

    private SkillTreeUI _treeUI;

    public void Bind(SkillTreeUI treeUI)
    {
        _treeUI = treeUI;
        if (treeUI == null || treeUI.TreeSo == null) return;

        for (int i = 0; i < _tabs.Length; i++)
        {
            SkillTreeBranchTabUI tab = _tabs[i];
            if (tab == null) continue;

            SkillTreeBranchSO branch = treeUI.TreeSo.GetBranch(tab.Branch);
            tab.Bind(this, branch);
        }
    }

    private void OnEnable()
    {
        SkillTreeEvents.StateChanged += UpdateProgress;
        UpdateProgress();
    }

    private void OnDisable()
    {
        SkillTreeEvents.StateChanged -= UpdateProgress;
    }

    public void OnTabClicked(SkillTreeBranchTabUI tab)
    {
        if (_treeUI == null || _panZoom == null) return;

        Vector3? framePoint = _treeUI.GetBranchCenter(tab.Branch);
        if (framePoint.HasValue)
            _panZoom.FrameWorldPoint(framePoint.Value, 1f, 0.5f);

        for (int i = 0; i < _tabs.Length; i++)
        {
            if (_tabs[i] == null) continue;
            _tabs[i].SetSelected(_tabs[i] == tab);
        }
    }

    private void UpdateProgress()
    {
        if (_treeUI == null || _treeUI.TreeSo == null || SkillTreeManager.Instance == null) return;

        Dictionary<SkillTreeBranch, (int purchased, int total)> stats = new();

        var nodes = _treeUI.TreeSo.Nodes;
        for (int i = 0; i < nodes.Count; i++)
        {
            SkillTreeNodeSO node = nodes[i];
            if (node == null) continue;

            if (!stats.TryGetValue(node.Branch, out var pair))
                pair = (0, 0);

            pair.total += node.MaxRank;
            SkillTreeNodeState state = SkillTreeManager.Instance.GetState(node);
            if (state != null) pair.purchased += state.CurrentRank;

            stats[node.Branch] = pair;
        }

        for (int i = 0; i < _tabs.Length; i++)
        {
            if (_tabs[i] == null) continue;
            stats.TryGetValue(_tabs[i].Branch, out var pair);
            _tabs[i].SetProgress(pair.purchased, pair.total);
        }
    }
}
