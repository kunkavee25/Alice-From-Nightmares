using System.Threading.Tasks;
using UnityEngine;

public class BasementDoor : MonoBehaviour, IInteractable
{


    [SerializeField] private Transform BasementPos;
    [SerializeField] private Transform player;

    public bool CanInteract()
    {
        return true;

    }

    public void Interact()
    {

        DollManager doll = DollManager.Instance;

        if (doll != null && doll.IsActive && doll.IsBasementOnly)
        {
            EnterBasement();
        }
        else
        {
            DialogueManager.Instance.ShowSubtitle(
                "Basement's door. It's locked", 3f
            );
        }


    }

    private async void EnterBasement()
    {

        await FadeTransition();

    }


    private async Task FadeTransition()
    {
        PauseController.SetPause(true);
        await ScreenFader.instance.FadeOut();



        player.position = BasementPos.position;
        await ScreenFader.instance.FadeIn();
        PauseController.SetPause(false);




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
