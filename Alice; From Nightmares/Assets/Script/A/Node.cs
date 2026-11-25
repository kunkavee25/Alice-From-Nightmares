using System.Collections.Generic;
using UnityEngine;

public class Node : MonoBehaviour
{
    [Header("Node Set")]
    public string nodeSet = "Default";
    public bool isStartNode;

    public List<Node> connections = new List<Node>();
}
