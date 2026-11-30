using UnityEngine;
using UnityEngine.UI;
using TMPro;

using System.Collections.Generic;
using System;
using System.Collections;
using UnityEngine.InputSystem;
using SmallHedge.SoundManager;

public class DialogueManager : MonoBehaviour
{

    [Header("Auto Subtitle")]
    [SerializeField] private GameObject subtitlePanel;
    [SerializeField] private TMP_Text subtitleText;

    private Coroutine subtitleRoutine;

    public static DialogueManager Instance;

    public Image characterIcon;
    public TextMeshProUGUI characterName;
    public TextMeshProUGUI dialoguesArea;
    public TextMeshProUGUI floatingDialogueArea;

    private Queue<DialogueLines> lines;

    public CanvasGroup DialoguePanel;

    public Image Portrait;

    private bool canAdvanceDialogue;

    public bool isDialoguesActive = false;
    public float typingSpeed = 0.3f;

    public bool isFloatDialogue = false;

    private Dialogue currentDialogue;

    private System.Action onFinished;

    //public Animator animator;

    void Awake()
    {
        
        if (Instance == null)
        {

            Instance = this;

        }
        else
        {
            Destroy(gameObject);

        }

        lines = new Queue<DialogueLines>();


    }

    public void StartDialogue(Dialogue dialogue , System.Action onComplete = null)
    {

        Debug.Log("Start Dialogue");
        Debug.Log($"Starting dialogue on {gameObject.name}, ID: {GetEntityId()}");

        Debug.LogWarning(
        $"StartDialogue called with {dialogue.dialologueLines.Count} lines\n" +
            System.Environment.StackTrace
         );

        onFinished = onComplete;
        

        currentDialogue = dialogue;
        isFloatDialogue = dialogue.isFloatingDialogue;

        isDialoguesActive = true;

        Debug.Log($"START: ID={GetEntityId()}, Active={isDialoguesActive}");

        canAdvanceDialogue = false;


        dialoguesArea.gameObject.SetActive(!isFloatDialogue);
        floatingDialogueArea.gameObject.SetActive(isFloatDialogue);


        DialoguePanel.alpha = 1;

        ApplyDialogueModeUI();

        PauseController.SetPause(true);

        lines.Clear();



        foreach (DialogueLines dialogueline in dialogue.dialologueLines)
        {

            lines.Enqueue(dialogueline);
        }

        

        Debug.Log("Queue after enqueue = " + lines.Count);

        Debug.Log($"START: ID={GetEntityId()}, " +
          $"Active={isDialoguesActive}, " +
          $"Queue={lines.Count}");


        DisplayNextDialogueLines();

        StartCoroutine(EnableDialogueInput());


    }

    public void onInteract(InputAction.CallbackContext context)
    {

        Debug.Log("E pressed");

        if (!context.performed) return;

        if (!isDialoguesActive) return;

        if (!canAdvanceDialogue) return;

        
        DisplayNextDialogueLines();

        
    }

    public void OnAdvanceDialogue(InputAction.CallbackContext context)
    {
        Debug.Log($"Dialogue input: {context.phase}");
        

        if (!context.performed) return;

        Debug.Log($"INPUT: ID={GetEntityId()}, " +
              $"Active={isDialoguesActive}, " +
              $"CanAdvance={canAdvanceDialogue}, " +
              $"Queue={lines.Count}");

        Debug.Log($"Active: {isDialoguesActive}");
        Debug.Log($"Can advance: {canAdvanceDialogue}");

        if (!isDialoguesActive) return;
        if (!canAdvanceDialogue) return;

        DisplayNextDialogueLines();
    }

    public void DisplayNextDialogueLines()
    {
        Debug.Log("Queue before dequeue = " + lines.Count);

        if (lines.Count == 0)
        {

            EndDialogue();

            return;


        }

        

        DialogueLines currentLine = lines.Dequeue();

        SoundManager.PlaySound(currentLine.sfx);

        UpdateCharacterUI(currentLine);

        Debug.Log("Showing: " + currentLine.line);

        

        StopAllCoroutines();

        StartCoroutine(TypeSentence(currentLine));




    }

    private void ApplyDialogueModeUI()
    {
        bool showSpeakerInfo = !isFloatDialogue;

        if (characterIcon != null)
            characterIcon.gameObject.SetActive(showSpeakerInfo);

        if (Portrait != null)
            Portrait.gameObject.SetActive(showSpeakerInfo);

        if (characterName != null)
            characterName.gameObject.SetActive(showSpeakerInfo);
    }

    public void ShowSubtitle(string text, float duration = 3f)
    {
        if (subtitleRoutine != null)
            StopCoroutine(subtitleRoutine);

        subtitleRoutine = StartCoroutine(
            SubtitleRoutine(text, duration)
        );
    }

    private IEnumerator SubtitleRoutine(string text, float duration)
    {
        subtitlePanel.SetActive(true);
        subtitleText.text = text;

        yield return new WaitForSeconds(duration);

        subtitlePanel.SetActive(false);
        subtitleRoutine = null;
    }


    private void UpdateCharacterUI(DialogueLines currentLine)
    {
        if (isFloatDialogue)
        {
            if (characterIcon != null) characterIcon.gameObject.SetActive(false);
            if (Portrait != null) Portrait.gameObject.SetActive(false);
            if (characterName != null) characterName.gameObject.SetActive(false);
            return;
        }

        if (currentLine.character.icon != null)
        {
            if (Portrait != null)
            {
                Portrait.gameObject.SetActive(true);
                Portrait.enabled = true;
                Portrait.sprite = currentLine.character.icon;
            }
        }
        else
        {
            if (Portrait != null)
                Portrait.enabled = false;
        }

        if (characterIcon != null)
        {
            characterIcon.gameObject.SetActive(true);
            characterIcon.sprite = currentLine.character.icon;
        }

        if (characterName != null)
        {
            characterName.gameObject.SetActive(true);
            characterName.text = currentLine.character.name;
        }
    }

    private TextMeshProUGUI GetActiveTextArea()
    {
        return isFloatDialogue ? floatingDialogueArea : dialoguesArea;
    }
    IEnumerator TypeSentence(DialogueLines dialogueLine)
    {

        TextMeshProUGUI targetArea = GetActiveTextArea();
        if (targetArea == null) yield break;

        targetArea.text = "";

        foreach (char letter in dialogueLine.line.ToCharArray())
        {

            targetArea.text += letter;
            yield return new WaitForSeconds(typingSpeed);

        }


    }

    IEnumerator EnableDialogueInput()
    {
        yield return null; 
        canAdvanceDialogue = true;
    }

    void EndDialogue()
    {
        Debug.Log("End Dialogue");
        Debug.Log($"END: ID={GetEntityId()}");
        DialoguePanel.alpha = 0;

        dialoguesArea.gameObject.SetActive(false);
        canAdvanceDialogue = false;
        isDialoguesActive = false;
        //PauseController.SetPause(false);
        //animator.Play("hide");


        StartCoroutine(InvokeDialogueFinishedRoutine());


    }

    private System.Collections.IEnumerator InvokeDialogueFinishedRoutine()
    {

        var finishedDialogue = currentDialogue;
        var callback = onFinished;

        onFinished = null;

        yield return null;
        currentDialogue?.onDialogueFinished?.Invoke();
        callback?.Invoke();
    }


}
