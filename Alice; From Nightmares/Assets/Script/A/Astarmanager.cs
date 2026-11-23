using System.Collections.Generic;
using UnityEngine;

public class Astarmanager : MonoBehaviour
{
    public static Astarmanager instance;

    private Node[] allNodes;

    private void Awake()
    {
        instance = this;
        allNodes = FindObjectsByType<Node>();
    }

    public Node[] GetAllNodes()
    {
        return allNodes;
    }

    public List<Node> GeneratePath(Node start, Node end)
    {
        if (start == null || end == null)
            return null;

        if (start == end)
            return new List<Node>();

        List<Node> openSet = new List<Node>();

        foreach (Node node in allNodes)
        {
            node.g = Mathf.Infinity;
            node.h = 0;
            node.From = null;
        }

        start.g = 0;

        start.h = Vector2.Distance(
            start.transform.position,
            end.transform.position
        );

        openSet.Add(start);

        while (openSet.Count > 0)
        {
            int lowestF = 0;

            for (int i = 1; i < openSet.Count; i++)
            {
                if (openSet[i].Sumf() < openSet[lowestF].Sumf())
                {
                    lowestF = i;
                }
            }

            Node currentNode = openSet[lowestF];
            openSet.RemoveAt(lowestF);

            if (currentNode == end)
            {
                List<Node> path = new List<Node>();

                while (currentNode != start)
                {
                    path.Insert(0, currentNode);
                    currentNode = currentNode.From;

                    if (currentNode == null)
                        return null;
                }

                return path;
            }

            foreach (Node connectedNode in currentNode.connections)
            {
                if (connectedNode == null)
                    continue;

                float newG = currentNode.g +
                    Vector2.Distance(
                        currentNode.transform.position,
                        connectedNode.transform.position
                    );

                if (newG < connectedNode.g)
                {
                    connectedNode.From = currentNode;
                    connectedNode.g = newG;

                    connectedNode.h = Vector2.Distance(
                        connectedNode.transform.position,
                        end.transform.position
                    );

                    if (!openSet.Contains(connectedNode))
                    {
                        openSet.Add(connectedNode);
                    }
                }
            }
        }

        return null;
    }
}