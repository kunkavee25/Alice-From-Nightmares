using UnityEngine;

[CreateAssetMenu(menuName = "Night Config")]
public class NightConfig : ScriptableObject
{
    public int nightNumber;
    public float duration = 300f;
    public int nightCycle;
    public GameObject[] activeGhosts;
    public bool isBossNight;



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
