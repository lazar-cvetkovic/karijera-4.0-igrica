using System;
using System.Collections.Generic;

[Serializable]
public sealed class SkillTreeSaveData
{
    public int Version = 1;
    public List<NodeEntry> Nodes = new();

    [Serializable]
    public sealed class NodeEntry
    {
        public string NodeId;
        public int CurrentRank;
        public bool IsRevealed;
    }
}
