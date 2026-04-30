using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

public static class SkillTreeGraphSaveLoad
{
    public static SkillTreeSO Save(SkillTreeGraphView graphView, SkillTreeSO existingTree, string treeName)
    {
        List<SkillTreeGraphNode> graphNodes = graphView.GetAllNodes();
        if (graphNodes.Count == 0)
        {
            EditorUtility.DisplayDialog("Skill Tree Editor", "Nothing to save — add some nodes first.", "OK");
            return existingTree;
        }

        SkillTreeGraphNode rootGraphNode = graphView.RootNode;
        if (rootGraphNode == null)
        {
            EditorUtility.DisplayDialog("Skill Tree Editor", "No root node set. Right-click a node → Set as Root.", "OK");
            return existingTree;
        }

        // Determine save folder
        string saveFolder;
        if (existingTree != null)
        {
            saveFolder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(existingTree));
        }
        else
        {
            saveFolder = EditorUtility.SaveFolderPanel("Save Skill Tree", "Assets", treeName);
            if (string.IsNullOrEmpty(saveFolder))
                return existingTree;

            // Convert absolute path to project-relative
            if (saveFolder.StartsWith(Application.dataPath))
                saveFolder = "Assets" + saveFolder.Substring(Application.dataPath.Length);
        }

        string nodesFolder = Path.Combine(saveFolder, $"{SanitizeFileName(treeName)}_Nodes");
        if (!AssetDatabase.IsValidFolder(nodesFolder))
        {
            string parent = Path.GetDirectoryName(nodesFolder).Replace("\\", "/");
            string folderName = Path.GetFileName(nodesFolder);
            AssetDatabase.CreateFolder(parent, folderName);
        }

        // Track old node assets for orphan cleanup
        HashSet<SkillTreeNodeSO> oldNodeAssets = new();
        if (existingTree != null && existingTree.Nodes != null)
        {
            for (int i = 0; i < existingTree.Nodes.Count; i++)
            {
                if (existingTree.Nodes[i] != null)
                    oldNodeAssets.Add(existingTree.Nodes[i]);
            }
        }

        // Create/update node assets
        var guidToAsset = new Dictionary<string, SkillTreeNodeSO>();
        var guidToGraphNode = new Dictionary<string, SkillTreeGraphNode>();

        foreach (var gNode in graphNodes)
        {
            SkillTreeNodeSO nodeAsset = gNode.LinkedAsset;

            if (nodeAsset == null)
            {
                nodeAsset = ScriptableObject.CreateInstance<SkillTreeNodeSO>();
                string fileName = SanitizeFileName(gNode.NodeName);
                string assetPath = AssetDatabase.GenerateUniqueAssetPath(
                    Path.Combine(nodesFolder, $"{fileName}.asset"));
                AssetDatabase.CreateAsset(nodeAsset, assetPath);
                gNode.LinkedAsset = nodeAsset;
            }

            oldNodeAssets.Remove(nodeAsset);

            // Write identity fields
            var so = new SerializedObject(nodeAsset);
            so.FindProperty("_displayName").stringValue = gNode.NodeName ?? "";
            so.FindProperty("_description").stringValue = gNode.Description ?? "";
            so.FindProperty("_icon").objectReferenceValue = gNode.Icon;

            // Auto-assign a stable runtime id if missing
            var nodeIdProp = so.FindProperty("_nodeId");
            if (nodeIdProp != null && string.IsNullOrEmpty(nodeIdProp.stringValue))
                nodeIdProp.stringValue = System.Guid.NewGuid().ToString("N");

            // Progression
            so.FindProperty("_maxRank").intValue = Mathf.Max(1, gNode.MaxRank);
            so.FindProperty("_costGrowth").floatValue = Mathf.Max(1f, gNode.CostGrowth);
            so.FindProperty("_branch").enumValueIndex = (int)gNode.Branch;

            // Write costs
            var costsProp = so.FindProperty("_costs");
            costsProp.arraySize = gNode.Costs.Count;
            for (int i = 0; i < gNode.Costs.Count; i++)
            {
                var elem = costsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("CurrencyType").enumValueIndex = (int)gNode.Costs[i].CurrencyType;
                elem.FindPropertyRelative("Amount").intValue = gNode.Costs[i].Amount;
            }

            // Write effects
            var effectsProp = so.FindProperty("_effects");
            effectsProp.arraySize = gNode.Effects.Count;
            for (int i = 0; i < gNode.Effects.Count; i++)
            {
                effectsProp.GetArrayElementAtIndex(i).objectReferenceValue = gNode.Effects[i];
            }

            // Write AND prerequisites
            var requiredProp = so.FindProperty("_additionalRequiredNodes");
            requiredProp.arraySize = gNode.AdditionalRequired.Count;
            for (int i = 0; i < gNode.AdditionalRequired.Count; i++)
            {
                requiredProp.GetArrayElementAtIndex(i).objectReferenceValue = gNode.AdditionalRequired[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            guidToAsset[gNode.Guid] = nodeAsset;
            guidToGraphNode[gNode.Guid] = gNode;
        }

        // Wire _childNodes based on graph edges
        foreach (var gNode in graphNodes)
        {
            SkillTreeNodeSO nodeAsset = guidToAsset[gNode.Guid];
            var so = new SerializedObject(nodeAsset);
            var childProp = so.FindProperty("_childNodes");

            var children = gNode.OutputPort.connections
                .Select(e => e.input.node as SkillTreeGraphNode)
                .Where(n => n != null)
                .Select(n => guidToAsset.GetValueOrDefault(n.Guid))
                .Where(a => a != null)
                .ToList();

            childProp.arraySize = children.Count;
            for (int i = 0; i < children.Count; i++)
            {
                childProp.GetArrayElementAtIndex(i).objectReferenceValue = children[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Create/update tree asset
        SkillTreeSO treeAsset = existingTree;
        if (treeAsset == null)
        {
            treeAsset = ScriptableObject.CreateInstance<SkillTreeSO>();
            string treePath = AssetDatabase.GenerateUniqueAssetPath(
                Path.Combine(saveFolder, $"{SanitizeFileName(treeName)}.asset"));
            AssetDatabase.CreateAsset(treeAsset, treePath);
        }

        var treeSo = new SerializedObject(treeAsset);
        treeSo.FindProperty("_displayName").stringValue = treeName ?? "";
        treeSo.FindProperty("_rootNode").objectReferenceValue = guidToAsset[rootGraphNode.Guid];

        var nodesProp = treeSo.FindProperty("_nodes");
        var allAssets = guidToAsset.Values.ToList();
        nodesProp.arraySize = allAssets.Count;
        for (int i = 0; i < allAssets.Count; i++)
        {
            nodesProp.GetArrayElementAtIndex(i).objectReferenceValue = allAssets[i];
        }

        treeSo.ApplyModifiedPropertiesWithoutUndo();

        // Orphan cleanup
        if (oldNodeAssets.Count > 0)
        {
            bool delete = EditorUtility.DisplayDialog(
                "Skill Tree Editor",
                $"{oldNodeAssets.Count} node asset(s) are no longer in the tree. Delete them?",
                "Delete", "Keep");

            if (delete)
            {
                foreach (var orphan in oldNodeAssets)
                {
                    string path = AssetDatabase.GetAssetPath(orphan);
                    if (!string.IsNullOrEmpty(path))
                        AssetDatabase.DeleteAsset(path);
                }
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[Skill Tree Editor] Saved tree '{treeName}' with {graphNodes.Count} node(s).");
        return treeAsset;
    }

    public static void Load(SkillTreeSO tree, SkillTreeGraphView graphView)
    {
        if (tree == null || tree.Nodes == null || tree.Nodes.Count == 0)
        {
            Debug.LogWarning("[Skill Tree Editor] Tree is empty or null.");
            return;
        }

        graphView.ClearGraph();

        // Create graph nodes
        var assetToGraphNode = new Dictionary<SkillTreeNodeSO, SkillTreeGraphNode>();

        for (int i = 0; i < tree.Nodes.Count; i++)
        {
            SkillTreeNodeSO nodeSo = tree.Nodes[i];
            if (nodeSo == null) continue;

            var gNode = graphView.CreateNode(Vector2.zero, nodeSo.DisplayName ?? "Unnamed");
            gNode.NodeName = nodeSo.DisplayName ?? "";
            gNode.Description = nodeSo.Description ?? "";
            gNode.Icon = nodeSo.Icon;
            gNode.LinkedAsset = nodeSo;
            gNode.MaxRank = nodeSo.MaxRank;
            gNode.CostGrowth = nodeSo.CostGrowth;
            gNode.Branch = nodeSo.Branch;

            // Copy costs
            gNode.Costs.Clear();
            if (nodeSo.Costs != null)
            {
                for (int c = 0; c < nodeSo.Costs.Count; c++)
                {
                    gNode.Costs.Add(new SkillTreeGraphNode.CostEntry
                    {
                        CurrencyType = nodeSo.Costs[c].CurrencyType,
                        Amount = nodeSo.Costs[c].Amount
                    });
                }
            }

            // Copy effects
            gNode.Effects.Clear();
            if (nodeSo.Effects != null)
            {
                for (int e = 0; e < nodeSo.Effects.Count; e++)
                {
                    gNode.Effects.Add(nodeSo.Effects[e]);
                }
            }

            // Copy AND prerequisites
            gNode.AdditionalRequired.Clear();
            if (nodeSo.AdditionalRequiredNodes != null)
            {
                for (int r = 0; r < nodeSo.AdditionalRequiredNodes.Count; r++)
                {
                    gNode.AdditionalRequired.Add(nodeSo.AdditionalRequiredNodes[r]);
                }
            }

            // Mark root
            if (tree.RootNode == nodeSo)
            {
                graphView.SetRootNode(gNode);
            }

            assetToGraphNode[nodeSo] = gNode;
        }

        // Create edges
        foreach (var kvp in assetToGraphNode)
        {
            SkillTreeNodeSO nodeSo = kvp.Key;
            SkillTreeGraphNode parentGNode = kvp.Value;

            if (nodeSo.ChildNodes == null) continue;

            for (int i = 0; i < nodeSo.ChildNodes.Count; i++)
            {
                SkillTreeNodeSO childSo = nodeSo.ChildNodes[i];
                if (childSo != null && assetToGraphNode.TryGetValue(childSo, out var childGNode))
                {
                    var edge = parentGNode.OutputPort.ConnectTo(childGNode.InputPort);
                    graphView.AddElement(edge);
                }
            }
        }

        // Auto-layout: BFS from root, top-down tree
        AutoLayout(tree, assetToGraphNode);
    }

    private static void AutoLayout(SkillTreeSO tree, Dictionary<SkillTreeNodeSO, SkillTreeGraphNode> map)
    {
        if (tree.RootNode == null || !map.ContainsKey(tree.RootNode))
            return;

        var visited = new HashSet<SkillTreeNodeSO>();
        var levels = new List<List<SkillTreeGraphNode>>();
        var queue = new Queue<(SkillTreeNodeSO node, int depth)>();

        queue.Enqueue((tree.RootNode, 0));
        visited.Add(tree.RootNode);

        while (queue.Count > 0)
        {
            var (nodeSo, depth) = queue.Dequeue();

            while (levels.Count <= depth)
                levels.Add(new List<SkillTreeGraphNode>());

            if (map.TryGetValue(nodeSo, out var gNode))
                levels[depth].Add(gNode);

            if (nodeSo.ChildNodes == null) continue;

            for (int i = 0; i < nodeSo.ChildNodes.Count; i++)
            {
                SkillTreeNodeSO child = nodeSo.ChildNodes[i];
                if (child != null && visited.Add(child))
                {
                    queue.Enqueue((child, depth + 1));
                }
            }
        }

        // Also place any orphan nodes (not reachable from root) at the bottom
        foreach (var kvp in map)
        {
            if (!visited.Contains(kvp.Key))
            {
                if (levels.Count == 0)
                    levels.Add(new List<SkillTreeGraphNode>());

                levels[levels.Count - 1].Add(kvp.Value);
            }
        }

        const float xSpacing = 320f;
        const float ySpacing = 280f;

        for (int depth = 0; depth < levels.Count; depth++)
        {
            var level = levels[depth];
            float totalWidth = (level.Count - 1) * xSpacing;
            float startX = -totalWidth / 2f;

            for (int i = 0; i < level.Count; i++)
            {
                float x = startX + i * xSpacing;
                float y = depth * ySpacing;
                level[i].SetPosition(new Rect(x, y, 280, 200));
            }
        }
    }

    private static string SanitizeFileName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Unnamed";

        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');

        return name.Trim();
    }
}
