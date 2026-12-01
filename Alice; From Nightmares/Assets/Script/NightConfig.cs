using UnityEngine;
using UnityEngine.Timeline;

[CreateAssetMenu(menuName = "Night Config")]


[System.Serializable]
public class GhostSpawnConfig
{
    public GameObject ghostPrefab;
    public float spawnDelay;

    
}

public class NightConfig : ScriptableObject
{
    public int nightNumber;
    public float duration = 300f;
    public int nightCycle;
    public GameObject[] activeGhosts;
    public bool isBossNight;

    public bool enableChild;


    public int storyIndex = 0;

    public GhostSpawnConfig[] ghosts;

    [Header("Special Ghosts")]
    public bool enablePainter;


    [Header("Doll Settings")]
    public bool enableDoll;
    public int dollRequiredInteractions = 3;
    public bool dollBasementOnly;




    public float GetDuration()
    {
        return duration;

    }

    public int GetNightNumber()
    {

        return nightNumber;

    }

    public bool CheckBossNight()
    {

        return isBossNight;

    }

}
