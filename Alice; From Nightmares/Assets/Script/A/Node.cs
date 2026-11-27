using System.Collections.Generic;
using UnityEngine;

public class Node : MonoBehaviour
{
    [Header("Node Set")]
    public string nodeSet = "Default";
    public bool isStartNode;

    [Header("Layer Transition")]
    public Node[] layerExitNodes = new Node[0];

    public List<Node> connections = new List<Node>();
}
