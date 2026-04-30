using UnityEngine;

public abstract class SkillEffectSO : ScriptableObject
{
    [SerializeField, TextArea] private string _description;

    public string Description => _description;

    /// <summary>
    /// Applies the effect for one rank step. Default forwards to <see cref="Apply"/>
    /// so legacy effects continue to work without changes.
    /// </summary>
    public virtual void ApplyRank(int rankApplied) => Apply();

    /// <summary>
    /// Legacy single-shot apply. Ranked effects override <see cref="ApplyRank"/> instead.
    /// </summary>
    public virtual void Apply() { }

    public virtual void Revert() { }

    /// <summary>
    /// Human-readable preview of the cumulative bonus at <paramref name="rank"/>.
    /// Used by tooltips to show "Damage +0.25 → +1.25 (rank 5)".
    /// </summary>
    public virtual string FormatPreview(int rank) => _description;
}
