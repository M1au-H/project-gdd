using UnityEngine;

public class Arrow : MonoBehaviour
{
    public float arrowSpeed = 7f;

    private Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    // dipanggil dari Player saat spawn
    public void SetDirection(Vector2 direction)
    {
        direction.Normalize();

        rb.velocity = direction * arrowSpeed;

        // rotasi panah menghadap arah terbang
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void Start()
    {
        Destroy(gameObject, 5f);
    }
}
