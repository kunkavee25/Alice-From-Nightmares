using UnityEngine;

public class Wanderer : NPC_Controller
{
    [Header("Teleport Settings")]
    public float teleportTriggerDistance = 12f;
    public float minimumNodeDistance = 3f;
    public float maximumNodeDistance = 7f;
    public float teleportCooldown = 2f;

    private float cooldownTimer;

    protected override void Start()
    {
        base.Start();
        alwaysChase = true;
    }

    protected override void Update()
    {
        base.Update();

        if (player == null ||Astarmanager.instance == null || IsPlayerHidden)
            return;

        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
            return;
        }

        if (Vector2.Distance(transform.position, player.position) <= teleportTriggerDistance)
            return;

        Node targetNode = null;
        float shortestDistance = Mathf.Infinity;

        foreach (Node node in Astarmanager.instance.GetAllNodes())
        {
            if (node == null || node.nodeSet != nodeSet)
                continue;

            float distance = Vector2.Distance(player.position, node.transform.position);

            if (distance < minimumNodeDistance ||
                distance > maximumNodeDistance ||
                distance >= shortestDistance)
                continue;

            shortestDistance = distance;
            targetNode = node;
        }

        if (targetNode != null && TeleportToNode(targetNode))
            cooldownTimer = teleportCooldown;
    }
}
