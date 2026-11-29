using UnityEngine;

public class GhostAnimation : MonoBehaviour
{

    [SerializeField] private Animator animator;
    [SerializeField] private Transform visual;

    private Vector3 lastPosition;
    private float facingX = 1f;

    private void OnEnable()
    {
        lastPosition = transform.position;
    }

    private void LateUpdate()
    {
        Vector3 movement = transform.position - lastPosition;

        bool isWalking = movement.sqrMagnitude > 0.000001f;

        if (movement.x > 0.001f)
            facingX = 1f;
        else if (movement.x < -0.001f)
            facingX = -1f;

        animator.SetFloat("FacingX", facingX);
        animator.SetBool("IsWalking", isWalking);

        visual.rotation = Quaternion.identity;

        lastPosition = transform.position;
    }



}
