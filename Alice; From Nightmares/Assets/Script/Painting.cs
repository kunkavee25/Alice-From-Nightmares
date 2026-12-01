using UnityEngine;
using SmallHedge.SoundManager;
public class Painting : MonoBehaviour,IInteractable
{
    [field: SerializeField]
    public bool IsPossessed { get; private set; }

    [SerializeField] private GameObject outline;
    [SerializeField] private SpriteRenderer blackOverlay;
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

    public void SetDarkness(float amount)
    {
        if (blackOverlay == null)
        {
            Debug.LogError($"{name}: Missing overlay!", this);
            return;
        }

        blackOverlay.color = new Color(
            0f, 0f, 0f, Mathf.Clamp01(amount)
        );

        Debug.Log($"{name} -> {blackOverlay.transform.parent.name}: {amount}");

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
