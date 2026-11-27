using UnityEngine;

public class Painting : MonoBehaviour,IInteractable
{

    public bool IsPossessed { get; private set; }

    [SerializeField] private GameObject outline;
    [SerializeField] private Sprite normalPicture;
    [SerializeField] private Sprite possessedPicture;

    public void SetHighlight(bool highlighted)
    {
        outline.SetActive(highlighted);
    }

    public void SetPossessed(bool possessed)
    {
        IsPossessed = possessed;
    }

    public void Interact()
    {

        Sprite picture = IsPossessed
        ? possessedPicture
        : normalPicture;

        PaintingUI.Instance.ShowPicture(picture);

    }

    public bool CanInteract()
    {
        return true;
    }
}
