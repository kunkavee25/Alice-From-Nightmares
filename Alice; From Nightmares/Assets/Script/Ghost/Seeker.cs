
using UnityEngine;

public class Seeker : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public SpiritEye playerSpiritEye;
    public GameObject visualRoot;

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
    public float teleportInterval = 1f;
    public float minimumDistanceFromPlayer = 2f;
    public float minimumProgress = 0.5f;
    public float maxTeleportStepDistance = 8f;

    private bool isRedLight;
    private float phaseTimer;
    private float teleportTimer;

    private Vector2 previousPlayerPosition;
    private SpriteRenderer[] visualRenderers;

    public bool IsRedLight => isRedLight;

    private void Start()
    {
        if (visualRoot == null)
            visualRoot = gameObject;

        visualRenderers =
            visualRoot.GetComponentsInChildren<SpriteRenderer>(true);

        if (player != null)
            previousPlayerPosition = player.position;


        SetRedLight(false);
    }

    private void Update()
    {
        UpdateVisibility();

        if (player == null)
            return;

        UpdateLightPhase();


        float movement = Vector2.Distance(
            player.position,
            previousPlayerPosition
        );

        previousPlayerPosition = player.position;


        if (teleportTimer > 0f)
            teleportTimer -= Time.deltaTime;


        if (isRedLight &&
            movement >= movementThreshold &&
            teleportTimer <= 0f)
        {
            if (TeleportCloser())
                teleportTimer = teleportInterval;
        }
    }

    private void UpdateLightPhase()
    {
        phaseTimer += Time.deltaTime;

        if (!isRedLight && phaseTimer >= greenDuration)
        {
            SetRedLight(true);
        }
        else if (isRedLight && phaseTimer >= redDuration)
        {
            SetRedLight(false);
        }
    }

    private void SetRedLight(bool red)
    {
        isRedLight = red;
        phaseTimer = 0f;

        if (eyesOpenVisual != null)
            eyesOpenVisual.SetActive(red);

        if (eyesClosedVisual != null)
            eyesClosedVisual.SetActive(!red);

        Debug.Log(red ? "RED LIGHT" : "GREEN LIGHT");
    }

    private bool TeleportCloser()
    {
        if (Astarmanager.instance == null)
            return false;

        Node targetNode = null;

        float currentDistance = Vector2.Distance(
            transform.position,
            player.position
        );

        float shortestDistance = Mathf.Infinity;

        foreach (Node node in Astarmanager.instance.GetAllNodes())
        {
            if (node == null || node.nodeSet != nodeSet)
                continue;

            float distanceToPlayer = Vector2.Distance(
                node.transform.position,
                player.position
            );

            float distanceToNPC = Vector2.Distance(
                transform.position,
                node.transform.position
            );

            
            if (distanceToPlayer < minimumDistanceFromPlayer)
                continue;

            
            if (distanceToPlayer >= currentDistance - minimumProgress)
                continue;

            
            if (distanceToNPC > maxTeleportStepDistance)
                continue;

            
            if (distanceToPlayer >= shortestDistance)
                continue;

            shortestDistance = distanceToPlayer;
            targetNode = node;
        }

        if (targetNode == null)
            return false;

        transform.position = targetNode.transform.position;

        Debug.Log(
            "Red Light NPC Teleport ไปยัง " + targetNode.name
        );

        return true;
    }

    private void UpdateVisibility()
    {
        if (playerSpiritEye == null || visualRenderers == null)
            return;

        // Spirit Eyes เป็น true = NPC มองไม่เห็น
        // Spirit Eyes เป็น false = NPC มองเห็น
        bool visible = !playerSpiritEye.isLeftEye;

        foreach (SpriteRenderer sr in visualRenderers)
        {
            if (sr != null)
                sr.enabled = visible;
        }
    }
}
