using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class BlockSpawner : MonoBehaviour
{
    public static Vector3 MapCenter { get; private set; }
    public static float IslandRadius { get; private set; }

    [Header("Blocks")]
    [SerializeField] private Block _fallbackBlock;
    [SerializeField] private List<Block> _blocks = new List<Block>();
    [SerializeField] private Block _sandBlock;

    [Header("Parent")]
    [SerializeField] private Transform _parentTransform;

    [Header("Volume")]
    [SerializeField, Min(1)] private int _xDistance = 40;
    [SerializeField, Min(1)] private int _yDistance = 26;
    [SerializeField, Min(1)] private int _zDistance = 40;
    [SerializeField] private float _blockWidth = 1f;

    [Header("Island Shape")]
    [SerializeField] private float _islandRadius = 18f;
    [SerializeField, Min(1)] private int _islandDepth = 7;
    [SerializeField] private float _islandNoiseScale = 0.075f;
    [SerializeField, Range(0f, 0.8f)] private float _islandEdgeVariation = 0.2f;
    [SerializeField] private float _islandFalloffPower = 1.8f;

    [Header("Mountain Shape")]
    [SerializeField] private float _mountainBaseRadius = 12f;
    [SerializeField] private float _mountainPeakRadius = 0.45f;
    [SerializeField] private float _mountainTaperPower = 1.35f;
    [SerializeField] private float _mountainNoiseScale = 0.11f;
    [SerializeField, Range(0f, 0.8f)] private float _mountainShapeVariation = 0.28f;
    [SerializeField] private float _outerShellThicknessInBlocks = 1.8f;

    [Header("Randomness")]
    [SerializeField] private bool _useRandomSeed = true;
    [SerializeField] private int _seed = 12345;

    [Header("Scale")]
    [SerializeField, Min(0.1f)] private float _mountainSizeMultiplier = 2f;
    [SerializeField, Min(1.05f)] private float _islandOverhangMultiplier = 3f;

    [Header("Island Decorations — Vegetation")]
    [SerializeField] private GameObject[] _palms;
    [SerializeField] private GameObject[] _groundVegetation;

    [Header("Island Decorations — Rocks & Props")]
    [SerializeField] private GameObject[] _decorativeRocks;
    [SerializeField] private GameObject[] _props;

    [Header("Island Decorations — Structures")]
    [SerializeField] private GameObject[] _docks;

    [Header("Decoration Settings")]
    [SerializeField, Range(0, 60)] private int _palmCount = 20;
    [SerializeField, Range(0, 100)] private int _groundVegetationCount = 40;
    [SerializeField, Range(0, 30)] private int _decorativeRockCount = 12;
    [SerializeField, Range(0, 20)] private int _propCount = 6;
    [SerializeField, Range(0, 4)] private int _dockCount = 1;
    [SerializeField, Range(0.05f, 2f)] private float _decorGlobalScale = 0.4f;
    [SerializeField, Range(0f, 0.4f)] private float _decorScaleVariation = 0.2f;
    [SerializeField] private float _decorMinSpacing = 1.5f;
    [SerializeField] private float _decorSurfaceY = 0f;

    private readonly List<Block> _allCandidates = new List<Block>();
    private readonly List<Block> _outerMountainCandidates = new List<Block>();

    private float _runtimeIslandRadius;
    private float _runtimeMountainBaseRadius;
    private float _runtimeMountainPeakRadius;
    private float _runtimeTaperPower;
    private int _runtimeXLevels;
    private int _runtimeZLevels;
    private int _runtimeMountainHeightLevels;
    private int _runtimeIslandDepth;
    private float _noiseOffsetA;
    private float _noiseOffsetB;
    private float _ridgePhase;
    private float _ridgeFrequency;

    private System.Random _decorRng;
    private readonly List<Vector2> _decorPositions = new List<Vector2>();

    private void Start()
    {
        SpawnBlocks();
    }

    private void SpawnBlocks()
    {
        List<SpawnRequest> spawnRequests = BuildSpawnRequests();
        PrewarmPools(spawnRequests);

        for (int i = 0; i < spawnRequests.Count; i++)
        {
            SpawnRequest request = spawnRequests[i];
            GameObjectPool.Instance.Get(request.Prefab, request.Position, Quaternion.identity, _parentTransform);
        }

        SpawnDecorations();
    }

    private List<SpawnRequest> BuildSpawnRequests()
    {
        PrepareBlockCandidates();
        InitializeGenerationParams();

        List<SpawnRequest> spawnRequests = new List<SpawnRequest>(_runtimeXLevels * _runtimeMountainHeightLevels * _runtimeZLevels);

        float halfX = (_runtimeXLevels - 1) * _blockWidth * 0.5f;
        float halfZ = (_runtimeZLevels - 1) * _blockWidth * 0.5f;
        float shellThicknessWorld = Mathf.Max(_blockWidth * 0.25f, _outerShellThicknessInBlocks * _blockWidth);

        Transform centerTransform = _parentTransform != null ? _parentTransform : transform;
        float centerHeight = Mathf.Max(0f, (_runtimeMountainHeightLevels - 1) * _blockWidth * 0.5f);
        MapCenter = centerTransform.TransformPoint(new Vector3(0f, centerHeight, 0f));
        IslandRadius = _runtimeIslandRadius;

        for (int i = 0; i < _runtimeXLevels; i++)
        {
            for (int k = 0; k < _runtimeZLevels; k++)
            {
                float localX = (i * _blockWidth) - halfX;
                float localZ = (k * _blockWidth) - halfZ;
                float radial = Mathf.Sqrt((localX * localX) + (localZ * localZ));

                float islandRadiusAtColumn = SampleIslandRadius(localX, localZ);
                if (radial <= islandRadiusAtColumn)
                {
                    float depth01 = Mathf.Clamp01(1f - (radial / Mathf.Max(0.001f, islandRadiusAtColumn)));
                    int columnDepth = Mathf.Max(1, Mathf.CeilToInt(_runtimeIslandDepth * Mathf.Pow(depth01, _islandFalloffPower)));

                    for (int depth = 1; depth <= columnDepth; depth++)
                    {
                        float localY = -depth * _blockWidth;
                        Vector3 localPos = new Vector3(localX, localY, localZ);
                        Block islandBlock = _sandBlock != null ? _sandBlock : SelectMountainBlock(isInnerLayer: false);
                        if (islandBlock != null)
                        {
                            spawnRequests.Add(new SpawnRequest(islandBlock, centerTransform.TransformPoint(localPos)));
                        }
                    }
                }

                for (int j = 0; j < _runtimeMountainHeightLevels; j++)
                {
                    float localY = j * _blockWidth;
                    float height01 = _runtimeMountainHeightLevels <= 1 ? 1f : (float)j / (_runtimeMountainHeightLevels - 1);
                    float mountainRadiusAtHeight = SampleMountainRadius(localX, localZ, height01);

                    if (radial > mountainRadiusAtHeight)
                    {
                        continue;
                    }

                    float surfaceDistance = mountainRadiusAtHeight - radial;
                    bool isInnerLayer = surfaceDistance > shellThicknessWorld;
                    Block mountainBlock = SelectMountainBlock(isInnerLayer);
                    if (mountainBlock == null)
                    {
                        continue;
                    }

                    Vector3 localPos = new Vector3(localX, localY, localZ);
                    spawnRequests.Add(new SpawnRequest(mountainBlock, centerTransform.TransformPoint(localPos)));
                }
            }
        }

        return spawnRequests;
    }

    // ─── Decoration Spawning ───

    private void SpawnDecorations()
    {
        _decorRng = new System.Random(_useRandomSeed ? Random.Range(0, int.MaxValue) : _seed + 9999);
        _decorPositions.Clear();

        Transform centerTransform = _parentTransform != null ? _parentTransform : transform;
        Transform decorRoot = new GameObject("== ISLAND DECORATIONS ==").transform;
        decorRoot.SetParent(centerTransform.parent);
        decorRoot.position = Vector3.zero;

        float mountainBase = SampleMountainRadius(0f, 0f, 0f);
        float ringWidth = _runtimeIslandRadius - mountainBase;

        Debug.Log($"[BlockSpawner] Decoration ring: mountainBase={mountainBase:F1}, islandRadius={_runtimeIslandRadius:F1}, ringWidth={ringWidth:F1}");

        if (ringWidth < 2f)
        {
            Debug.LogWarning("[BlockSpawner] Island ring too narrow for decorations. Increase Island Overhang Multiplier or Island Radius.");
            return;
        }

        // Use proportional margins based on ring width
        float innerMargin = Mathf.Min(0.5f, ringWidth * 0.1f);
        float outerMargin = Mathf.Min(0.5f, ringWidth * 0.1f);
        float inner = mountainBase + innerMargin;
        float outer = _runtimeIslandRadius - outerMargin;

        // Palms — across the sand ring
        SpawnDecorCategory(_palms, _palmCount, decorRoot, centerTransform,
            inner, outer,
            minScale: 0.8f, maxScale: 1.3f, clusterSize: 2, clusterSpread: Mathf.Min(3f, ringWidth * 0.4f));

        // Ground vegetation — dense coverage
        SpawnDecorCategory(_groundVegetation, _groundVegetationCount, decorRoot, centerTransform,
            inner, outer,
            minScale: 0.5f, maxScale: 1.0f, clusterSize: 3, clusterSpread: Mathf.Min(2f, ringWidth * 0.3f));

        // Decorative rocks
        SpawnDecorCategory(_decorativeRocks, _decorativeRockCount, decorRoot, centerTransform,
            inner, outer,
            minScale: 0.4f, maxScale: 0.9f, clusterSize: 2, clusterSpread: Mathf.Min(3f, ringWidth * 0.4f));

        // Props (barrels, crates, etc.)
        SpawnDecorCategory(_props, _propCount, decorRoot, centerTransform,
            inner, Mathf.Min(outer, mountainBase + ringWidth * 0.5f),
            minScale: 0.5f, maxScale: 0.9f, clusterSize: 2, clusterSpread: Mathf.Min(2f, ringWidth * 0.3f));

        // Docks
        SpawnDocks(decorRoot, centerTransform);
    }

    private void SpawnDecorCategory(GameObject[] prefabs, int count, Transform decorRoot,
        Transform centerTransform, float innerRadius, float outerRadius,
        float minScale, float maxScale, int clusterSize, float clusterSpread)
    {
        if (prefabs == null || prefabs.Length == 0 || count <= 0)
            return;

        int placed = 0;
        int maxAttempts = count * 8;
        int attempts = 0;

        while (placed < count && attempts < maxAttempts)
        {
            float angle = NextFloat(_decorRng) * Mathf.PI * 2f;
            float dist = Mathf.Lerp(innerRadius, outerRadius, NextFloat(_decorRng));
            float clusterX = Mathf.Cos(angle) * dist;
            float clusterZ = Mathf.Sin(angle) * dist;

            float islandR = SampleIslandRadius(clusterX, clusterZ);
            float mountainR = SampleMountainRadius(clusterX, clusterZ, 0f);
            float radial = Mathf.Sqrt(clusterX * clusterX + clusterZ * clusterZ);

            if (radial > islandR - 0.2f || radial < mountainR + 0.2f)
            {
                attempts++;
                continue;
            }

            int thisCluster = Mathf.Min(clusterSize, count - placed);
            for (int c = 0; c < thisCluster; c++)
            {
                float offsetAngle = NextFloat(_decorRng) * Mathf.PI * 2f;
                float offsetDist = NextFloat(_decorRng) * clusterSpread;
                float localX = clusterX + Mathf.Cos(offsetAngle) * offsetDist;
                float localZ = clusterZ + Mathf.Sin(offsetAngle) * offsetDist;

                float posRadial = Mathf.Sqrt(localX * localX + localZ * localZ);
                float posIslandR = SampleIslandRadius(localX, localZ);
                float posMountainR = SampleMountainRadius(localX, localZ, 0f);

                if (posRadial > posIslandR - 0.2f || posRadial < posMountainR + 0.2f)
                    continue;

                // Enforce minimum spacing against all previously placed decorations
                Vector2 candidate = new Vector2(localX, localZ);
                bool tooClose = false;
                for (int p = 0; p < _decorPositions.Count; p++)
                {
                    if (Vector2.Distance(candidate, _decorPositions[p]) < _decorMinSpacing)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                GameObject prefab = prefabs[NextInt(_decorRng, 0, prefabs.Length)];
                if (prefab == null) continue;

                Vector3 localPos = new Vector3(localX, _decorSurfaceY, localZ);
                Vector3 worldPos = centerTransform.TransformPoint(localPos);

                float scale = Mathf.Lerp(minScale, maxScale, NextFloat(_decorRng));
                scale *= _decorGlobalScale;
                scale *= Mathf.Lerp(1f - _decorScaleVariation, 1f + _decorScaleVariation, NextFloat(_decorRng));

                Quaternion rot = Quaternion.Euler(
                    Mathf.Lerp(-3f, 3f, NextFloat(_decorRng)),
                    NextFloat(_decorRng) * 360f,
                    Mathf.Lerp(-3f, 3f, NextFloat(_decorRng))
                );

                GameObject instance = Instantiate(prefab, worldPos, rot, decorRoot);
                instance.transform.localScale = Vector3.one * scale;
                instance.isStatic = true;

                Collider[] cols = instance.GetComponentsInChildren<Collider>(true);
                for (int ci = 0; ci < cols.Length; ci++)
                    cols[ci].enabled = false;

                _decorPositions.Add(candidate);
                placed++;
            }

            attempts++;
        }
    }

    private void SpawnDocks(Transform decorRoot, Transform centerTransform)
    {
        if (_docks == null || _docks.Length == 0 || _dockCount <= 0)
            return;

        for (int i = 0; i < _dockCount; i++)
        {
            // Place dock at island edge
            float angle = (i / (float)Mathf.Max(1, _dockCount)) * Mathf.PI * 2f;
            angle += Mathf.Lerp(-0.3f, 0.3f, NextFloat(_decorRng));

            float localX = Mathf.Cos(angle) * (_runtimeIslandRadius * 0.85f);
            float localZ = Mathf.Sin(angle) * (_runtimeIslandRadius * 0.85f);

            GameObject prefab = _docks[NextInt(_decorRng, 0, _docks.Length)];
            if (prefab == null) continue;

            Vector3 localPos = new Vector3(localX, _decorSurfaceY, localZ);
            Vector3 worldPos = centerTransform.TransformPoint(localPos);

            // Face outward from center
            Quaternion rot = Quaternion.Euler(0f, angle * Mathf.Rad2Deg + 90f, 0f);

            float scale = Mathf.Lerp(0.8f, 1.2f, NextFloat(_decorRng)) * _decorGlobalScale;

            GameObject instance = Instantiate(prefab, worldPos, rot, decorRoot);
            instance.transform.localScale = Vector3.one * scale;
            instance.isStatic = true;

            Collider[] cols = instance.GetComponentsInChildren<Collider>(true);
            for (int ci = 0; ci < cols.Length; ci++)
                cols[ci].enabled = false;
        }
    }

    // ─── Block Generation (unchanged) ───

    private void PrewarmPools(List<SpawnRequest> spawnRequests)
    {
        Dictionary<Block, int> prefabCounts = new Dictionary<Block, int>();

        for (int i = 0; i < spawnRequests.Count; i++)
        {
            Block prefab = spawnRequests[i].Prefab;
            if (prefab == null)
            {
                continue;
            }

            if (!prefabCounts.ContainsKey(prefab))
            {
                prefabCounts.Add(prefab, 0);
            }

            prefabCounts[prefab]++;
        }

        foreach (KeyValuePair<Block, int> entry in prefabCounts)
        {
            GameObjectPool.Instance.Prewarm(entry.Key.gameObject, entry.Value);
        }
    }

    private void PrepareBlockCandidates()
    {
        _allCandidates.Clear();
        _outerMountainCandidates.Clear();

        HashSet<Block> unique = new HashSet<Block>();

        AddCandidate(_fallbackBlock, unique);
        for (int i = 0; i < _blocks.Count; i++)
        {
            AddCandidate(_blocks[i], unique);
        }

        for (int i = 0; i < _allCandidates.Count; i++)
        {
            Block candidate = _allCandidates[i];
            if (candidate == null)
            {
                continue;
            }

            if (candidate.ResourceType == ResourceType.None)
            {
                _outerMountainCandidates.Add(candidate);
                continue;
            }

            if (candidate.ResourceType == ResourceType.Silver)
            {
                _outerMountainCandidates.Add(candidate);
            }
        }

        if (_outerMountainCandidates.Count == 0)
        {
            _outerMountainCandidates.AddRange(_allCandidates);
        }
    }

    private void AddCandidate(Block candidate, HashSet<Block> unique)
    {
        if (candidate == null || !unique.Add(candidate))
        {
            return;
        }

        _allCandidates.Add(candidate);
    }

    private void InitializeGenerationParams()
    {
        int activeSeed = _useRandomSeed ? Random.Range(int.MinValue + 1, int.MaxValue) : _seed;
        System.Random prng = new System.Random(activeSeed);

        _runtimeXLevels = Mathf.Max(1, Mathf.RoundToInt(_xDistance * _mountainSizeMultiplier));
        _runtimeZLevels = Mathf.Max(1, Mathf.RoundToInt(_zDistance * _mountainSizeMultiplier));
        _runtimeMountainHeightLevels = Mathf.Max(1, Mathf.RoundToInt(_yDistance * _mountainSizeMultiplier));
        _runtimeIslandDepth = Mathf.Max(1, Mathf.RoundToInt(_islandDepth * Mathf.Lerp(1f, _mountainSizeMultiplier, 0.8f)));

        float halfX = (_runtimeXLevels - 1) * _blockWidth * 0.5f;
        float halfZ = (_runtimeZLevels - 1) * _blockWidth * 0.5f;
        float maxHorizontal = Mathf.Max(_blockWidth, Mathf.Min(halfX, halfZ));

        float baseMountainRadius = Mathf.Min(_mountainBaseRadius * _mountainSizeMultiplier, maxHorizontal * 0.9f);
        _runtimeMountainBaseRadius = Mathf.Max(_blockWidth, baseMountainRadius * NextRange(prng, 0.94f, 1.08f));

        float targetIslandRadius = Mathf.Max(_islandRadius * _mountainSizeMultiplier, _runtimeMountainBaseRadius * _islandOverhangMultiplier);
        _runtimeIslandRadius = Mathf.Min(targetIslandRadius, maxHorizontal);
        _runtimeIslandRadius *= NextRange(prng, 1f, 1.08f);
        _runtimeIslandRadius = Mathf.Clamp(_runtimeIslandRadius, _runtimeMountainBaseRadius * _islandOverhangMultiplier, maxHorizontal);

        _runtimeMountainPeakRadius = Mathf.Max(_mountainPeakRadius * _mountainSizeMultiplier * NextRange(prng, 0.85f, 1.2f), _blockWidth * 0.2f);
        _runtimeMountainPeakRadius = Mathf.Min(_runtimeMountainPeakRadius, _runtimeMountainBaseRadius * 0.5f);
        _runtimeTaperPower = _mountainTaperPower * NextRange(prng, 0.9f, 1.18f);

        _noiseOffsetA = NextRange(prng, 0f, 1000f);
        _noiseOffsetB = NextRange(prng, 0f, 1000f);
        _ridgePhase = NextRange(prng, -Mathf.PI, Mathf.PI);
        _ridgeFrequency = NextRange(prng, 3f, 6.5f);
    }

    private float SampleIslandRadius(float localX, float localZ)
    {
        float noise = RemapToSigned(Mathf.PerlinNoise(
            (localX * _islandNoiseScale) + _noiseOffsetA,
            (localZ * _islandNoiseScale) + _noiseOffsetB
        ));

        float angle = Mathf.Atan2(localZ, localX);
        float ridge = Mathf.Sin((angle + _ridgePhase) * _ridgeFrequency);
        float variation = (noise * 0.65f) + (ridge * 0.35f);

        return Mathf.Max(_blockWidth, _runtimeIslandRadius * (1f + (variation * _islandEdgeVariation)));
    }

    private float SampleMountainRadius(float localX, float localZ, float height01)
    {
        float taper = Mathf.Pow(1f - height01, _runtimeTaperPower);
        float baseRadius = Mathf.Lerp(_runtimeMountainPeakRadius, _runtimeMountainBaseRadius, taper);

        float noise = RemapToSigned(Mathf.PerlinNoise(
            (localX * _mountainNoiseScale) + _noiseOffsetB + (height01 * 1.7f),
            (localZ * _mountainNoiseScale) + _noiseOffsetA + (height01 * 1.3f)
        ));

        float angle = Mathf.Atan2(localZ, localX);
        float ridge = Mathf.Sin((angle + (_ridgePhase * 0.6f)) * (_ridgeFrequency + 1.4f) + (height01 * 4f));
        float variationNoise = (noise * 0.65f) + (ridge * 0.35f);
        float variationStrength = _mountainShapeVariation * Mathf.Lerp(1f, 0.35f, height01);

        return Mathf.Max(_runtimeMountainPeakRadius, baseRadius * (1f + (variationNoise * variationStrength)));
    }

    private Block SelectMountainBlock(bool isInnerLayer)
    {
        if (isInnerLayer)
        {
            return GetWeightedRandomBlock(_allCandidates, _fallbackBlock);
        }

        return GetWeightedRandomBlock(_outerMountainCandidates, _fallbackBlock);
    }

    private Block GetWeightedRandomBlock(List<Block> candidates, Block fallback)
    {
        if (candidates == null || candidates.Count == 0)
        {
            return fallback;
        }

        float totalWeight = 0f;
        for (int i = 0; i < candidates.Count; i++)
        {
            Block candidate = candidates[i];
            if (candidate == null)
            {
                continue;
            }

            totalWeight += Mathf.Max(0f, candidate.SpawnProbability);
        }

        if (totalWeight <= 0f)
        {
            return candidates[Random.Range(0, candidates.Count)];
        }

        float randomValue = Random.value * totalWeight;
        float cumulative = 0f;

        for (int i = 0; i < candidates.Count; i++)
        {
            Block candidate = candidates[i];
            if (candidate == null)
            {
                continue;
            }

            cumulative += Mathf.Max(0f, candidate.SpawnProbability);
            if (randomValue <= cumulative)
            {
                return candidate;
            }
        }

        return fallback != null ? fallback : candidates[candidates.Count - 1];
    }

    private static float RemapToSigned(float value01)
    {
        return (value01 - 0.5f) * 2f;
    }

    private static float NextRange(System.Random prng, float min, float max)
    {
        return min + ((float)prng.NextDouble() * (max - min));
    }

    private static float NextFloat(System.Random rng)
    {
        return (float)rng.NextDouble();
    }

    private static int NextInt(System.Random rng, int min, int max)
    {
        return min + (int)(rng.NextDouble() * (max - min));
    }

    private readonly struct SpawnRequest
    {
        public Block Prefab { get; }
        public Vector3 Position { get; }

        public SpawnRequest(Block prefab, Vector3 position)
        {
            Prefab = prefab;
            Position = position;
        }
    }
}
