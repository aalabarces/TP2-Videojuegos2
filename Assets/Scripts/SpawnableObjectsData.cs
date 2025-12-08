using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class SpawnableObjectsData
{
    public GameObject prefab;
    public int maxPoolSize;
    public string objectType;
    public float spawnSinceAct = 0f; // Minimum act since which this object can spawn
    public List<GameObject> pool = new List<GameObject>();
    public List<GameObject> active = new List<GameObject>();
}