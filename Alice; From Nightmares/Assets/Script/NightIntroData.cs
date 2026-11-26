using UnityEngine;


[System.Serializable]

public class AliceDiary
{

    [TextArea(3, 10)]

    public string textIntro;

    public Sprite diaryCg;

}

[CreateAssetMenu(

        fileName = "NightIntro",

        menuName = "AliceNightIntro"

        )]
public class NightIntroData : ScriptableObject
{

    public int nightNumber = 1;
    public int cybleNumber = 1;

    public AliceDiary[] entries;

    public Dialogue dialogue = new Dialogue(); 

}
