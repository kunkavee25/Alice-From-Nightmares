using System.Collections.Generic;
using UnityEngine;

public class Astarmanager : MonoBehaviour
{
    public static Astarmanager instance;

    [Header("Obstacle Settings")]
    public string obstacleTag = "Collision";

    [Header("Node Settings")]
    public float maxConnectionDistance = 2f;

    private Node[] allNodes;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            enabled = false;
            return;
        }

        instance = this;
        allNodes = FindObjectsByType<Node>(FindObjectsSortMode.None);
        ConnectAllNodes();
        Debug.Log("Total Nodes: " + allNodes.Length);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    public Node[] GetAllNodes()
    {
        return allNodes;
    }

    public Node GetNearestNode(Vector3 position)
    {
        return GetNearestNodeInSet(null, position, 0f, Mathf.Infinity, false);
    }

    public Node GetNearestNodeInSet(
        string targetSet,
        Vector3 position,
        float minDistance = 0f,
        float maxDistance = Mathf.Infinity,
        bool startNodesOnly = false)
    {
        if (allNodes == null)
            return null;

        Node nearestNode = null;
        float shortestDistance = Mathf.Infinity;

        foreach (Node node in allNodes)
        {
            if (node == null)
                continue;

            if (!string.IsNullOrEmpty(targetSet) && node.nodeSet != targetSet)
                continue;

            if (startNodesOnly && !node.isStartNode)
                continue;

            float distance = Vector2.Distance(position, node.transform.position);
            if (distance < minDistance || distance > maxDistance || distance >= shortestDistance)
                continue;

            shortestDistance = distance;
            nearestNode = node;
        }

        return nearestNode;
    }

    public Node GetNearestStartNode(string targetSet, Vector3 position, float searchRadius)
    {
        return GetNearestNodeInSet(targetSet, position, 0f, searchRadius, true);
    }

    private void ConnectAllNodes()
    {
        foreach (Node node in allNodes)
        {
            if (node != null)
                node.connections.Clear();
        }

        for (int i = 0; i < allNodes.Length; i++)
        {
            Node nodeA = allNodes[i];
            if (nodeA == null)
                continue;

            for (int j = i + 1; j < allNodes.Length; j++)
            {
                Node nodeB = allNodes[j];
                if (nodeB == null || nodeA.nodeSet != nodeB.nodeSet)
                    continue;

                float distance = Vector2.Distance(nodeA.transform.position, nodeB.transform.position);
                if (distance > maxConnectionDistance || IsBlocked(nodeA.transform.position, nodeB.transform.position))
                    continue;

                nodeA.connections.Add(nodeB);
                nodeB.connections.Add(nodeA);
            }
        }
    }

    public bool HasCollisionTag(Collider2D col)
    {
        if (col == null)
            return false;

        Transform current = col.transform;
        while (current != null)
        {
            if (current.CompareTag(obstacleTag))
                return true;

            current = current.parent;
        }

        return false;
    }

    public bool IsBlocked(Vector2 start, Vector2 end)
    {
        foreach (RaycastHit2D hit in Physics2D.LinecastAll(start, end))
        {
            if (HasCollisionTag(hit.collider))
                return true;
        }

        return false;
    }

    public List<Node> GeneratePath(Node start, Node end)
    {
        if (start == null || end == null || start.nodeSet != end.nodeSet)
            return null;

        if (start == end)
            return new List<Node>();

        List<Node> openSet = new List<Node>();
        HashSet<Node> closedSet = new HashSet<Node>();
        Dictionary<Node, float> gScore = new Dictionary<Node, float>();
        Dictionary<Node, float> fScore = new Dictionary<Node, float>();
        Dictionary<Node, Node> cameFrom = new Dictionary<Node, Node>();

        foreach (Node node in allNodes)
        {
            if (node == null)
                continue;

            gScore[node] = Mathf.Infinity;
            fScore[node] = Mathf.Infinity;
        }

        if (!gScore.ContainsKey(start) || !gScore.ContainsKey(end))
            return null;

        gScore[start] = 0f;
        fScore[start] = Vector2.Distance(start.transform.position, end.transform.position);
        openSet.Add(start);

        while (openSet.Count > 0)
        {
            int lowestIndex = 0;
            for (int i = 1; i < openSet.Count; i++)
            {
                if (fScore[openSet[i]] < fScore[openSet[lowestIndex]])
                    lowestIndex = i;
            }

            Node current = openSet[lowestIndex];
            openSet.RemoveAt(lowestIndex);

            if (current == end)
                return ReconstructPath(start, end, cameFrom);

            closedSet.Add(current);

            foreach (Node neighbor in current.connections)
            {
                if (neighbor == null || closedSet.Contains(neighbor) || !gScore.ContainsKey(neighbor))
                    continue;

                float distance = Vector2.Distance(current.transform.position, neighbor.transform.position);
                float tentativeG = gScore[current] + distance;
                if (tentativeG >= gScore[neighbor])
                    continue;

                cameFrom[neighbor] = current;
                gScore[neighbor] = tentativeG;
                fScore[neighbor] = tentativeG + Vector2.Distance(neighbor.transform.position, end.transform.position);

                if (!openSet.Contains(neighbor))
                    openSet.Add(neighbor);
            }
        }

        return null;
    }

    private List<Node> ReconstructPath(Node start, Node end, Dictionary<Node, Node> cameFrom)
    {
        List<Node> result = new List<Node>();
        Node current = end;

        while (current != start)
        {
            result.Insert(0, current);
            if (!cameFrom.TryGetValue(current, out Node previous))
                return null;

            current = previous;
        }

        return result;
    }
}
