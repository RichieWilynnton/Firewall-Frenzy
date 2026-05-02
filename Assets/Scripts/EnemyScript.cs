using TMPro;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public abstract class Enemy : MonoBehaviour
{
    [System.Serializable]
    private class DifficultyStats
    {
        [Min(0f)] public float speed = 2f;
        [Min(0f)] public int minLetters = 4;
        [Min(0f)] public int maxLetters = 7;
    }

    protected string word = "";

    [SerializeField]
    protected int health = 1;
    private DifficultyStats curStats = new();

    [Header("Difficulty Tuning")]
    [SerializeField] private DifficultyStats easyStats = new();
    [SerializeField] private DifficultyStats mediumStats = new();
    [SerializeField] private DifficultyStats hardStats = new();

    protected Rigidbody2D rb;
    protected TMP_Text textMesh;

    [Header("Intro")]
    [SerializeField] private EnemyIntroData introData;

    [Header("Audio")]
    [SerializeField] private AudioClip deathSound;

    private float slowdownTimer = 0f;
    private float slowdownDuration = 0.3f;

    [Header("Movement Variation")]
    [SerializeField]
    [Range(0f, 0.25f)]
    private float speedVariancePercent = 0.05f;

    private float sampledMovementSpeed;

    private bool reachedPlayerZone = false;

    private EnemyOpeningBoost openingBoost;

    private bool openingBoostComplete = false;

    public enum MovementDirection
    {
        HORIZONTAL,
        VERTICAL,
        STATIC,
        BOSS
    }

    public MovementDirection movementDirection = MovementDirection.HORIZONTAL;

    private Animator anim;

    private void Awake()
    {
        if (GetComponent<Collider2D>() == null)
        {
            gameObject.AddComponent<BoxCollider2D>();
        }
        rb = GetComponent<Rigidbody2D>();
        textMesh = GetComponentInChildren<TMP_Text>();
        anim = GetComponentInChildren<Animator>();
        openingBoost = GetComponent<EnemyOpeningBoost>();
        curStats = easyStats; // default to inspector values; overridden by ApplyDifficulty if called
        RefreshSampledMovementSpeed();

        OnEnemyAwake();
    }

    protected abstract void OnEnemyAwake();

    void Start()
    {
        string newWord = WordBank.instance.GetRandomEnglishWord(curStats.minLetters, curStats.maxLetters);
        SetWord(newWord);

        if (introData != null)
        {
            GameEvents.RaiseNewEnemyTypeEncountered(introData);
        }
    }

    void FixedUpdate()
    {
        if (movementDirection == MovementDirection.STATIC || movementDirection == MovementDirection.BOSS)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (TryHandleOpeningBoost())
        {
            if (movementDirection == MovementDirection.VERTICAL)
            {
                Debug.Log("Vertical enemies shouldn't be boosted!!!");
                return;
            }
            return;
        }

        // VERTICAL enemies are not slowed down
        if (slowdownTimer > 0)
        {
            rb.linearVelocity = new Vector2(-sampledMovementSpeed * 0.5f, rb.linearVelocity.y);
            slowdownTimer -= Time.fixedDeltaTime;
        }
        else
        {
            if (movementDirection == MovementDirection.VERTICAL)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, sampledMovementSpeed);

                // Destroy quietly once fully off the top of the screen
                Camera cam = Camera.main;
                if (cam != null)
                {
                    float topEdge = cam.ViewportToWorldPoint(new Vector3(0.5f, 1f, 0f)).y;
                    if (rb.position.y > topEdge + 2f)
                        DieQuietly();
                }
            }
            else
                rb.linearVelocity = new Vector2(-sampledMovementSpeed, rb.linearVelocity.y);
        }
    }

    private bool TryHandleOpeningBoost()
    {
        if (openingBoost == null || !openingBoost.enabled || openingBoostComplete)
        {
            return false;
        }

        Camera cam = Camera.main;
        if (cam == null)
        {
            return false;
        }

        float dashUntil = 0.2f; // Percentage of screen size to dash through

        Vector3 viewportPos = cam.WorldToViewportPoint(rb.position);
        float stopViewportX = Mathf.Clamp01(1f - dashUntil);

        if (viewportPos.x <= stopViewportX)
        {
            openingBoostComplete = true;
            return false;
        }

        rb.linearVelocity = new Vector2(-openingBoost.openingBoostSpeed, rb.linearVelocity.y);
        return true;
    }

    public void ApplyDifficulty(WaveDifficulty difficulty)
    {
        curStats = difficulty switch
        {
            WaveDifficulty.EASY => easyStats,
            WaveDifficulty.MEDIUM => mediumStats,
            WaveDifficulty.HARD => hardStats,
            _ => mediumStats
        };

        RefreshSampledMovementSpeed();
    }

    private void RefreshSampledMovementSpeed()
    {
        float multiplier = Random.Range(1f - speedVariancePercent, 1f + speedVariancePercent);
        sampledMovementSpeed = curStats.speed * multiplier;
    }

    private void SetWord(string newWord)
    {
        word = newWord;
        textMesh.SetText(word.ToUpperInvariant());
        textMesh.ForceMeshUpdate();
    }

    public virtual string GetWord()
    {
        return word.ToUpperInvariant();
    }

    public int GetWordLength()
    {
        return word.Length;
    }

    public int GetHealth()
    {
        return health;
    }

    public void TypeWordUpToIndex(int index)
    {
        HighlightWordUpToIndex(index);
        OnLetterTyped();
    }

    private void HighlightWordUpToIndex(int index)
    {
        if (index < 0 || index >= word.Length)
        {
            Debug.Log("Index out of bounds");
            return;
        }

        string highlighted = $"<color=red>{word.Substring(0, index + 1).ToUpperInvariant()}</color>{word[(index + 1)..].ToUpperInvariant()}";
        textMesh.SetText(highlighted);
        textMesh.ForceMeshUpdate();
    }

    public void DealDamage(int damageAmount = 1, bool triggerPassive = true, float xpMultiplier = 1f)
    {
        health -= damageAmount;
        if (triggerPassive)
        {
            OnDamagePassive();
        }
        WordBank.instance.ReleaseWord(word);
        SetWord(WordBank.instance.GetRandomEnglishWord(curStats.minLetters, curStats.maxLetters));

        if (health <= 0)
        {
            Die(xpMultiplier);
        }
        else
        {
            GameEvents.RaiseEnemyDamaged(this);
        }
    }

    [Header("Rewards")]
    [SerializeField] private int xpGained = 10;
    [Tooltip("How much to fill the Debugger meter when this enemy is defeated.")]
    [SerializeField] private int debuggerMeterFill = 5;

    public void Die(float xpMultiplier = 1f)
    {
        OnDeathPassive();
        GameEvents.RaiseEnemyDefeated(Mathf.RoundToInt(xpGained * xpMultiplier), debuggerMeterFill, transform.position, reachedPlayerZone);
        if (anim != null) anim.SetTrigger("OnDeath");
        textMesh.enabled = false;
        rb.linearVelocity = Vector2.zero;

        if (deathSound != null)
        {
            AudioSource.PlayClipAtPoint(deathSound, Camera.main.transform.position, 0.1f);
        }
    }

    // Called when a vertical enemy leaves the screen — awards XP but no damage or sound.
    private void DieQuietly(float xpMultiplier = 1f)
    {
        Destroy(gameObject);
    }

    public void OnDeathAnimationFinished()
    {
        Destroy(gameObject);
    }

    public abstract void OnDamagePassive();
    public abstract void OnDeathPassive();


    protected void OnLetterTyped()
    {
        if (movementDirection == MovementDirection.HORIZONTAL)
        {
            slowdownTimer = slowdownDuration;
        }
    }

    public void OnPlayerZoneReached()
    {
        reachedPlayerZone = true;
        DealDamage(health, false);
    }

    void OnBecameInvisible()
    {
        if (movementDirection == MovementDirection.VERTICAL)
            DieQuietly();
        else
            Destroy(gameObject);
    }

    void OnDestroy()
    {
        WordBank.instance.ReleaseWord(word);
    }

}
