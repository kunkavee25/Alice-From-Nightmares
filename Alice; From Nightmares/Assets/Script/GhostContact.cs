using UnityEngine;

public class GhostContact : MonoBehaviour
{

    [SerializeField] private NightManager nightManager;
    [SerializeField] private bool canCatchPlayer = true;

    private void Awake()
    {
        if (nightManager == null)
            nightManager = FindFirstObjectByType<NightManager>();
    }


    public void SetCanCatchPlayer(bool value)
    {
        canCatchPlayer = value;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!canCatchPlayer) return;
        if (PauseController.IsGamePaused) return;

        if (other.CompareTag("Player"))
        {
            nightManager.GameOver();
        }
    }




}
