using System.Collections;
using System.Threading.Tasks;
using UnityEngine;



public class PainterManager : MonoBehaviour
{

    public static PainterManager Instance;

    private bool forceSpawnPainter;

    [ContextMenu("DEBUG - Summon Painter")]

    private void DebugSummonPainter()
    {
        if (!Application.isPlaying)
            return;

        if (!isActive)
        {
            Debug.LogWarning("Painter is not active!");
            return;
        }

        if (possessedPainting != null)
        {
            Debug.LogWarning("A painting is already possessed!");
            return;
        }

        forceSpawnPainter = true;

        Debug.Log("DEBUG: Painter summon requested!");
    }


    [SerializeField] private Painting[] paintings;

    [SerializeField] private SpiritEye spiritEye;

    [SerializeField] private GameObject alicePainting;

    private bool isGameOverSequence;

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

            while (delay > 0f && !forceSpawnPainter)
            {
                delay -= Time.deltaTime;
                yield return null;
            }

            forceSpawnPainter = false;


            PossessRandomPainting();

            RemainingTime = timeLimit;


            while (possessedPainting != null && RemainingTime > 0)
            {
                if (!PauseController.IsGamePaused)
                {
                    RemainingTime -= Time.deltaTime;

                    float darkness = 1f - (RemainingTime / timeLimit);


                    foreach (Painting painting in paintings)
                    {
                        if (painting != null)
                            painting.SetDarkness(darkness);
                    }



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


    private async void OnPainterTimeout()
    {

        if (isGameOverSequence) return;


        isGameOverSequence = true;
        spiritEye.ForceCloseEye();
        VolumeController.Instance.ResetAllVolumes();


        PauseController.SetPause(true);
        NightManager.Instance.IsTimeFrozen = true;

        possessionSource.Stop();
        AmbienceManager.Instance?.PauseAmbience();

        await ScreenFader.instance.FadeOut(0.5f);

        alicePainting.SetActive(true);

        await ScreenFader.instance.FadeIn(0.5f);

        await Task.Delay(3000);

        if (this == null) return;

        NightManager.Instance.GameOver();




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
        DialogueManager.Instance.ShowSubtitle("There is something trying to break free from the painting. I need to find it.", 6f);

    }

    public void ClearPossession()
    {
        possessionSource.Stop();

        if (possessedPainting == null)

            return;

        ResetPaintingVisuals();
        possessedPainting.SetPossessed(false);
        possessedPainting = null;
    }

    private void ResetPaintingVisuals()
    {
        foreach (Painting painting in paintings)
        {
            if (painting != null)
                painting.SetDarkness(0f);
        }
    }

    public void StopPainter()
    {

        isActive = false;

        if (painterRoutine != null)
        {
            StopCoroutine(painterRoutine);
            painterRoutine = null;
        }

        isActive = false;
        forceSpawnPainter = false;

        ClearPossession();



    }


}
