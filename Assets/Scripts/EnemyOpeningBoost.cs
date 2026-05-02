using UnityEngine;

public class EnemyOpeningBoost : MonoBehaviour
{
    [Header("Opening Boost")]
    [Min(0f)] public float openingBoostSpeed = 8f;
    [Min(0f)] public float openingBoostStopDistance = 0.2f;
}
