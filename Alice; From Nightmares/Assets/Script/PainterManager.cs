using System.Collections;
using UnityEngine;

public class PainterManager : MonoBehaviour
{

    public static PainterManager Instance;

    [SerializeField] private Painting[] paintings;

    [SerializeField] private float minDelay = 20f;
    [SerializeField] private float maxDelay = 40f;

    private Coroutine painterRoutine;
    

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

            
            yield return new WaitUntil(
                () => possessedPainting == null
            );
        }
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
    }

    public void ClearPossession()
    {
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
