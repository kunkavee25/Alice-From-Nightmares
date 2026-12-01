
using System.Collections;
using UnityEngine;

public class HideAndSeekGame : MonoBehaviour
{
    public enum HideSeekState
    {
        Preparing,
        Escaping,
        Searching,
        Chasing,
        Finished
    }

    [Header("Player")]
    public string playerTag = "Player";
    public Transform player;
    public PlayerMovement playerMovementScript;

    [Header("Player Spawn Nodes")]
    public Node[] housePlayerSpawnNodes;

    [Header("Ghost Spawn Nodes")]
    public Node[] ghostSpawnNodes;
    public Node[] ghostHideNodes;

    [Header("Round Settings")]
    [Min(1)] public int totalRounds = 4;

    [Header("Timing")]
    public float ghostHidingTime = 10f;
    public float searchTime = 60f;
    public float startDelayAfterTeleport = 1f;

    private TheChildSystemManager manager;

    private NPC_Controller ghostAI;
    private Rigidbody2D ghostRb;
    private Collider2D ghostCollider;
    private SpriteRenderer[] ghostRenderers;

    private HideSeekState currentState = HideSeekState.Finished;

    private Node currentGhostSpawnNode;

    private int currentRound;
    private float phaseTimer;

    private bool isRunning;
    private bool isEnding;
    private bool isGhostHiding;

    private void Awake()
    {
        ghostAI = GetComponent<NPC_Controller>();
        ghostRb = GetComponent<Rigidbody2D>();
        ghostCollider = GetComponent<Collider2D>();

        // ค้นหา SpriteRenderer ทั้งตัวหลักและ Child
        ghostRenderers = GetComponentsInChildren<SpriteRenderer>(true);

        StopGhostAI();

        // เริ่มต้นให้มองเห็นผี
        SetGhostVisible(true);
    }

    // ==========================================
    // Begin Game
    // ==========================================

    public void BeginGame(TheChildSystemManager systemManager)
    {
        manager = systemManager;

        if (manager == null || Astarmanager.instance == null)
        {
            Debug.LogError("HideAndSeekGame: ไม่พบ SystemManager หรือ Astarmanager");
            return;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);

            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player == null || ghostAI == null)
        {
            Debug.LogError("HideAndSeekGame: ไม่พบ Player หรือ NPC_Controller");
            return;
        }

        if (housePlayerSpawnNodes == null || housePlayerSpawnNodes.Length == 0 ||
            ghostHideNodes == null || ghostHideNodes.Length == 0)
        {
            Debug.LogError("HideAndSeekGame: กรุณากำหนด Spawn Nodes ให้ครบ");
            return;
        }

        if (totalRounds >= 2 &&
            (ghostSpawnNodes == null || ghostSpawnNodes.Length == 0))
        {
            Debug.LogError("HideAndSeekGame: กรุณากำหนด Ghost Spawn Nodes");
            return;
        }

        StopAllCoroutines();

        currentRound = 0;
        isRunning = false;
        isEnding = false;
        currentState = HideSeekState.Preparing;

        StopGhostAI();

        SetPlayerMovement(true);
        SetGhostVisible(true);

        if (ghostCollider != null)
            ghostCollider.enabled = true;

        StartNextRound();
    }

    // ==========================================
    // Round Management
    // ==========================================

    private void StartNextRound()
    {
        if (isEnding)
            return;

        currentRound++;

        if (currentRound > totalRounds)
        {
            FinishGame();
            return;
        }

        isRunning = false;
        currentState = HideSeekState.Preparing;

        currentGhostSpawnNode = GetRandomNode(ghostSpawnNodes);

        // รอบเลขคี่: ผีซ่อน ผู้เล่นค้นหา
        // รอบเลขคู่: ผีไล่ผู้เล่น
        isGhostHiding = currentRound % 2 == 1;

        Debug.Log("Hide And Seek: เริ่มรอบที่ " + currentRound);

        if (isGhostHiding)
            StartCoroutine(GhostHidingRoundRoutine());
        else
            StartCoroutine(GhostChasingRoundRoutine());
    }

    // ==========================================
    // Odd Round: Ghost Hides
    // ==========================================

    private IEnumerator GhostHidingRoundRoutine()
    {
        // ล็อกผู้เล่นระหว่างที่ผีกำลังไปซ่อน
        SetPlayerMovement(false);

        // ปิด AI ไม่ให้ผีไล่ผู้เล่น
        StopGhostAI();

        // ให้มองเห็นผีระหว่างเตรียมซ่อน
        SetGhostVisible(true);

        if (ghostCollider != null)
            ghostCollider.enabled = true;

        bool teleportComplete = false;
        bool teleportSuccess = false;

        manager.TeleportPlayerToRandomNode(
            housePlayerSpawnNodes,
            success =>
            {
                teleportSuccess = success;
                teleportComplete = true;
            }
        );

        while (!teleportComplete)
            yield return null;

        if (!teleportSuccess)
        {
            manager.FailGame();
            yield break;
        }

        if (startDelayAfterTeleport > 0f)
            yield return new WaitForSecondsRealtime(startDelayAfterTeleport);

        if (ghostHideNodes == null || ghostHideNodes.Length == 0)
        {
            manager.FailGame();
            yield break;
        }

        // เริ่มนับเวลาที่ผีกำลังเตรียมซ่อน
        currentState = HideSeekState.Escaping;
        phaseTimer = ghostHidingTime;
        isRunning = true;

        DialogueManager.Instance.ShowSubtitle("\"Wait. I'm going to hide.\"", 5.5f);

        Debug.Log("ผีกำลังเตรียมซ่อน ผู้เล่นยังขยับไม่ได้");
    }

    private void StartGhostHiding()
    {
        Node hideNode = GetRandomNode(ghostHideNodes);

        if (hideNode == null)
        {
            manager.FailGame();
            return;
        }

        // ปิด AI อีกครั้งเพื่อความแน่นอน
        StopGhostAI();

        // ย้ายผีไปยังจุดซ่อน
        SetGhostPosition(hideNode.transform.position);

        // แก้ไข: ให้ผู้เล่นมองเห็นผี แม้ผีจะอยู่ที่จุดซ่อน
        SetGhostVisible(true);

        // เปลี่ยนเป็นช่วงค้นหา
        currentState = HideSeekState.Searching;
        phaseTimer = searchTime;

        // ปลดล็อกผู้เล่นให้เริ่มค้นหาผี
        SetPlayerMovement(true);

        DialogueManager.Instance.ShowSubtitle("\"Now. Come find me.\"", 5.5f);

        Debug.Log("ผีซ่อนแล้ว ผู้เล่นเริ่มค้นหา");
    }

    // ==========================================
    // Even Round: Ghost Chases
    // ==========================================

    private IEnumerator GhostChasingRoundRoutine()
    {
        SetPlayerMovement(false);
        SetGhostVisible(true);

        if (ghostCollider != null)
            ghostCollider.enabled = true;

        if (currentGhostSpawnNode == null)
        {
            manager.FailGame();
            yield break;
        }

        StopGhostAI();

        bool teleportComplete = false;
        bool teleportSuccess = false;

        manager.TeleportPlayerToRandomNode(
            housePlayerSpawnNodes,
            success =>
            {
                teleportSuccess = success;
                teleportComplete = true;
            }
        );

        while (!teleportComplete)
            yield return null;

        if (!teleportSuccess)
        {
            manager.FailGame();
            yield break;
        }

        if (startDelayAfterTeleport > 0f)
            yield return new WaitForSecondsRealtime(startDelayAfterTeleport);

        CapsuleCollider2D playerCollider =
        player.GetComponentInChildren<CapsuleCollider2D>(true);

        if (playerCollider != null)
            playerCollider.enabled = true;

        Physics2D.SyncTransforms();

        SetPlayerMovement(true);

        
        ghostAI.enabled = true;
        ghostAI.player = player;

        ghostAI.StartTemporaryChaseAt(currentGhostSpawnNode, true);

        currentState = HideSeekState.Chasing;
        phaseTimer = searchTime;
        isRunning = true;

        DialogueManager.Instance.ShowSubtitle("\"I will find you. Make sure you can see me.\"", 5.5f);

        Debug.Log("ผีเริ่มไล่ผู้เล่น!");
    }

    // ==========================================
    // Update
    // ==========================================

    private void Update()
    {
        if (!isRunning || isEnding || PauseController.IsGamePaused)
            return;

        phaseTimer -= Time.deltaTime;

        if (phaseTimer > 0f)
            return;

        switch (currentState)
        {
            case HideSeekState.Escaping:
                StartGhostHiding();
                break;

            case HideSeekState.Searching:
                // ผู้เล่นค้นหาผีไม่ทันเวลา
                isRunning = false;
                manager.FailGame();
                break;

            case HideSeekState.Chasing:
                // ผู้เล่นหนีรอดจากผี
                CompleteRound();
                break;
        }
    }

    // ==========================================
    // Ghost Control
    // ==========================================

    private void StopGhostAI()
    {
        if (ghostAI != null)
            ghostAI.enabled = false;

        if (ghostRb != null)
        {
            ghostRb.linearVelocity = Vector2.zero;
            ghostRb.angularVelocity = 0f;
        }
    }

    private void SetGhostPosition(Vector3 position)
    {
        if (ghostRb != null)
        {
            ghostRb.linearVelocity = Vector2.zero;
            ghostRb.angularVelocity = 0f;
            ghostRb.position = position;
        }
        else
        {
            transform.position = position;
        }
    }

    private void SetGhostVisible(bool visible)
    {
        if (ghostRenderers == null)
            return;

        foreach (SpriteRenderer renderer in ghostRenderers)
        {
            if (renderer == null)
                continue;

            renderer.enabled = visible;

            Color color = renderer.color;
            color.a = visible ? 1f : 0f;
            renderer.color = color;
        }
    }

    // ==========================================
    // Player Control
    // ==========================================

    private void SetPlayerMovement(bool enabledState)
    {
        if (playerMovementScript != null)
            playerMovementScript.enabled = enabledState;
    }

    // ==========================================
    // Node
    // ==========================================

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

    // ==========================================
    // Player Contact
    // ==========================================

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

        if (currentState != HideSeekState.Searching &&
            currentState != HideSeekState.Chasing)
            return;

        Transform target = other.transform;

        while (target != null)
        {
            if (target.CompareTag(playerTag))
            {
                if (isGhostHiding)
                {
                    // ผู้เล่นค้นพบผี
                    CompleteRound();
                }
                else
                {
                    // ผีจับผู้เล่นได้
                    isRunning = false;
                    manager.FailGame();
                }

                return;
            }

            target = target.parent;
        }
    }

    // ==========================================
    // Round Completion
    // ==========================================

    private void CompleteRound()
    {
        if (isEnding || !isRunning)
            return;

        isRunning = false;
        currentState = HideSeekState.Preparing;

        StopGhostAI();

        SetGhostVisible(true);
        SetPlayerMovement(true);

        if (ghostCollider != null)
            ghostCollider.enabled = true;

        Debug.Log("ผ่านรอบที่ " + currentRound);

        StartNextRound();
    }

    // ==========================================
    // Finish Game
    // ==========================================

    private void FinishGame()
    {
        isRunning = false;
        isEnding = true;
        currentState = HideSeekState.Finished;

        StopGhostAI();

        SetGhostVisible(true);
        SetPlayerMovement(true);

        if (ghostCollider != null)
            ghostCollider.enabled = true;

        Debug.Log("Hide And Seek: จบครบทุก รอบ");

        manager.CompleteMinigame(3);
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        StopGhostAI();

        SetPlayerMovement(true);
    }
}
