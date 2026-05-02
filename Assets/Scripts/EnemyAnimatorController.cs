using UnityEngine;

public class EnemyAnimatorController : MonoBehaviour
{
    [SerializeField]
    Enemy enemyScript;

    public void OnDeathAnimationFinished()
    {
        enemyScript.OnDeathAnimationFinished();
    }
}
