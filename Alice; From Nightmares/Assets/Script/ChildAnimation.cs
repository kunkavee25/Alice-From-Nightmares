using UnityEngine;

public class ChildAnimation : MonoBehaviour
{

    [SerializeField] private Transform ghostRoot;

    private Animator animator;
    private Vector2 lastPosition;

    private float idleTimer;
    [SerializeField] private float idleDelay = 0.15f;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        lastPosition = ghostRoot.position;
    }


    private void LateUpdate()
    {

        transform.rotation = Quaternion.identity;

        Vector2 currentPosition = ghostRoot.position;
        Vector2 movement = currentPosition - lastPosition;

        lastPosition = currentPosition;

        if (movement.sqrMagnitude > 0.000001f)
        {
            idleTimer = idleDelay;

            Vector2 direction = movement.normalized;

            animator.SetFloat("InputX", direction.x);
            animator.SetFloat("InputY", direction.y);
            animator.SetFloat("LastInputX", direction.x);
            animator.SetFloat("LastInputY", direction.y);
        }
        else
        {
            idleTimer -= Time.deltaTime;
        }


        bool isWalking = idleTimer > 0f;

        animator.SetBool("IsWalking", isWalking);

        if (!isWalking)
        {
            animator.SetFloat("LastInputX", 0f);
            animator.SetFloat("LastInputY", -1f);
        }

    }



}
