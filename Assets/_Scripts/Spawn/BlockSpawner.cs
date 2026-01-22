using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class BlockSpawner : MonoBehaviour
{
    [Header("Blocks")]
    [SerializeField] private Block _fallbackBlock;
    [SerializeField] private List<Block> _blocks = new List<Block>();

    [Header("Parent")]
    [SerializeField] private Transform _parentTransform;

    [Header("Grid")]
    [SerializeField] private int _xDistance = 10;
    [SerializeField] private int _yDistance = 10;
    [SerializeField] private int _zDistance = 10;
    [SerializeField] private float _blockWidth = 1f;

    private void Start()
    {
        SpawnBlocks();
    }

    private void SpawnBlocks()
    {
        for (int i = 0; i < _xDistance; i++)
        {
            for (int j = 0; j < _yDistance; j++)
            {
                for (int k = 0; k < _zDistance; k++)
                {
                    SpawnRandomBlock(i, j, k);
                }
            }
        }
    }

    private void SpawnRandomBlock(int i, int j, int k)
    {
        Vector3 pos = new Vector3(i, j, k) * _blockWidth;
        Block prefab = GetRandomBlock();

        Instantiate(prefab, pos, Quaternion.identity, _parentTransform);
    }

    private Block GetRandomBlock()
    {
        float currentBlockProbability = UnityEngine.Random.value;
        float cumulative = 0f;

        for (int i = 0; i < _blocks.Count; i++)
        {
            Block block = _blocks[i];
            if (block == null)
            {
                continue;
            }

            cumulative += Mathf.Clamp01(block.SpawnProbability);

            if (currentBlockProbability < cumulative)
            {
                return block;
            }
        }

        return _fallbackBlock;
    }
}
