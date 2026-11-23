
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class NodeConnectionWindow : EditorWindow
{
    int connectionCount = 3;

    [MenuItem("Tools/Node/Connection Window")]
    static void Open()
    {
        GetWindow<NodeConnectionWindow>("Node Connection");
    }

    void OnGUI()
    {
        GUILayout.Label("Node Connection Tool", EditorStyles.boldLabel);

        connectionCount = EditorGUILayout.IntField(
            "Connections Per Node", connectionCount
        );

        connectionCount = Mathf.Max(1, connectionCount);

        if (GUILayout.Button("Connect Nearest Nodes"))
            ConnectNodes();
    }

    void ConnectNodes()
    {
        List<Node> nodes = new List<Node>();

        foreach (GameObject obj in Selection.gameObjects)
        {
            Node node = obj.GetComponent<Node>();

            if (node != null && !nodes.Contains(node))
                nodes.Add(node);
        }

        if (nodes.Count < 2)
        {
            Debug.LogWarning("Select at least 2 Nodes.");
            return;
        }

        Undo.RecordObjects(nodes.ToArray(), "Connect Nodes");

        foreach (Node node in nodes)
        {
            if (node.connections == null)
                node.connections = new List<Node>();
        }

        foreach (Node node in nodes)
        {
            List<Node> nearestNodes = new List<Node>(nodes);

            nearestNodes.Remove(node);

            nearestNodes.Sort((a, b) =>
            {
                float distanceA = (a.transform.position -
                    node.transform.position).sqrMagnitude;

                float distanceB = (b.transform.position -
                    node.transform.position).sqrMagnitude;

                return distanceA.CompareTo(distanceB);
            });

            int count = Mathf.Min(connectionCount, nearestNodes.Count);

            for (int i = 0; i < count; i++)
            {
                Node other = nearestNodes[i];

                if (!node.connections.Contains(other))
                    node.connections.Add(other);

                if (!other.connections.Contains(node))
                    other.connections.Add(node);
            }
        }

        foreach (Node node in nodes)
        {
            EditorUtility.SetDirty(node);
            PrefabUtility.RecordPrefabInstancePropertyModifications(node);
        }

        Debug.Log("Nodes Connected Successfully!");
    }
}
