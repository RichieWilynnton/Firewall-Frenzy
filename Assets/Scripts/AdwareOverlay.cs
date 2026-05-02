using UnityEngine;
using UnityEngine.UI;

public class AdwareOverlay : MonoBehaviour
{
    [SerializeField] private Image overlay;
    [SerializeField] private float fadeSpeed = 3f;
    [SerializeField] private float targetAlpha = 0.6f;
    [SerializeField] private Color slowMoColor = new Color(0.5f, 0.8f, 1f, 1f);
    [SerializeField] private float slowMoTargetAlpha = 0.15f;

    private Color defaultColor;
    private float currentAlpha = 0f;
    private bool adwareActive = false;
    private bool introActive = false;
    private bool slowMoActive = false;
    private float currentSlowMoTargetAlpha = 0f;

    public void SetIntroActive(bool active)
    {
        introActive = active;
    }

    public void SetSlowMoActive(bool active)
    {
        slowMoActive = active;
    }

    void OnEnable()
    {
        GameEvents.AbilityUseSuccessful += HandleSlowMoStarted;
        GameEvents.SlowMoEnded += HandleSlowMoEnded;
        GameEvents.DebuggerMeterChanged += HandleDebuggerMeterChanged;
    }

    void OnDisable()
    {
        GameEvents.AbilityUseSuccessful -= HandleSlowMoStarted;
        GameEvents.SlowMoEnded -= HandleSlowMoEnded;
        GameEvents.DebuggerMeterChanged -= HandleDebuggerMeterChanged;
    }

    private void HandleSlowMoStarted()
    {
        slowMoActive = true;
        currentSlowMoTargetAlpha = slowMoTargetAlpha;
    }

    private void HandleSlowMoEnded()
    {
        slowMoActive = false;
        currentSlowMoTargetAlpha = 0f;
    }

    private void HandleDebuggerMeterChanged(int meter, bool isInitialSync)
    {
        if (slowMoActive)
            currentSlowMoTargetAlpha = (meter / 100f) * slowMoTargetAlpha;
    }

    void Start()
    {
        if (overlay != null)
        {
            defaultColor = overlay.color;
            Color c = overlay.color;
            c.a = 0f;
            overlay.color = c;
        }
    }

    void Update()
    {
        adwareActive = HasAdware();

        bool darkActive = adwareActive || introActive;
        float target = darkActive ? targetAlpha : (slowMoActive ? currentSlowMoTargetAlpha : 0f);
        currentAlpha = Mathf.MoveTowards(currentAlpha, target, fadeSpeed * Time.unscaledDeltaTime);

        if (overlay != null)
        {
            Color baseColor = darkActive ? defaultColor : (slowMoActive ? slowMoColor : defaultColor);
            baseColor.a = currentAlpha;
            overlay.color = baseColor;
        }
    }

    private bool HasAdware()
    {
        foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
        {
            if (enemy.movementDirection == Enemy.MovementDirection.STATIC)
            {
                return true;
            }
        }
        return false;
    }
}
