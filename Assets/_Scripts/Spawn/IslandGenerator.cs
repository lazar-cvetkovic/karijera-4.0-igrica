using System.Collections.Generic;
using UnityEngine;

public sealed class IslandGenerator : MonoBehaviour
{
    [Header("Prefabs — Island Bases")]
    [SerializeField] private GameObject[] _islandBases;

    [Header("Prefabs — Rocks")]
    [SerializeField] private GameObject[] _rocks;

    [Header("Prefabs — Vegetation")]
    [SerializeField] private GameObject[] _vegetation;

    [Header("Prefabs — Structures")]
    [SerializeField] private GameObject[] _structures;

    [Header("Prefabs — Docks")]
    [SerializeField] private GameObject[] _docks;

    [Header("Prefabs — Decorations")]
    [SerializeField] private GameObject[] _decorations;

    [Header("Prefabs — Boats")]
    [SerializeField] private GameObject[] _boats;

    [Header("Placement")]
    [SerializeField] private float _playableRadius = 50f;
    [SerializeField] private float _minIslandDistance = 80f;
    [SerializeField] private float _maxIslandDistance = 400f;
    [SerializeField, Range(5, 100)] private int _islandCount = 25;
    [SerializeField] private float _minIslandSeparation = 40f;

    [Header("Island Composition")]
    [SerializeField] private int _minRocksPerIsland = 1;
    [SerializeField] private int _maxRocksPerIsland = 6;
    [SerializeField] private int _minVegetationPerIsland = 2;
    [SerializeField] private int _maxVegetationPerIsland = 15;
    [SerializeField, Range(0f, 1f)] private float _structureChance = 0.3f;
    [SerializeField, Range(0f, 1f)] private float _dockChance = 0.2f;
    [SerializeField] private int _minDecorationsPerIsland = 0;
    [SerializeField] private int _maxDecorationsPerIsland = 5;

    [Header("Boats")]
    [SerializeField, Range(0f, 1f)] private float _boatSpawnChance = 0.4f;
    [SerializeField] private int _minBoatsPerIsland = 1;
    [SerializeField] private int _maxBoatsPerIsland = 3;

    [Header("Variation")]
    [SerializeField] private float _minIslandScale = 0.8f;
    [SerializeField] private float _maxIslandScale = 2.5f;
    [SerializeField, Range(0f, 0.5f)] private float _propScaleVariation = 0.2f;
    [SerializeField] private float _waterLevel = 0f;

    [Header("Seed")]
    [SerializeField] private bool _useRandomSeed = true;
    [SerializeField] private int _seed = 42;

    private readonly List<Vector2> _islandPositions = new List<Vector2>();
    private Transform _islandsRoot;

    private void Start()
    {
        // Run after BlockSpawner.Start() has set MapCenter
        Invoke(nameof(Generate), 0.1f);
    }

    private void Generate()
    {
        _islandsRoot = new GameObject("== ISLANDS ==").transform;

        System.Random rng = _useRandomSeed
            ? new System.Random(UnityEngine.Random.Range(int.MinValue + 1, int.MaxValue))
            : new System.Random(_seed);

        Vector3 center = BlockSpawner.MapCenter;
        Vector2 center2D = new Vector2(center.x, center.z);

        GenerateIslandPositions(center2D, rng);

        for (int i = 0; i < _islandPositions.Count; i++)
        {
            Vector2 pos2D = _islandPositions[i];
            float distFromCenter = Vector2.Distance(pos2D, center2D);

            // Islands farther away tend to be larger
            float distNorm = Mathf.InverseLerp(_minIslandDistance, _maxIslandDistance, distFromCenter);
            float scaleBias = Mathf.Lerp(0.3f, 1f, distNorm);
            float scale = Mathf.Lerp(_minIslandScale, _maxIslandScale, scaleBias * (float)rng.NextDouble());

            Vector3 worldPos = new Vector3(pos2D.x, _waterLevel, pos2D.y);

            GameObject islandGO = new GameObject($"Island_{i:D2}");
            islandGO.transform.SetParent(_islandsRoot);
            islandGO.transform.position = worldPos;

            IslandBuilder.IslandConfig config = new IslandBuilder.IslandConfig
            {
                bases = _islandBases,
                rocks = _rocks,
                vegetation = _vegetation,
                structures = _structures,
                docks = _docks,
                decorations = _decorations,
                boats = _boats,

                minRocks = Mathf.RoundToInt(_minRocksPerIsland * scale),
                maxRocks = Mathf.RoundToInt(_maxRocksPerIsland * scale),
                minVegetation = Mathf.RoundToInt(_minVegetationPerIsland * scale),
                maxVegetation = Mathf.RoundToInt(_maxVegetationPerIsland * scale),
                minDecorations = _minDecorationsPerIsland,
                maxDecorations = Mathf.RoundToInt(_maxDecorationsPerIsland * scale),
                structureChance = _structureChance,
                dockChance = _dockChance,
                boatSpawnChance = _boatSpawnChance,
                minBoats = _minBoatsPerIsland,
                maxBoats = _maxBoatsPerIsland,
                propScaleVariation = _propScaleVariation,
                waterLevel = _waterLevel,
                islandScale = scale
            };

            IslandBuilder.Build(islandGO.transform, config, rng);

            // Mark static for batching
            SetStaticRecursive(islandGO);
        }
    }

    private void GenerateIslandPositions(Vector2 center, System.Random rng)
    {
        _islandPositions.Clear();

        int maxAttempts = _islandCount * 10;
        int attempts = 0;

        // Noise offsets for organic distance variation
        float noiseOffX = (float)rng.NextDouble() * 1000f;
        float noiseOffY = (float)rng.NextDouble() * 1000f;

        while (_islandPositions.Count < _islandCount && attempts < maxAttempts)
        {
            attempts++;

            float angle = (float)rng.NextDouble() * Mathf.PI * 2f;

            // Use perlin noise to modulate distance for organic clustering
            float noiseVal = Mathf.PerlinNoise(
                noiseOffX + Mathf.Cos(angle) * 2f,
                noiseOffY + Mathf.Sin(angle) * 2f
            );
            float distRange = _maxIslandDistance - _minIslandDistance;
            float distance = _minIslandDistance + (float)rng.NextDouble() * distRange;
            distance += (noiseVal - 0.5f) * distRange * 0.3f;
            distance = Mathf.Clamp(distance, _minIslandDistance, _maxIslandDistance);

            Vector2 candidate = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

            // Reject if inside playable area
            if (Vector2.Distance(candidate, center) < _playableRadius)
                continue;

            // Reject if too close to existing island
            bool tooClose = false;
            for (int i = 0; i < _islandPositions.Count; i++)
            {
                if (Vector2.Distance(candidate, _islandPositions[i]) < _minIslandSeparation)
                {
                    tooClose = true;
                    break;
                }
            }

            if (tooClose)
                continue;

            _islandPositions.Add(candidate);
        }
    }

    private static void SetStaticRecursive(GameObject go)
    {
        // Don't mark boats static (they move)
        if (go.GetComponent<BoatController>() != null)
            return;

        go.isStatic = true;
        for (int i = 0; i < go.transform.childCount; i++)
            SetStaticRecursive(go.transform.GetChild(i).gameObject);
    }
}
