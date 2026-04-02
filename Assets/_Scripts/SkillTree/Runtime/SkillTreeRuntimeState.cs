using System.Collections.Generic;

public sealed class SkillTreeRuntimeState
{
    private readonly Dictionary<SkillTreeNodeSO, SkillTreeNodeState> _states = new();

    public SkillTreeRuntimeState(SkillTreeSO treeSo)
    {
        for (int i = 0; i < treeSo.Nodes.Count; i++)
        {
            _states[treeSo.Nodes[i]] = new SkillTreeNodeState();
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
}
