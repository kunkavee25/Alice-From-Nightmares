using UnityEngine;

public class TheChild : MonoBehaviour
{
    [Header("Spawn Settings")]
    public Node[] spawnNodes;

    [Header("Player Settings")]
    public string playerTag = "Player";

    private TheChildSystemManager manager;
    private bool hasBeenFound;

    public void Initialize(TheChildSystemManager systemManager)
    {
        manager = systemManager;
        hasBeenFound = false;
    }

    public bool SpawnRandomNode()
    {
        if (spawnNodes == null || spawnNodes.Length == 0)
        {
            Debug.LogError("The Child ไม่มี Spawn Node");
            return false;
        }

        Node[] availableNodes = System.Array.FindAll(
            spawnNodes,
            node => node != null
        );

        if (availableNodes.Length == 0)
        {
            Debug.LogError("The Child ไม่มี Node ที่ใช้งานได้");
            return false;
        }

        Node selectedNode = availableNodes[Random.Range(0, availableNodes.Length)];

        transform.position = selectedNode.transform.position;

        hasBeenFound = false;
        gameObject.SetActive(true);

        return true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasBeenFound || manager == null)
            return;

        if (!other.CompareTag(playerTag))
            return;

        hasBeenFound = true;
        manager.ChildFound();
    }
}