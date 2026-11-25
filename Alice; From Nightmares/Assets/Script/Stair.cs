using UnityEngine;

public class Stair : MonoBehaviour
{

    private bool isTrigger = false;

    [SerializeField] GameObject destination;
    [SerializeField] GameObject Player;
    [SerializeField] private float CooldownDuration;

    private float CoolDownTimer = 0f;
    private bool isCooldown = false;


    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {

        if (isCooldown)
        {

            CoolDownTimer -= Time.deltaTime;

            if (CoolDownTimer <= 0f)
            {

                isCooldown = false;

            }




        }


    }


    private void OnTriggerEnter2D(Collider2D collision)
    {

        

        if (isCooldown) return;

        if (collision.GetComponent<PlayerMovement>() != null)
        {

            Player.transform.position = destination.transform.position;

            StartCooldown();



        }
        



    }

    private void StartCooldown()
    {
        isCooldown = true;
        CoolDownTimer = CooldownDuration;


    }
}
