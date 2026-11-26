using Unity.VisualScripting;
using UnityEngine;

public class Gamemanage : MonoBehaviour
{
    public static bool Continue = false;

    public static Gamemanage Instance;

    

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

}
