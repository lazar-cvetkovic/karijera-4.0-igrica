using System.Collections.Generic;
using UnityEngine;

public class SkillTreeUI : MonoBehaviour
{
    [SerializeField] private GameObject _holder;
    [SerializeField] private RectTransform _connectionContainer;
    [SerializeField] private SkillTreeConnectionRenderer _connectionPrefab;

    private SkillTreeNodeUI[] _nodeUIs;

    private void Start()
    {
        _nodeUIs = GetComponentsInChildren<SkillTreeNodeUI>(true);
        _holder.SetActive(false);
        BuildConnections();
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
        Dictionary<SkillTreeNodeSO, SkillTreeNodeUI> lookup = new();

        for (int i = 0; i < _nodeUIs.Length; i++)
        {
            SkillTreeNodeUI nodeUI = _nodeUIs[i];
            if (nodeUI.NodeSo != null)
            {
                lookup[nodeUI.NodeSo] = nodeUI;
            }
        }

        for (int i = 0; i < _nodeUIs.Length; i++)
        {
            SkillTreeNodeUI nodeUI = _nodeUIs[i];
            if (nodeUI.NodeSo == null)
                continue;

            IReadOnlyList<SkillTreeNodeSO> children = nodeUI.NodeSo.ChildNodes;
            if (children == null)
                continue;

            for (int j = 0; j < children.Count; j++)
            {
                SkillTreeNodeSO childDef = children[j];
                if (childDef != null && lookup.TryGetValue(childDef, out SkillTreeNodeUI childUI))
                {
                    SpawnConnection(nodeUI.RectTransform, childUI.RectTransform);
                }
            }
        }
    }

    private void SpawnConnection(RectTransform from, RectTransform to)
    {
        if (_connectionPrefab == null || _connectionContainer == null)
            return;

        SkillTreeConnectionRenderer skillTreeConnectionRenderer = Instantiate(_connectionPrefab, _connectionContainer);
        if (skillTreeConnectionRenderer != null)
        {
            skillTreeConnectionRenderer.SetEndpoints(from, to);
        }
    }

    public void Show()
    {
        _holder.SetActive(true);
    }

    public void Hide()
    {
        _holder.SetActive(false);
    }

    public void OnCloseButtonPressed()
    {
        Hide();
        GameManager.Instance?.StartNewGame();
    }
}