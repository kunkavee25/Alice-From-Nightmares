using System.Collections.Generic;
using UnityEngine;

public class NPC_Controller : MonoBehaviour
{
    public enum AIState
    {
        Patrol,
        Chase
    }

    [Header("Movement")]
    public Node currentNode;
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;

    public List<Node> path = new List<Node>();

    [Header("Field Of View")]
    public Transform player;
    public float viewDistance = 5f;

    [Range(0, 360)]
    public float viewAngle = 90f;

    public LayerMask obstacleMask;

    [Header("FOV Visual")]
    public Material fovMaterial;
    public Color fovColor = new Color(1f, 1f, 0f, 0.2f);
    public int fovSegments = 30;
    public int fovSortingOrder = 5;

    [Header("Chase")]
    public float lostPlayerTime = 10f;

    private AIState currentState = AIState.Patrol;

    private Vector3 lastSeenPosition;
    private float lostTimer;

    private Node chaseTargetNode;

    private Mesh fovMesh;
    private MeshRenderer fovRenderer;
    private float previousViewDistance;
    private float previousViewAngle;

    private void Start()
    {
        CreateFOVVisual();
    }

    private void Update()
{
    if (currentNode == null)
        return;

    UpdateFOVVisual();

    bool canSeePlayer =
        player != null && CanSeePlayer();


    if (canSeePlayer)
    {

        currentState = AIState.Chase;
        lostTimer = 0f;
    }
    else if (currentState == AIState.Chase)
    {

        lostTimer += Time.deltaTime;

        if (lostTimer >= lostPlayerTime)
        {
            currentState = AIState.Patrol;

            path.Clear();
            chaseTargetNode = null;
        }
    }


    if (currentState == AIState.Chase)
    {
        // ติดตามตำแหน่งปัจจุบันของ Player ตลอดเวลา
        Node targetNode = GetNearestNode(player.position);

        // ถ้า Node เป้าหมายเปลี่ยน ให้คำนวณ Path ใหม่ทันที
        if (targetNode != chaseTargetNode)
        {
            chaseTargetNode = targetNode;
            CalculateChasePath();
        }
    }


    if (path.Count > 0)
    {
        MoveAlongPath();
        return;
    }

    if (currentState == AIState.Patrol)
    {
        Patrol();
    }
}



    bool CanSeePlayer()
    {
        Vector2 direction =
            player.position - transform.position;

        float distance = direction.magnitude;

        if (distance > viewDistance)
            return false;

        float angle = Vector2.Angle(
            transform.up,
            direction
        );

        if (angle > viewAngle / 2f)
            return false;

        RaycastHit2D hit = Physics2D.Raycast(
            transform.position,
            direction.normalized,
            distance,
            obstacleMask
        );

        return hit.collider == null;
    }



    Node GetNearestNode(Vector3 position)
    {
        Node[] nodes = Astarmanager.instance.GetAllNodes();

        Node nearestNode = null;
        float shortestDistance = Mathf.Infinity;

        foreach (Node node in nodes)
        {
            float distance = Vector2.Distance(
                position,
                node.transform.position
            );

            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                nearestNode = node;
            }
        }

        return nearestNode;
    }



    void CalculateChasePath()
{
    if (chaseTargetNode == null)
    {
        path.Clear();
        return;
    }

    if (chaseTargetNode == currentNode)
    {
        path.Clear();
        return;
    }

    path = Astarmanager.instance.GeneratePath(
        currentNode,
        chaseTargetNode
    ) ?? new List<Node>();
}



    void Patrol()
    {
        Node[] nodes = Astarmanager.instance.GetAllNodes();

        List<Node> availableNodes = new List<Node>(nodes);

        availableNodes.Remove(currentNode);

        
        while (availableNodes.Count > 0)
        {
            int randomIndex = Random.Range(
                0,
                availableNodes.Count
            );

            Node targetNode = availableNodes[randomIndex];

            availableNodes.RemoveAt(randomIndex);

            List<Node> newPath =
                Astarmanager.instance.GeneratePath(
                    currentNode,
                    targetNode
                );

            if (newPath != null && newPath.Count > 0)
            {
                path = newPath;
                return;
            }
        }
    }



    void MoveAlongPath()
    {
        Node target = path[0];

        if (target == null)
        {
            path.RemoveAt(0);
            return;
        }

        Vector2 direction =
            target.transform.position - transform.position;


        if (direction.sqrMagnitude > 0.001f)
        {
            float angle =
                Mathf.Atan2(direction.y, direction.x)
                * Mathf.Rad2Deg - 90f;

            transform.rotation =
                Quaternion.Euler(0, 0, angle);
        }


        float currentSpeed =
            currentState == AIState.Chase
                ? chaseSpeed
                : patrolSpeed;

        transform.position = Vector3.MoveTowards(
            transform.position,
            new Vector3(
                target.transform.position.x,
                target.transform.position.y,
                transform.position.z
            ),
            currentSpeed * Time.deltaTime
        );


        if (Vector2.Distance(
            transform.position,
            target.transform.position
        ) < 0.1f)
        {
            currentNode = target;
            path.RemoveAt(0);
        }
    }


    void CreateFOVVisual()
    {
        GameObject cone = new GameObject("FOV Visual");

        cone.transform.SetParent(transform);
        cone.transform.localPosition = new Vector3(0, 0, -0.1f);
        cone.transform.localRotation = Quaternion.identity;

        MeshFilter meshFilter = cone.AddComponent<MeshFilter>();

        fovRenderer = cone.AddComponent<MeshRenderer>();

        fovMesh = new Mesh();
        fovMesh.name = "FOV Mesh";

        meshFilter.mesh = fovMesh;

        if (fovMaterial != null)
        {
            fovRenderer.material = new Material(fovMaterial);
        }
        else
        {
            Shader shader = Shader.Find("Sprites/Default");

            if (shader != null)
            {
                fovRenderer.material = new Material(shader);
            }
        }

        if (fovRenderer.material != null)
        {
            fovRenderer.material.color = fovColor;
        }

        fovRenderer.sortingOrder = fovSortingOrder;

        previousViewDistance = -1f;
        previousViewAngle = -1f;

        UpdateFOVVisual();
    }

    void UpdateFOVVisual()
    {
        if (fovMesh == null)
            return;

        if (previousViewDistance == viewDistance &&
            previousViewAngle == viewAngle)
            return;

        previousViewDistance = viewDistance;
        previousViewAngle = viewAngle;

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

            float radian = angle * Mathf.Deg2Rad;

            float x = Mathf.Sin(radian) * viewDistance;
            float y = Mathf.Cos(radian) * viewDistance;

            vertices[i + 1] = new Vector3(x, y, 0);
        }

        for (int i = 0; i < segments; i++)
        {
            int triangleIndex = i * 3;

            triangles[triangleIndex] = 0;
            triangles[triangleIndex + 1] = i + 1;
            triangles[triangleIndex + 2] = i + 2;
        }

        fovMesh.Clear();
        fovMesh.vertices = vertices;
        fovMesh.triangles = triangles;
        fovMesh.RecalculateBounds();
        fovMesh.RecalculateNormals();

        if (fovRenderer != null &&
            fovRenderer.material != null)
        {
            fovRenderer.material.color = fovColor;
        }
    }

    private void OnDestroy()
    {
        if (fovMesh != null)
        {
            Destroy(fovMesh);
        }
    }
}