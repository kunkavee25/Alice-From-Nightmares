using UnityEngine;

[CreateAssetMenu(menuName = "Night Config")]


[System.Serializable]
public class GhostSpawnConfig
{
    public GameObject ghostPrefab;
    public float spawnDelay;

    public float PainterDelay;
}

public class NightConfig : ScriptableObject
{
    public int nightNumber;
    public float duration = 300f;
    public int nightCycle;
    public GameObject[] activeGhosts;
    public bool isBossNight;

    public GhostSpawnConfig[] ghosts;

    [Header("Special Ghosts")]
    public bool enablePainter;
    public bool enableDoll;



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
