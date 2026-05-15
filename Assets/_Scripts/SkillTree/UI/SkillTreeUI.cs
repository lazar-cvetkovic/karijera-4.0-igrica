using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Thin orchestrator: opens/closes the panel, builds connection lines under the
/// connections layer, and runs the depth-staggered reveal on first open.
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
    [SerializeField] private SkillTreePurchaseFX _purchaseFx;

    [Header("Reveal")]
    [SerializeField] private float _revealDepthDelay = 0.07f;
    [SerializeField] private float _revealDelayCap = 1.0f;

    private SkillTreeNodeUI[] _nodeUIs;
    private readonly Dictionary<SkillTreeNodeSO, SkillTreeNodeUI> _lookup = new();
    private readonly List<SkillTreeConnectionRenderer> _connections = new();
    private readonly Dictionary<SkillTreeNodeUI, int> _depthByNode = new();
    private bool _firstOpenDone;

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
        ComputeDepths();

        if (_panelAnimator != null)
            _panelAnimator.Opened += HandlePanelOpened;
    }

    private void OnEnable()
    {
        GameEvents.SkillTreeOpened += Show;
    }

    private void OnDisable()
    {
        GameEvents.SkillTreeOpened -= Show;
        if (_panelAnimator != null)
            _panelAnimator.Opened -= HandlePanelOpened;
    }

    private void BuildConnections()
    {
        if (_connectionPrefab == null)
        {
            Debug.LogError("[SkillTreeUI] _connectionPrefab not assigned — no lines will render.");
            return;
        }
        if (_connectionsLayer == null)
        {
            Debug.LogError("[SkillTreeUI] _connectionsLayer not assigned — no lines will render.");
            return;
        }
        if (_nodeUIs == null || _nodeUIs.Length == 0)
        {
            Debug.LogWarning("[SkillTreeUI] No SkillTreeNodeUI children found under _nodesLayer.");
            return;
        }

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
                conn.gameObject.SetActive(true);
                conn.SetEndpoints(parent.RectTransform, childUI.RectTransform);

                SkillTreeConnectionAnimator anim = conn.GetComponent<SkillTreeConnectionAnimator>();
                if (anim != null) anim.Bind(parent, childUI);

                _connections.Add(conn);
            }
        }

        Debug.Log($"[SkillTreeUI] Built {_connections.Count} connections across {_nodeUIs.Length} nodes.");
    }

    private void ComputeDepths()
    {
        _depthByNode.Clear();
        if (_nodeUIs == null) return;

        // Roots = nodes that are never referenced as a child of another node in the wired set.
        HashSet<SkillTreeNodeSO> hasParent = new();
        for (int i = 0; i < _nodeUIs.Length; i++)
        {
            SkillTreeNodeUI n = _nodeUIs[i];
            if (n == null || n.NodeSo == null) continue;
            var children = n.NodeSo.ChildNodes;
            if (children == null) continue;
            for (int j = 0; j < children.Count; j++)
                if (children[j] != null) hasParent.Add(children[j]);
        }

        Queue<SkillTreeNodeUI> queue = new();
        for (int i = 0; i < _nodeUIs.Length; i++)
        {
            SkillTreeNodeUI n = _nodeUIs[i];
            if (n == null || n.NodeSo == null) continue;
            if (!hasParent.Contains(n.NodeSo))
            {
                _depthByNode[n] = 0;
                queue.Enqueue(n);
            }
        }

        while (queue.Count > 0)
        {
            SkillTreeNodeUI parent = queue.Dequeue();
            int parentDepth = _depthByNode[parent];
            var children = parent.NodeSo.ChildNodes;
            if (children == null) continue;
            for (int j = 0; j < children.Count; j++)
            {
                if (children[j] == null) continue;
                if (!_lookup.TryGetValue(children[j], out SkillTreeNodeUI childUI)) continue;
                int next = parentDepth + 1;
                if (!_depthByNode.TryGetValue(childUI, out int existing) || next < existing)
                {
                    _depthByNode[childUI] = next;
                    queue.Enqueue(childUI);
                }
            }
        }

        // Any node not reached (orphan) gets depth 0 so it still reveals.
        for (int i = 0; i < _nodeUIs.Length; i++)
        {
            SkillTreeNodeUI n = _nodeUIs[i];
            if (n == null) continue;
            if (!_depthByNode.ContainsKey(n)) _depthByNode[n] = 0;
        }
    }

    private void HandlePanelOpened()
    {
        if (_firstOpenDone) return;
        _firstOpenDone = true;

        if (_nodeUIs == null) return;
        for (int i = 0; i < _nodeUIs.Length; i++)
        {
            SkillTreeNodeUI n = _nodeUIs[i];
            if (n == null) continue;
            int depth = _depthByNode.TryGetValue(n, out int d) ? d : 0;
            float delay = Mathf.Min(_revealDelayCap, depth * _revealDepthDelay);
            n.PlayRevealWithDelay(delay);
        }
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
