using System.Threading.Tasks;
using UnityEngine;

public class Seeker : MonoBehaviour
{

    [SerializeField] private GhostContact ghostContact;

    [Header("References")]
    public Transform player;
    public SpiritEye playerSpiritEye;
    public GameObject visualRoot;
    public GameObject light;

    [Header("Eye Visual")]
    public GameObject eyesOpenVisual;
    public GameObject eyesClosedVisual;

    [Header("Game Duration")]
    public float greenDuration = 5f;
    public float redDuration = 3f;

    [Header("Movement Detection")]
    public float movementThreshold = 0.02f;

    [Header("Teleport Settings")]
    public string nodeSet = "Default";
    public bool enableLayerChange = true;
    public float viewDistance = 8f;
    [Range(0f, 360f)] public float viewAngle = 90f;
    public float teleportInterval = 1f;
    public float minimumDistanceFromPlayer = 2f;
    public float minimumProgress = 0.5f;
    public float maxTeleportStepDistance = 8f;

    private bool isRedLight;
    private float phaseTimer;
    private float teleportTimer;
    private Vector2 previousPlayerPosition;
    private SpriteRenderer[] visualRenderers;

    [SerializeField] private AudioSource teleportSource;

    private bool isTeleporting;

    public bool IsRedLight => isRedLight;

    private void Start()
    {
        if (visualRoot == null)
            visualRoot = gameObject;

        visualRenderers = visualRoot.GetComponentsInChildren<SpriteRenderer>(true);

        if (player != null)
            previousPlayerPosition = player.position;

        SetRedLight(false);
    }

    private void Update()
    {
        UpdateVisibility();

        if (isTeleporting) return;


        if (player == null || Astarmanager.instance == null)
            return;

        UpdateLightPhase();

        float movement = Vector2.Distance(player.position, previousPlayerPosition);
        previousPlayerPosition = player.position;

        teleportTimer = Mathf.Max(0f, teleportTimer - Time.deltaTime);

        bool isChasing = isRedLight &&
                         movement >= movementThreshold &&
                         IsPlayerInsideViewCone() &&
                         HasLineOfSight();

        if (isChasing && teleportTimer <= 0f && !isTeleporting)
        {

            TryTeleport();

        }
            
                
    }

    private void UpdateLightPhase()
    {
        phaseTimer += Time.deltaTime;

        if (!isRedLight && phaseTimer >= greenDuration)
            SetRedLight(true);
        else if (isRedLight && phaseTimer >= redDuration)
            SetRedLight(false);
    }

    private async void TryTeleport()
    {

        bool success = await TeleportCloser();

        if (this == null) return;

        if (success)
            teleportTimer = teleportInterval;

    }

    private void SetRedLight(bool red)
    {
        isRedLight = red;
        phaseTimer = 0f;

        if (eyesOpenVisual != null)
            eyesOpenVisual.SetActive(red);

        


        if (eyesClosedVisual != null)
            eyesClosedVisual.SetActive(!red);

        if (ghostContact != null)
            ghostContact.SetCanCatchPlayer(red);



        Debug.Log(red ? "RED LIGHT" : "GREEN LIGHT");
    }

    private bool IsPlayerInsideViewCone()
    {
        Vector2 direction = player.position - transform.position;

        if (direction.sqrMagnitude > viewDistance * viewDistance)
            return false;

        return Vector2.Angle(transform.up, direction) <= viewAngle / 2f;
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
            if (hit.collider == null || hit.transform == transform ||
                hit.transform.IsChildOf(transform))
                continue;

            if (Astarmanager.instance.HasCollisionTag(hit.collider))
                return false;
        }

        return true;
    }

    private string GetTargetNodeSet()
    {
        Node playerNode = Astarmanager.instance.GetNearestNode(player.position);

        if (playerNode == null || playerNode.nodeSet == nodeSet || !enableLayerChange)
            return nodeSet;

        foreach (Node node in Astarmanager.instance.GetAllNodes())
        {
            if (node == null || node.nodeSet != nodeSet || node.layerExitNodes == null)
                continue;

            foreach (Node exitNode in node.layerExitNodes)
            {
                if (exitNode != null && exitNode.nodeSet == playerNode.nodeSet)
                    return playerNode.nodeSet;
            }
        }

        return nodeSet;
    }

    private async Task<bool> TeleportCloser()
    {

        if (isTeleporting)
            return false;

        string targetSet = GetTargetNodeSet();
        Node targetNode = null;
        float shortestDistance = Mathf.Infinity;

        float currentDistance = Vector2.Distance(transform.position, player.position);
        bool changingLayer = targetSet != nodeSet;

        foreach (Node node in Astarmanager.instance.GetAllNodes())
        {
            if (node == null || node.nodeSet != targetSet)
                continue;

            float distanceToPlayer = Vector2.Distance(node.transform.position, player.position);
            float distanceToNPC = Vector2.Distance(transform.position, node.transform.position);

            if (distanceToPlayer < minimumDistanceFromPlayer)
                continue;

            if (changingLayer)
            {
                if (distanceToPlayer >= shortestDistance)
                    continue;
            }
            else
            {
                if (distanceToPlayer >= currentDistance - minimumProgress ||
                    distanceToNPC > maxTeleportStepDistance ||
                    distanceToPlayer >= shortestDistance)
                    continue;
            }

            shortestDistance = distanceToPlayer;
            targetNode = node;
        }

        if (targetNode == null)
            return false;

        isTeleporting = true;

        try
        {
            if (teleportSource != null)
                teleportSource.Play();

            await ScreenFader.instance.FadeOut(0.15f);

            if (this == null || targetNode == null)
                return false;

            transform.position = targetNode.transform.position;
            nodeSet = targetNode.nodeSet;

            if (ScreenFader.instance == null)
                return false;

            await ScreenFader.instance.FadeIn(0.15f);

            if (this == null)
                return false;

            return true;


        }
        finally
        {
            isTeleporting = false;
        }


    }

    private void UpdateVisibility()
    {
        if (playerSpiritEye == null || visualRenderers == null)
            return;

        bool visible = !playerSpiritEye.isLeftEye;

        foreach (SpriteRenderer sr in visualRenderers)
        {
            if (sr != null)
                sr.enabled = visible;
        }

        if (light != null)
            light.SetActive(visible && isRedLight);


    }
}
