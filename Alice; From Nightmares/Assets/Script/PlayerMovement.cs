using SmallHedge.SoundManager;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created



    [SerializeField] private float Speed = 5f;
    private Rigidbody2D rb;
    private Vector2 moveInput;
    private Animator animator;

    private bool playingFootSteps = false;
    public float footStepSpeed = 0.5f;

    void Start()
    {

        

        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        
    }

    public void SetFacing(FacingDirection dir)
    {

        if (dir == FacingDirection.None) return;
        
            

        switch (dir)
        {
            case FacingDirection.Up:
                animator.SetFloat("LastInputX", 0);
                animator.SetFloat("LastInputY", 1);
                break;

            case FacingDirection.Down:
                animator.SetFloat("LastInputX", 0);
                animator.SetFloat("LastInputY", -1);
                break;

            case FacingDirection.Left:
                animator.SetFloat("LastInputX", -1);
                animator.SetFloat("LastInputY", 0);
                break;

            case FacingDirection.Right:
                animator.SetFloat("LastInputX", 1);
                animator.SetFloat("LastInputY", 0);
                break;
        }

        animator.SetBool("IsWalking", false);
    }

    // Update is called once per frame
    void Update()
    {

        if (moveInput != Vector2.zero)
        {
            animator.SetFloat("LastInputX", moveInput.x);
            animator.SetFloat("LastInputY", moveInput.y);
        }

        if (PauseController.IsGamePaused)
        {
            if (rb.linearVelocity!= Vector2.zero)
            {

                

                
                StopAnimations();
                Stopfootstep();

                rb.linearVelocity = Vector2.zero;
                moveInput = Vector2.zero;
            }

            return;

        }

        rb.linearVelocity = moveInput * Speed;
        animator.SetBool("IsWalking", rb.linearVelocity.magnitude > 0);

        if (rb.linearVelocity.magnitude > 0 && !playingFootSteps)
        {

            StartFootSteop();

        }else if(rb.linearVelocity.magnitude <= 0.0001f )
        {

            Stopfootstep();

        }


    }

    void StopAnimations()
    {
        animator.SetBool("IsWalking", false);
        


    }

    public void Move(InputAction.CallbackContext context)
    {

        

        if (context.canceled)
        {

            StopAnimations();
            Stopfootstep();




        }

        if (PauseController.IsGamePaused) return;

        moveInput = context.ReadValue<Vector2>();
        animator.SetFloat("InputX", moveInput.x);
        animator.SetFloat("InputY", moveInput.y);




    }

    void StartFootSteop()
    {
        if (PauseController.IsGamePaused) return;

        playingFootSteps = true;

        InvokeRepeating(nameof(PlayfootStep), 0f, footStepSpeed);

    }

    void Stopfootstep()
    {

        playingFootSteps = false;
        CancelInvoke(nameof(PlayfootStep));

        

    }

    void PlayfootStep()
    {

       

        SoundManager.PlaySound(SoundType.footstep);

    }


}
