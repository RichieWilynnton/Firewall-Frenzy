using UnityEngine;
using TMPro;

/// <summary>
/// Attach this to a UI prefab that has a TextMeshProUGUI component.
/// Call Init() immediately after instantiating to set the message and colour.
/// The text rises upward and fades out, then destroys itself.
/// </summary>
public class FloatingFeedbackText : MonoBehaviour
{
    [SerializeField] private float duration = 1.5f;
    [SerializeField] private float riseSpeed = 60f;

    private TextMeshProUGUI label;
    private RectTransform rectTransform;
    private Color startColor;
    private float timer;

    void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
        rectTransform = GetComponent<RectTransform>();
    }

    public void Init(string message, Color color)
    {
        label.text = message;
        label.color = color;
        startColor = color;
        timer = 0f;
    }

    void Update()
    {
        timer += Time.deltaTime;
        float t = timer / duration;

        rectTransform.anchoredPosition += Vector2.up * riseSpeed * Time.deltaTime;
        label.color = new Color(startColor.r, startColor.g, startColor.b, Mathf.Lerp(1f, 0f, t));

        if (timer >= duration)
            Destroy(gameObject);
    }
}
