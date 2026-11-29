using System.Collections.Generic;
using UnityEngine;

public class NPC_Controller : MonoBehaviour
{
    public enum AIState
    {
        Patrol,
        Chase,
        Search
    }

    public SpiritEye spiritEye;
    private SpriteRenderer spriteRenderer;
    [Header("Movement")]
    public Node currentNode;
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;

    [Header("Node Set")]
    public string nodeSet = "Default";

    [Header("Chase")]
    public bool alwaysChase = false;

    [Header("Field Of View")]
    public Transform player;
    public float viewDistance = 5f;

    [Range(0f, 360f)]
    public float viewAngle = 90f;

    [Header("FOV Visual")]
    public bool showFOV = true;
    public Material fovMaterial;
    public Color fovColor = new Color(1f, 1f, 0f, 0.2f);

    [Range(15, 180)]
    public int fovSegments = 90;

    public int fovSortingOrder = 5;

    public float lostPlayerTime = 5f;

    [Header("Search Rotation")]
    public float searchRotationSpeed = 180f;

    [Range(0f, 180f)]
    public float searchRotationAngle = 90f;

    [Header("Patrol Rotation")]
    public float patrolRotationSpeed = 120f;

    [Range(0f, 180f)]
    public float patrolRotationAngle = 60f;

    [Header("Patrol Settings")]
    public float patrolRetryDelay = 1.5f;
    public float patrolWaitDuration = 3f;

    [Header("Player Floor Tracking")]
    public bool followPlayerLayer = true;
    public float layerCheckInterval = 0.2f;

    [Header("Automatic Layer Change")]
    public bool enableAutomaticLayerChange = false;
    public bool useRandomLayerChangeInterval = false;
    public float layerChangeInterval = 30f;
    public float minLayerChangeInterval = 15f;
    public float maxLayerChangeInterval = 45f;
    [Header("Layer Change Delay")]
    public float chaseLayerChangeDelay = 2f;
    public float patrolLayerChangeDelay = 5f;
    private float layerTransitionDelayTimer;
    private bool isWaitingAtLayerTransition;

    private AIState currentState = AIState.Patrol;

    private List<Node> path = new List<Node>();

    private Node chaseTargetNode;
    private Node searchTargetNode;
    private Node hiddenPlayerNode;

    private HidingSpot activeHidingSpot;

    private float lostTimer;
    private float patrolRetryTimer;
    private float patrolWaitTimer;
    private float scanTravelled;

    private bool isPatrolWaiting;
    private bool isPatrolScanning;
    private bool isSearchScanning;
    protected virtual bool CanDetectPlayer => true;
    private bool isPlayerHidden;
    private bool isGoingToKickHiddenPlayer;
    public bool IsPlayerHidden => isPlayerHidden;
    public AIState CurrentState => currentState;

    private float layerCheckTimer;
    private float layerChangeTimer;
    private float nextLayerChangeTime;
    private bool pendingLayerChangeForChase;
    private Node pendingLayerChangeNode;
    private string pendingLayerSet;

    private Quaternion scanStartRotation;

    private Mesh fovMesh;
    private MeshRenderer fovRenderer;
    private Material runtimeMaterial;

    protected virtual void Start()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (Astarmanager.instance == null)
        {
            Debug.LogError("no Astarmanager");
            enabled = false;
            return;
        }

        if (currentNode == null || currentNode.nodeSet != nodeSet)
            currentNode = GetNearestNode(transform.position);

        if (currentNode == null)
        {
            Debug.LogError("no npcnode");
            enabled = false;
            return;
        }

        CreateFOVVisual();
        ChoosePatrolPath();
        ResetLayerChangeTimer();
    }

    protected virtual void Update()
    {    
        if (spiritEye != null && spriteRenderer != null)
    {
        Color color = spriteRenderer.color;
        color.a = spiritEye.isLeftEye ? 1f : 0f;
        spriteRenderer.color = color;
    }
        if (Astarmanager.instance == null)
            return;

        if (player == null && currentState != AIState.Patrol && !alwaysChase)
            EnterPatrol();

        UpdateFOVVisual();
        if (isWaitingAtLayerTransition)
        {
            UpdateLayerChangeDelay();
            return;
        }

        
        if (!isPlayerHidden && player != null && CanDetectPlayer)
        {
            if (alwaysChase)
            {
                if (currentState != AIState.Chase)
                    EnterChase();

                lostTimer = 0f;
            }
            else
            {
                bool canSeePlayer = CanSeePlayerNow();

                if (canSeePlayer)
                {
                    if (currentState != AIState.Chase)
                        EnterChase();

                    lostTimer = 0f;
                }
                else if (currentState == AIState.Chase)
                {
                    lostTimer += Time.deltaTime;

                    if (lostTimer >= lostPlayerTime)
                        EnterSearch();
                }
            }
        }

        switch (currentState)
        {
            case AIState.Patrol:
                UpdatePatrol();
                break;

            case AIState.Chase:
                UpdateChase();
                break;

            case AIState.Search:
                UpdateSearch();
                break;
        }

        UpdateAutomaticLayerChange();
    }

    public bool CanSeePlayerNow()
    {
        if (player == null || isPlayerHidden)
            return false;

        return IsPlayerInsideViewCone() && HasLineOfSight();
    }

    
    
private bool TryFollowPlayerLayer()
{
    if (pendingLayerChangeNode != null)
        return true;

    layerCheckTimer += Time.deltaTime;

    if (layerCheckTimer < layerCheckInterval)
        return false;

    layerCheckTimer = 0f;

    Node playerNode = Astarmanager.instance.GetNearestNode(player.position);

    if (playerNode == null || playerNode.nodeSet == nodeSet)
        return false;

    Node startNode = currentNode != null
        ? currentNode
        : GetNearestNode(transform.position);

    if (startNode == null)
        return false;

    Node transitionNode = null;
    List<Node> bestPath = null;

    foreach (Node node in Astarmanager.instance.GetAllNodes())
    {
        if (node == null ||
            node.nodeSet != nodeSet ||
            !node.isStartNode ||
            node.layerExitNodes == null)
            continue;

        bool connectsToPlayerLayer = false;

        foreach (Node exitNode in node.layerExitNodes)
        {
            if (exitNode != null &&
                exitNode.nodeSet == playerNode.nodeSet)
            {
                connectsToPlayerLayer = true;
                break;
            }
        }

        if (!connectsToPlayerLayer)
            continue;

        List<Node> candidatePath =
            Astarmanager.instance.GeneratePath(startNode, node);

        if (candidatePath == null)
            continue;

        if (bestPath == null || candidatePath.Count < bestPath.Count)
        {
            bestPath = candidatePath;
            transitionNode = node;
        }
    }

    if (transitionNode == null)
        return false;

    pendingLayerChangeNode = transitionNode;
    pendingLayerSet = playerNode.nodeSet;
    pendingLayerChangeForChase = true;
    path = bestPath;

    if (path.Count == 0)
        BeginLayerChangeDelay();

    return true;
}



    private void ResetLayerChangeTimer()
    {
        layerChangeTimer = 0f;
        nextLayerChangeTime = useRandomLayerChangeInterval
            ? Random.Range(
                Mathf.Min(minLayerChangeInterval, maxLayerChangeInterval),
                Mathf.Max(minLayerChangeInterval, maxLayerChangeInterval))
            : Mathf.Max(0.1f, layerChangeInterval);
    }

    private void UpdateAutomaticLayerChange()
    {
        if (!enableAutomaticLayerChange || currentState != AIState.Patrol ||
            isPlayerHidden || pendingLayerChangeNode != null)
            return;

        layerChangeTimer += Time.deltaTime;
        if (layerChangeTimer < nextLayerChangeTime)
            return;

        Node[] nodes = Astarmanager.instance.GetAllNodes();
        List<Node> transitionNodes = new List<Node>();

        foreach (Node node in nodes)
        {
            if (node == null || node.nodeSet != nodeSet ||
                node.layerExitNodes == null || node.layerExitNodes.Length == 0)
                continue;

            transitionNodes.Add(node);
        }

        if (transitionNodes.Count == 0)
        {
            ResetLayerChangeTimer();
            return;
        }

        Node target = transitionNodes[Random.Range(0, transitionNodes.Count)];
        pendingLayerChangeNode = target;
        pendingLayerSet = null;
        pendingLayerChangeForChase = false;
        path.Clear();

        if (!SetPathToNode(target))
        {
            pendingLayerChangeNode = null;
            ResetLayerChangeTimer();
            return;
        }

        if (path.Count == 0)
            BeginLayerChangeDelay();

        Debug.Log("NPC กำลังไปยังจุดเปลี่ยนชั้น: " + target.name);
    }

    
    
private void CompleteAutomaticLayerChange(Node transitionNode)
{
    if (transitionNode == null || transitionNode.layerExitNodes == null)
    {
        pendingLayerChangeNode = null;
        pendingLayerSet = null;
        pendingLayerChangeForChase = false;
        ResetLayerChangeTimer();
        return;
    }

    bool wasChaseTransition = pendingLayerChangeForChase;
    string destinationSet = pendingLayerSet;

    List<Node> destinations = new List<Node>();

    foreach (Node destination in transitionNode.layerExitNodes)
    {
        if (destination == null || destination.nodeSet == nodeSet)
            continue;

        if (!string.IsNullOrEmpty(destinationSet) &&
            destination.nodeSet != destinationSet)
            continue;

        destinations.Add(destination);
    }

    pendingLayerChangeNode = null;
    pendingLayerSet = null;
    pendingLayerChangeForChase = false;

    ResetLayerChangeTimer();

    if (destinations.Count == 0)
    {
        Debug.LogWarning(
            "ไม่พบ Node จุดเปลี่ยนชั้น: " + transitionNode.name
        );
        return;
    }

    Node destinationNode;

    if (wasChaseTransition)
    {
        if (player == null)
            return;

        destinationNode = null;
        float shortestDistance = Mathf.Infinity;

        foreach (Node destination in destinations)
        {
            float distance = Vector2.Distance(
                destination.transform.position,
                player.position
            );

            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                destinationNode = destination;
            }
        }

        if (destinationNode == null)
            return;
    }
    else
    {
        destinationNode = destinations[Random.Range(0, destinations.Count)];
    }

    nodeSet = destinationNode.nodeSet;
    TeleportTransform(destinationNode.transform.position);

    currentNode = destinationNode;
    path.Clear();
    chaseTargetNode = null;
    searchTargetNode = null;

    if (wasChaseTransition)
        EnterChase();
    else
        EnterPatrol();

    Debug.Log("NPC เปลี่ยนชั้นไป: " + nodeSet);
}



    public Node GetNearestNode(Vector3 position)
    {
        if (Astarmanager.instance == null)
            return null;

        Node[] nodes = Astarmanager.instance.GetAllNodes();

        Node nearestNode = null;
        float shortestDistance = Mathf.Infinity;

        foreach (Node node in nodes)
        {
            if (node == null || node.nodeSet != nodeSet)
                continue;

            float distance = Vector2.Distance(
                position,
                node.transform.position
            );

            if (distance >= shortestDistance)
                continue;

            shortestDistance = distance;
            nearestNode = node;
        }

        return nearestNode;
    }

    public bool ChangeNodeSet(string newSet, float searchRadius)
    {
        if (string.IsNullOrWhiteSpace(newSet) ||
            Astarmanager.instance == null ||
            isPlayerHidden ||
            isGoingToKickHiddenPlayer)
            return false;

        Node startNode = Astarmanager.instance.GetNearestStartNode(
            newSet,
            transform.position,
            searchRadius
        );

        if (startNode == null)
            return false;

        nodeSet = newSet;

        Rigidbody2D rb = GetComponent<Rigidbody2D>();

        if (rb != null)
            rb.position = startNode.transform.position;
        else
            transform.position = startNode.transform.position;

        currentNode = startNode;

        if (alwaysChase || currentState == AIState.Chase)
            EnterChase();
        else if (currentState == AIState.Patrol)
            EnterPatrol();
        else
            EnterSearch();

        return true;
    }

    public bool TeleportToNode(Node targetNode)
    {
        if (targetNode == null ||
        targetNode.nodeSet != nodeSet ||
        isPlayerHidden ||
        isGoingToKickHiddenPlayer)
            return false;

        
        pendingLayerChangeNode = null;
        pendingLayerSet = null;
        pendingLayerChangeForChase = false;
        isWaitingAtLayerTransition = false;
        layerTransitionDelayTimer = 0f;

        TeleportTransform(targetNode.transform.position);

        currentNode = targetNode;
        path.Clear();
        chaseTargetNode = null;

        EnterChase();

        return true;
    }

    public bool StartTemporaryPatrolAt(Node spawnNode)
    {
    if (spawnNode == null || IsPlayerHidden)
        return false;

    nodeSet = spawnNode.nodeSet;
    TeleportTransform(spawnNode.transform.position);

    currentNode = spawnNode;
    path.Clear();
    chaseTargetNode = null;

    alwaysChase = false;
    EnterPatrol();

    return true;
    }
    
    public void StartTemporaryPatrol()
    {
    alwaysChase = false;

    path.Clear();
    chaseTargetNode = null;

    EnterPatrol();
    }
    public bool StartTemporaryChaseAt(Node spawnNode, bool forceChase = true)
    {
        if (spawnNode == null || isPlayerHidden || isGoingToKickHiddenPlayer)
            return false;

        pendingLayerChangeForChase = false;
        isWaitingAtLayerTransition = false;
        layerTransitionDelayTimer = 0f;
        nodeSet = spawnNode.nodeSet;
        TeleportTransform(spawnNode.transform.position);
        currentNode = spawnNode;
        path.Clear();
        chaseTargetNode = null;
        alwaysChase = forceChase;
        pendingLayerChangeNode = null;
        pendingLayerSet = null;
        EnterChase();
        return true;
    }

    
    public void StopTemporaryChase()
    {
    alwaysChase = false;
    pendingLayerChangeNode = null;
    pendingLayerSet = null;

    pendingLayerChangeForChase = false;
    isWaitingAtLayerTransition = false;
    layerTransitionDelayTimer = 0f;

    EnterPatrol();
    }

    private void TeleportTransform(Vector3 position)
    {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
            rb.position = position;
        else
            transform.position = position;
    }

    public virtual void SetPlayerHidden(
        HidingSpot hidingSpot,
        bool hidden,
        bool wasSeenWhenHiding,
        Node lastKnownNode)
    {
        if (hidden)
{
    isPlayerHidden = true;
    activeHidingSpot = hidingSpot;
    hiddenPlayerNode = lastKnownNode;

    
    if (alwaysChase)
    {
        EnterPatrol();
        Debug.Log("Seeker: Player ซ่อนตัวแล้ว กลับไป Patrol");
        return;
    }

    if (wasSeenWhenHiding)
    {
        BeginHiddenPlayerKick();
    }
    else if (currentState == AIState.Chase)
    {
        EnterSearchAtNode(lastKnownNode);
    }

    return;
}

        isPlayerHidden = false;

        if (activeHidingSpot == hidingSpot)
            activeHidingSpot = null;

        if (isGoingToKickHiddenPlayer)
        {
            isGoingToKickHiddenPlayer = false;
            hiddenPlayerNode = null;

            EnterChase();
        }
    }

    private void BeginHiddenPlayerKick()
{
    currentState = AIState.Chase;
    isGoingToKickHiddenPlayer = true;

    isPatrolWaiting = false;
    isPatrolScanning = false;
    isSearchScanning = false;

    patrolWaitTimer = 0f;
    lostTimer = 0f;

    searchTargetNode = null;
    chaseTargetNode = null;

    ResetScan();

    if (hiddenPlayerNode == null)
    {
        Debug.LogWarning("ไม่พบ Node ตำแหน่งที่ Player ซ่อนตัว");
        isGoingToKickHiddenPlayer = false;
        return;
    }


    path.Clear();

    currentNode = GetNearestNode(transform.position);

    if (currentNode == null)
    {
        
        isGoingToKickHiddenPlayer = false;
        return;
    }

    List<Node> newPath = Astarmanager.instance.GeneratePath(
        currentNode,
        hiddenPlayerNode
    );

    if (newPath == null)
    {
        
        isGoingToKickHiddenPlayer = false;
        return;
    }

    path = newPath;

    

    if (path.Count == 0)
        CompleteHiddenPlayerKick();
}

    private void CompleteHiddenPlayerKick()
    {
        if (!isGoingToKickHiddenPlayer)
            return;

        Debug.Log("NPC เตะ Player ออกจากตู้");

        if (activeHidingSpot != null)
            activeHidingSpot.ForcePlayerOut();

        isPlayerHidden = false;
        isGoingToKickHiddenPlayer = false;

        activeHidingSpot = null;
        hiddenPlayerNode = null;

        EnterChase();
    }


    private void EnterPatrol()
    {
        currentState = AIState.Patrol;

        isPatrolWaiting = false;
        patrolWaitTimer = 0f;
        lostTimer = 0f;
        isPatrolScanning = false;
        isSearchScanning = false;

        isGoingToKickHiddenPlayer = false;

        path.Clear();
        chaseTargetNode = null;
        searchTargetNode = null;

        ResetScan();
        ChoosePatrolPath();
    }

    private void EnterChase()
    {
        currentState = AIState.Chase;

        isPatrolWaiting = false;
        patrolWaitTimer = 0f;
        lostTimer = 0f;
        isPatrolScanning = false;
        isSearchScanning = false;

        isGoingToKickHiddenPlayer = false;

        path.Clear();
        chaseTargetNode = null;
        searchTargetNode = null;

        ResetScan();

        Debug.Log("NPC ไล่ Player");
    }

    private void EnterSearch()
    {
        currentState = AIState.Search;

        path.Clear();
        chaseTargetNode = null;
        searchTargetNode = null;

        isPatrolWaiting = false;
        isPatrolScanning = false;
        isSearchScanning = false;

        ResetScan();

        Debug.Log("NPC หา Player");
    }

    private void EnterSearchAtNode(Node targetNode)
    {
        currentState = AIState.Search;

        isPatrolWaiting = false;
        isPatrolScanning = false;
        isSearchScanning = false;

        lostTimer = 0f;
        chaseTargetNode = null;
        searchTargetNode = targetNode;

        ResetScan();

        if (targetNode != null && !SetPathToNode(targetNode))
        {
            Debug.LogWarning("Search: ไม่พบเส้นทางไปยัง Node เป้าหมาย");
            path.Clear();
            searchTargetNode = null;
        }

        Debug.Log("NPC หาตำแหน่งสุดท้ายของ Player");
    }


    private void UpdatePatrol()
    {
        if (isPatrolWaiting)
        {
            patrolWaitTimer += Time.deltaTime;

            if (patrolWaitTimer >= patrolWaitDuration)
            {
                isPatrolWaiting = false;
                patrolWaitTimer = 0f;

                BeginPatrolScan();
            }

            return;
        }

        if (isPatrolScanning)
        {
            if (RotateAround(
                patrolRotationSpeed,
                patrolRotationAngle))
            {
                isPatrolScanning = false;
                ChoosePatrolPath();
            }

            return;
        }

        if (path.Count > 0)
        {
            MoveAlongPath();
            return;
        }

        patrolRetryTimer += Time.deltaTime;

        if (patrolRetryTimer >= patrolRetryDelay)
        {
            patrolRetryTimer = 0f;
            ChoosePatrolPath();
        }
    }

    private void ChoosePatrolPath()
    {
        if (currentState != AIState.Patrol)
            return;

        Node startNode = currentNode != null
            ? currentNode
            : GetNearestNode(transform.position);

        if (startNode == null)
        {
            Debug.LogWarning("ไม่พบ Node ใกล้ NPC");
            return;
        }

        currentNode = startNode;

        Node[] nodes = Astarmanager.instance.GetAllNodes();
        List<Node> availableNodes = new List<Node>();

        foreach (Node node in nodes)
        {
            if (node != null && node != startNode && node.nodeSet == nodeSet)
                availableNodes.Add(node);
        }

        
        for (int i = availableNodes.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            Node temp = availableNodes[i];
            availableNodes[i] = availableNodes[randomIndex];
            availableNodes[randomIndex] = temp;
        }

        foreach (Node targetNode in availableNodes)
        {
            List<Node> newPath = Astarmanager.instance.GeneratePath(
                startNode,
                targetNode
            );

            if (newPath == null || newPath.Count == 0)
                continue;

            path = newPath;
            patrolRetryTimer = 0f;

            Debug.Log("Patrol: เลือก Node " + targetNode.name);
            return;
        }

        path.Clear();

        
    }

    private void BeginPatrolWait()
    {
        isPatrolWaiting = true;
        patrolWaitTimer = 0f;
        isPatrolScanning = false;
    }

    private void BeginPatrolScan()
    {
        isPatrolScanning = true;
        ResetScan();
    }



    private void UpdateChase()
    {
        if (isGoingToKickHiddenPlayer)
        {
            if (path.Count > 0)
                MoveAlongPath();
            else
                CompleteHiddenPlayerKick();

            return;
        }

        if (isPlayerHidden || player == null)
            return;

        if (pendingLayerChangeNode != null)
        {
            if (path.Count > 0)
                MoveAlongPath();

            return;
        }

        if (followPlayerLayer && TryFollowPlayerLayer())
        {
            if (path.Count > 0)
                MoveAlongPath();

            return;
        }

        Node targetNode = GetNearestNode(player.position);
        if (targetNode == null)
            return;

        if (targetNode != chaseTargetNode)
            CalculateChasePath(targetNode);

        if (path.Count > 0)
            MoveAlongPath();
    }

    private void CalculateChasePath(Node targetNode)
    {
    if (targetNode == null)
        return;

    if (!SetPathToNode(targetNode))
    {
        path.Clear();

        
    }

    chaseTargetNode = targetNode;
    }


    private bool SetPathToNode(Node targetNode)
    {
        if (targetNode == null)
            return false;

        bool hasNextNode = path.Count > 0;

        Node nextNode = hasNextNode
            ? path[0]
            : currentNode;

        if (nextNode == null)
            nextNode = GetNearestNode(transform.position);

        if (nextNode == null)
            return false;

        List<Node> newPath = new List<Node>();


        if (hasNextNode)
            newPath.Add(nextNode);


        if (nextNode != targetNode)
        {
            List<Node> route = Astarmanager.instance.GeneratePath(
                nextNode,
                targetNode
            );

            if (route == null)
                return false;

            newPath.AddRange(route);
        }

        path = newPath;
        return true;
    }


    private void UpdateSearch()
    {

        if (searchTargetNode != null)
        {
            if (path.Count > 0)
            {
                MoveAlongPath();
                return;
            }

            searchTargetNode = null;
        }

        if (!isSearchScanning)
        {
            isSearchScanning = true;
            ResetScan();
        }

        if (RotateAround(
            searchRotationSpeed,
            searchRotationAngle))
        {
            Debug.Log("return to patrol");
            EnterPatrol();
        }
    }


    private bool RotateAround(float speed, float targetAngle)
    {
        float angle = Mathf.Clamp(targetAngle, 0f, 180f);

        if (angle <= 0.001f || speed <= 0f)
        {
            transform.rotation = scanStartRotation;
            return true;
        }

        float totalTravel = angle * 4f;

        scanTravelled = Mathf.Min(
            scanTravelled + speed * Time.deltaTime,
            totalTravel
        );

        float offset;

        if (scanTravelled <= angle)
        {
            offset = scanTravelled;
        }
        else if (scanTravelled <= angle * 3f)
        {
            offset = angle * 2f - scanTravelled;
        }
        else
        {
            offset = scanTravelled - totalTravel;
        }

        transform.rotation = scanStartRotation *
            Quaternion.Euler(0f, 0f, offset);

        if (scanTravelled >= totalTravel)
        {
            transform.rotation = scanStartRotation;
            return true;
        }

        return false;
    }

    private void ResetScan()
    {
        scanTravelled = 0f;
        scanStartRotation = transform.rotation;
    }


    private void MoveAlongPath()
    {
        if (path.Count == 0)
            return;

        Node target = path[0];

        if (target == null)
        {
            path.RemoveAt(0);
            return;
        }

        Vector2 currentPosition = transform.position;
        Vector2 targetPosition = target.transform.position;

        if (IsBlocked(currentPosition, targetPosition))
        {
            HandleBlockedPath();
            return;
        }

        Vector2 direction = targetPosition - currentPosition;

        if (direction.sqrMagnitude > 0.001f)
        {
            float angle = Mathf.Atan2(
                direction.y,
                direction.x
            ) * Mathf.Rad2Deg - 90f;

            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        float speed = currentState == AIState.Chase
            ? chaseSpeed
            : patrolSpeed;

        Vector2 nextPosition = Vector2.MoveTowards(
            currentPosition,
            targetPosition,
            speed * Time.deltaTime
        );

        transform.position = new Vector3(
            nextPosition.x,
            nextPosition.y,
            transform.position.z
        );

        if (Vector2.Distance(nextPosition, targetPosition) > 0.05f)
            return;

        transform.position = new Vector3(
            targetPosition.x,
            targetPosition.y,
            transform.position.z
        );

        currentNode = target;
        path.RemoveAt(0);

        if (target == pendingLayerChangeNode)
    {
         BeginLayerChangeDelay();
         return;
    }

        if (currentState == AIState.Patrol && path.Count == 0)
            BeginPatrolWait();
    }

    private void HandleBlockedPath()
    {
        path.Clear();

        currentNode = GetNearestNode(transform.position);

        if (pendingLayerChangeNode != null)
        {
            pendingLayerChangeNode = null;
            pendingLayerSet = null;
            pendingLayerChangeForChase = false;
            isWaitingAtLayerTransition = false;
            layerTransitionDelayTimer = 0f;
            layerCheckTimer = layerCheckInterval;

        }

        if (currentState == AIState.Chase)
    {
        if (isGoingToKickHiddenPlayer)
    {
        if (hiddenPlayerNode != null &&
            SetPathToNode(hiddenPlayerNode))
            return;

        Debug.LogWarning("NPC ไปตู้ไม่ได้");

        isGoingToKickHiddenPlayer = false;
        return;
    }

        chaseTargetNode = null;
    }
        else if (currentState == AIState.Patrol)
        {
            if (pendingLayerChangeNode != null)
            {
                pendingLayerChangeNode = null;
                pendingLayerSet = null;
                ResetLayerChangeTimer();
            }

            patrolRetryTimer = patrolRetryDelay;
        }
        else if (currentState == AIState.Search)
        {
            searchTargetNode = null;
            isSearchScanning = false;
            ResetScan();
        }
    }

    private bool IsBlocked(Vector2 start, Vector2 end)
    {
        RaycastHit2D[] hits = Physics2D.LinecastAll(start, end);

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || IsOwnCollider(hit.collider))
                continue;

            if (Astarmanager.instance.HasCollisionTag(hit.collider))
                return true;
        }

        return false;
    }

    private bool IsPlayerInsideViewCone()
    {
        Vector2 direction = player.position - transform.position;

        if (direction.sqrMagnitude > viewDistance * viewDistance)
            return false;

        return Vector2.Angle(
            transform.up,
            direction
        ) <= viewAngle / 2f;
    }

    private bool HasLineOfSight()
    {
        Vector2 direction = player.position - transform.position;
        float distance = direction.magnitude;

        RaycastHit2D[] hits = Physics2D.RaycastAll(
            transform.position,
            direction.normalized,
            distance
        );

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || IsOwnCollider(hit.collider))
                continue;

            if (Astarmanager.instance.HasCollisionTag(hit.collider))
                return false;
        }

        return true;
    }

    private bool IsOwnCollider(Collider2D col)
    {
        return col.transform == transform ||
               col.transform.IsChildOf(transform);
    }

    private void CreateFOVVisual()
    {
        Transform oldVisual = transform.Find("FOV Visual");

        if (oldVisual != null)
            Destroy(oldVisual.gameObject);

        GameObject cone = new GameObject("FOV Visual");

        cone.transform.SetParent(transform);
        cone.transform.localPosition = new Vector3(0f, 0f, -0.1f);
        cone.transform.localRotation = Quaternion.identity;

        MeshFilter meshFilter = cone.AddComponent<MeshFilter>();
        fovRenderer = cone.AddComponent<MeshRenderer>();

        fovMesh = new Mesh();
        fovMesh.name = "FOV Mesh";

        meshFilter.mesh = fovMesh;

        if (fovMaterial != null)
        {
            runtimeMaterial = new Material(fovMaterial);
        }
        else
        {
            Shader shader = Shader.Find("Sprites/Default");

            if (shader == null)
            {
                shader = Shader.Find(
                    "Universal Render Pipeline/2D/Sprite-Unlit-Default"
                );
            }

            if (shader != null)
                runtimeMaterial = new Material(shader);
        }

        if (runtimeMaterial != null)
        {
            runtimeMaterial.color = fovColor;
            fovRenderer.material = runtimeMaterial;
        }

        fovRenderer.sortingOrder = fovSortingOrder;

        UpdateFOVVisual();
    }

    private void UpdateFOVVisual()
    {
    if (fovRenderer == null)
        return;

    fovRenderer.enabled = showFOV;

    if (!showFOV || fovMesh == null)
        return;

        int segments = Mathf.Max(3, fovSegments);

        Vector3[] vertices = new Vector3[segments + 2];
        int[] triangles = new int[segments * 3];

        vertices[0] = Vector3.zero;

        float halfAngle = viewAngle / 2f;

        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.Lerp(
                -halfAngle,
                halfAngle,
                (float)i / segments
            );

            Vector2 direction =
                Quaternion.Euler(0f, 0f, angle) * transform.up;

            float distance = viewDistance;

            RaycastHit2D[] hits = Physics2D.RaycastAll(
                transform.position,
                direction,
                viewDistance
            );

            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider == null || IsOwnCollider(hit.collider))
                    continue;

                if (Astarmanager.instance.HasCollisionTag(hit.collider))
                    distance = Mathf.Min(distance, hit.distance);
            }

            Vector3 localDirection =
                Quaternion.Euler(0f, 0f, angle) * Vector3.up;

            vertices[i + 1] = localDirection * distance;
        }

        for (int i = 0; i < segments; i++)
        {
            int index = i * 3;

            triangles[index] = 0;
            triangles[index + 1] = i + 1;
            triangles[index + 2] = i + 2;
        }

        fovMesh.Clear();
        fovMesh.vertices = vertices;
        fovMesh.triangles = triangles;

        fovMesh.RecalculateBounds();
        fovMesh.RecalculateNormals();

        if (runtimeMaterial != null)
            runtimeMaterial.color = fovColor;

        fovRenderer.sortingOrder = fovSortingOrder;
    }


    protected virtual void OnDestroy()
    {
        if (fovMesh != null)
            Destroy(fovMesh);

        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Vector3 left = Quaternion.Euler(
            0f,
            0f,
            viewAngle / 2f
        ) * transform.up;

        Vector3 right = Quaternion.Euler(
            0f,
            0f,
            -viewAngle / 2f
        ) * transform.up;

        Gizmos.DrawLine(
            transform.position,
            transform.position + left * viewDistance
        );

        Gizmos.DrawLine(
            transform.position,
            transform.position + right * viewDistance
        );

        Gizmos.DrawWireSphere(
            transform.position,
            viewDistance
        );
    }
    private void BeginLayerChangeDelay()
{
    isWaitingAtLayerTransition = true;
    layerTransitionDelayTimer = 0f;
}

    private void UpdateLayerChangeDelay()
    {
    float delay = pendingLayerChangeForChase
        ? chaseLayerChangeDelay
        : patrolLayerChangeDelay;

    layerTransitionDelayTimer += Time.deltaTime;

    if (layerTransitionDelayTimer < Mathf.Max(0f, delay))
        return;

    isWaitingAtLayerTransition = false;

    CompleteAutomaticLayerChange(pendingLayerChangeNode);
    }
}
