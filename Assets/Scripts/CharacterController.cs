using UnityEngine;
using System;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(AudioSource))]
public class Player : MonoBehaviour
{
    public event Action<int> OnLivesChanged;
    public event Action OnPowerUsed;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    [SerializeField]
    public GameObject cannon;
    private SpriteRenderer cannonSpriteRenderer;
    [SerializeField]
    public int maxLives = 6;
    public int currentLives { get; private set; }
    [SerializeField]
    private float speed = 10.0f;
    [SerializeField]
    private float defaultSpeed = 10.0f;
    [SerializeField]
    private float rotationSpeed = 200.0f;
    [SerializeField]
    private float fireRate = 2f;
    [SerializeField]
    public float amplitude = 0.005f;
    [SerializeField]
    public float frequency = 20f;
    public bool isFiring { get; private set; } = false;
    public bool isMulticolor { get; private set; } = false;
    private Coroutine multiColorCoroutine;
    private Color currentZone = Color.white;
    private bool isInvincible = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        cannonSpriteRenderer = cannon.GetComponent<SpriteRenderer>();
    }
    void Start()
    {
        currentLives = maxLives;
        UIManager.Instance.InitializeHearts(maxLives);
        OnLivesChanged?.Invoke(currentLives);
    }
    void FixedUpdate()
    {
        if (!GameManager.Instance.isGameActive) return;
        rb.angularVelocity = 0f;
        Movement();
    }

    private void Movement()
    {
        float horizontalInput = Input.GetAxis("Horizontal");
        float verticalInput = Input.GetAxis("Vertical");

        Vector2 move = transform.up * -verticalInput * speed;
        Vector2 newPosition = rb.position + move * Time.fixedDeltaTime;

        newPosition = Utils.Instance.GetClampedPosition(newPosition);

        // Engine vibration effect
        float vibration = Mathf.Sin(Time.time * frequency) * amplitude;
        Vector2 vibrationVector = new Vector2(vibration, vibration);
        newPosition += vibrationVector;

        rb.MovePosition(newPosition);

        // Only rotate if there's horizontal input
        if (Mathf.Abs(horizontalInput) > 0.01f)
        {
            float rotation = -verticalInput > 0 ? horizontalInput * rotationSpeed * Time.fixedDeltaTime
                                   : -horizontalInput * rotationSpeed * Time.fixedDeltaTime;
            rb.MoveRotation(rb.rotation + rotation);
        }

        updateAnimatorAndSoundBasedOnMovement(verticalInput);
    }

    private void updateAnimatorAndSoundBasedOnMovement(float verticalInput)
    {
        if (Mathf.Abs(verticalInput) > 0.01f)
        {   // Moving
            animator.SetBool("isMoving", true);
            if (!AudioManager.Instance.IsSoundPlaying("FX_Engine"))
            {
                AudioManager.Instance.PlaySound("FX_Engine");
            }
        }
        else
        {   // Not Moving
            animator.SetBool("isMoving", false);
            if (AudioManager.Instance.IsSoundPlaying("FX_Engine"))
            {
                AudioManager.Instance.StopSound("FX_Engine");
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.layer != LayerMask.NameToLayer("Interactable"))
            return;
        if (collision.gameObject.CompareTag("Enemy"))
        {
            Debug.Log("Collided with an enemy!");
            LoseLife();
            Debug.Log("Lives remaining: " + currentLives);
            collision.gameObject.GetComponent<Enemy>().GetHit(1, collision.gameObject.GetComponent<Enemy>().color);
        }
    }
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer("Interactable"))
            return;
        if (other.gameObject.CompareTag("TriggerButton"))
        {
            Debug.Log($"Collided with a Trigger Button! Changing color from {spriteRenderer.color} to {other.gameObject.GetComponent<SpriteRenderer>().color}");
            Color otherColor = other.gameObject.GetComponent<SpriteRenderer>().color;
            Color otherColorWithoutAlpha = new Color(otherColor.r, otherColor.g, otherColor.b, 1f);
            spriteRenderer.color = otherColorWithoutAlpha;
            cannonSpriteRenderer.color = otherColorWithoutAlpha;
            currentZone = otherColorWithoutAlpha;
        }
    }
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer("Interactable"))
            return;
        if (other.gameObject.CompareTag("TriggerButton"))
        {
            Debug.Log($"Exited a Trigger Button! Changing color back to white from {spriteRenderer.color}");
            spriteRenderer.color = Color.white;
            cannonSpriteRenderer.color = Color.white;
            currentZone = Color.white;
        }
    }

    public void LoseLife(int amount = 1)
    {
        if (isInvincible)
        {
            Debug.Log("Player is invincible, no life lost.");
            return;
        }
        currentLives -= amount;
        OnLivesChanged?.Invoke(currentLives);
        Debug.Log("Lives remaining: " + currentLives);
        if (currentLives <= 0)
        {
            Die();
        }
        else
        {
            StartCoroutine(InvincibilityCoroutine(1.0f));
        }
    }

    private void Die()
    {
        PlayerPrefs.SetInt("deathCount", PlayerPrefs.GetInt("deathCount", 0) + 1);
        Debug.Log("Game Over!");
        // animator.SetTrigger("Die");
        AudioManager.Instance.StopSound("FX_Engine");
        StartCoroutine(GameManager.Instance.GameOver());
    }

    public void SetFiringState(bool state)
    {
        isFiring = state;
    }

    public void FireCannon(Vector3 direction)
    {
        // Debug.Log("Firing cannon...");
        if (isFiring)
        {
            Debug.Log("Already firing, cannot fire again yet.");
            return;
        }

        GameObject projectile = SpawnManager.Instance.GetProjectileFromPool();
        if (projectile != null)
        {
            Vector3 spawnPosition = cannon.transform.position + direction.normalized * 0.5f;
            projectile.transform.position = new Vector3(spawnPosition.x, spawnPosition.y, 0);
            projectile.transform.rotation = cannon.transform.rotation;
            projectile.GetComponent<Projectile>().SetDirection(direction);
            projectile.GetComponent<Projectile>().SetColor(spriteRenderer.color);
            projectile.GetComponent<Projectile>().isMulticolor = this.isMulticolor;
            Debug.Log($"Projectile fired towards {direction}");
            SetFiringState(true);
            cannon.GetComponent<Animator>().SetBool("isFiring", true);
            cannon.GetComponent<AimingScript>().PlayCannonSound();

            Invoke(nameof(ResetFiringState), fireRate);
        }
        else
        {
            Debug.Log("No projectiles available in pool!");
        }
    }

    public void ResetFiringState()
    {
        SetFiringState(false);
        cannon.GetComponent<Animator>().SetBool("isFiring", false);
    }

    public void ResetPlayer()
    {
        currentLives = maxLives;
        OnLivesChanged?.Invoke(currentLives);
        transform.position = Vector3.zero;
        transform.rotation = Quaternion.identity;
        spriteRenderer.color = Color.white;
        cannonSpriteRenderer.color = Color.white;
    }

    public void Heal(int amount)
    {
        currentLives += amount;
        if (currentLives > maxLives)
        {
            currentLives = maxLives;
        }
        OnLivesChanged?.Invoke(currentLives);
        Debug.Log("Healed! Current lives: " + currentLives);
    }

    public void ApplySpeedBoost(float amount, float duration)
    {
        IncreaseSpeed(amount);
        StartCoroutine(SpeedBoostRoutine(duration));
    }

    private IEnumerator SpeedBoostRoutine(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (GameManager.Instance.isGameActive) elapsed += Time.deltaTime;
            yield return null;
        }
        ResetSpeed();
        AudioManager.Instance.PlaySound("FX_PowerDown");
    }

    public void IncreaseSpeed(float amount)
    {
        speed += amount;
    }
    public void ResetSpeed()
    {
        speed = defaultSpeed;
    }

    public void ApplyMultiColorPowerup(float duration)
    {
        if (multiColorCoroutine != null)
        {
            StopCoroutine(multiColorCoroutine);
        }
        multiColorCoroutine = StartCoroutine(MultiColorPowerupRoutine(duration));
    }

    private IEnumerator MultiColorPowerupRoutine(float duration)
    {
        isMulticolor = true;
        float elapsed = 0f;
        float changeTimer = 0f;
        while (elapsed < duration)
        {
            if (GameManager.Instance.isGameActive)
            {
                elapsed += Time.deltaTime;
                changeTimer += Time.deltaTime;
            }
            if (changeTimer >= 0.5f)
            {
                spriteRenderer.color = Utils.Instance.GetRandomColorDifferentFrom(spriteRenderer.color);
                cannonSpriteRenderer.color = spriteRenderer.color;
                changeTimer = 0f;
            }
            yield return null;
        }
        spriteRenderer.color = currentZone;
        cannonSpriteRenderer.color = currentZone;
        AudioManager.Instance.PlaySound("FX_PowerDown");
        isMulticolor = false;
    }

    private IEnumerator InvincibilityCoroutine(float duration)
    {
        isInvincible = true;
        Color originalColor = spriteRenderer.color;
        for (int i = 0; i < duration / 0.2f; i++)
        {
            // Flicker effect
            spriteRenderer.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0.5f);
            yield return new WaitForSeconds(0.1f);
            spriteRenderer.color = originalColor;
            yield return new WaitForSeconds(0.1f);
        }
        spriteRenderer.color = originalColor;
        isInvincible = false;
    }

    public void GoBoom()
    {
        AudioManager.Instance.PlaySound("FX_Boom");
        OnPowerUsed?.Invoke();
        LoseLife(2);
    }
}