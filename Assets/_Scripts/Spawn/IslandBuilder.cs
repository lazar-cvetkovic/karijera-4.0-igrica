using System.Collections.Generic;
using UnityEngine;

public static class IslandBuilder
{
    public struct IslandConfig
    {
        public GameObject[] bases;
        public GameObject[] rocks;
        public GameObject[] vegetation;
        public GameObject[] structures;
        public GameObject[] docks;
        public GameObject[] decorations;
        public GameObject[] boats;

        public int minRocks, maxRocks;
        public int minVegetation, maxVegetation;
        public int minDecorations, maxDecorations;
        public float structureChance;
        public float dockChance;
        public float boatSpawnChance;
        public int minBoats, maxBoats;
        public float propScaleVariation;
        public float waterLevel;
        public float islandScale;
    }

    public static void Build(Transform parent, IslandConfig config, System.Random rng)
    {
        float baseRadius = PlaceBases(parent, config, rng);
        float propRadius = baseRadius * 0.7f;

        PlaceProps(parent, config.rocks, Range(rng, config.minRocks, config.maxRocks + 1),
            propRadius, 0.6f, 1.4f, config.propScaleVariation, config.waterLevel, rng);

        PlaceVegetationClusters(parent, config, propRadius, rng);

        if (config.structures != null && config.structures.Length > 0 && NextFloat(rng) < config.structureChance)
            PlaceStructure(parent, config, propRadius, rng);

        if (config.docks != null && config.docks.Length > 0 && NextFloat(rng) < config.dockChance)
            PlaceDock(parent, config, baseRadius, rng);

        PlaceProps(parent, config.decorations, Range(rng, config.minDecorations, config.maxDecorations + 1),
            propRadius * 0.5f, 0.7f, 1.2f, config.propScaleVariation, config.waterLevel, rng);

        if (config.boats != null && config.boats.Length > 0 && NextFloat(rng) < config.boatSpawnChance)
            SpawnBoats(parent, config, baseRadius, rng);

        DisableColliders(parent);
    }

    private static float PlaceBases(Transform parent, IslandConfig config, System.Random rng)
    {
        if (config.bases == null || config.bases.Length == 0)
            return 5f;

        int baseCount = Range(rng, 1, 4);
        float baseRadius = 0f;

        for (int i = 0; i < baseCount; i++)
        {
            GameObject prefab = config.bases[Range(rng, 0, config.bases.Length)];
            if (prefab == null) continue;

            float offsetDist = i == 0 ? 0f : NextFloat(rng) * 3f * config.islandScale;
            float offsetAngle = NextFloat(rng) * Mathf.PI * 2f;
            Vector3 offset = new Vector3(
                Mathf.Cos(offsetAngle) * offsetDist,
                0f,
                Mathf.Sin(offsetAngle) * offsetDist
            );

            float scale = config.islandScale * Lerp(rng, 0.8f, 1.3f);
            if (i > 0) scale *= 0.7f;

            GameObject instance = Object.Instantiate(prefab, parent);
            instance.transform.localPosition = offset + Vector3.up * (config.waterLevel - parent.position.y);
            instance.transform.localRotation = Quaternion.Euler(0f, NextFloat(rng) * 360f, 0f);
            instance.transform.localScale = Vector3.one * scale;

            Renderer r = instance.GetComponentInChildren<Renderer>();
            if (r != null)
            {
                float extent = Mathf.Max(r.bounds.extents.x, r.bounds.extents.z) * scale;
                baseRadius = Mathf.Max(baseRadius, extent);
            }
        }

        return Mathf.Max(baseRadius, 3f * config.islandScale);
    }

    private static void PlaceVegetationClusters(Transform parent, IslandConfig config, float radius, System.Random rng)
    {
        if (config.vegetation == null || config.vegetation.Length == 0)
            return;

        int totalCount = Range(rng, config.minVegetation, config.maxVegetation + 1);
        int placed = 0;

        while (placed < totalCount)
        {
            int clusterSize = Mathf.Min(Range(rng, 2, 5), totalCount - placed);

            float clusterAngle = NextFloat(rng) * Mathf.PI * 2f;
            float clusterDist = NextFloat(rng) * radius;
            Vector3 clusterCenter = new Vector3(
                Mathf.Cos(clusterAngle) * clusterDist,
                0f,
                Mathf.Sin(clusterAngle) * clusterDist
            );

            for (int i = 0; i < clusterSize; i++)
            {
                GameObject prefab = config.vegetation[Range(rng, 0, config.vegetation.Length)];
                if (prefab == null) { placed++; continue; }

                float offsetAngle = NextFloat(rng) * Mathf.PI * 2f;
                float offsetDist = NextFloat(rng) * 2f * config.islandScale;
                Vector3 pos = clusterCenter + new Vector3(
                    Mathf.Cos(offsetAngle) * offsetDist,
                    0f,
                    Mathf.Sin(offsetAngle) * offsetDist
                );
                pos.y = config.waterLevel - parent.position.y;

                float scale = config.islandScale * Lerp(rng, 1f - config.propScaleVariation, 1f + config.propScaleVariation);

                GameObject instance = Object.Instantiate(prefab, parent);
                instance.transform.localPosition = pos;
                instance.transform.localRotation = Quaternion.Euler(0f, NextFloat(rng) * 360f, 0f);
                instance.transform.localScale = Vector3.one * scale;

                placed++;
            }
        }
    }

    private static void PlaceProps(Transform parent, GameObject[] prefabs, int count, float radius,
        float minScale, float maxScale, float scaleVariation, float waterLevel, System.Random rng)
    {
        if (prefabs == null || prefabs.Length == 0 || count <= 0)
            return;

        for (int i = 0; i < count; i++)
        {
            GameObject prefab = prefabs[Range(rng, 0, prefabs.Length)];
            if (prefab == null) continue;

            float angle = NextFloat(rng) * Mathf.PI * 2f;
            float dist = NextFloat(rng) * radius;
            Vector3 pos = new Vector3(
                Mathf.Cos(angle) * dist,
                waterLevel - parent.position.y,
                Mathf.Sin(angle) * dist
            );

            float scale = Lerp(rng, minScale, maxScale);
            scale *= Lerp(rng, 1f - scaleVariation, 1f + scaleVariation);

            GameObject instance = Object.Instantiate(prefab, parent);
            instance.transform.localPosition = pos;
            instance.transform.localRotation = Quaternion.Euler(
                Lerp(rng, -5f, 5f),
                NextFloat(rng) * 360f,
                Lerp(rng, -5f, 5f)
            );
            instance.transform.localScale = Vector3.one * scale;
        }
    }

    private static void PlaceStructure(Transform parent, IslandConfig config, float radius, System.Random rng)
    {
        GameObject prefab = config.structures[Range(rng, 0, config.structures.Length)];
        if (prefab == null) return;

        float angle = NextFloat(rng) * Mathf.PI * 2f;
        float dist = NextFloat(rng) * radius * 0.4f;
        Vector3 pos = new Vector3(
            Mathf.Cos(angle) * dist,
            config.waterLevel - parent.position.y,
            Mathf.Sin(angle) * dist
        );

        float scale = config.islandScale * Lerp(rng, 0.9f, 1.2f);

        GameObject instance = Object.Instantiate(prefab, parent);
        instance.transform.localPosition = pos;
        instance.transform.localRotation = Quaternion.Euler(0f, NextFloat(rng) * 360f, 0f);
        instance.transform.localScale = Vector3.one * scale;
    }

    private static void PlaceDock(Transform parent, IslandConfig config, float baseRadius, System.Random rng)
    {
        GameObject prefab = config.docks[Range(rng, 0, config.docks.Length)];
        if (prefab == null) return;

        float angle = NextFloat(rng) * Mathf.PI * 2f;
        Vector3 pos = new Vector3(
            Mathf.Cos(angle) * baseRadius * 0.8f,
            config.waterLevel - parent.position.y,
            Mathf.Sin(angle) * baseRadius * 0.8f
        );

        float scale = config.islandScale * Lerp(rng, 0.9f, 1.1f);

        GameObject instance = Object.Instantiate(prefab, parent);
        instance.transform.localPosition = pos;
        // Face outward from island center
        instance.transform.localRotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg + 90f, 0f);
        instance.transform.localScale = Vector3.one * scale;
    }

    private static void SpawnBoats(Transform parent, IslandConfig config, float baseRadius, System.Random rng)
    {
        int boatCount = Range(rng, config.minBoats, config.maxBoats + 1);
        Vector3 islandWorldPos = parent.position;

        for (int i = 0; i < boatCount; i++)
        {
            GameObject prefab = config.boats[Range(rng, 0, config.boats.Length)];
            if (prefab == null) continue;

            float orbitRadius = baseRadius * Lerp(rng, 1.2f, 2.5f);
            float startAngle = NextFloat(rng) * Mathf.PI * 2f;
            float speed = Lerp(rng, 0.03f, 0.12f);
            float bobAmp = Lerp(rng, 0.05f, 0.2f);
            float bobFreq = Lerp(rng, 0.8f, 1.5f);

            Vector3 startPos = islandWorldPos + new Vector3(
                Mathf.Cos(startAngle) * orbitRadius,
                config.waterLevel,
                Mathf.Sin(startAngle) * orbitRadius
            );

            float scale = config.islandScale * Lerp(rng, 0.8f, 1.3f);

            // Boats are NOT parented to island (they orbit in world space)
            GameObject instance = Object.Instantiate(prefab, startPos, Quaternion.identity);
            instance.transform.localScale = Vector3.one * scale;
            instance.name = $"Boat ({parent.name})";

            // Disable colliders
            Collider[] colliders = instance.GetComponentsInChildren<Collider>(true);
            for (int c = 0; c < colliders.Length; c++)
                colliders[c].enabled = false;

            BoatController controller = instance.AddComponent<BoatController>();
            controller.Initialize(
                new Vector3(islandWorldPos.x, config.waterLevel, islandWorldPos.z),
                orbitRadius, speed, bobAmp, bobFreq, startAngle
            );
        }
    }

    private static void DisableColliders(Transform parent)
    {
        Collider[] colliders = parent.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;
    }

    private static int Range(System.Random rng, int min, int max)
    {
        return min + (int)(rng.NextDouble() * (max - min));
    }

    private static float NextFloat(System.Random rng)
    {
        return (float)rng.NextDouble();
    }

    private static float Lerp(System.Random rng, float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }
}
