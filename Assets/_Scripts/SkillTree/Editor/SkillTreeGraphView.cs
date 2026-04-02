using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class SkillTreeGraphView : GraphView
{
    private SkillTreeGraphNode _rootNode;

    public SkillTreeGraphNode RootNode => _rootNode;

    public SkillTreeGraphView()
    {
        var grid = new GridBackground();
        Insert(0, grid);
        grid.StretchToParentSize();

        this.AddManipulator(new ContentZoomer());
        this.AddManipulator(new ContentDragger());
        this.AddManipulator(new SelectionDragger());
        this.AddManipulator(new RectangleSelector());

        SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);

        style.flexGrow = 1;

        graphViewChanged = OnGraphViewChanged;
    }

    public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
    {
        var compatible = new List<Port>();
        ports.ForEach(port =>
        {
            if (port.direction != startPort.direction &&
                port.node != startPort.node &&
                port.portType == startPort.portType)
            {
                compatible.Add(port);
            }
        });
        return compatible;
    }

    public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
    {
        evt.menu.AppendAction("Create Node", action =>
        {
            Vector2 localPos = contentViewContainer.WorldToLocal(action.eventInfo.mousePosition);
            CreateNode(localPos, "New Skill");
        });
    }

    public SkillTreeGraphNode CreateNode(Vector2 position, string nodeName)
    {
        var node = new SkillTreeGraphNode(nodeName, this);
        node.SetPosition(new Rect(position, new Vector2(280, 200)));
        AddElement(node);
        return node;
    }

    public void SetRootNode(SkillTreeGraphNode node)
    {
        if (_rootNode != null && _rootNode != node)
        {
            _rootNode.SetAsRoot(false);
        }

        _rootNode = node;
        if (_rootNode != null)
        {
            _rootNode.SetAsRoot(true);
        }
    }

    public List<SkillTreeGraphNode> GetAllNodes()
    {
        return nodes.OfType<SkillTreeGraphNode>().ToList();
    }

    public void ClearGraph()
    {
        _rootNode = null;
        graphElements.ForEach(RemoveElement);
    }

    private GraphViewChange OnGraphViewChanged(GraphViewChange change)
    {
        if (change.edgesToCreate != null)
        {
            for (int i = change.edgesToCreate.Count - 1; i >= 0; i--)
            {
                Edge edge = change.edgesToCreate[i];
                var parentNode = edge.output.node as SkillTreeGraphNode;
                var childNode = edge.input.node as SkillTreeGraphNode;

                if (parentNode != null && childNode != null && WouldCreateCycle(parentNode, childNode))
                {
                    change.edgesToCreate.RemoveAt(i);
                    Debug.LogWarning("[Skill Tree Editor] Connection rejected — would create a cycle.");
                }
            }
        }

        return change;
    }

    private bool WouldCreateCycle(SkillTreeGraphNode parent, SkillTreeGraphNode child)
    {
        var visited = new HashSet<SkillTreeGraphNode>();
        return CanReach(child, parent, visited);
    }

    private bool CanReach(SkillTreeGraphNode from, SkillTreeGraphNode target, HashSet<SkillTreeGraphNode> visited)
    {
        if (from == target)
            return true;

        if (!visited.Add(from))
            return false;

        foreach (var edge in from.OutputPort.connections)
        {
            if (edge.input.node is SkillTreeGraphNode next && CanReach(next, target, visited))
                return true;
        }

        return false;
    }
}
