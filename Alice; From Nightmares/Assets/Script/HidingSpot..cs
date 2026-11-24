using UnityEngine;
using UnityEngine.InputSystem;

public class HidingSpot : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public NPC_Controller npc;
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

        if (npc == null ||
            hidePosition == null ||
            exitPosition == null)
        {
            Debug.LogWarning(
                "HidingSpot: กรุณากำหนด References ให้ครบ"
            );
            return;
        }


        bool wasSeen = npc.CanSeePlayerNow();


        Node lastKnownNode = npc.GetNearestNode(player.position);

        Debug.Log(
            "Player เข้าตู้ | NPC เห็น Player: " + wasSeen +
            " | Last Node: " +
            (lastKnownNode != null ? lastKnownNode.name : "ไม่มี")
        );

        MovePlayerTo(hidePosition);

        if (playerMovement != null)
            playerMovement.enabled = false;

        isHidden = true;

        npc.SetPlayerHidden(
            this,
            true,
            wasSeen,
            lastKnownNode
        );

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

        if (notifyNPC && npc != null)
        {
            npc.SetPlayerHidden(
                this,
                false,
                false,
                null
            );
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
        ExitHiding(false);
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