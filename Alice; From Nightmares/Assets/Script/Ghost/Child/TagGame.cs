using UnityEngine.SceneManagement;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

public class TagGame : MonoBehaviour



{

    [Header("Ghost Sound")]
    [SerializeField] private AudioSource giggleSource;
    [SerializeField] private float giggleInterval = 3f;

    private float giggleTimer;

    public enum TagState
    {
        Countdown,
        GhostChasesPlayer,
        PlayerChasesGhost,
        Finished
    }
    [Header("Scene Settings")]
    public string mainMenuSceneName = "MainMenu";
    [Header("Player")]
    public string playerTag = "Player";
    public Transform player;

    [Header("Spawn Settings")]
    public Node[] playgroundPlayerSpawnNodes;
    public Node[] ghostSpawnNodes;

    [Header("Countdown")]
    public float countdownTime = 3f;

    [Header("Game Time")]
    public float surviveTime = 30f;
    public float hunterTimeLimit = 30f;

    private TheChildSystemManager manager;
    private TagGhost ghostAI;

    private TagState currentState;
    private Node ghostSpawnNode;

    private float phaseTimer;

    private bool isRunning;
    private bool isEnding;

    private void Awake()
    {
        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag(playerTag);

            if (playerObject != null)
                player = playerObject.transform;
        }

        ghostAI = GetComponent<TagGhost>();

        Wanderer oldAI = GetComponent<Wanderer>();

        if (oldAI != null)
            oldAI.enabled = false;

        if (ghostAI != null)
            ghostAI.StopAI();

        currentState = TagState.Finished;
        isRunning = false;
        isEnding = false;
    }

    public void BeginGame(TheChildSystemManager systemManager)
    {
        manager = systemManager;

        if (manager == null ||
            player == null ||
            Astarmanager.instance == null ||
            ghostAI == null)
        {
            Debug.LogError("TagGame: ตรวจสอบ Manager, Player, Astarmanager และ TagGhost");
            manager?.FailGame();
            return;
        }

        ghostSpawnNode = GetRandomNode(ghostSpawnNodes);

        if (ghostSpawnNode == null)
        {
            Debug.LogError("TagGame: ไม่ได้กำหนด Ghost Spawn Nodes");
            manager.FailGame();
            return;
        }

        isRunning = false;
        isEnding = false;
        currentState = TagState.Countdown;

        ghostAI.StopAI();

        manager.TeleportPlayerToRandomNode(
            playgroundPlayerSpawnNodes,
            success =>
            {
                if (!success)
                {
                    manager.FailGame();
                    return;
                }

                StartCoroutine(StartCountdown());
            }
        );
    }

    private IEnumerator StartCountdown()
    {
        currentState = TagState.Countdown;

        ghostAI.Initialize(player, ghostSpawnNode);

        float timer = countdownTime;

        while (timer > 0f)
        {
            if (PauseController.IsGamePaused)
            {
                yield return null;
                continue;
            }

            timer -= Time.deltaTime;
            yield return null;
        }

        StartChasePhase();
    }

    private void StartChasePhase()
    {
        if (ghostAI == null || ghostSpawnNode == null)
            return;

        ghostAI.Initialize(player, ghostSpawnNode);
        ghostAI.StartChasing();

        currentState = TagState.GhostChasesPlayer;
        phaseTimer = surviveTime;
        isRunning = true;

        DialogueManager.Instance.ShowSubtitle("\"I will catch you. Run.\"",5.5f);
    }

    private void Update()
    {
        if (!isRunning ||
            isEnding ||
            PauseController.IsGamePaused)
            return;

        phaseTimer -= Time.deltaTime;

        switch (currentState)
        {
            case TagState.GhostChasesPlayer:

                if (phaseTimer <= 0f)
                    StartPlayerChasePhase();

                break;

            case TagState.PlayerChasesGhost:

                giggleTimer -= Time.deltaTime;

                if (giggleTimer <= 0f)
                {
                    if (giggleSource != null)
                        giggleSource.Play();

                    giggleTimer = giggleInterval;
                }

                if (phaseTimer <= 0f)
                    FinishGame(false);

                break;
        }
    }

    private void StartPlayerChasePhase()
    {

        if (ghostAI == null)
            return;

        currentState = TagState.PlayerChasesGhost;
        phaseTimer = hunterTimeLimit;

        giggleTimer = 0f;

        ghostAI.StartFleeing();

        DialogueManager.Instance.ShowSubtitle("\"Now Catch me.\"", 5.5f);




    }

    private Node GetRandomNode(Node[] nodes)
    {
        if (nodes == null || nodes.Length == 0)
            return null;

        int validCount = 0;

        foreach (Node node in nodes)
        {
            if (node != null)
                validCount++;
        }

        if (validCount == 0)
            return null;

        int selectedIndex = Random.Range(0, validCount);

        foreach (Node node in nodes)
        {
            if (node == null)
                continue;

            if (selectedIndex == 0)
                return node;

            selectedIndex--;
        }

        return null;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        CheckPlayerContact(collision.gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckPlayerContact(other.gameObject);
    }

    private void CheckPlayerContact(GameObject other)
    {
        if (!isRunning || isEnding || other == null)
            return;

        if (!IsPlayerObject(other.transform))
            return;

        if (currentState == TagState.GhostChasesPlayer)
        {
            FinishGame(false);
        }
        else if (currentState == TagState.PlayerChasesGhost)
        {
            CompleteGame();
        }
    }

    private bool IsPlayerObject(Transform target)
    {
        Transform current = target;

        while (current != null)
        {
            if (current.CompareTag(playerTag))
                return true;

            current = current.parent;
        }

        return false;
    }

    private void CompleteGame()
    {
        if (isEnding)
            return;

        isEnding = true;
        isRunning = false;
        currentState = TagState.Finished;

        if (ghostAI != null)
            ghostAI.StopAI();

        StartCoroutine(CompleteGameRoutine());
    }

    private IEnumerator CompleteGameRoutine()
{
    // 1. Fade หน้าจอเป็นสีดำ
    if (ScreenFader.instance != null)
    {
        Task fadeTask = ScreenFader.instance.FadeOut();

        while (!fadeTask.IsCompleted)
            yield return null;

        if (fadeTask.IsFaulted)
        {
            Debug.LogException(fadeTask.Exception);
            yield break;
        }
    }

    // 2. เริ่มมินิเกมถัดไปขณะที่หน้าจอยังดำ
    if (manager != null)
        manager.CompleteMinigame(2);

    // 3. Fade หน้าจอกลับมา
    if (ScreenFader.instance != null)
    {
        Task fadeTask = ScreenFader.instance.FadeIn();

        while (!fadeTask.IsCompleted)
            yield return null;

        if (fadeTask.IsFaulted)
            Debug.LogException(fadeTask.Exception);
    }
}

    private void FinishGame(bool playerWon)
    {
        if (!isRunning || isEnding)
            return;

        if (playerWon)
        {
            CompleteGame();
            return;
        }

        isRunning = false;
        isEnding = true;
        currentState = TagState.Finished;

        if (ghostAI != null)
            ghostAI.StopAI();

        manager?.FailGame();
    }

    private void OnDisable()
    {
        if (ghostAI != null)
            ghostAI.StopAI();
    }
    private void ReturnToMainMenu()
{
    if (isEnding)
        return;

    isEnding = true;
    isRunning = false;
    currentState = TagState.Finished;

    if (ghostAI != null)
        ghostAI.StopAI();

    StartCoroutine(ReturnToMainMenuRoutine());
}

    private IEnumerator ReturnToMainMenuRoutine()
{
    // Fade หน้าจอเป็นสีดำ
    if (ScreenFader.instance != null)
    {
        Task fadeTask = ScreenFader.instance.FadeOut();

        while (!fadeTask.IsCompleted)
            yield return null;

        if (fadeTask.IsFaulted)
            Debug.LogException(fadeTask.Exception);
    }

    // กลับไปหน้า Main Menu
    SceneManager.LoadScene(mainMenuSceneName);
}
}
