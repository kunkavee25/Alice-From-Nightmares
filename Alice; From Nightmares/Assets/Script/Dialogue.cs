using SmallHedge.SoundManager;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[System.Serializable]

public class DialogueCharacter
{
    public string name;
    public Sprite icon;

}


[System.Serializable]

public class DialogueLines
{

    public DialogueCharacter character;
    [TextArea(3, 10)]
    public string line;

    public SoundType sfx;

}

[System.Serializable]

public class Dialogue
{

    public bool isFloatingDialogue;

    public List<DialogueLines> dialologueLines = new List<DialogueLines>();

    public UnityEvent onDialogueFinished;

}

public class DialogueMaker : MonoBehaviour
{
    
    void Start()
    {
        
    }

    
    void Update()
    {
        
    }
}
