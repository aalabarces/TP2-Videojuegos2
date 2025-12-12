using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    [Header("Game Config")]
    public GlobalConfig globalConfig;
    public LevelsConfig levelsConfig;
    public UIManager uiManager;
    [SerializeField] private int countdown = 3;
    public Player player;
    public float currentLevel = 1f;
    public LevelData currentLevelData;
    public bool isGameActive { get; private set; } = false;
    public bool isSpawningAllowed { get; private set; } = false;
    public bool timerIsActive { get; private set; } = false;
    public float gameTimer { get; private set; } = 300f;
    [SerializeField] private float fakeTimer;
    public int score { get; private set; } = 0;

    public event Action<int> OnScoreChanged;
    public event Action<float> OnTimerUpdated;

    public Dictionary<string, IGameState> gameStates = new Dictionary<string, IGameState>();
    public IGameState currentState;
    public PowerCooldownManager powerCooldownManager;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        gameStates.Add("Inactive", new InactiveState());
        gameStates.Add("Dialogue", new DialogueState());
        gameStates.Add("Active", new ActiveState());
        gameStates.Add("Pause", new PauseState());
        currentState = gameStates["Inactive"]; // initial state
        currentState.EnterState(this);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Update()
    {

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            currentState.HandleEscapeKey(this);
        }
        currentState.UpdateState(this);
    }

    public LevelData GetLevelData(float act)
    {
        return levelsConfig.GetLevel(act);
    }

    public void ChangeState(IGameState newState)
    {
        currentState.ExitState(this);
        currentState = newState;
        currentState.EnterState(this);
    }

    public IEnumerator GetReferences()
    {
        // uiManager and player might not be ready yet
        while (UIManager.Instance == null)
        {
            yield return null;
        }
        uiManager = UIManager.Instance;
        Debug.Log("uiManager found: " + uiManager);
        while (FindObjectOfType<Player>() == null)
        {
            yield return null;
        }
        player = FindObjectOfType<Player>();
        Debug.Log("Player found: " + player);
        while (SpawnManager.Instance == null)
        {
            yield return null;
        }
        Debug.Log("SpawnManager found: " + SpawnManager.Instance);
        while (FindObjectOfType<PowerCooldownManager>() == null)
        {
            yield return null;
        }
        powerCooldownManager = FindObjectOfType<PowerCooldownManager>();
        Debug.Log("PowerCooldownManager found: " + powerCooldownManager);
    }

    private bool AreReferencesEmpty()
    {
        return uiManager == null || player == null || SpawnManager.Instance == null || powerCooldownManager == null;
    }

    public IEnumerator StartAct(float act = 1f)
    {
        yield return EnsureReferencesReady();
        yield return PrepareSpawnManager();
        yield return ResetState();

        if (!LoadLevelData(act))
            yield break;

        SetupLevelParameters(act);

        // Title screen + diálogos intro
        yield return HandleActIntroSequence(act);

        // Configuración particular del acto (diálogos, UI, enemigos, cooldowns…)
        ApplyActRules(act);

        // Vuelve a estado Inactive antes del countdown
        ChangeState(gameStates["Inactive"]);

        yield return WaitForCountdown();

        StartGameplay(act);
    }

    private IEnumerator EnsureReferencesReady()
    {
        if (AreReferencesEmpty())
            yield return GetReferences();
    }

    private IEnumerator PrepareSpawnManager()
    {
        if (!SpawnManager.Instance.loopHasStarted)
            SpawnManager.Instance.StartEnemySpawnLoop();

        yield return null;
    }
    private bool LoadLevelData(float act)
    {
        currentLevelData = GetLevelData(act);
        if (currentLevelData == null)
        {
            Debug.LogError("Act " + act + " no encontrado!");
            return false;
        }

        currentLevel = act;
        PlayerPrefs.SetFloat("currentLevel", currentLevel);
        PlayerPrefs.Save();

        return true;
    }
    private IEnumerator HandleActIntroSequence(float act)
    {
        if (currentLevelData.titles.title != "")
        {
            if (currentLevelData.hasTitleAnimation) StartCoroutine(uiManager.title.StartColorTitleCoroutine());

            uiManager.title.SetupTitles(currentLevelData.titles);
            yield return uiManager.title.ShowTitle();
        }

        while (uiManager.title.isPlaying)
            yield return null;

        if (act == 1f)
        {
            ChangeState(gameStates["Dialogue"]);
            yield return DialogueManager.Instance.PlayDialogueSequence("Act1_Intro");
            yield return new WaitUntil(() => Input.anyKey);
        }

        if (act == 3f)
        {
            ChangeState(gameStates["Dialogue"]);
            yield return DialogueManager.Instance.PlayDialogueSequence("Act3_Intro");
            yield return new WaitUntil(() => Input.anyKey);
        }
    }

    private void SetupLevelParameters(float act)
    {
        SpawnManager.Instance.spawnDelay = currentLevelData.spawnInterval;

        if (act < 2f) UIManager.Instance.HideColorTriggers();
        else UIManager.Instance.ShowColorTriggers();
    }

    private void ApplyActRules(float act)
    {
        if (act == 1f)
        {
            // Act 1 specific ugly UI
            UIManager.Instance.HideHearts();
            UIManager.Instance.MakeScoreUgly();
            UIManager.Instance.ShowFakeBack();
        }
        else
        {
            UIManager.Instance.MakeScoreNice();
            UIManager.Instance.ChangeLivesTextToHearts();
            UIManager.Instance.HideFakeBack();
        }


        if (act == 2f)
            SpawnManager.Instance.ChangeEnemyStatesToSeek();

        // Aquí activás el cooldown
        if (act >= 2f)
            powerCooldownManager.EnablePower();
    }

    private void StartGameplay(float act)
{
    ChangeState(gameStates["Active"]);

    if (currentLevelData.timer > 0)
    {
        timerIsActive = true;
        gameTimer = currentLevelData.timer;
        fakeTimer = 60f;

        uiManager.InitializeTimer(act == 1f ? fakeTimer : gameTimer);
        OnTimerUpdated?.Invoke(gameTimer);
    }
    else
    {
        timerIsActive = false;
        OnTimerUpdated?.Invoke(0);
        uiManager.prettyTimer.SetActive(false);
    }

    SpawnManager.Instance.SpawnFirstEnemyForCurrentLevel();
    uiManager.ShowHud();
    StartCoroutine(HideCountdownDelayed());
}

private IEnumerator HideCountdownDelayed()
{
    yield return new WaitForSeconds(1);
    uiManager.HideCountdownText();
}

    public void StartGame()
    {
        Debug.Log("Game Started!");
        if (!isGameActive) ToggleIsGameActive();
        isSpawningAllowed = true;
        uiManager.StartPlayableState();
    }

    public void StopGame()
    {
        Debug.Log("Game Stopped!");
        if (isGameActive) ToggleIsGameActive();
        isSpawningAllowed = false;
    }

    private IEnumerator WaitForCountdown()
    {
        uiManager.countdownText.gameObject.SetActive(true);
        countdown = 3;
        while (countdown > 0)
        {
            uiManager.UpdateCountdown(countdown.ToString());
            countdown--;
            AudioManager.Instance.PlaySound("UI_Countdown_0");
            yield return new WaitForSeconds(1);
        }
        AudioManager.Instance.PlaySound("UI_Countdown_1");
        uiManager.UpdateCountdown("Go!");
    }

    public IEnumerator GameOver()
    {
        Debug.Log("Game Over!");
        ChangeState(gameStates["Inactive"]);
        if (currentLevel == 3f) yield return DialogueManager.Instance.PlayDialogueSequence("DefeatAct3");
        uiManager.ShowGameOverScreen();
        yield return null;
    }

    public void PlayerKilledEnemy(Enemy enemy)
    {
        IncreaseScore(enemy.scoreValue);
    }

    public void IncreaseScore(float points)
    {
        score += (int)points;
        OnScoreChanged?.Invoke(score);
    }

    public void handleTimer()
    {
        if (!timerIsActive) return;
        gameTimer -= Time.deltaTime;

        if (currentLevel == 1f)
        {
            // Fake timer logic for Act 1
            float randomSpeed = UnityEngine.Random.Range(0.01f, 1f);
            fakeTimer -= Time.deltaTime * randomSpeed;
            OnTimerUpdated?.Invoke(fakeTimer);

        }
        else
        {
            OnTimerUpdated?.Invoke(gameTimer);
        }
        // si el timer llega a 0 y el juego esta activo, termina la wave
        if (gameTimer <= 0 && isGameActive)
        {
            Debug.Log("Time's up!");
            timerIsActive = false;
            StartCoroutine(TimeIsUp());
        }
    }

    private IEnumerator TimeIsUp()
    {
        gameTimer = 0;
        OnTimerUpdated?.Invoke(gameTimer);
        ChangeState(gameStates["Inactive"]);
        switch (currentLevel)
        {
            case 1f:
                ChangeState(gameStates["Dialogue"]);
                yield return DialogueManager.Instance.PlayDialogueSequence("Act1Ending");
                yield return new WaitUntil(() => Input.anyKey);
                ChangeState(gameStates["Inactive"]);
                StartCoroutine(StartAct(1.5f));
                break;
            case 1.5f:
                StartCoroutine(StartAct(2));
                break;
            case 2f:
                StartCoroutine(StartAct(3f));
                break;
            default:
                break;
        }
    }

    public void ToggleIsGameActive()
    {
        isGameActive = !isGameActive;
    }
    public void RestartGame()
    {
        score = 0;
        Debug.Log("Restarting Game...");
        StartCoroutine(StartAct(PlayerPrefs.GetFloat("currentLevel", 1)));
    }

    public void SetTimerTo(float newTime)
    {
        gameTimer = newTime;
    }

    public IEnumerator BossDefeated(Boss boss)
    {
        int maxScore = PlayerPrefs.GetInt("maxScore", 0);
        if (score > maxScore)
        {
            PlayerPrefs.SetInt("maxScore", score);
            PlayerPrefs.Save();
        }
        ChangeState(gameStates["Dialogue"]);
        yield return DialogueManager.Instance.PlayDialogueSequence("VictoryAct3");
        uiManager.ShowVictoryScreen();
        AudioManager.Instance.PlaySound("Music_Victory");
        yield return DialogueManager.Instance.PlayDialogueSequence("Ending");
        yield return new WaitUntil(() => Input.anyKey);
        // TODO: Credits
        ChangeState(gameStates["Inactive"]);
        SceneManager.LoadScene("Menu");
    }

    public IEnumerator ResetState()
    {
        player.ResetPlayer();
        SpawnManager.Instance.RetrieveAllEnemies();
        SpawnManager.Instance.RetrieveAllProjectiles();
        SpawnManager.Instance.RetrieveAllDroppables();
        uiManager.HideEverything();
        yield return null;
    }

    public void OnExitGameScene()
    {
        score = 0;
        Debug.Log("Exiting Game Scene...");
        // Cleanup: Stop listening when leaving the game 
        Enemy.OnEnemyDeath -= PlayerKilledEnemy;
        AudioManager.Instance.StopSound("Music_Game"); // stop game music so it goes back to start
        ChangeState(gameStates["Inactive"]);
        SpawnManager.Instance.ResetState();
    }

    public void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Game") 
        {
            Enemy.OnEnemyDeath += PlayerKilledEnemy; 
        }
    }
}
