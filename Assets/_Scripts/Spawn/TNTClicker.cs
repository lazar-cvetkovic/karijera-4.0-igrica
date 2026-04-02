using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class TNTClicker : MonoBehaviour
{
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
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            return;

        if (Input.GetMouseButtonDown(0))
        {
            TryShootRocket();
        }
    }

    private void TryShootRocket()
    {
        if (PlayerStatsManager.Instance != null && !PlayerStatsManager.Instance.TryConsumeAmmo())
        {
            GameManager.Instance?.StartGameOver();
            return;
        }

        Ray ray = _camera.ScreenPointToRay(Input.mousePosition);

        if (!Physics.Raycast(ray, out RaycastHit hit, 100f, _blockLayer))
            return;

        float damage = PlayerStatsManager.Instance != null ? PlayerStatsManager.Instance.RocketDamage : 1f;
        float radius = PlayerStatsManager.Instance != null ? PlayerStatsManager.Instance.ExplosionRadius : 2.5f;

        bool isCrit = PlayerStatsManager.Instance != null && Random.value < PlayerStatsManager.Instance.CritChance;
        if (isCrit)
        {
            damage *= PlayerStatsManager.Instance.CritMultiplier;
        }

        SpawnRocket(_rocketPrefab, hit.point, radius, damage);

        if (PlayerStatsManager.Instance != null && Random.value < PlayerStatsManager.Instance.MultiRocketChance)
        {
            SpawnRocket(_rocketPrefab, hit.point, radius, damage);
        }

        if (PlayerStatsManager.Instance != null)
        {
            IReadOnlyList<SpecialRocketSO> specials = PlayerStatsManager.Instance.UnlockedSpecialRockets;
            for (int i = 0; i < specials.Count; i++)
            {
                if (Random.value < specials[i].SpawnChance)
                {
                    float specialDamage = damage * specials[i].DamageMultiplier;
                    SpawnRocket(specials[i].RocketPrefab, hit.point, radius, specialDamage);
                }
            }
        }
    }

    private void SpawnRocket(TNTRocket prefab, Vector3 target, float radius, float damage)
    {
        Vector3 spawnPosition = GetRandomSpawnPositionBehindCamera();
        TNTRocket rocket = GameObjectPool.Instance.Get(prefab, spawnPosition, Quaternion.identity);
        if (rocket != null)
        {
            rocket.Initialize(target, radius, _blockLayer, damage);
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

    public static void ExplodeBlocks(Vector3 position, float radius, LayerMask blockLayer, float damage)
    {
        ExplodeBlocks(position, radius, blockLayer, damage, position);
    }

    public static void ExplodeBlocks(Vector3 position, float radius, LayerMask blockLayer, float damage, Vector3 animationStartPosition)
    {
        Collider[] hits = Physics.OverlapSphere(position, radius, blockLayer);

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].TryGetComponent(out Block block))
            {
                block.TakeDamage(damage, animationStartPosition);
            }
        }

        CameraController.Instance.ShakeCamera();
        PostProcessingController.Instance.PlayExplosionEffect();
    }
}
