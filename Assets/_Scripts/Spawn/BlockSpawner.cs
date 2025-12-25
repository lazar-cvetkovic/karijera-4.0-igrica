using System;
using UnityEngine;

public class BlockSpawner : MonoBehaviour
{
    [Header("Objects")]
    [SerializeField] private GameObject _blockPrefab;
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
                    Instantiate(_blockPrefab, new Vector3(i, j, z) * _blockWidth, Quaternion.identity, _parentTransform);
                }
            }
        }
    }
}
