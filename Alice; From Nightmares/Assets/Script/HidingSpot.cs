using UnityEngine;
using UnityEngine.InputSystem;

public class HidingSpot : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public NPC_Controller[] npcs = new NPC_Controller[0];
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
        if (player == null || interactAction == null || interactAction.action == null)
            return;

        if (!interactAction.action.WasPressedThisFrame())
            return;

        if (isHidden)
        {
            ExitHiding(true);
            return;
        }

        if (Vector2.Distance(player.position, transform.position) <= interactionDistance)
            TryEnterHiding();
    }

    private void TryEnterHiding()
    {
        if (isHidden || hidePosition == null || exitPosition == null)
        {
            if (hidePosition == null || exitPosition == null)
                Debug.LogWarning("HidingSpot: Reference ตำแหน่งซ่อนไม่ครบ");

            return;
        }

        NPC_Controller[] registeredNPCs = npcs ?? new NPC_Controller[0];
        bool[] wasSeen = new bool[registeredNPCs.Length];
        Node[] lastKnownNodes = new Node[registeredNPCs.Length];

        for (int i = 0; i < registeredNPCs.Length; i++)
        {
            NPC_Controller npc = registeredNPCs[i];
            if (npc == null)
                continue;

            wasSeen[i] = npc.CanSeePlayerNow();
            lastKnownNodes[i] = npc.GetNearestNode(player.position);
        }

        MovePlayerTo(hidePosition);

        if (playerMovement != null)
            playerMovement.enabled = false;

        isHidden = true;

        for (int i = 0; i < registeredNPCs.Length; i++)
        {
            NPC_Controller npc = registeredNPCs[i];
            if (npc == null)
                continue;

            npc.SetPlayerHidden(this, true, wasSeen[i], lastKnownNodes[i]);
        }
    }

    private void ExitHiding(bool notifyNPC)
    {
        if (!isHidden)
            return;

        if (exitPosition != null)
            MovePlayerTo(exitPosition);

        if (playerMovement != null)
            playerMovement.enabled = true;

        isHidden = false;

        if (notifyNPC)
        {
            NPC_Controller[] registeredNPCs = npcs ?? new NPC_Controller[0];

            foreach (NPC_Controller npc in registeredNPCs)
            {
                if (npc != null)
                    npc.SetPlayerHidden(this, false, false, null);
            }
        }
    }

    private void MovePlayerTo(Transform target)
    {
        if (target == null || player == null)
            return;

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
        Gizmos.DrawWireSphere(transform.position, interactionDistance);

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
