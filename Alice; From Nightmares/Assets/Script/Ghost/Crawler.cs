using UnityEngine;

public class Crawler : NPC_Controller
{

    [Header("Audio")]
    [SerializeField] private AudioSource crawlerSource;
    [SerializeField] private AudioClip spawnSound;
    [SerializeField] private AudioClip returnSound;

    [Header("Follow Player")]
    public Vector3 followOffset;

    [Header("Timing")]
    public float waitBeforeSpawn = 20f;
    public float chaseDelay = 2f;
    public float patrolDuration = 5f;

    [Header("Spawn Distance From Player")]
    public float minimumSpawnDistance = 3f;
    public float maximumSpawnDistance = 7f;

    private bool isAttached = true;
    private bool isWaitingToChase;
    private bool isPatrolling;
    private float waitTimer;
    private float chaseDelayTimer;
    private float patrolTimer;

    private SpriteRenderer[] visualRenderers;
    private Collider2D[] npcColliders;
    private Rigidbody2D npcRigidbody;

    [Header("Footstep Audio")]
    [SerializeField] private AudioSource walkingSource;

    private Vector3 lastPosition;


    protected override bool CanDetectPlayer => !isAttached && !isWaitingToChase;

    protected override void Start()
    {
        alwaysChase = false;
        showFOV = false;

        if (player == null || Astarmanager.instance == null)
        {
            Debug.LogError("กำหนด Player และ Astarmanager");
            enabled = false;
            return;
        }

        Node playerNode = Astarmanager.instance.GetNearestNode(player.position);
        if (playerNode != null)
        {
            nodeSet = playerNode.nodeSet;
            currentNode = Astarmanager.instance.GetNearestNodeInSet(nodeSet, player.position);
        }
        if (crawlerSource == walkingSource)
        {
            Debug.LogError("Crawler audio sources are the same!");
        }

        base.Start();
        if (!enabled)
            return;

        visualRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        npcColliders = GetComponentsInChildren<Collider2D>(true);
        npcRigidbody = GetComponent<Rigidbody2D>();

        AttachToPlayer();
    }

    private void LateUpdate()
    {
        UpdateWalkingSound();
    }


    protected override void Update()
    {
        UpdateCrawlerVisibility();

        if (player == null)
            return;
        if (player == null)
            return;

        if (isAttached)
        {
            transform.position = player.position + followOffset;

            if (IsPlayerHidden)
                return;

            waitTimer += Time.deltaTime;

            if (waitTimer >= waitBeforeSpawn)
                TrySpawn();

            return;
        }

        if (IsPlayerHidden)
            return;

        if (isWaitingToChase)
        {
            chaseDelayTimer += Time.deltaTime;

            if (chaseDelayTimer >= chaseDelay)
            {
                isWaitingToChase = false;
                alwaysChase = false;
                EnterChaseAfterDelay();
            }

            return;
        }

        base.Update();

        if (!isPatrolling)
        {
            if (CurrentState != AIState.Chase)
            {
                StartTemporaryPatrol();
                isPatrolling = true;
                patrolTimer = 0f;
            }

            return;
        }

        if (CurrentState == AIState.Chase)
        {
            isPatrolling = false;
            patrolTimer = 0f;
            return;
        }

        if (CurrentState != AIState.Patrol)
        {
            StartTemporaryPatrol();
            patrolTimer = 0f;
            return;
        }

        patrolTimer += Time.deltaTime;

        if (patrolTimer >= patrolDuration)
            ReturnToPlayer();
    }

    private void TrySpawn()
    {
        Node playerNode = Astarmanager.instance.GetNearestNode(player.position);
        if (playerNode == null)
            return;

        float minDistance = Mathf.Max(0f, minimumSpawnDistance);
        float maxDistance = Mathf.Max(minDistance, maximumSpawnDistance);

        Node spawnNode = Astarmanager.instance.GetNearestNodeInSet(
            playerNode.nodeSet,
            player.position,
            minDistance,
            maxDistance
        );

        if (spawnNode == null)
        {
            waitTimer = Mathf.Max(0f, waitBeforeSpawn - 1f);
            return;
        }

        isAttached = false;
        isWaitingToChase = true;
        chaseDelayTimer = 0f;
        SetAttachedVisuals(false);

        if (!StartTemporaryPatrolAt(spawnNode))
        {
            AttachToPlayer();
            return;
        }

        isWaitingToChase = true;

        crawlerSource.PlayOneShot(spawnSound);

        Debug.Log("Crawler ลงมาและกำลังรอก่อน Chase");
    }

    private void EnterChaseAfterDelay()
    {
        alwaysChase = false;
        if (!StartTemporaryChaseAt(currentNode, false))
        {
            AttachToPlayer();
            return;
        }

        isPatrolling = false;
        patrolTimer = 0f;
        Debug.Log("Crawler เริ่ม Chase");
    }


    private float stopSoundGraceTimer;
    private const float StopSoundGraceDuration = 0.1f;

    private void UpdateWalkingSound()
    {
        float distance = Vector2.Distance(
            transform.position, lastPosition
        );

        bool isMoving = distance > 0.001f;

        bool shouldPlay = isMoving &&
                          !isAttached &&
                          !isWaitingToChase &&
                          !PauseController.IsGamePaused;

        

        if (shouldPlay)
        {
            if (!walkingSource.isPlaying)
                walkingSource.Play();
        }
        else
        {
            if (walkingSource.isPlaying)
                walkingSource.Stop();
        }

        lastPosition = transform.position;
    }





    private void ReturnToPlayer()
    {
        StopTemporaryChase();
        AttachToPlayer();

        crawlerSource.PlayOneShot(returnSound);

        Debug.Log("Crawler กลับไปเกาะ Player");
    }

    private void AttachToPlayer()
    {
        isAttached = true;
        isWaitingToChase = false;
        isPatrolling = false;

        waitTimer = 0f;
        chaseDelayTimer = 0f;
        patrolTimer = 0f;
        alwaysChase = false;

        transform.position = player.position + followOffset;
        SetAttachedVisuals(true);
    }

    private void SetAttachedVisuals(bool attached)
    {
        if (visualRenderers != null)
        {
            foreach (SpriteRenderer renderer in visualRenderers)
            {
                if (renderer != null)
                    renderer.enabled = !attached;
            }
        }

        if (npcColliders != null)
        {
            foreach (Collider2D col in npcColliders)
            {
                if (col != null)
                    col.enabled = !attached;
            }
        }

        if (npcRigidbody != null)
            npcRigidbody.simulated = !attached;
    }

    public override void SetPlayerHidden(
        HidingSpot hidingSpot,
        bool hidden,
        bool wasSeenWhenHiding,
        Node lastKnownNode)
    {
        base.SetPlayerHidden(hidingSpot, hidden, false, lastKnownNode);
    }
    private void UpdateCrawlerVisibility()
    {
    bool canSeeCrawler = !isAttached &&
                         spiritEye != null &&
                         spiritEye.isLeftEye;

    if (visualRenderers == null)
        return;

    foreach (SpriteRenderer renderer in visualRenderers)
    {
        if (renderer != null)
            renderer.enabled = canSeeCrawler;
    }
}
}


