using UnityEngine;

public class InteractableHighlight : MonoBehaviour
{

    [SerializeField] private GameObject outline;

    private void Awake()
    {
        SetHighlight(false);
    }

    public void SetHighlight(bool highlighted)
    {
        if (outline != null)
            outline.SetActive(highlighted);
    }


}
