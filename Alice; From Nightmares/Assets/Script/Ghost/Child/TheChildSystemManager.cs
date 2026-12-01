using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

public class TheChildSystemManager : MonoBehaviour
{
    [Header("Main Settings")]
    [SerializeField] private TheChild theChild;
    [SerializeField] private Transform player;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Search Settings")]
    [SerializeField] private float searchTime = 60f;

    [Header("Minigames")]
    [SerializeField] private MusicalChairsGame musicalChairs;

    [SerializeField] private NightManager nightManager;
    [SerializeField] private TagGame tagGame;
    [SerializeField] private HideAndSeekGame hideAndSeek;

    [Header("Completion")]
    [SerializeField] private UnityEvent onAllMinigamesCompleted;

    private float searchTimer;
    private bool isSearching;
    private bool isPlayingMinigame;
    private bool gameEnded;

    private int currentMinigameIndex;

    public Transform Player => player;

    private void Start()
    {

        

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);

            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player == null || theChild == null)
        {
            Debug.LogError("TheChildSystemManager: ไม่พบ Player หรือ TheChild");
            enabled = false;
            return;
        }

        if (musicalChairs == null || tagGame == null || hideAndSeek == null)
        {
            Debug.LogError("TheChildSystemManager: กำหนด Minigame ใน Inspector ให้ครบ");
            enabled = false;
            return;
        }

        Debug.Log("CHILD: Initializing");

        theChild.Initialize(this);

        Debug.Log("CHILD: Spawning");

        

        if (!theChild.SpawnRandomNode())
        {
            enabled = false;
            return;
        }

        Debug.Log("CHILD: Spawn successful");


        searchTimer = searchTime;
        isSearching = true;

        Debug.Log("CHILD: Search started");

        DialogueManager.Instance.ShowSubtitle("\"Let's play together. Come find me.\"",5.5f);

    }

    private void Update()
    {
        if (!isSearching || gameEnded)
            return;

        searchTimer -= Time.deltaTime;

        if (searchTimer <= 0f)
            FailGame();
    }

    public void ChildFound()
    {
        if (!isSearching || gameEnded)
            return;

        isSearching = false;
        isPlayingMinigame = true;

        Collider2D childCollider = theChild.GetComponent<Collider2D>();

        if (childCollider != null)
            childCollider.enabled = false;

        currentMinigameIndex = 0;

        BeginCurrentMinigame();
    }

    private void BeginCurrentMinigame()
    {
        if (gameEnded)
            return;

        PauseController.SetPause(false);

        switch (currentMinigameIndex)
        {
            case 0:
                musicalChairs.BeginGame(this);
                break;

            case 1:
                tagGame.BeginGame(this);
                break;

            case 2:
                hideAndSeek.BeginGame(this);
                break;

            default:
                FinishAllMinigames();
                break;
        }
    }

    public void CompleteMinigame(int minigameNumber)
    {
        if (gameEnded || !isPlayingMinigame)
            return;

        if (minigameNumber != currentMinigameIndex + 1)
            return;

        currentMinigameIndex++;

        PauseController.SetPause(false);

        BeginCurrentMinigame();
    }

    private void FinishAllMinigames()
    {
        isPlayingMinigame = false;
        PauseController.SetPause(false);

        onAllMinigamesCompleted?.Invoke();

        Debug.Log("The Child: จบ Minigame ทั้งหมดแล้ว");
    }

    public void FailGame()
    {

        if (gameEnded) return;

        gameEnded = true;
        isSearching = false;
        isPlayingMinigame = false;

        StopAllCoroutines();

        nightManager.GameOver();



    }

    public void TeleportPlayerToRandomNode(Node[] spawnNodes, Action<bool> onComplete)
    {
        if (spawnNodes == null || spawnNodes.Length == 0 || player == null)
        {
            Debug.LogError("ไม่พบ Player หรือ Spawn Node");
            onComplete?.Invoke(false);
            return;
        }

        Node[] availableNodes = Array.FindAll(
            spawnNodes,
            node => node != null
        );

        if (availableNodes.Length == 0)
        {
            Debug.LogError("ไม่มี Spawn Node ที่ใช้งานได้");
            onComplete?.Invoke(false);
            return;
        }

        StartCoroutine(TeleportPlayerRoutine(availableNodes, onComplete));
    }

    private IEnumerator TeleportPlayerRoutine(
    Node[] spawnNodes,
    Action<bool> onComplete)
    {
        PauseController.SetPause(true);

        yield return null;

        Node targetNode = spawnNodes[
            Random.Range(0, spawnNodes.Length)
        ];

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        player.position = targetNode.transform.position;

        Physics2D.SyncTransforms();

        yield return new WaitForSecondsRealtime(0.5f);
        yield return new WaitForFixedUpdate();

        PauseController.SetPause(false);

        onComplete?.Invoke(true);
    }


}