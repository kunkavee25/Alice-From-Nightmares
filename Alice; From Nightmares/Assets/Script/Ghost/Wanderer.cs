using UnityEngine;

public class Wanderer : NPC_Controller
{
    [Header("Teleport Settings")]
    public float teleportTriggerDistance = 12f;
    public float minimumNodeDistance = 3f;
    public float maximumNodeDistance = 7f;
    public float teleportCooldown = 2f;

    [SerializeField] private AudioSource teleportSource;

    private float cooldownTimer;

    protected override void Start()
    {
        alwaysChase = true;
        base.Start();
    }

    protected override void Update()
    {
        base.Update();

        if (player == null || Astarmanager.instance == null ||
            IsPlayerHidden || CurrentState != AIState.Chase)
            return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f)
            return;

        if (Vector2.Distance(transform.position, player.position) <= teleportTriggerDistance)
            return;

        Node targetNode = Astarmanager.instance.GetNearestNodeInSet(
            nodeSet,
            player.position,
            minimumNodeDistance,
            maximumNodeDistance
        );

        if (targetNode != null && TeleportToNode(targetNode))
        {

            if (teleportSource != null)
                teleportSource.Play();

            cooldownTimer = teleportCooldown;



        }
            
    }
    
}
