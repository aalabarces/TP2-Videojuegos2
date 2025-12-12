using UnityEngine;
using System;
using System.Collections;

public class PowerCooldownManager : MonoBehaviour
{
    public Action OnPowerAvailable;
    public float powerCooldownDuration = 20f;
    public bool powerAvailable = false;
    private float cooldownTimer = 20f;
    
    void Start()
    {
        Player player = FindObjectOfType<Player>();
        if (player != null)
        player.OnPowerUsed += ResetCooldown;
    }

    void OnDisable()
    {
        Player player = FindObjectOfType<Player>();
        if (player != null)
        player.OnPowerUsed -= ResetCooldown;
    }

    public void EnablePower()
    {
        powerAvailable = false;
        cooldownTimer = powerCooldownDuration;
        StartCoroutine(CooldownRoutine());
    }

    private IEnumerator CooldownRoutine()
    {
        while (cooldownTimer > 0)
        {
            if (GameManager.Instance.isGameActive) cooldownTimer -= Time.deltaTime;
            yield return null;
        }
        powerAvailable = true;
        OnPowerAvailable?.Invoke();
    }
    public void ResetCooldown()
    {
        StopAllCoroutines();
        EnablePower();
    }
}
