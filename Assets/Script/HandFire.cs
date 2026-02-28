using UnityEngine;

public class HandFire : MonoBehaviour
{
    private Player player;

    void Awake()
    {
        player = GetComponentInParent<Player>();
    }

    // DIPANGGIL DARI ANIMATION EVENT
    public void FireArrow()
    {
        player.FireArrow();
    }

    public void EndFire()
    {
        player.EndFire();
    }
}
