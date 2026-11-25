using UnityEngine;

public class Stair : MonoBehaviour
{

    private bool isTrigger = false;

    [SerializeField] GameObject destination;
    [SerializeField] GameObject Player;
    [SerializeField] private float CooldownDuration;

    private static float CoolDownTimer = 0f;
    private bool isCooldown = false;


    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {

        
        if (CoolDownTimer > 0)
        {

            CoolDownTimer -= Time.deltaTime;

        }




    } 


    private void OnTriggerEnter2D(Collider2D collision)
    {


        if (CoolDownTimer > 0f) return;
        

        if (collision.GetComponent<PlayerMovement>() != null)
        {

            
            

            

            StartCooldown();

            FadeTransition();



        }
        



    }


    async void FadeTransition()
    {
        PauseController.SetPause(true);
        await ScreenFader.instance.FadeOut();



        Player.transform.position = destination.transform.position;
        await ScreenFader.instance.FadeIn();
        PauseController.SetPause(false);




    }

    private void StartCooldown()
    {
        
        CoolDownTimer = CooldownDuration;


    }
}
