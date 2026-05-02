using UnityEngine;

[CreateAssetMenu(fileName = "EnemyIntro_", menuName = "Game/Enemy Intro Data")]
public class EnemyIntroData : ScriptableObject
{
    public string enemyName = "Unknown";

    [TextArea(2, 5)]
    public string description = "A new threat has appeared.";

    public Sprite portrait;
    [Header("Sprite Tint")] 
    public Color spriteTint = Color.white;
}
