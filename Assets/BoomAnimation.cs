using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoomAnimation : MonoBehaviour
{
    private Animator animator;
    
    void Awake()
    {
        animator = GetComponent<Animator>();
    }

    void Start()
    {
        Player player = FindObjectOfType<Player>();
        if (player != null)
        player.OnPowerUsed += PlayBoom;
        gameObject.SetActive(false);
    }

    public void PlayBoom()
    {
        if (animator == null) return;
        Player player = FindObjectOfType<Player>();
        if (player != null) transform.position = player.transform.position;
        gameObject.SetActive(true);
        animator.Play("Boom", 0, 0f);
    }

    public void EndOfBoomAnimation()
    {
        gameObject.SetActive(false);
    }
}
