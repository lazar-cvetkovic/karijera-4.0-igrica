using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class BlockSpawner : MonoBehaviour
{
    public static Vector3 MapCenter { get; private set; }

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
