using UnityEngine;

public class Doll : MonoBehaviour,IInteractable
{

    [SerializeField] private GameObject outline;

    public void SetHighlight(bool highlighted)
    {
        outline.SetActive(highlighted);
    }

    public bool CanInteract()
    {
        return true;
    }

    public void Interact()
    {

        DollManager.Instance.OnDollFound();

    }





    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
