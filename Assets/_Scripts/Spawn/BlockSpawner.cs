using System;
using UnityEngine;

public class BlockSpawner : MonoBehaviour
{
    [Header("Objects")]
    [SerializeField] private StoneBlock _stoneBlock;
    [SerializeField] private DiamondBlock _diamondBlock;

    [SerializeField] private Transform _parentTransform;

    [Header("Distance")]
    [SerializeField] private int _xDistance = 10;
    [SerializeField] private int _yDistance = 10;
    [SerializeField] private int _zDistance = 10;
    [SerializeField] float _blockWidth = 1;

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
                for (int z = 0; z < _zDistance; z++)
                {
                    SpawnRandomBlock(i, j, z);
                }
            }
        }
    }

    private void SpawnRandomBlock(int i, int j, int z)
    {
        var pos = new Vector3(i, j, z) * _blockWidth;
        bool shouldSpawnDiamond = UnityEngine.Random.value < 0.1f;

        if (shouldSpawnDiamond)
        {
            Instantiate(_diamondBlock, pos, Quaternion.identity, _parentTransform);
        }
        else
        {
            Instantiate(_stoneBlock, pos, Quaternion.identity, _parentTransform);
        }
    }
}
