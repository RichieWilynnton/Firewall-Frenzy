using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class PlayerZone : MonoBehaviour
{
    private void HandleEnemyContact(GameObject otherObject)
    {
        if (!otherObject.CompareTag("Enemy"))
        {
            return;
        }

        GameEvents.RaisePlayerDamageRequested(1);

        Enemy enemy = otherObject.GetComponent<Enemy>();
        if (enemy != null)
        {
            enemy.OnPlayerZoneReached();
        }
        else
        {
            Destroy(otherObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        HandleEnemyContact(other.gameObject);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        HandleEnemyContact(collision.gameObject);
    }

    void Start()
    {
        
    }

    void Update()
    {
        
    }
}
