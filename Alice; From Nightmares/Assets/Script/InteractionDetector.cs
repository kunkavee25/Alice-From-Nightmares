using SmallHedge.SoundManager;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;


public class InteractionDetector : MonoBehaviour
{

    

    private IInteractable interactableInRange = null;

    //[SerializeField] private GameObject Icon;

    private InteractableHighlight currentHighlight;







    void Start()
    {

        

        




    }

    public void onInteract(InputAction.CallbackContext context)
    {

        if (PauseController.IsGamePaused) return;

        if (context.performed)
        {

            if (PaintingUI.isPaintingActive)
            {
                PaintingUI.Instance.ClosePicture();
                //PainterManager.Instance.ClearPossession();
                return;
            }


            if (DialogueManager.Instance.isDialoguesActive)
                return;

            interactableInRange?.Interact();

            


            


            //SoundManager.PlaySound(SoundType.click);



           

        }

    }

    private void OnTriggerEnter2D(Collider2D collision)
    {


        if (DialogueManager.Instance.isDialoguesActive)
            return;

        

        if (collision.TryGetComponent(out IInteractable interactable) && interactable.CanInteract())
        {


            interactableInRange = interactable;

            currentHighlight?.SetHighlight(false);

            interactableInRange = interactable;

            currentHighlight =
                collision.GetComponent<InteractableHighlight>();

            currentHighlight?.SetHighlight(true);




            //spotLight2.color = Color.red;


        }
    }


    private void OnTriggerExit2D(Collider2D collision)
    {

        if (collision.TryGetComponent(out IInteractable interactable) && interactable == interactableInRange)
        {

            currentHighlight?.SetHighlight(false);

            currentHighlight = null;
            interactableInRange = null;


            interactableInRange = null;


            


        }

    }
}
