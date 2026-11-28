using UnityEngine;

public class ListenerOrientation : MonoBehaviour
{

    private void LateUpdate()
    {
        transform.rotation = Camera.main.transform.rotation;
    }

}
