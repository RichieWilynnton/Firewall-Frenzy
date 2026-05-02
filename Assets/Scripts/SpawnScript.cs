using UnityEngine;

public class Spawn : MonoBehaviour
{
    private const string RightSpawnerTag = "RightEnemySpawner";
    private const string BottomSpawnerTag = "BottomEnemySpawner";
    private const string UISpawnerTag = "UIEnemySpawner";

    public enum SpawnOrientation
    {
        VERTICAL,
        HORIZONTAL,
        UI
    }

    private SpawnOrientation spawnOrientation = SpawnOrientation.VERTICAL;

    private float timer;
    private WaveEvent curWaveEvent;
    private int currentSpawnIndex;

    [SerializeField]
    private RectTransform rect;

    void Awake()
    {
        SyncSpawnOrientationFromTag();
    }

    void OnEnable()
    {
        GameEvents.WaveSpawnTriggered += HandleWaveSpawnTriggered;
    }

    void OnDisable()
    {
        GameEvents.WaveSpawnTriggered -= HandleWaveSpawnTriggered;
    }

    void Start()
    {
        curWaveEvent = null;
        currentSpawnIndex = -1;
    }

    void OnValidate()
    {
        SyncSpawnOrientationFromTag();
    }

    void Update()
    {
        if (curWaveEvent == null) return;

        timer -= Time.deltaTime;
        if (timer <= 0)
        {
            if (currentSpawnIndex < curWaveEvent.enemySpawns.Count)
            {
                SpawnEvent spawnEvent = curWaveEvent.enemySpawns[currentSpawnIndex];
                currentSpawnIndex++;
                SpawnEnemies(spawnEvent);

                timer = curWaveEvent.spawnInterval;
            }
            else if (GameObject.FindGameObjectsWithTag("Enemy").Length == 0)
            {
                curWaveEvent = null;
                currentSpawnIndex = -1;
                GameEvents.RaiseWaveFinished();
            }

        }
    }

    public void TriggerWaveEvent(WaveEvent waveEvent)
    {
        curWaveEvent = waveEvent;
        currentSpawnIndex = 0;
        timer = 0f;
    }

    private void HandleWaveSpawnTriggered(int waveNumber, WaveEvent waveEvent)
    {
        if (spawnOrientation == SpawnOrientation.UI)
        {
            SpawnUIEnemies(waveEvent);
            return;
        }

        if (!CanHandleWaveType(waveEvent.waveType))
        {
            return;
        }

        TriggerWaveEvent(waveEvent);
    }

    private bool CanHandleWaveType(WaveType waveType)
    {
        Debug.Log($"Spawner '{name}' checking wave type {waveType} against spawn orientation {spawnOrientation}");
        return (waveType == WaveType.VERTICAL && spawnOrientation == SpawnOrientation.VERTICAL)
            || (waveType == WaveType.HORIZONTAL && spawnOrientation == SpawnOrientation.HORIZONTAL);
    }

    private void SpawnUIEnemies(WaveEvent waveEvent)
    {
        if (waveEvent.uiSpawns == null || waveEvent.uiSpawns.Count == 0) return;

        if (!GetSpawnArea(out float minX, out float maxX, out float minY, out float maxY))
        {
            Debug.LogWarning($"UI Spawner '{name}' requires a RectTransform spawn area.");
            return;
        }

        int laneCount = LaneSettings.UI_LANES;

        foreach (SpawnEvent spawnEvent in waveEvent.uiSpawns)
        {
            if (spawnEvent.enemies.Count <= 0) continue;

            float laneWidth = (maxX - minX) / laneCount;
            float spawnWorldZ = transform.position.z;

            for (int i = 0; i < laneCount; i++)
            {
                if (spawnEvent.enemies[i] != null)
                {
                    float lanePos = minX + (laneWidth / 2f) + (i * laneWidth);
                    float randomY = Random.Range(minY, maxY);
                    Vector3 spawnPos = new Vector3(lanePos, randomY, spawnWorldZ);

                    GameObject spawnedEnemy = Instantiate(spawnEvent.enemies[i], spawnPos, Quaternion.identity);
                    ApplyDifficulty(spawnedEnemy, waveEvent.difficulty);

                    Enemy enemy = spawnedEnemy.GetComponent<Enemy>();
                    if (enemy != null)
                    {
                        enemy.movementDirection = Enemy.MovementDirection.STATIC;
                    }
                }
            }
        }
    }

    private void SpawnEnemies(SpawnEvent spawnEvent)
    {
        int laneCount = spawnEvent.enemies.Count;
        if (laneCount <= 0) return;

        float minAxis;
        float maxAxis;

        if (GetSpawnArea(out float minX, out float maxX, out float minY, out float maxY))
        {
            minAxis = spawnOrientation == SpawnOrientation.VERTICAL ? minX : minY;
            maxAxis = spawnOrientation == SpawnOrientation.VERTICAL ? maxX : maxY;
        }
        else
        {
            Debug.LogWarning($"Spawn '{name}' requires a RectTransform spawn area to place lanes.");
            return;
        }

        float laneWidth = (maxAxis - minAxis) / laneCount;
        float fixedWorldX = minX;
        float fixedWorldY = minY;
        float spawnWorldZ = transform.position.z;

        if (spawnEvent.randomizeLanes)
        {
            for (int i = laneCount - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                GameObject temp = spawnEvent.enemies[i];
                spawnEvent.enemies[i] = spawnEvent.enemies[j];
                spawnEvent.enemies[j] = temp;
            }
        }

        for (int i = 0; i < laneCount; i++)
        {
            if (spawnEvent.enemies[i] != null)
            {
                float lanePos = maxAxis - (laneWidth / 2f) - (i * laneWidth);
                Vector3 spawnPos = spawnOrientation == SpawnOrientation.VERTICAL
                    ? new Vector3(lanePos, fixedWorldY, spawnWorldZ)
                    : new Vector3(fixedWorldX, lanePos, spawnWorldZ);

                GameObject spawnedEnemy = Instantiate(spawnEvent.enemies[i], spawnPos, Quaternion.identity);
                ApplyDifficulty(spawnedEnemy, curWaveEvent.difficulty);
            }
        }
    }

    private void ApplyDifficulty(GameObject enemyObject, WaveDifficulty difficulty)
    {
        Enemy enemy = enemyObject.GetComponent<Enemy>();
        if (enemy == null) return;

        enemy.ApplyDifficulty(difficulty);
    }

    private bool GetSpawnArea(out float minX, out float maxX, out float minY, out float maxY)
    {
        Vector3[] spawnCorners = new Vector3[4];
        Vector3[] convertedCorners = new Vector3[4];

        rect.GetWorldCorners(spawnCorners);

        Vector3[] sourceCorners = spawnCorners;
        Canvas canvas = rect.GetComponentInParent<Canvas>();
        bool isScreenSpaceCanvas = canvas != null && canvas.renderMode != RenderMode.WorldSpace;
        if (isScreenSpaceCanvas)
        {
            Camera cameraForConversion = Camera.main;

            float distanceToSpawner = Mathf.Abs(transform.position.z - cameraForConversion.transform.position.z);
            for (int i = 0; i < spawnCorners.Length; i++)
            {
                Vector3 screenPoint = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, spawnCorners[i]);
                screenPoint.z = distanceToSpawner;
                convertedCorners[i] = cameraForConversion.ScreenToWorldPoint(screenPoint);
            }

            sourceCorners = convertedCorners;
        }

        minX = sourceCorners[0].x;
        maxX = sourceCorners[0].x;
        minY = sourceCorners[0].y;
        maxY = sourceCorners[0].y;

        for (int i = 1; i < sourceCorners.Length; i++)
        {
            Vector3 corner = sourceCorners[i];
            if (corner.x < minX) minX = corner.x;
            if (corner.x > maxX) maxX = corner.x;
            if (corner.y < minY) minY = corner.y;
            if (corner.y > maxY) maxY = corner.y;
        }

        return true;
    }

    private void SyncSpawnOrientationFromTag()
    {
        string currentTag = gameObject.tag;

        if (currentTag == RightSpawnerTag)
        {
            spawnOrientation = SpawnOrientation.HORIZONTAL;
        }
        else if (currentTag == BottomSpawnerTag)
        {
            spawnOrientation = SpawnOrientation.VERTICAL;
        }
        else if (currentTag == UISpawnerTag)
        {
            spawnOrientation = SpawnOrientation.UI;
        }
    }

    void OnDrawGizmos()
    {
        if (!GetSpawnArea(out float minX, out float maxX, out float minY, out float maxY))
        {
            return;
        }

        Gizmos.color = Color.green;
        Vector3 center = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, transform.position.z);
        Vector3 size = new Vector3(maxX - minX, maxY - minY, 0f);
        Gizmos.DrawWireCube(center, size);

        Gizmos.color = new Color(1f, 0.8f, 0.2f, 1f);

        if (spawnOrientation == SpawnOrientation.VERTICAL)
        {
            float laneWidth = (maxX - minX) / LaneSettings.VERTICAL_LANES;
            for (int i = 1; i < LaneSettings.VERTICAL_LANES; i++)
            {
                float x = minX + laneWidth * i;
                Gizmos.DrawLine(new Vector3(x, minY, 0f), new Vector3(x, maxY, 0f));
            }
        }
        else if (spawnOrientation == SpawnOrientation.UI)
        {
            float laneWidth = (maxX - minX) / LaneSettings.UI_LANES;
            for (int i = 1; i < LaneSettings.UI_LANES; i++)
            {
                float x = minX + laneWidth * i;
                Gizmos.DrawLine(new Vector3(x, minY, 0f), new Vector3(x, maxY, 0f));
            }
        }
        else
        {
            float laneHeight = (maxY - minY) / LaneSettings.HORIZONTAL_LANES;
            for (int i = 1; i < LaneSettings.HORIZONTAL_LANES; i++)
            {
                float y = minY + laneHeight * i;
                Gizmos.DrawLine(new Vector3(minX, y, 0f), new Vector3(maxX, y, 0f));
            }
        }
    }
}
