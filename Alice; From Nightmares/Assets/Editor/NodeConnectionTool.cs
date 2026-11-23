
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

public static class NodeConnectionTool
{
    static Node[] GetSelectedNodes()
    {
        List<Node> nodes = new List<Node>();

        foreach (GameObject obj in Selection.gameObjects)
        {
            Node node = obj.GetComponent<Node>();

            if (node != null)
                nodes.Add(node);
        }

        return nodes.ToArray();
    }

    [MenuItem("Tools/Node/Connect")]
    static void Connect()
    {
        ModifyConnections(true);
    }

    [MenuItem("Tools/Node/Disconnect")]
    static void Disconnect()
    {
        ModifyConnections(false);
    }

    static void ModifyConnections(bool connect)
    {
        Node[] nodes = GetSelectedNodes();

        if (nodes.Length < 2)
            return;

        Undo.RecordObjects(nodes, connect ? "Connect Nodes" : "Disconnect Nodes");

        foreach (Node A in nodes)
        {
            if (A.connections == null)
                A.connections = new List<Node>();

            foreach (Node B in nodes)
            {
                if (A == B)
                    continue;

                if (connect && !A.connections.Contains(B))
                    A.connections.Add(B);
                else if (!connect)
                    A.connections.Remove(B);
            }

            EditorUtility.SetDirty(A);
            PrefabUtility.RecordPrefabInstancePropertyModifications(A);
        }

        Debug.Log(connect ? "Nodes Connected" : "Nodes Disconnected");
    }

    [MenuItem("Tools/Node/Connect", true)]
    [MenuItem("Tools/Node/Disconnect", true)]
    static bool ValidateSelection()
    {
        return GetSelectedNodes().Length >= 2;
    }

[MenuItem("Tools/Node/Connect Nearest Nodes")]
static void ConnectNearestNodes()
{
    Node[] nodes = GetSelectedNodes();

    if (nodes.Length < 2)
        return;

    Undo.RecordObjects(nodes, "Connect Nearest Nodes");

    foreach (Node A in nodes)
    {
        Node nearest = null;
        float minDistance = float.MaxValue;

        foreach (Node B in nodes)
        {
            if (A == B)
                continue;

            float distance = (A.transform.position -
                              B.transform.position).sqrMagnitude;

            if (distance < minDistance)
            {
                minDistance = distance;
                nearest = B;
            }
        }

        if (A.connections == null)
            A.connections = new List<Node>();

        if (nearest.connections == null)
            nearest.connections = new List<Node>();

        if (!A.connections.Contains(nearest))
            A.connections.Add(nearest);

        if (!nearest.connections.Contains(A))
            nearest.connections.Add(A);
    }

    foreach (Node node in nodes)
    {
        EditorUtility.SetDirty(node);
        PrefabUtility.RecordPrefabInstancePropertyModifications(node);
    }

    Debug.Log($"Connected nearest Nodes from {nodes.Length} Nodes.");
}


[MenuItem("Tools/Node/Connect Nearest N Nodes")]
static void ConnectNearestNNodes()
{
    Node[] nodes = GetSelectedNodes();

    if (nodes.Length < 2)
        return;

    int amount = Mathf.Clamp(
        EditorPrefs.GetInt("NodeConnectionAmount", 2),
        1,
        nodes.Length - 1
    );

    amount = EditorGUILayout.IntField("Connections Per Node", amount);
}

}
