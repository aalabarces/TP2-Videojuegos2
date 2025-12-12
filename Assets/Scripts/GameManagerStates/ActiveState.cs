using UnityEngine;

public class ActiveState : IGameState
{
    public void EnterState(GameManager manager)
    {
        Debug.Log("Entering Active State");
        manager.StartGame();
        AudioManager.Instance.ChangeState(AudioManager.Instance.audioStates["Active"]);
        // CursorManager.Instance.SetCrosshairCursor();
        manager.uiManager.ShowHud();
    }

    public void UpdateState(GameManager manager)
    {
        if (!manager.isGameActive) return;
        manager.handleTimer();
        if (Input.GetMouseButtonDown(0))
        {
            handleClick(manager);
        }
        if (Input.GetKeyDown(KeyCode.E) && manager.powerCooldownManager.powerAvailable)
        {
            manager.player.GoBoom();
        }
        // Cheat keys
        if (Input.GetKeyDown(KeyCode.P) && Input.GetKey(KeyCode.LeftShift))
        {
            manager.SetTimerTo(1f);
        }
        if (Input.GetKeyDown(KeyCode.L) && Input.GetKey(KeyCode.LeftShift))
        {
            if (manager.currentLevel != 3f) return;
            SpawnManager.Instance.currentSpawned.ForEach(enemyGO =>
            {
                Enemy enemy = enemyGO.GetComponent<Enemy>();
                if (enemy is Boss boss)
                {
                    boss.CheatKill();
                }
            });
        }
    }

    public void ExitState(GameManager manager)
    {
        Debug.Log("Exiting Active State");
        manager.StopGame();
        // CursorManager.Instance.SetDefaultCursor();
    }

    private void handleClick(GameManager manager)
    {
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mouseWorld.z = manager.player.cannon.transform.position.z;
        Vector3 direction = (mouseWorld - manager.player.cannon.transform.position).normalized;
        manager.player.FireCannon(direction);
    }

    public void HandleEscapeKey(GameManager manager)
    {
        manager.ChangeState(manager.gameStates["Pause"]);
    }
}
