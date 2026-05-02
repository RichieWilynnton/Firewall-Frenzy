using UnityEngine;

class TrojanHorse : Enemy
{
    [Header("Spawn On Death")]
    [SerializeField] private GameObject spawnAbove;
    [SerializeField] private GameObject spawnBelow;
    [SerializeField] private GameObject spawnInPlace;

    private const string RightSpawnerTag = "RightEnemySpawner";
    private const int HorizontalLaneCount = LaneSettings.HORIZONTAL_LANES;

    private static bool laneCacheInitialized;
    private static float cachedMaxLaneAxis;
    private static float cachedLaneSize;

    protected override void OnEnemyAwake()
    {
        
    }
    public override void OnDamagePassive()
    {

    }
    public override void OnDeathPassive()
    {
        if (!TryInitializeHorizontalLaneCache())
            return;

        int currentLane = AxisToLaneIndex(transform.position.y, cachedMaxLaneAxis, cachedLaneSize, HorizontalLaneCount);

        SpawnAtLane(currentLane - 1, spawnAbove);
        SpawnAtLane(currentLane + 1, spawnBelow);
        SpawnAtLane(currentLane,     spawnInPlace);
    }

    private void SpawnAtLane(int laneIndex, GameObject prefab)
    {
        if (prefab == null) return;
        if (laneIndex < 0 || laneIndex >= HorizontalLaneCount) return;

        float laneAxis = cachedMaxLaneAxis - (cachedLaneSize * 0.5f) - (laneIndex * cachedLaneSize);
        Vector3 spawnPosition = new Vector3(transform.position.x, laneAxis, transform.position.z);

        GameObject spawned = Instantiate(prefab, spawnPosition, Quaternion.identity);
        Enemy spawnedEnemy = spawned.GetComponent<Enemy>();
        if (spawnedEnemy != null)
            spawnedEnemy.movementDirection = MovementDirection.HORIZONTAL;
    }

    private int AxisToLaneIndex(float axis, float maxAxis, float laneSize, int laneCount)
    {
        int lane = Mathf.RoundToInt((maxAxis - axis - (laneSize * 0.5f)) / laneSize);
        return Mathf.Clamp(lane, 0, laneCount - 1);
    }

    private bool TryInitializeHorizontalLaneCache()
    {
        if (laneCacheInitialized)
        {
            return true;
        }

        GameObject spawner = GameObject.FindGameObjectWithTag(RightSpawnerTag);
        if (spawner == null)
        {
            Debug.LogWarning($"Could not find spawner with tag '{RightSpawnerTag}' for TrojanHorse split lanes.", this);
            return false;
        }

        RectTransform spawnRect = spawner.GetComponent<RectTransform>();
        if (spawnRect == null)
        {
            Debug.LogWarning($"Spawner '{spawner.name}' is missing RectTransform for lane lookup.", spawner);
            return false;
        }

        if (!TryGetRectMinMax(spawnRect, out _, out _, out float minY, out float maxY))
        {
            return false;
        }

        cachedMaxLaneAxis = maxY;
        cachedLaneSize = (maxY - minY) / HorizontalLaneCount;
        if (cachedLaneSize <= 0f)
        {
            return false;
        }

        laneCacheInitialized = true;
        return true;
    }

    private bool TryGetRectMinMax(RectTransform rect, out float minX, out float maxX, out float minY, out float maxY)
    {
        minX = maxX = minY = maxY = 0f;

        Vector3[] corners = new Vector3[4];
        Vector3[] convertedCorners = new Vector3[4];
        rect.GetWorldCorners(corners);

        Vector3[] sourceCorners = corners;
        Canvas canvas = rect.GetComponentInParent<Canvas>();
        bool isScreenSpaceCanvas = canvas != null && canvas.renderMode != RenderMode.WorldSpace;
        if (isScreenSpaceCanvas)
        {
            Camera cameraForConversion = Camera.main;
            if (cameraForConversion == null)
            {
                Debug.LogWarning("Main camera is required for screen-space lane conversion.", rect);
                return false;
            }

            float distanceToSpawner = Mathf.Abs(transform.position.z - cameraForConversion.transform.position.z);
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 screenPoint = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, corners[i]);
                screenPoint.z = distanceToSpawner;
                convertedCorners[i] = cameraForConversion.ScreenToWorldPoint(screenPoint);
            }

            sourceCorners = convertedCorners;
        }

        minX = maxX = sourceCorners[0].x;
        minY = maxY = sourceCorners[0].y;
        for (int i = 1; i < sourceCorners.Length; i++)
        {
            Vector3 c = sourceCorners[i];
            if (c.x < minX) minX = c.x;
            if (c.x > maxX) maxX = c.x;
            if (c.y < minY) minY = c.y;
            if (c.y > maxY) maxY = c.y;
        }

        return true;
    }
}