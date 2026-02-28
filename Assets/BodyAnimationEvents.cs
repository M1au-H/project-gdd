using UnityEngine;

public class BodyAnimationEvents : MonoBehaviour
{
    public Player player;

    // dipanggil dari Animation Event
    public void EndSwordAttack()
    {
        player.EndSwordAttack();
    }

    public void PlaySwordAttackSound()
    {
        player.PlaySwordAttackSound();
    }

    public void EndUnarmedAttack()
    {
        player.EndUnarmedAttack();
    }

    public void SpawnStone()
    {
        player.SpawnStone();
    }

    public void EndThrow()
    {
        player.EndThrow();
    }
}
