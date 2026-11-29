using UnityEngine;

public class Doll : MonoBehaviour,IInteractable
{

    [SerializeField] private GameObject outline;

    [SerializeField] private GameObject DollLight;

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


    public void SetLight(bool active)
    {
        if (DollLight != null)
            DollLight.SetActive(active);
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
