using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GlobalConfig", menuName = "Game Config/Global Config", order = 1)]
public class GlobalConfig : ScriptableObject
{
    // public List<SpawnableObjectsData> spawnableObjects; // Legacy, removed
    public List<SpawnableObjectsData> enemies;
    public List<SpawnableObjectsData> droppables;
    public List<SpawnableObjectsData> projectiles;
    
    // Config fields
    public float spawnDelay = 5.0f;
    public float minDistanceBetweenEnemies = 2.0f;
    public float spawnOffsetFromScreen = 1.0f;
    
    // Legacy fields that might serve as defaults or be removed if handled by specific configs
    public int maxProjectiles = 20; 
    public int maxPotions = 10;
    public float droppableChance = 0.3f;
    public List<string> objectTagsThatDontCollideWithProjectiles;
}