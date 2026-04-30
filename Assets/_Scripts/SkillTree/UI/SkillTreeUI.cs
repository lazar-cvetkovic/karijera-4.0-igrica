using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Thin orchestrator: opens/closes the panel, builds connection lines under the
/// connections layer, and exposes lookups for branch framing and purchase FX.
/// Nodes are authored manually as children of <see cref="_nodesLayer"/>.
/// </summary>
public class SkillTreeUI : MonoBehaviour
{
    [Header("Layout")]
    [SerializeField] private SkillTreePanelAnimator _panelAnimator;
    [SerializeField] private RectTransform _connectionsLayer;
    [SerializeField] private RectTransform _nodesLayer;
    [SerializeField] private SkillTreeConnectionRenderer _connectionPrefab;

    [Header("Subsystems")]
    [SerializeField] private SkillTreePanZoomController _panZoom;
    [SerializeField] private SkillTreeBranchHeaderUI _branchHeader;
    [SerializeField] private SkillTreePurchaseFX _purchaseFx;

    private SkillTreeNodeUI[] _nodeUIs;
    private readonly Dictionary<SkillTreeNodeSO, SkillTreeNodeUI> _lookup = new();
    private readonly List<SkillTreeConnectionRenderer> _connections = new();

    public SkillTreeSO TreeSo => SkillTreeManager.Instance != null ? SkillTreeManager.Instance.TreeSo : null;

    private void Start()
    {
        if (_nodesLayer != null)
            _nodeUIs = _nodesLayer.GetComponentsInChildren<SkillTreeNodeUI>(true);
        else
            _nodeUIs = GetComponentsInChildren<SkillTreeNodeUI>(true);

        for (int i = 0; i < _nodeUIs.Length; i++)
        {
            SkillTreeNodeUI nodeUI = _nodeUIs[i];
            if (nodeUI == null || nodeUI.NodeSo == null) continue;
            nodeUI.Bind(this);
            _lookup[nodeUI.NodeSo] = nodeUI;
        }

        BuildConnections();

        if (_branchHeader != null)
            _branchHeader.Bind(this);

        if (_panelAnimator != null)
            _panelAnimator.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        GameEvents.SkillTreeOpened += Show;
    }

    private void OnDisable()
    {
        GameEvents.SkillTreeOpened -= Show;
    }

    private void BuildConnections()
    {
        if (_connectionPrefab == null || _connectionsLayer == null) return;

        for (int i = 0; i < _nodeUIs.Length; i++)
        {
            SkillTreeNodeUI parent = _nodeUIs[i];
            if (parent == null || parent.NodeSo == null) continue;

            IReadOnlyList<SkillTreeNodeSO> children = parent.NodeSo.ChildNodes;
            if (children == null) continue;

            for (int j = 0; j < children.Count; j++)
            {
                SkillTreeNodeSO childDef = children[j];
                if (childDef == null) continue;
                if (!_lookup.TryGetValue(childDef, out SkillTreeNodeUI childUI)) continue;

                SkillTreeConnectionRenderer conn = Instantiate(_connectionPrefab, _connectionsLayer);
                conn.SetEndpoints(parent.RectTransform, childUI.RectTransform);

                SkillTreeConnectionAnimator anim = conn.GetComponent<SkillTreeConnectionAnimator>();
                if (anim != null) anim.Bind(parent, childUI);

                _connections.Add(conn);
            }
        }
    }

    public Vector3? GetBranchCenter(SkillTreeBranch branch)
    {
        if (_nodeUIs == null) return null;

        Vector3 sum = Vector3.zero;
        int count = 0;
        for (int i = 0; i < _nodeUIs.Length; i++)
        {
            SkillTreeNodeUI nodeUI = _nodeUIs[i];
            if (nodeUI == null || nodeUI.NodeSo == null) continue;
            if (nodeUI.NodeSo.Branch != branch) continue;
            sum += nodeUI.RectTransform.position;
            count++;
        }
        return count > 0 ? sum / count : (Vector3?)null;
    }

    public void PlayPurchaseFX(SkillTreeNodeUI nodeUI, Color tint)
    {
        if (_purchaseFx != null && nodeUI != null)
            _purchaseFx.Burst(nodeUI.RectTransform, tint);
    }

    public void Show()
    {
        if (_panelAnimator != null)
            _panelAnimator.Open();
    }

    public void Hide()
    {
        if (_panelAnimator != null)
            _panelAnimator.Close(null);
    }

    public void OnCloseButtonPressed()
    {
        if (SkillTreeManager.Instance != null)
            SkillTreeManager.Instance.Save();

        if (_panelAnimator != null)
            _panelAnimator.Close(() =>
            {
                if (GameManager.Instance != null) GameManager.Instance.StartNewGame();
            });
        else if (GameManager.Instance != null)
        {
            GameManager.Instance.StartNewGame();
        }
    }
}
