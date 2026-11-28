using UnityEngine;
using SmallHedge.SoundManager;
public class Painting : MonoBehaviour,IInteractable
{
    [field: SerializeField]
    public bool IsPossessed { get; private set; }

    [SerializeField] private GameObject outline;
    [SerializeField] private Sprite normalPicture;
    [SerializeField] private Sprite possessedPicture;

    [SerializeField] private AudioSource jumpscareSource;
    [SerializeField] private AudioClip painterScare;
    

    public void PlayPainterScare()
    {
        jumpscareSource.PlayOneShot(painterScare);
    }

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

        if (IsPossessed)
        {
            PlayPainterScare();
            PainterManager.Instance.ClearPossession();

        }

    }

    public bool CanInteract()
    {
        return true;
    }
}
