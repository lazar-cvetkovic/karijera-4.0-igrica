using System.Collections.Generic;

public sealed class SkillTreeRuntimeState
{
    private readonly Dictionary<SkillTreeNodeSO, SkillTreeNodeState> _states = new();
    private readonly Dictionary<string, SkillTreeNodeSO> _idLookup = new();

    public SkillTreeRuntimeState(SkillTreeSO treeSo)
    {
        for (int i = 0; i < treeSo.Nodes.Count; i++)
        {
            SkillTreeNodeSO node = treeSo.Nodes[i];
            if (node == null) continue;

            _states[node] = new SkillTreeNodeState();

            if (!string.IsNullOrEmpty(node.NodeId))
                _idLookup[node.NodeId] = node;
        }
    }

    public SkillTreeNodeState GetState(SkillTreeNodeSO node)
    {
        return _states[node];
    }

    public bool TryGetState(SkillTreeNodeSO node, out SkillTreeNodeState state)
    {
        return _states.TryGetValue(node, out state);
    }

    public IEnumerable<SkillTreeNodeState> GetAllStates()
    {
        return _states.Values;
    }

    public IEnumerable<KeyValuePair<SkillTreeNodeSO, SkillTreeNodeState>> GetAll()
    {
        return _states;
    }

    public bool TryGetById(string nodeId, out SkillTreeNodeSO node)
    {
        return _idLookup.TryGetValue(nodeId, out node);
    }
}
