using System.Collections;
using UnityEngine;

/// <summary>
/// Attach to the Main Camera. Shakes the camera whenever the player takes damage.
/// </summary>
public class CameraShake : MonoBehaviour
{
    [SerializeField] private float duration = 0.35f;
    [SerializeField] private float magnitude = 0.18f;

    private int lastKnownHealth = -1;
    private Vector3 originalLocalPos;
    private Coroutine shakeCoroutine;

    void OnEnable()
    {
        GameEvents.HealthChanged += HandleHealthChanged;
    }

    void OnDisable()
    {
        GameEvents.HealthChanged -= HandleHealthChanged;
    }

    private void HandleHealthChanged(int currentHealth, int maxHealth, bool isInitialSync)
    {
        if (isInitialSync)
        {
            lastKnownHealth = currentHealth;
            return;
        }

        if (currentHealth < lastKnownHealth)
        {
            if (shakeCoroutine != null)
                StopCoroutine(shakeCoroutine);
            shakeCoroutine = StartCoroutine(ShakeRoutine());
        }

        lastKnownHealth = currentHealth;
    }

    private IEnumerator ShakeRoutine()
    {
        originalLocalPos = transform.localPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = 1f - (elapsed / duration); // magnitude fades out
            float offsetX = Random.Range(-1f, 1f) * magnitude * t;
            float offsetY = Random.Range(-1f, 1f) * magnitude * t;
            transform.localPosition = originalLocalPos + new Vector3(offsetX, offsetY, 0f);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        transform.localPosition = originalLocalPos;
        shakeCoroutine = null;
    }
}
