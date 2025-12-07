using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class MultiColorPUController : DroppableObject
{
    [SerializeField] private float duration = 5f;
    
    void OnTriggerEnter2D(Collider2D other)
    {
        Player player = other.GetComponent<Player>();
        if (player != null)
        {
            AudioManager.Instance.PlaySound("FX_PowerUp");
            SpawnManager.Instance.RetrieveDroppable(gameObject);
            player.ApplyMultiColorPowerup(duration);
        }
    }
}
