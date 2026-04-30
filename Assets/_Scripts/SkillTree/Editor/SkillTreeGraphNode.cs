using System;
using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public class SkillTreeGraphNode : Node
{
    public string NodeName;
    public string Description;
    public Sprite Icon;
    public List<CostEntry> Costs = new();
    public List<SkillEffectSO> Effects = new();
    public List<SkillTreeNodeSO> AdditionalRequired = new();
    public int MaxRank = 1;
    public float CostGrowth = 1f;
    public SkillTreeBranch Branch = SkillTreeBranch.None;
    public bool IsRoot;
    public string Guid;
    public SkillTreeNodeSO LinkedAsset;

    public Port InputPort { get; private set; }
    public Port OutputPort { get; private set; }

    private readonly SkillTreeGraphView _graphView;
    private VisualElement _costsContainer;
    private VisualElement _effectsContainer;
    private VisualElement _requiredContainer;
    private VisualElement _rootBadge;

    [Serializable]
    public class CostEntry
    {
        public ResourceType CurrencyType;
        public int Amount;
    }

    public SkillTreeGraphNode(string nodeName, SkillTreeGraphView graphView)
    {
        _graphView = graphView;
        NodeName = nodeName;
        Guid = System.Guid.NewGuid().ToString();
        title = nodeName;

        InputPort = InstantiatePort(Orientation.Vertical, Direction.Input, Port.Capacity.Multi, typeof(bool));
        InputPort.portName = "Parent";
        inputContainer.Add(InputPort);

        OutputPort = InstantiatePort(Orientation.Vertical, Direction.Output, Port.Capacity.Multi, typeof(bool));
        OutputPort.portName = "Children";
        outputContainer.Add(OutputPort);

        BuildExtensionUI();

        RefreshExpandedState();
        RefreshPorts();
    }

    private void BuildExtensionUI()
    {
        var container = new VisualElement();
        container.style.paddingLeft = 8;
        container.style.paddingRight = 8;
        container.style.paddingBottom = 8;
        container.style.paddingTop = 4;
        container.style.minWidth = 280;

        _rootBadge = new Label("★ ROOT");
        _rootBadge.style.color = new Color(1f, 0.85f, 0.2f);
        _rootBadge.style.unityFontStyleAndWeight = FontStyle.Bold;
        _rootBadge.style.fontSize = 11;
        _rootBadge.style.marginBottom = 4;
        _rootBadge.style.display = DisplayStyle.None;
        container.Add(_rootBadge);

        var nameField = new TextField("Name") { value = NodeName };
        nameField.RegisterValueChangedCallback(evt =>
        {
            NodeName = evt.newValue;
            title = evt.newValue;
        });
        container.Add(nameField);

        var descField = new TextField("Description") { value = Description ?? "", multiline = true };
        descField.style.maxHeight = 60;
        descField.RegisterValueChangedCallback(evt => Description = evt.newValue);
        container.Add(descField);

        var iconField = new ObjectField("Icon") { objectType = typeof(Sprite), allowSceneObjects = false, value = Icon };
        iconField.RegisterValueChangedCallback(evt => Icon = evt.newValue as Sprite);
        container.Add(iconField);

        var branchField = new EnumField("Branch", Branch);
        branchField.RegisterValueChangedCallback(evt => Branch = (SkillTreeBranch)evt.newValue);
        container.Add(branchField);

        var maxRankField = new IntegerField("Max Rank") { value = MaxRank };
        maxRankField.RegisterValueChangedCallback(evt => MaxRank = Mathf.Max(1, evt.newValue));
        container.Add(maxRankField);

        var growthField = new FloatField("Cost Growth") { value = CostGrowth };
        growthField.RegisterValueChangedCallback(evt => CostGrowth = Mathf.Max(1f, evt.newValue));
        container.Add(growthField);

        // Costs
        var costsFoldout = new Foldout { text = "Costs", value = false };
        _costsContainer = new VisualElement();
        costsFoldout.Add(_costsContainer);

        var addCostBtn = new Button(() =>
        {
            Costs.Add(new CostEntry { CurrencyType = ResourceType.Gold, Amount = 1 });
            RebuildCostsUI();
        }) { text = "+ Add Cost" };
        addCostBtn.style.marginTop = 4;
        costsFoldout.Add(addCostBtn);
        container.Add(costsFoldout);

        // Effects
        var effectsFoldout = new Foldout { text = "Effects", value = false };
        _effectsContainer = new VisualElement();
        effectsFoldout.Add(_effectsContainer);

        var addEffectBtn = new Button(() =>
        {
            Effects.Add(null);
            RebuildEffectsUI();
        }) { text = "+ Add Effect" };
        addEffectBtn.style.marginTop = 4;
        effectsFoldout.Add(addEffectBtn);
        container.Add(effectsFoldout);

        // AND prerequisites
        var requiredFoldout = new Foldout { text = "AND Prerequisites", value = false };
        _requiredContainer = new VisualElement();
        requiredFoldout.Add(_requiredContainer);

        var addReqBtn = new Button(() =>
        {
            AdditionalRequired.Add(null);
            RebuildRequiredUI();
        }) { text = "+ Add Prerequisite" };
        addReqBtn.style.marginTop = 4;
        requiredFoldout.Add(addReqBtn);
        container.Add(requiredFoldout);

        extensionContainer.Add(container);

        RebuildCostsUI();
        RebuildEffectsUI();
        RebuildRequiredUI();
    }

    private void RebuildCostsUI()
    {
        _costsContainer.Clear();
        for (int i = 0; i < Costs.Count; i++)
        {
            int index = i;
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 2 } };

            var enumField = new EnumField("", Costs[index].CurrencyType);
            enumField.style.flexGrow = 1;
            enumField.RegisterValueChangedCallback(evt =>
            {
                Costs[index].CurrencyType = (ResourceType)evt.newValue;
            });
            row.Add(enumField);

            var amountField = new IntegerField { value = Costs[index].Amount };
            amountField.style.width = 50;
            amountField.style.marginLeft = 4;
            amountField.RegisterValueChangedCallback(evt =>
            {
                Costs[index].Amount = evt.newValue;
            });
            row.Add(amountField);

            var removeBtn = new Button(() =>
            {
                Costs.RemoveAt(index);
                RebuildCostsUI();
            }) { text = "−" };
            removeBtn.style.width = 24;
            removeBtn.style.marginLeft = 4;
            row.Add(removeBtn);

            _costsContainer.Add(row);
        }
    }

    private void RebuildEffectsUI()
    {
        _effectsContainer.Clear();
        for (int i = 0; i < Effects.Count; i++)
        {
            int index = i;
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 2 } };

            var objField = new ObjectField
            {
                objectType = typeof(SkillEffectSO),
                allowSceneObjects = false,
                value = Effects[index]
            };
            objField.style.flexGrow = 1;
            objField.RegisterValueChangedCallback(evt =>
            {
                Effects[index] = evt.newValue as SkillEffectSO;
            });
            row.Add(objField);

            var removeBtn = new Button(() =>
            {
                Effects.RemoveAt(index);
                RebuildEffectsUI();
            }) { text = "−" };
            removeBtn.style.width = 24;
            removeBtn.style.marginLeft = 4;
            row.Add(removeBtn);

            _effectsContainer.Add(row);
        }
    }

    private void RebuildRequiredUI()
    {
        _requiredContainer.Clear();
        for (int i = 0; i < AdditionalRequired.Count; i++)
        {
            int index = i;
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 2 } };

            var objField = new ObjectField
            {
                objectType = typeof(SkillTreeNodeSO),
                allowSceneObjects = false,
                value = AdditionalRequired[index]
            };
            objField.style.flexGrow = 1;
            objField.RegisterValueChangedCallback(evt =>
            {
                AdditionalRequired[index] = evt.newValue as SkillTreeNodeSO;
            });
            row.Add(objField);

            var removeBtn = new Button(() =>
            {
                AdditionalRequired.RemoveAt(index);
                RebuildRequiredUI();
            }) { text = "−" };
            removeBtn.style.width = 24;
            removeBtn.style.marginLeft = 4;
            row.Add(removeBtn);

            _requiredContainer.Add(row);
        }
    }

    public void SetAsRoot(bool isRoot)
    {
        IsRoot = isRoot;
        _rootBadge.style.display = isRoot ? DisplayStyle.Flex : DisplayStyle.None;

        if (isRoot)
        {
            titleContainer.style.backgroundColor = new Color(0.6f, 0.4f, 0.1f, 0.6f);
        }
        else
        {
            titleContainer.style.backgroundColor = StyleKeyword.Null;
        }
    }

    public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
    {
        base.BuildContextualMenu(evt);

        if (IsRoot)
        {
            evt.menu.AppendAction("Unset as Root", _ =>
            {
                _graphView.SetRootNode(null);
            });
        }
        else
        {
            evt.menu.AppendAction("Set as Root", _ =>
            {
                _graphView.SetRootNode(this);
            });
        }
    }
}
