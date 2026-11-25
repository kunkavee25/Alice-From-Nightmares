using UnityEngine;
using UnityEngine.InputSystem;

public class HidingSpot : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public NPC_Controller[] npcs;
    public Behaviour playerMovement;
    public Rigidbody2D playerRigidbody;

    [Header("Hiding Position")]
    public Transform hidePosition;
    public Transform exitPosition;

    [Header("Interaction")]
    public InputActionReference interactAction;
    public float interactionDistance = 1.5f;

    private bool isHidden;

    private void Update()
    {
        if (player == null || interactAction == null)
            return;

        if (!interactAction.action.WasPressedThisFrame())
            return;

        if (isHidden)
        {
            ExitHiding(true);
            return;
        }

        float distance = Vector2.Distance(
            player.position,
            transform.position
        );

        if (distance <= interactionDistance)
            TryEnterHiding();
    }

    private void TryEnterHiding()
{
    if (isHidden)
        return;

    if (hidePosition == null || exitPosition == null)
    {
        Debug.LogWarning("Reference ไม่ครบ");
        return;
    }

    
    bool[] wasSeen = new bool[npcs.Length];
    Node[] lastKnownNodes = new Node[npcs.Length];

    for (int i = 0; i < npcs.Length; i++)
    {
        if (npcs[i] == null)
            continue;

        wasSeen[i] = npcs[i].CanSeePlayerNow();
        lastKnownNodes[i] = npcs[i].GetNearestNode(player.position);
    }

    MovePlayerTo(hidePosition);

    if (playerMovement != null)
        playerMovement.enabled = false;

    isHidden = true;

    
    for (int i = 0; i < npcs.Length; i++)
    {
        if (npcs[i] == null)
            continue;

        npcs[i].SetPlayerHidden(
            this,
            true,
            wasSeen[i],
            lastKnownNodes[i]
        );

        Debug.Log("ส่งคำสั่งเข้าตู้ให้ NPC: " + npcs[i].name);
    }

    Debug.Log("Player ซ่อนตัวในตู้");
}

    private void ExitHiding(bool notifyNPC)
{
    if (!isHidden)
        return;

    MovePlayerTo(exitPosition);

    if (playerMovement != null)
        playerMovement.enabled = true;

    isHidden = false;

    if (notifyNPC)
    {
        foreach (NPC_Controller npc in npcs)
        {
            if (npc == null)
                continue;

            npc.SetPlayerHidden(
                this,
                false,
                false,
                null
            );
        }
    }

    Debug.Log("Player ออกจากตู้");
}

    private void MovePlayerTo(Transform target)
    {
        if (playerRigidbody != null)
        {
            playerRigidbody.linearVelocity = Vector2.zero;
            playerRigidbody.angularVelocity = 0f;

            playerRigidbody.position = target.position;
        }


        player.position = target.position;
    }

    public void ForcePlayerOut()
    {
        ExitHiding(true);
    }

    public bool IsHidden()
    {
        return isHidden;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            transform.position,
            interactionDistance
        );

        if (hidePosition != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(hidePosition.position, 0.12f);
        }

        if (exitPosition != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(exitPosition.position, 0.12f);
        }
    }
}