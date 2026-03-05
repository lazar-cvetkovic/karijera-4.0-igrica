using System;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class TNTClicker : MonoBehaviour
{
    [SerializeField] private float _explosionRadius = 2.5f;
    [SerializeField] private LayerMask _blockLayer;
    [SerializeField] private TNTRocket _rocketPrefab;
    [SerializeField] private int _rocketPoolSize = 16;

    [Header("Rocket Spawn")]
    [SerializeField] private float _spawnDistanceBehindCamera = 3f;
    [SerializeField] private float _randomXRange = 1.5f;
    [SerializeField] private float _randomYRange = 1.0f;

    private Camera _camera;

    private void Awake()
    {
        _camera = Camera.main;
    }

    private void Start()
    {
        GameObjectPool.Instance.Prewarm(_rocketPrefab.gameObject, Mathf.Max(1, _rocketPoolSize));
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            TryShootRocket();
        }
    }

    private void TryShootRocket()
    {
        Ray ray = _camera.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, _blockLayer))
        {
            Vector3 spawnPosition = GetRandomSpawnPositionBehindCamera();
            TNTRocket rocket = GameObjectPool.Instance.Get(_rocketPrefab, spawnPosition, Quaternion.identity);
            if (rocket != null)
            {
                rocket.Initialize(hit.point, _explosionRadius, _blockLayer);
            }
        }
    }

    private Vector3 GetRandomSpawnPositionBehindCamera()
    {
        Vector3 basePosition = _camera.transform.position 
                               - _camera.transform.forward * _spawnDistanceBehindCamera;

        float randomX = Random.Range(-_randomXRange, _randomXRange);
        float randomY = Random.Range(-_randomYRange, _randomYRange);

        basePosition += _camera.transform.right * randomX;
        basePosition += _camera.transform.up * randomY;

        return basePosition;
    }

    public static void ExplodeBlocks(Vector3 position, float radius, LayerMask blockLayer)
    {
        ExplodeBlocks(position, radius, blockLayer, position);
    }

    public static void ExplodeBlocks(Vector3 position, float radius, LayerMask blockLayer, Vector3 animationStartPosition)
    {
        Collider[] hits = Physics.OverlapSphere(position, radius, blockLayer);

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].TryGetComponent(out Block block))
            {
                block.Explode(animationStartPosition, radius);
            }
        }

        CameraController.Instance.ShakeCamera();
        PostProcessingController.Instance.PlayExplosionEffect();
    }
}
