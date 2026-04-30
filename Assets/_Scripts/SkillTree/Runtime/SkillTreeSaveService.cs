using UnityEngine;

public static class SkillTreeSaveService
{
    private const string SaveKey = "skilltree.v1";

    public static void Save(SkillTreeRuntimeState runtimeState)
    {
        if (runtimeState == null) return;

        SkillTreeSaveData data = new();
        foreach (var kvp in runtimeState.GetAll())
        {
            SkillTreeNodeSO node = kvp.Key;
            SkillTreeNodeState state = kvp.Value;

            if (node == null || string.IsNullOrEmpty(node.NodeId))
                continue;

            if (state.CurrentRank == 0 && !state.IsRevealed)
                continue;

            data.Nodes.Add(new SkillTreeSaveData.NodeEntry
            {
                NodeId = node.NodeId,
                CurrentRank = state.CurrentRank,
                IsRevealed = state.IsRevealed,
            });
        }

        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Loads ranks/reveals from PlayerPrefs into runtimeState and replays each effect's
    /// ApplyRank for every rank purchased so the player's stats are restored.
    /// Returns true if save data was found and applied.
    /// </summary>
    public static bool Load(SkillTreeRuntimeState runtimeState)
    {
        if (runtimeState == null) return false;
        if (!PlayerPrefs.HasKey(SaveKey)) return false;

        string json = PlayerPrefs.GetString(SaveKey);
        if (string.IsNullOrEmpty(json)) return false;

        SkillTreeSaveData data;
        try { data = JsonUtility.FromJson<SkillTreeSaveData>(json); }
        catch { return false; }

        if (data == null || data.Nodes == null) return false;

        for (int i = 0; i < data.Nodes.Count; i++)
        {
            SkillTreeSaveData.NodeEntry entry = data.Nodes[i];
            if (entry == null || string.IsNullOrEmpty(entry.NodeId))
                continue;

            if (!runtimeState.TryGetById(entry.NodeId, out SkillTreeNodeSO node))
                continue;

            SkillTreeNodeState state = runtimeState.GetState(node);
            state.IsRevealed = entry.IsRevealed || entry.CurrentRank > 0;
            state.CurrentRank = Mathf.Clamp(entry.CurrentRank, 0, node.MaxRank);

            // Replay effects so PlayerStatsManager gets restored.
            for (int rank = 1; rank <= state.CurrentRank; rank++)
            {
                var effects = node.Effects;
                if (effects == null) continue;
                for (int e = 0; e < effects.Count; e++)
                {
                    if (effects[e] != null)
                        effects[e].ApplyRank(rank);
                }
            }
        }

        return true;
    }

    public static void ClearSave()
    {
        if (PlayerPrefs.HasKey(SaveKey))
            PlayerPrefs.DeleteKey(SaveKey);
    }
}
