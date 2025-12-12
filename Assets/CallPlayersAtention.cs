using UnityEngine;

public class CallPlayersAtention : MonoBehaviour
{
    void Update()
    {
        if (!GameManager.Instance.isGameActive) return;
        if (GameManager.Instance.powerCooldownManager.powerAvailable)
        {
            transform.localScale = Vector3.one * (1.0f + 0.1f * Mathf.Sin(Time.time * 10f));
        }
    }
}
