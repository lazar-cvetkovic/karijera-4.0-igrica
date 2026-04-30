using System;
using UnityEngine;

[Serializable]
public struct SkillTreeCost
{
    public ResourceType CurrencyType;
    public int Amount;

    public static int Scale(int baseAmount, float growth, int targetRank)
    {
        if (targetRank <= 1 || growth <= 1f)
            return Mathf.Max(0, baseAmount);

        return Mathf.CeilToInt(baseAmount * Mathf.Pow(growth, targetRank - 1));
    }
}
