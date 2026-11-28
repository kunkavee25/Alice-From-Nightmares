using System.Collections;
using UnityEngine;

public class PainterManager : MonoBehaviour
{

    public static PainterManager Instance;

    [SerializeField] private Painting[] paintings;

    [SerializeField] private float minDelay = 20f;
    [SerializeField] private float maxDelay = 40f;
    [SerializeField] private float timeLimit = 30f;

    [SerializeField] private AudioSource possessionSource;

    private Coroutine painterRoutine;

    [field: SerializeField]
    public float RemainingTime { get; private set; }

    private Painting possessedPainting;
    private bool isActive;

    private void Awake()
    {
        Instance = this;
    }

    public void StartPainter()
    {

        if (isActive) return;


        isActive = true;

        painterRoutine = StartCoroutine(PainterLoop());
    }

    private IEnumerator PainterLoop()
    {
        while (isActive)
        {
            float delay = Random.Range(minDelay, maxDelay);

            yield return new WaitForSeconds(delay);

            PossessRandomPainting();

            RemainingTime = timeLimit;


            while (possessedPainting != null && RemainingTime > 0)
            {
                if (!PauseController.IsGamePaused)
                {
                    RemainingTime -= Time.deltaTime;
                }

                yield return null;
            }

            RemainingTime = Mathf.Max(0, RemainingTime);

            if (possessedPainting != null)
            {
                OnPainterTimeout();
                yield break;
            }

            
        }
    }


    private void OnPainterTimeout()
    {

        Debug.Log("DEAD DEAD DEAD PAINTER KILEED!");

        ClearPossession();

    }


    public void PossessRandomPainting()
    {
        if (!isActive || paintings.Length == 0)
            return;

        if (possessedPainting != null)
            return;

        possessedPainting = paintings[
            Random.Range(0, paintings.Length)
        ];

        possessedPainting.SetPossessed(true);
        possessionSource.Play();

    }

    public void ClearPossession()
    {
        possessionSource.Stop();

        if (possessedPainting == null)
            return;

        possessedPainting.SetPossessed(false);
        possessedPainting = null;
    }

    public void StopPainter()
    {

        isActive = false;

        if (painterRoutine != null)
        {
            StopCoroutine(painterRoutine);
            painterRoutine = null;
        }

        ClearPossession();



    }


}
