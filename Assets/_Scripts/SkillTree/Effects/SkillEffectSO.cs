using UnityEngine;

public abstract class SkillEffectSO : ScriptableObject
{
    [SerializeField, TextArea] private string _description;

    public string Description => _description;

    public abstract void Apply();

    public virtual void Revert() { }
}
