using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Collider2D))]
public abstract class DroppableObject : MonoBehaviour
{
    [Tooltip("Time in seconds before the object disappears.")]
    [SerializeField] protected float lifeTime = 10f;
    
    [Tooltip("Time in seconds remaining when the object starts blinking.")]
    [SerializeField] protected float blinkDuration = 3f;
    
    [Tooltip("Blink interval in seconds.")]
    [SerializeField] protected float blinkInterval = 0.2f;

    private SpriteRenderer _spriteRenderer;
    private Coroutine _lifetimeCoroutine;

    protected virtual void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    protected virtual void OnEnable()
    {
        // Restart routine when reused from pool
        if (_lifetimeCoroutine != null) StopCoroutine(_lifetimeCoroutine);
        _lifetimeCoroutine = StartCoroutine(LifetimeRoutine());
        
        // Ensure alpha is reset
        Color color = _spriteRenderer.color;
        color.a = 1f;
        _spriteRenderer.color = color;
    }

    protected virtual void OnDisable()
    {
        if (_lifetimeCoroutine != null) StopCoroutine(_lifetimeCoroutine);
    }

    private IEnumerator LifetimeRoutine()
    {
        float elapsedTime = 0f;
        float blinkStartTime = lifeTime - blinkDuration;

        // Wait until it's time to blink
        while (elapsedTime < blinkStartTime)
        {
            if (GameManager.Instance.isGameActive) elapsedTime += Time.deltaTime;
            yield return null;
        }

        // Blinking phase
        while (elapsedTime < lifeTime)
        {
            // Toggle alpha
            float alpha = _spriteRenderer.color.a == 1f ? 0.5f : 1f;
            Color color = _spriteRenderer.color;
            color.a = alpha;
            _spriteRenderer.color = color;

            yield return new WaitForSeconds(blinkInterval);
            elapsedTime += blinkInterval;
        }

        // Time's up, return to pool
        SpawnManager.Instance.RetrieveDroppable(gameObject);
    }
}
