using System.Collections.Generic;

public static class SkillTreeValidator
{
    public static bool Validate(SkillTreeSO treeSo, out string error)
    {
        error = string.Empty;

        if (treeSo == null)
        {
            error = "Tree definition is null.";
            return false;
        }

        if (treeSo.Nodes == null || treeSo.Nodes.Count == 0)
        {
            error = "Tree definition has no nodes.";
            return false;
        }

        if (treeSo.RootNode == null)
        {
            error = "Tree definition has no root node assigned.";
            return false;
        }

        HashSet<SkillTreeNodeSO> nodeSet = new();

        for (int i = 0; i < treeSo.Nodes.Count; i++)
        {
            SkillTreeNodeSO node = treeSo.Nodes[i];

            if (node == null)
            {
                error = $"Null node at index {i}.";
                return false;
            }

            if (!nodeSet.Add(node))
            {
                error = $"Duplicate node found: '{node.name}'.";
                return false;
            }

            if (node.MaxRank < 1)
            {
                error = $"Node '{node.name}' has MaxRank < 1.";
                return false;
            }

            if (node.CostGrowth < 1f)
            {
                error = $"Node '{node.name}' has CostGrowth < 1.";
                return false;
            }
        }

        if (!nodeSet.Contains(treeSo.RootNode))
        {
            error = "Root node is not in the nodes list.";
            return false;
        }

        for (int i = 0; i < treeSo.Nodes.Count; i++)
        {
            SkillTreeNodeSO node = treeSo.Nodes[i];

            if (node.ChildNodes != null)
            {
                for (int j = 0; j < node.ChildNodes.Count; j++)
                {
                    SkillTreeNodeSO child = node.ChildNodes[j];
                    if (child != null && !nodeSet.Contains(child))
                    {
                        error = $"Node '{node.name}' has child '{child.name}' not in the tree.";
                        return false;
                    }
                }
            }

            if (node.AdditionalRequiredNodes != null)
            {
                for (int j = 0; j < node.AdditionalRequiredNodes.Count; j++)
                {
                    SkillTreeNodeSO required = node.AdditionalRequiredNodes[j];
                    if (required != null && !nodeSet.Contains(required))
                    {
                        error = $"Node '{node.name}' requires '{required.name}' not in the tree.";
                        return false;
                    }
                }
            }
        }

        for (int i = 0; i < treeSo.Nodes.Count; i++)
        {
            HashSet<SkillTreeNodeSO> visited = new();
            if (HasCycle(treeSo.Nodes[i], visited))
            {
                error = $"Cycle detected starting from node '{treeSo.Nodes[i].name}'.";
                return false;
            }
        }

        return true;
    }

    private static bool HasCycle(SkillTreeNodeSO node, HashSet<SkillTreeNodeSO> visited)
    {
        if (!visited.Add(node))
            return true;

        if (node.ChildNodes == null)
            return false;

        for (int i = 0; i < node.ChildNodes.Count; i++)
        {
            SkillTreeNodeSO child = node.ChildNodes[i];
            if (child != null && HasCycle(child, visited))
                return true;
        }

        visited.Remove(node);
        return false;
    }
}
