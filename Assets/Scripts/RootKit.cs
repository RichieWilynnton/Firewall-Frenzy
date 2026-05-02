using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// RootKit — mini-boss enemy.
///
/// Behaviour overview:
/// - Hovers on the right side of the screen (fixed X, sine-wave Y drift).
/// - Periodically spawns minion enemies into the scene.
/// - Normally invulnerable: word is hidden and movement is STATIC so
///   InputManager cannot lock onto it.
/// - When the player uses the Debugger ability (BossVulnerabilityOpened),
///   the boss "opens", makes its word visible, and sets movementDirection
///   to STATIC so InputManager's adware-priority path targets it first.
/// - When slow-mo ends (BossVulnerabilityClosed) it closes again.
/// - Each successful word completion deals 1 damage via the normal DealDamage
///   path (word refreshes automatically).
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class RootKit : Enemy
{
    // ── Hovering ──────────────────────────────────────────────────────────────

    [Header("Hover Settings")]
    [Tooltip("Viewport X position the boss idles at (0=left, 1=right edge).")]
    [SerializeField] [Range(0f, 1f)] private float hoverViewportX = 0.88f;

    [Tooltip("Amplitude of the vertical sine-wave drift in world units.")]
    [SerializeField] private float hoverAmplitude = 1.5f;

    [Tooltip("Speed of the vertical sine-wave drift.")]
    [SerializeField] private float hoverFrequency = 0.6f;

    private float hoverPhase;          // randomised per instance
    private float hoverCentreY;        // world Y around which it oscillates

    // ── Minion Spawning ───────────────────────────────────────────────────────

    [System.Serializable]
    public class MinionWave
    {
        public GameObject enemyPrefab;
        [Min(1)] public int count = 3;
        [Min(0f)] public float intervalBetweenSpawns = 1f;
        [Min(0f)] public float cooldownAfterWave = 5f;
        public WaveDifficulty difficulty = WaveDifficulty.EASY;
    }

    [Header("Minion Spawning")]
    [SerializeField] private MinionWave[] minionWaves;

    private Coroutine spawnCoroutine;

    // ── Vulnerability ─────────────────────────────────────────────────────────

    [Header("Vulnerability")]
    [Tooltip("Root GameObject shown when the boss is open (the 'body revealed' visuals + word).")]
    [SerializeField] private GameObject openBodyRoot;

    [Tooltip("Root GameObject shown when the boss is closed (default idle visuals).")]
    [SerializeField] private GameObject closedBodyRoot;

    [Header("Death")]
    [SerializeField] private ParticleSystem deathParticle;
    [SerializeField] private AudioClip rootkitDeathSound;

    [Header("Spawn Sound")]
    [SerializeField] private AudioClip spawnSound;

    [Header("Health Bar")]
    [Tooltip("UI Slider used as the boss health bar. Set min=0, max=1, no interactable.")]
    [SerializeField] private Slider healthBar;

    private int maxHealth;

    private Animator bossAnimator;
    private bool isVulnerable = false;
    private bool isDead = false;

    private static readonly int AnimOpen  = Animator.StringToHash("Open");
    private static readonly int AnimClose = Animator.StringToHash("Close");

    protected override void OnEnemyAwake()
    {
        movementDirection = MovementDirection.BOSS;

        bossAnimator = GetComponentInChildren<Animator>();

        // Start closed — word is invisible to InputManager
        SetVulnerable(false);

        // Randomise hover phase so multiple bosses don't sync
        hoverPhase = Random.Range(0f, Mathf.PI * 2f);

        // Snap to hover column on first frame
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 worldPos = cam.ViewportToWorldPoint(new Vector3(hoverViewportX, 0.5f, 0f));
            transform.position = new Vector3(worldPos.x, transform.position.y, transform.position.z);
            hoverCentreY = transform.position.y;
        }

        // Cache max health for health bar normalisation
        maxHealth = health;
        if (healthBar != null)
        {
            healthBar.minValue = 0f;
            healthBar.maxValue = 1f;
            healthBar.value = 1f;
        }

        SetRenderers(false);
    }

    void OnEnable()
    {
        GameEvents.BossVulnerabilityOpened += HandleVulnerabilityOpened;
        GameEvents.BossVulnerabilityClosed += HandleVulnerabilityClosed;
        GameEvents.GameIntroFinished       += HandleGameIntroFinished;
    }

    void OnDisable()
    {
        GameEvents.BossVulnerabilityOpened -= HandleVulnerabilityOpened;
        GameEvents.BossVulnerabilityClosed -= HandleVulnerabilityClosed;
        GameEvents.GameIntroFinished       -= HandleGameIntroFinished;
    }

    void Update()
    {
        ApplyHover();

        if (isDead)
        {
            if (openBodyRoot  != null) openBodyRoot.SetActive(true);
            if (closedBodyRoot != null) closedBodyRoot.SetActive(false);
        }
    }

    public override void OnDamagePassive()
    {
        // Flash effect — animator trigger if one is set up, otherwise nothing.
        if (bossAnimator != null)
            bossAnimator.SetTrigger("Hit");

        if (healthBar != null && maxHealth > 0)
            healthBar.value = (float)health / maxHealth;
    }

    public override void OnDeathPassive()
    {
        isDead = true;
        gameObject.tag = "Untagged";

        if (spawnCoroutine != null)
            StopCoroutine(spawnCoroutine);

        // Show open body on death
        if (openBodyRoot  != null) openBodyRoot.SetActive(true);
        if (closedBodyRoot != null) closedBodyRoot.SetActive(false);
        if (textMesh != null) textMesh.enabled = false;

        if (healthBar != null)
            healthBar.gameObject.SetActive(false);

        if (deathParticle != null)
        {
            deathParticle.gameObject.SetActive(true);
            deathParticle.Play();
        }

        if (rootkitDeathSound != null)
            AudioSource.PlayClipAtPoint(rootkitDeathSound, Camera.main.transform.position, 1f);
    }
    private void ApplyHover()
    {
        if (isDead) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        // Keep X pinned to viewport column
        float worldX = cam.ViewportToWorldPoint(new Vector3(hoverViewportX, 0f, 0f)).x;

        // Sine-wave Y
        float worldY = hoverCentreY + Mathf.Sin(Time.time * hoverFrequency + hoverPhase) * hoverAmplitude;

        transform.position = new Vector3(worldX, worldY, transform.position.z);
    }

    private const string RightSpawnerTag = "RightEnemySpawner";
    private const int HorizontalLaneCount = LaneSettings.HORIZONTAL_LANES;

    private bool laneCacheInitialized = false;
    private float cachedMaxLaneAxis;
    private float cachedLaneSize;

    [Tooltip("A lane cannot be reused until this many enemies have been spawned after it was last used.")]
    [SerializeField] [Min(1)] private int laneCooldownSpawns = 3;

    private int totalSpawnCount = 0;
    private int[] laneLastUsedAt; // spawn index when each lane was last used, -laneCooldownSpawns means available immediately

    private IEnumerator SpawnRoutine()
    {
        while (true)
        {
            if (minionWaves == null || minionWaves.Length == 0)
            {
                yield return null;
                continue;
            }

            MinionWave wave = minionWaves[Random.Range(0, minionWaves.Length)];
            if (wave == null || wave.enemyPrefab == null)
            {
                yield return new WaitForSeconds(1f);
                continue;
            }

            if (spawnSound != null)
                AudioSource.PlayClipAtPoint(spawnSound, Camera.main.transform.position, 1f);

            for (int i = 0; i < wave.count; i++)
            {
                SpawnMinion(wave);
                if (i < wave.count - 1)
                    yield return new WaitForSeconds(wave.intervalBetweenSpawns);
            }

            yield return new WaitForSeconds(wave.cooldownAfterWave);
        }
    }

    private void SpawnMinion(MinionWave wave)
    {
        if (!TryInitializeLaneCache()) return;

        if (laneLastUsedAt == null)
        {
            laneLastUsedAt = new int[HorizontalLaneCount];
            for (int i = 0; i < HorizontalLaneCount; i++)
                laneLastUsedAt[i] = -laneCooldownSpawns;
        }

        // Build list of available lanes
        System.Collections.Generic.List<int> available = new();
        for (int i = 0; i < HorizontalLaneCount; i++)
        {
            if (totalSpawnCount - laneLastUsedAt[i] >= laneCooldownSpawns)
                available.Add(i);
        }

        // Fallback: all lanes if somehow none are available
        if (available.Count == 0)
        {
            for (int i = 0; i < HorizontalLaneCount; i++)
                available.Add(i);
        }

        int lane = available[Random.Range(0, available.Count)];
        laneLastUsedAt[lane] = totalSpawnCount;
        totalSpawnCount++;

        float spawnX = transform.position.x - 4f;
        float laneY = cachedMaxLaneAxis - (cachedLaneSize * 0.5f) - (lane * cachedLaneSize);
        Vector3 pos = new Vector3(spawnX, laneY, transform.position.z);

        GameObject spawned = Instantiate(wave.enemyPrefab, pos, Quaternion.identity);
        Enemy spawnedEnemy = spawned.GetComponent<Enemy>();
        if (spawnedEnemy != null)
        {
            spawnedEnemy.ApplyDifficulty(wave.difficulty);
            spawnedEnemy.movementDirection = MovementDirection.HORIZONTAL;
        }
    }

    private bool TryInitializeLaneCache()
    {
        if (laneCacheInitialized) return true;

        GameObject spawner = GameObject.FindGameObjectWithTag(RightSpawnerTag);
        if (spawner == null) return false;

        RectTransform spawnRect = spawner.GetComponent<RectTransform>();
        if (spawnRect == null) return false;

        if (!TryGetRectMinMax(spawnRect, out _, out _, out float minY, out float maxY)) return false;

        cachedMaxLaneAxis = maxY;
        cachedLaneSize = (maxY - minY) / HorizontalLaneCount;
        if (cachedLaneSize <= 0f) return false;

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
            Camera cam = Camera.main;
            if (cam == null) return false;

            float dist = Mathf.Abs(transform.position.z - cam.transform.position.z);
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 screenPoint = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, corners[i]);
                screenPoint.z = dist;
                convertedCorners[i] = cam.ScreenToWorldPoint(screenPoint);
            }
            sourceCorners = convertedCorners;
        }

        minX = maxX = sourceCorners[0].x;
        minY = maxY = sourceCorners[0].y;
        for (int i = 1; i < sourceCorners.Length; i++)
        {
            if (sourceCorners[i].x < minX) minX = sourceCorners[i].x;
            if (sourceCorners[i].x > maxX) maxX = sourceCorners[i].x;
            if (sourceCorners[i].y < minY) minY = sourceCorners[i].y;
            if (sourceCorners[i].y > maxY) maxY = sourceCorners[i].y;
        }
        return true;
    }

    // ── Vulnerability state ───────────────────────────────────────────────────

    private void HandleVulnerabilityOpened()
    {
        SetVulnerable(true);
    }

    private void HandleVulnerabilityClosed()
    {
        SetVulnerable(false);
    }

    private void HandleGameIntroFinished()
    {
        SetRenderers(true);
        spawnCoroutine = StartCoroutine(SpawnRoutine());
    }

    private void SetRenderers(bool visible)
    {
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
            sr.enabled = visible;
    }

    public override string GetWord()
    {
        return isVulnerable ? base.GetWord() : "~";
    }

    private void SetVulnerable(bool open)
    {
        isVulnerable = open;

        if (openBodyRoot  != null) openBodyRoot.SetActive(open);
        if (closedBodyRoot != null) closedBodyRoot.SetActive(!open);

        if (bossAnimator != null)
            bossAnimator.SetTrigger(open ? AnimOpen : AnimClose);

        if (textMesh != null)
        {
            if (open)
            {
                textMesh.SetText(base.GetWord());
            }
            else
            {
                // Reset any partial highlight before hiding
                textMesh.SetText(base.GetWord());
            }
            textMesh.enabled = open;
        }
    }
}
