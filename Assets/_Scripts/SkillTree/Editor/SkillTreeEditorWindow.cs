using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public class SkillTreeEditorWindow : EditorWindow
{
    private SkillTreeGraphView _graphView;
    private ObjectField _treeField;
    private TextField _treeNameField;

    private SkillTreeSO _currentTree;

    [MenuItem("Tools/Skill Tree Editor")]
    public static void OpenWindow()
    {
        var window = GetWindow<SkillTreeEditorWindow>("Skill Tree Editor");
        window.minSize = new Vector2(600, 400);
    }

    private void CreateGUI()
    {
        var toolbar = new VisualElement();
        toolbar.style.flexDirection = FlexDirection.Row;
        toolbar.style.paddingLeft = 4;
        toolbar.style.paddingRight = 4;
        toolbar.style.paddingTop = 4;
        toolbar.style.paddingBottom = 4;
        toolbar.style.backgroundColor = new Color(0.2f, 0.2f, 0.2f, 1f);
        toolbar.style.minHeight = 28;
        toolbar.style.alignItems = Align.Center;

        _treeField = new ObjectField("Tree SO")
        {
            objectType = typeof(SkillTreeSO),
            allowSceneObjects = false
        };
        _treeField.style.width = 250;
        _treeField.RegisterValueChangedCallback(evt =>
        {
            _currentTree = evt.newValue as SkillTreeSO;
            if (_currentTree != null)
            {
                _treeNameField.SetValueWithoutNotify(_currentTree.DisplayName);
                LoadTree();
            }
        });
        toolbar.Add(_treeField);

        _treeNameField = new TextField("Tree Name") { value = "New Skill Tree" };
        _treeNameField.style.width = 200;
        _treeNameField.style.marginLeft = 8;
        toolbar.Add(_treeNameField);

        var newNodeBtn = new Button(OnNewNodeClicked) { text = "New Node" };
        newNodeBtn.style.marginLeft = 12;
        toolbar.Add(newNodeBtn);

        var saveBtn = new Button(OnSaveClicked) { text = "Save" };
        saveBtn.style.marginLeft = 4;
        toolbar.Add(saveBtn);

        var loadBtn = new Button(OnLoadClicked) { text = "Load" };
        loadBtn.style.marginLeft = 4;
        toolbar.Add(loadBtn);

        rootVisualElement.Add(toolbar);

        _graphView = new SkillTreeGraphView();
        _graphView.style.flexGrow = 1;
        rootVisualElement.Add(_graphView);
    }

    private void OnNewNodeClicked()
    {
        Vector2 center = _graphView.contentViewContainer.WorldToLocal(
            _graphView.layout.center);
        _graphView.CreateNode(center, "New Skill");
    }

    private void OnSaveClicked()
    {
        _currentTree = SkillTreeGraphSaveLoad.Save(_graphView, _currentTree, _treeNameField.value);
        if (_currentTree != null)
        {
            _treeField.SetValueWithoutNotify(_currentTree);
        }
    }

    private void OnLoadClicked()
    {
        LoadTree();
    }

    private void LoadTree()
    {
        if (_currentTree == null)
        {
            EditorUtility.DisplayDialog("Skill Tree Editor", "Assign a SkillTreeSO first.", "OK");
            return;
        }

        SkillTreeGraphSaveLoad.Load(_currentTree, _graphView);
    }
}
