
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class TagGhost : MonoBehaviour
{
    private enum GhostMode
    {
        Idle,
        Chase,
        Flee
    }

    [Header("Movement Speed")]
    public float chaseSpeed = 4f;
    public float fleeSpeed = 3f;

    [Header("Chase Nodes")]
    public Node[] chaseTargetNodes;

    [Header("Flee Nodes")]
    public Node[] fleeTargetNodes;

    [Header("Flee Settings")]
    public float repathInterval = 0.25f;
    public float nodeArrivalDistance = 0.1f;
    public float minimumEscapeDistance = 0.2f;

    [Range(-1f, 1f)]
    public float minimumEscapeDirection = 0f;

    [Tooltip("คะแนนที่เป้าหมายใหม่ต้องดีกว่าเป้าหมายเดิม")]
    public float targetSwitchThreshold = 0.5f;

    [Header("Obstacle Settings")]
    public string obstacleTag = "Collision";

    [Range(0.5f, 1f)]
    public float obstacleCheckSize = 0.85f;

    [Header("Chase Teleport")]
    public bool enableChaseTeleport = true;
    public float chaseTeleportDistance = 12f;
    public float chaseTeleportCooldown = 3f;
    public float chaseTeleportPlayerDistance = 2f;
    public float chaseTeleportDistanceTolerance = 0.5f;

    [Header("Flee Teleport")]
    [Header("Flee Teleport")]
    public bool enableFleeTeleport = true;
    public float fleeTeleportDistance = 12f;
    public float fleeTeleportCooldown = 3f;
    public float fleeTeleportMinDistance = 3f;
    public float fleeTeleportMaxDistance = 7f;

    [Tooltip("ระยะปลอดภัยจาก Collision รอบจุดวาร์ป")]
    public float fleeTeleportSafeDistance = 0.5f;

    [Header("Corner Recovery")]
    public bool enableCornerRecovery = true;
    public float stuckTimeToRecover = 0.8f;
    public float cornerRecoverySpeed = 3f;
    public float cornerCheckDistance = 0.6f;
    public float cornerRecoveryDuration = 0.6f;
    public float stuckCheckInterval = 0.25f;

    private Rigidbody2D rb;
    private Collider2D ghostCollider;
    private Transform player;

    private GhostMode mode = GhostMode.Idle;

    private Node currentNode;
    private Node targetNode;

    private float repathTimer;
    private float teleportTimer;

    private float stuckTimer;
    private float stuckCheckTimer;
    private float recoveryTimer;

    private Vector2 lastPosition;

    private readonly RaycastHit2D[] castResults =
        new RaycastHit2D[32];

    private readonly Collider2D[] overlapResults =
        new Collider2D[32];

    private static readonly Vector2[] recoveryDirections =
    {
        Vector2.up,
        Vector2.down,
        Vector2.left,
        Vector2.right,
        new Vector2(1f, 1f).normalized,
        new Vector2(1f, -1f).normalized,
        new Vector2(-1f, 1f).normalized,
        new Vector2(-1f, -1f).normalized
    };

    // --------------------------------------------------
    // INITIALIZATION
    // --------------------------------------------------

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        ghostCollider = GetComponent<Collider2D>();

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        lastPosition = rb.position;
    }

    private void Update()
    {
        if (mode == GhostMode.Idle || player == null)
            return;

        teleportTimer -= Time.deltaTime;
        repathTimer -= Time.deltaTime;

        if (TryTeleport())
            return;

        if (mode == GhostMode.Flee && repathTimer <= 0f)
{
    if (targetNode == null)
        UpdateFleeTarget();

    repathTimer = Mathf.Max(0.1f, repathInterval);
}
    }

    private void FixedUpdate()
    {
        if (mode == GhostMode.Idle || player == null)
            return;

        if (mode == GhostMode.Chase)
        {
            MoveChase();
        }
        else if (mode == GhostMode.Flee)
        {
            if (recoveryTimer > 0f)
            {
                MoveOutOfCorner();
                recoveryTimer -= Time.fixedDeltaTime;
            }
            else
            {
                MoveFlee();
                CheckIfStuck();
            }
        }
    }

    public void Initialize(Transform targetPlayer, Node spawnNode)
    {
        player = targetPlayer;

        StopAI();

        if (spawnNode == null)
            return;

        currentNode = spawnNode;
        SetPosition(spawnNode.transform.position);
    }

    public void StartChasing()
    {
        if (player == null || currentNode == null)
            return;

        mode = GhostMode.Chase;
        targetNode = null;

        repathTimer = 0f;
        teleportTimer = 0f;

        ResetRecovery();
    }

    public void StartFleeing()
    {
        if (player == null || currentNode == null)
            return;

        mode = GhostMode.Flee;
        targetNode = null;

        repathTimer = 0f;
        teleportTimer = 0f;

        ResetRecovery();

        lastPosition = rb.position;

        UpdateFleeTarget();

        repathTimer = Mathf.Max(0.1f, repathInterval);
    }

    public void StopAI()
    {
        mode = GhostMode.Idle;
        targetNode = null;

        repathTimer = 0f;
        teleportTimer = 0f;

        ResetRecovery();

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    private void ResetRecovery()
    {
        stuckTimer = 0f;
        stuckCheckTimer = 0f;
        recoveryTimer = 0f;
    }

    // --------------------------------------------------
    // CHASE MOVEMENT
    // --------------------------------------------------

    private void MoveChase()
    {
        Vector2 position = rb.position;
        Vector2 direction = (Vector2)player.position - position;

        float distance = direction.magnitude;

        if (distance <= 0.01f)
            return;

        direction.Normalize();

        float moveDistance = Mathf.Min(
            chaseSpeed * Time.fixedDeltaTime,
            distance
        );

        if (CanMove(direction, moveDistance))
        {
            rb.MovePosition(position + direction * moveDistance);
            return;
        }

        Vector2 horizontal = new Vector2(direction.x, 0f);
        Vector2 vertical = new Vector2(0f, direction.y);

        bool canMoveX = horizontal.sqrMagnitude > 0.001f &&
            CanMove(horizontal.normalized,
                moveDistance * Mathf.Abs(direction.x));

        bool canMoveY = vertical.sqrMagnitude > 0.001f &&
            CanMove(vertical.normalized,
                moveDistance * Mathf.Abs(direction.y));

        if (canMoveX && canMoveY)
        {
            if (Mathf.Abs(direction.x) >= Mathf.Abs(direction.y))
                canMoveY = false;
            else
                canMoveX = false;
        }

        if (canMoveX)
        {
            rb.MovePosition(position +
                horizontal.normalized *
                moveDistance * Mathf.Abs(direction.x));
        }
        else if (canMoveY)
        {
            rb.MovePosition(position +
                vertical.normalized *
                moveDistance * Mathf.Abs(direction.y));
        }
    }

    // --------------------------------------------------
    // FLEE TARGET SELECTION
    // --------------------------------------------------

    private void UpdateFleeTarget()
    {
        if (player == null || currentNode == null)
            return;

        Node[] candidates = GetFleeCandidates();

        Node bestNode = null;
        float bestScore = float.NegativeInfinity;

        float currentPlayerDistance = Vector2.Distance(
            rb.position,
            player.position
        );

        Vector2 awayDirection =
            (rb.position - (Vector2)player.position).normalized;

        foreach (Node node in candidates)
        {
            float score = GetFleeNodeScore(
                node,
                currentPlayerDistance,
                awayDirection
            );

            if (score > bestScore)
            {
                bestScore = score;
                bestNode = node;
            }
        }

        if (bestNode == null)
        {
            targetNode = null;
            return;
        }

        // ตรวจว่าเป้าหมายเดิมยังใช้งานได้หรือไม่
        if (targetNode != null)
        {
            float oldScore = GetFleeNodeScore(
                targetNode,
                currentPlayerDistance,
                awayDirection
            );

            if (oldScore > float.NegativeInfinity &&
                bestNode != targetNode &&
                bestScore <= oldScore + targetSwitchThreshold)
            {
                return;
            }
        }

        targetNode = bestNode;
    }

    private float GetFleeNodeScore(
        Node node,
        float currentPlayerDistance,
        Vector2 awayDirection)
    {
        if (node == null ||
            node == currentNode ||
            node.nodeSet != currentNode.nodeSet)
            return float.NegativeInfinity;

        Vector2 nodePosition = node.transform.position;

        float playerDistance = Vector2.Distance(
            nodePosition,
            player.position
        );

        // ต้องเป็นจุดที่ไกลจากผู้เล่นกว่าตำแหน่งปัจจุบัน
        if (playerDistance <
            currentPlayerDistance + minimumEscapeDistance)
            return float.NegativeInfinity;

        Vector2 direction = (nodePosition - rb.position).normalized;

        float directionScore = Vector2.Dot(
            awayDirection,
            direction
        );

        if (directionScore <= minimumEscapeDirection)
            return float.NegativeInfinity;

        // ต้องมีทางเดินตรงไปยัง Node โดยไม่ชนกำแพง
        if (!IsConnectionClear(rb.position, nodePosition))
            return float.NegativeInfinity;

        // คะแนนยิ่งสูงยิ่งเหมาะกับการหนี
        return playerDistance + directionScore;
    }

    // --------------------------------------------------
    // FLEE MOVEMENT
    // --------------------------------------------------

    private void MoveFlee()
{
    // ถ้าไม่มีเป้าหมาย ให้หาเป้าหมายใหม่ทันที
    if (targetNode == null)
        UpdateFleeTarget();

    Vector2 position = rb.position;

    // มี Node เป้าหมาย ให้เดินตรงไปหา
    if (targetNode != null)
    {
        Vector2 destination = targetNode.transform.position;
        float distance = Vector2.Distance(position, destination);

        if (distance <= nodeArrivalDistance)
        {
            currentNode = targetNode;
            targetNode = null;

            UpdateFleeTarget();
            return;
        }

        Vector2 direction = (destination - position).normalized;

        float moveDistance = Mathf.Min(
            fleeSpeed * Time.fixedDeltaTime,
            distance
        );

        if (CanMove(direction, moveDistance))
        {
            rb.MovePosition(position + direction * moveDistance);
            return;
        }

        // ถ้าเดินไปไม่ได้ ให้หา Node ใหม่
        targetNode = null;
        UpdateFleeTarget();

        if (targetNode != null)
            return;
    }

    // ไม่มี Node ที่เหมาะสม ให้หนีผู้เล่นโดยตรง
    MoveAwayFromPlayer();
}

    // --------------------------------------------------
    // OBSTACLE CHECK
    // --------------------------------------------------

    private bool CanMove(Vector2 direction, float distance)
    {
        if (distance <= 0.001f || ghostCollider == null)
            return true;

        Vector2 size =
            ghostCollider.bounds.size * obstacleCheckSize;

        Vector2 origin = GetColliderCenter(rb.position);

        int count = Physics2D.BoxCastNonAlloc(
            origin,
            size,
            0f,
            direction,
            castResults,
            distance,
            Physics2D.AllLayers
        );

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = castResults[i].collider;

            if (hit == null || IsOwnCollider(hit))
                continue;

            if (IsObstacle(hit))
                return false;
        }

        return true;
    }

    private bool IsConnectionClear(Vector2 start, Vector2 end)
    {
        Vector2 direction = end - start;
        float distance = direction.magnitude;

        if (distance <= 0.001f)
            return true;

        if (ghostCollider == null)
        {
            RaycastHit2D hit = Physics2D.Linecast(start, end);

            return hit.collider == null ||
                   IsOwnCollider(hit.collider) ||
                   !IsObstacle(hit.collider);
        }

        Vector2 size =
            ghostCollider.bounds.size * obstacleCheckSize;

        Vector2 origin = GetColliderCenter(rb.position);

        // ใช้จุดเริ่มต้นจริงของผี ไม่ใช่ตำแหน่งของ Node ก่อนหน้า
        int count = Physics2D.BoxCastNonAlloc(
            origin,
            size,
            0f,
            direction.normalized,
            castResults,
            distance,
            Physics2D.AllLayers
        );

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = castResults[i].collider;

            if (hit == null || IsOwnCollider(hit))
                continue;

            if (IsObstacle(hit))
                return false;
        }

        return true;
    }

    private bool IsPositionClear(Vector2 position)
    {
        if (ghostCollider == null)
            return true;

        Vector2 size =
            ghostCollider.bounds.size * obstacleCheckSize;

        Vector2 center = GetColliderCenter(position);

        int count = Physics2D.OverlapBoxNonAlloc(
            center,
            size,
            0f,
            overlapResults,
            Physics2D.AllLayers
        );

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = overlapResults[i];

            if (hit == null || IsOwnCollider(hit))
                continue;

            if (IsObstacle(hit))
                return false;
        }

        return true;
    }

    private Vector2 GetColliderCenter(Vector2 bodyPosition)
    {
        if (ghostCollider == null)
            return bodyPosition;

        return bodyPosition +
            ((Vector2)ghostCollider.bounds.center - rb.position);
    }

    private bool IsOwnCollider(Collider2D col)
    {
        return col == ghostCollider ||
               col.transform == transform ||
               col.transform.IsChildOf(transform);
    }

    private bool IsObstacle(Collider2D other)
    {
        if (other == null)
            return false;

        Transform current = other.transform;

        while (current != null)
        {
            if (current.CompareTag(obstacleTag))
                return true;

            current = current.parent;
        }

        return false;
    }

    // --------------------------------------------------
    // TELEPORT
    // --------------------------------------------------

    private bool TryTeleport()
    {
        if (player == null || currentNode == null)
            return false;

        bool enabled;
        float triggerDistance;
        float cooldown;

        if (mode == GhostMode.Chase)
        {
            enabled = enableChaseTeleport;
            triggerDistance = chaseTeleportDistance;
            cooldown = chaseTeleportCooldown;
        }
        else if (mode == GhostMode.Flee)
        {
            enabled = enableFleeTeleport;
            triggerDistance = fleeTeleportDistance;
            cooldown = fleeTeleportCooldown;
        }
        else
        {
            return false;
        }

        if (!enabled || teleportTimer > 0f)
            return false;

        float distance = Vector2.Distance(
            rb.position,
            player.position
        );

        if (distance < triggerDistance)
            return false;

        Node destination = mode == GhostMode.Chase
            ? GetChaseTeleportNode()
            : GetFleeTeleportNode();

        if (destination == null)
            return false;

        currentNode = destination;
        targetNode = null;

        SetPosition(destination.transform.position);

        teleportTimer = cooldown;
        repathTimer = 0f;

        ResetRecovery();

        if (mode == GhostMode.Flee)
        {
            UpdateFleeTarget();
            repathTimer = Mathf.Max(0.1f, repathInterval);
        }

        return true;
    }

    private Node GetChaseTeleportNode()
    {
        Node[] candidates = GetChaseCandidates();

        Node bestNode = null;

        float minDistance = Mathf.Max(
            0f,
            chaseTeleportPlayerDistance -
            chaseTeleportDistanceTolerance
        );

        float maxDistance =
            chaseTeleportPlayerDistance +
            chaseTeleportDistanceTolerance;

        foreach (Node node in candidates)
        {
            if (node == null ||
                node == currentNode ||
                node.nodeSet != currentNode.nodeSet)
                continue;

            float distance = Vector2.Distance(
                node.transform.position,
                player.position
            );

            if (distance < minDistance || distance > maxDistance)
                continue;

            if (!IsPositionClear(node.transform.position))
                continue;

            bestNode = node;
            break;
        }

        return bestNode;
    }

    private Node GetFleeTeleportNode()
    {
        Node[] candidates = GetFleeCandidates();

        Node bestNode = null;
        float greatestPlayerDistance = float.NegativeInfinity;

        float currentPlayerDistance = Vector2.Distance(
            rb.position,
            player.position
        );

        Vector2 awayDirection =
            (rb.position - (Vector2)player.position).normalized;

        foreach (Node node in candidates)
        {
            if (node == null ||
                node == currentNode ||
                node.nodeSet != currentNode.nodeSet)
                continue;

            float ghostDistance = Vector2.Distance(
                rb.position,
                node.transform.position
            );

            if (ghostDistance < fleeTeleportMinDistance ||
                ghostDistance > fleeTeleportMaxDistance)
                continue;

            float playerDistance = Vector2.Distance(
                node.transform.position,
                player.position
            );

            if (playerDistance <
                currentPlayerDistance + minimumEscapeDistance)
                continue;

            Vector2 direction = (
                (Vector2)node.transform.position - rb.position
            ).normalized;

            if (Vector2.Dot(awayDirection, direction) <=
                minimumEscapeDirection)
                continue;

            if (!IsFleeTeleportPositionSafe(node.transform.position))
                continue;

            if (playerDistance > greatestPlayerDistance)
            {
                greatestPlayerDistance = playerDistance;
                bestNode = node;
            }
        }

        return bestNode;
    }

    // --------------------------------------------------
    // CORNER RECOVERY
    // --------------------------------------------------

    private void CheckIfStuck()
    {
        if (!enableCornerRecovery || targetNode == null)
            return;

        stuckCheckTimer += Time.fixedDeltaTime;

        if (stuckCheckTimer < Mathf.Max(0.05f, stuckCheckInterval))
            return;

        float movedDistance = Vector2.Distance(
            rb.position,
            lastPosition
        );

        if (movedDistance < 0.02f)
            stuckTimer += stuckCheckTimer;
        else
            stuckTimer = 0f;

        lastPosition = rb.position;
        stuckCheckTimer = 0f;

        if (stuckTimer >= stuckTimeToRecover)
        {
            recoveryTimer = cornerRecoveryDuration;

            stuckTimer = 0f;
            stuckCheckTimer = 0f;

            targetNode = null;
            repathTimer = 0f;
        }
    }

    private void MoveOutOfCorner()
    {
        Vector2 position = rb.position;

        Vector2 awayDirection =
            (position - (Vector2)player.position).normalized;

        Vector2 bestDirection = Vector2.zero;
        float bestScore = float.NegativeInfinity;

        foreach (Vector2 direction in recoveryDirections)
        {
            if (!CanMove(direction, cornerCheckDistance))
                continue;

            Vector2 farPosition =
                position + direction * (cornerCheckDistance * 1.5f);

            float openSpace = IsPositionClear(farPosition) ? 1f : 0f;

            float escapeScore = Vector2.Dot(
                direction,
                awayDirection
            );

            float score = escapeScore + openSpace * 0.5f;

            if (score > bestScore)
            {
                bestScore = score;
                bestDirection = direction;
            }
        }

        if (bestDirection == Vector2.zero)
            return;

        float moveDistance =
            cornerRecoverySpeed * Time.fixedDeltaTime;

        if (!CanMove(bestDirection, moveDistance))
            return;

        rb.MovePosition(position + bestDirection * moveDistance);
    }

    // --------------------------------------------------
    // NODE HELPERS
    // --------------------------------------------------

    private Node[] GetFleeCandidates()
    {
        if (fleeTargetNodes != null &&
            fleeTargetNodes.Length > 0)
            return fleeTargetNodes;

        if (Astarmanager.instance == null)
            return new Node[0];

        return Astarmanager.instance.GetAllNodes();
    }

    private Node[] GetChaseCandidates()
    {
        if (chaseTargetNodes != null &&
            chaseTargetNodes.Length > 0)
            return chaseTargetNodes;

        if (Astarmanager.instance == null)
            return new Node[0];

        return Astarmanager.instance.GetAllNodes();
    }

    // --------------------------------------------------
    // POSITION
    // --------------------------------------------------

    private void SetPosition(Vector3 position)
    {
        rb.position = position;
        rb.linearVelocity = Vector2.zero;

        lastPosition = rb.position;
    }
    private bool IsFleeTeleportPositionSafe(Vector2 position)
{
    if (ghostCollider == null)
        return IsPositionClear(position);

    Vector2 size = ghostCollider.bounds.size * obstacleCheckSize;

    // ขยายพื้นที่ตรวจสอบออกทุกด้าน
    size += Vector2.one * fleeTeleportSafeDistance * 2f;

    Vector2 center = GetColliderCenter(position);

    int count = Physics2D.OverlapBoxNonAlloc(
        center,
        size,
        0f,
        overlapResults,
        Physics2D.AllLayers
    );

    for (int i = 0; i < count; i++)
    {
        Collider2D hit = overlapResults[i];

        if (hit == null || IsOwnCollider(hit))
            continue;

        if (IsObstacle(hit))
            return false;
    }

    return true;
}
private void MoveAwayFromPlayer()
{
    Vector2 position = rb.position;

    Vector2 awayDirection =
        (position - (Vector2)player.position).normalized;

    Vector2 bestDirection = Vector2.zero;
    float bestScore = float.NegativeInfinity;

    foreach (Vector2 direction in recoveryDirections)
    {
        if (!CanMove(direction, cornerCheckDistance))
            continue;

        float score = Vector2.Dot(direction, awayDirection);

        if (score > bestScore)
        {
            bestScore = score;
            bestDirection = direction;
        }
    }

    if (bestDirection == Vector2.zero)
        return;

    float moveDistance = fleeSpeed * Time.fixedDeltaTime;

    if (CanMove(bestDirection, moveDistance))
    {
        rb.MovePosition(position + bestDirection * moveDistance);
    }
}
}
