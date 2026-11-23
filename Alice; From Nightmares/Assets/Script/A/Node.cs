using System.Collections.Generic;
using UnityEngine;

public class Node : MonoBehaviour
{
    [Header("Connections")]
    public List<Node> connections = new List<Node>();

    [Header("A*")]
    public Node From;
    public float g;
    public float h;

    public float Sumf()
    {
        return g + h;
    }
}