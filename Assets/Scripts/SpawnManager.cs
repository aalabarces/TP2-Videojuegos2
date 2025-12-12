using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;
using System.Linq;
using Unity.VisualScripting;

public class SpawnManager : MonoBehaviour
{
    public static SpawnManager Instance { get; private set; }
    private GlobalConfig globalConfig;

    public List<GameObject> currentSpawned { get; private set; } = new List<GameObject>();

    // Dictionaries for fast lookup by name/type
    private Dictionary<string, SpawnableObjectsData> enemyDict = new Dictionary<string, SpawnableObjectsData>();
    private Dictionary<string, SpawnableObjectsData> droppableDict = new Dictionary<string, SpawnableObjectsData>();
    private Dictionary<string, SpawnableObjectsData> projectileDict = new Dictionary<string, SpawnableObjectsData>();

    private List<GameObject> activeProjectiles = new List<GameObject>(); 
    public bool loopHasStarted { get; private set; } = false;
    public float spawnDelay;
    private float minDistanceBetweenEnemies;
    private float spawnOffsetFromScreen;


    void Awake()
    {
        if (Instance == null) 
        {
            Instance = this;
        }
        else 
        {
            Destroy(gameObject);
            return;
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    void Start()
    {
        globalConfig = GameManager.Instance.globalConfig;
        spawnDelay = globalConfig.spawnDelay;
        minDistanceBetweenEnemies = globalConfig.minDistanceBetweenEnemies;
        spawnOffsetFromScreen = globalConfig.spawnOffsetFromScreen;
        Player player = FindObjectOfType<Player>();
        if (player != null) player.OnPowerUsed += PlayerUsedPower;
    }

    public void StartEnemySpawnLoop()
    {
        loopHasStarted = true;
        Utils.Instance.SetLimits();
        InitializePools();
        StartCoroutine(SpawnLoop());
    }

    public IEnumerator SpawnLoop()
    {
        yield return new WaitForSeconds(spawnDelay);
        while (true)
        {
            if (GameManager.Instance.isSpawningAllowed && currentSpawned.Count < GameManager.Instance.currentLevelData.enemyData.maxEnemiesAtOnce)
            {
                SpawnEnemy();
            }
            yield return new WaitForSeconds(spawnDelay);
        }
    }

    public void SpawnFirstEnemyForCurrentLevel()
    {
        SpawnEnemy(GameManager.Instance.currentLevelData.enemyData.firstEnemyType);
    }

    public void SpawnEnemy(string enemyType = null)
    {
        Vector3 spawnPosition;
        if (enemyType == "EnemyBoss")
        {
            spawnPosition = new Vector3(0, Utils.Instance.topLimit + 2.0f, 0);
        }
        else
        {
            spawnPosition = GetValidSpawnPosition();
        }

        GameObject enemy = null;
        if (enemyType != null)
        {
            enemy = GetObjectFromPool(enemyType, enemyDict);
        }
        else
        {
            enemy = WhichEnemyToSpawnAccordingToLevel();
        }
        
        Debug.Log("Spawning enemy of type: " + (enemy != null ? enemy.name : "null"));

        if (!enemy)
        {
            Debug.LogWarning("No available enemies of type " + enemyType + " in the pool");
            return;
        }

        enemy.transform.position = spawnPosition;
        enemy.transform.rotation = (spawnPosition.x < 0) ? Quaternion.Euler(0, 0, 90) : Quaternion.Euler(0, 0, -90);
        Utils.Instance.ChangeLayerTo(enemy, "Interactable");
        enemy.SetActive(true);
        enemy.GetComponent<Enemy>().ResetState();
        currentSpawned.Add(enemy);
        Debug.Log("Enemy spawned at position: " + spawnPosition);
    }

    private GameObject WhichEnemyToSpawnAccordingToLevel()
    {
        List<EnemyType> availableEnemies = GameManager.Instance.currentLevelData.enemyData.availableEnemies;
        float randomPoint = Random.value;

        foreach (var e in availableEnemies)
        {
            if (randomPoint < e.spawnProbability)
            {
                return GetObjectFromPool(e.name, enemyDict);
            }
            else
            {
                randomPoint -= e.spawnProbability;
            }
        }
        return GetObjectFromPool(availableEnemies[0].name, enemyDict);
    }
    
    private GameObject GetObjectFromPool(string type, Dictionary<string, SpawnableObjectsData> dict)
    {
        if (dict.TryGetValue(type, out SpawnableObjectsData data))
        {
            GameObject obj = data.pool.Find(e => !e.activeInHierarchy);
            if (obj != null)
            {
                data.active.Add(obj);
            }
            return obj;
        }
        Debug.LogWarning($"Object type {type} not found in dictionary.");
        return null;
    }

    private GameObject GetEnemyFromPool(string name)
    {
        return GetObjectFromPool(name, enemyDict);
    }

    private Vector3 GetValidSpawnPosition()
    {
        float topBound = Utils.Instance.topLimit - 2.0f;
        float bottomBound = Utils.Instance.bottomLimit + 2.0f;
        float leftBound = Utils.Instance.leftLimit - spawnOffsetFromScreen;
        float rightBound = Utils.Instance.rightLimit + spawnOffsetFromScreen;

        Vector3 spawnPosition;
        int maxAttempts = 50;
        int attempts = 0;

        do
        {
            float spawnY = Random.Range(bottomBound, topBound);
            float spawnX = Random.Range(0, 2) == 0 ? leftBound : rightBound;
            spawnPosition = new Vector3(spawnX, spawnY, 0);
            attempts++;
            if (attempts >= maxAttempts) break;
        } while (!IsPositionValidForSpawn(spawnPosition));

        return spawnPosition;
    }

    private bool IsPositionValidForSpawn(Vector3 position)
    {
        foreach (GameObject enemy in currentSpawned)
        {
            if (enemy.activeInHierarchy)
            {
                float distance = Mathf.Abs(position.y - enemy.transform.position.y);
                if (distance < minDistanceBetweenEnemies)
                    return false;
            }
        }
        return true;
    }

    public void KillSpawn(GameObject enemy)
    {
        if (enemy) {
            currentSpawned.Remove(enemy);
            ReturnObjectToPool(enemy);
        } else {
            Debug.LogWarning("Trying to kill a null enemy spawn.");
            return;
        }
    }
    
    public void ReturnObjectToPool(GameObject obj)
    {
        obj.SetActive(false);
        foreach(var data in enemyDict.Values) { if(data.active.Remove(obj)) return; }
        foreach(var data in droppableDict.Values) { if(data.active.Remove(obj)) return; }
        foreach(var data in projectileDict.Values) { if(data.active.Remove(obj)) return; }
    }

    private void InitializePools()
    {
        if (globalConfig.enemies != null)
        {
            foreach (var data in globalConfig.enemies) InitializePool(data, enemyDict);
        }

        if (globalConfig.droppables != null)
        {
            foreach (var data in globalConfig.droppables) InitializePool(data, droppableDict);
        }

        if (globalConfig.projectiles != null)
        {
            foreach (var data in globalConfig.projectiles) InitializePool(data, projectileDict);
        }
    }

    private void InitializePool(SpawnableObjectsData data, Dictionary<string, SpawnableObjectsData> dict)
    {
        data.pool.Clear();
        data.active.Clear();

        if (string.IsNullOrEmpty(data.objectType))
        {
            Debug.LogWarning("SpawnableObjectData has empty objectType!");
            return;
        }

        if (dict.ContainsKey(data.objectType)) dict[data.objectType] = data;
        else dict.Add(data.objectType, data);

        for (int i = 0; i < data.maxPoolSize; i++)
        {
            GameObject obj = Instantiate(data.prefab);
            obj.SetActive(false);
            data.pool.Add(obj);
        }
    }

    // Generic droppable spawn
    public void SpawnDroppable(string type, Vector3 position)
    {
        GameObject obj = GetObjectFromPool(type, droppableDict);
        if (obj != null)
        {
            obj.transform.position = position;
            Utils.Instance.ChangeLayerTo(obj, "Interactable");
            obj.SetActive(true);
        }
        else
        {
            Debug.LogWarning($"No available droppable of type {type}!");
        }
    }
    
    // Random droppable spawn
    public void SpawnDroppableAtPosition(Vector3 position)
    {
        if (globalConfig.droppables == null || globalConfig.droppables.Count == 0) return;
        List<SpawnableObjectsData> validDroppables = globalConfig.droppables
            .Where(d => GameManager.Instance.currentLevel >= d.spawnSinceAct).ToList();
        var randomData = validDroppables[Random.Range(0, validDroppables.Count)];
        SpawnDroppable(randomData.objectType, position);
    }
    
    // Legacy mapping
    public void SpawnPotionAtPosition(Vector3 position)
    {
        SpawnDroppable("Potion", position);
    }

    public GameObject GetProjectileFromPool()
    {
        GameObject projectile = null;
        if (projectileDict.Count > 0)
        {
             var data = projectileDict.Values.First(); 
             projectile = data.pool.Find(p => !p.activeInHierarchy);
             if (projectile != null) data.active.Add(projectile);
        }

        if (projectile != null)
        {
            projectile.SetActive(true);
            Utils.Instance.ChangeLayerTo(projectile, "Interactable");
            activeProjectiles.Add(projectile);
            projectile.GetComponent<Projectile>().ResetState();
            return projectile;
        }
        else
        {
            Debug.LogWarning("No available projectiles in the pool!");
            return null;
        }
    }
    
    public void ReturnProjectileToPool(GameObject projectile)
    {
        projectile.SetActive(false);
        activeProjectiles.Remove(projectile);
        ReturnObjectToPool(projectile);
    }
    
    public void RetrieveAllEnemies()
    {
        Debug.Log("Retrieving all enemies...");
        for (int i = currentSpawned.Count - 1; i >= 0; i--)
        {
            var enemy = currentSpawned[i];
            KillSpawn(enemy);
        }
    }
    
    public void RetrieveAllProjectiles()
    {
        Debug.Log("Retrieving all projectiles...");
        for (int i = activeProjectiles.Count - 1; i >= 0; i--)
        {
            var projectile = activeProjectiles[i];
            ReturnProjectileToPool(projectile);
        }
    }

    public void ChangeEnemyStatesToSeek()
    {
        Debug.Log("Changing all enemies to Seek State...");

        List<GameObject> enemies = currentSpawned.ToList(); 
        foreach(var data in enemyDict.Values)
        {
            enemies.AddRange(data.pool);
        }
        enemies = enemies.Distinct().ToList();

        foreach (GameObject enemyGO in enemies)
        {
            Enemy enemy = enemyGO.GetComponent<Enemy>();
            enemy.ChangeState(enemy.states["Seek"]);
        }
    }

    public void RetrieveDroppable(GameObject obj)
    {
        ReturnObjectToPool(obj);
    }

    public void RetrieveAllDroppables()
    {
        Debug.Log("Retrieving all droppables...");
        foreach (var data in droppableDict.Values)
        {
             for(int i = data.active.Count - 1; i >= 0; i--)
             {
                 ReturnObjectToPool(data.active[i]);
             }
        }
    }

    public void ResetState()
    {
        loopHasStarted = false;
        StopAllCoroutines();
        CleanLists();
    }

    public void CleanLists()
    {
        enemyDict.Clear();
        droppableDict.Clear();
        projectileDict.Clear();
        
        currentSpawned.Clear();
        activeProjectiles.Clear();
    }

    private void PlayerUsedPower()
    {
        currentSpawned.ForEach(enemyGO =>
        {
            Enemy enemy = enemyGO.GetComponent<Enemy>();
            enemy.ReactToPlayerPower();
        });
        activeProjectiles.ForEach(projectileGO =>
        {
            Projectile projectile = projectileGO.GetComponent<Projectile>();
            projectile.ReactToPlayerPower();
        });
    }
}
