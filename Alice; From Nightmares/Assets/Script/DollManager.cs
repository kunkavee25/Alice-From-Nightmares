using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

public class DollManager : MonoBehaviour
{

    public static DollManager Instance;

    [SerializeField] private float MinDelay;
    [SerializeField] private float MaxDelay;
    [SerializeField] private GameObject dollPrefab;
    [SerializeField] private Transform[] houseSpawnPoints;
    [SerializeField] private Transform[] basementSpawnPoints;

    [SerializeField] private Transform TPbackPos;
    [SerializeField] private Transform player;

    [SerializeField] private Volume dollVolume;




    private bool isCompleting;


    private Coroutine startDollRoutine;

    private GameObject activeDoll;
    private Transform lastSpawnPoint;

    private int interactionCount;
    private int requiredInteractions;
    private bool isActive;

    private bool basementOnly;

    public bool IsActive => isActive;
    public bool IsBasementOnly => basementOnly;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }


    public bool IsTimeFrozen { get; set; }

    private IEnumerator StartDollRoutine()
    {
        float delay = Random.Range(MinDelay, MaxDelay);

        yield return new WaitForSeconds(delay);

        NightManager.Instance.IsTimeFrozen = true;

        Task transition = StartDollTransition();

        while (!transition.IsCompleted)
            yield return null;

        if (transition.IsFaulted)
            Debug.LogException(transition.Exception);

        startDollRoutine = null;
    }


    public async void StopDoll()
    {

        if (startDollRoutine != null)
        {
            StopCoroutine(startDollRoutine);
            startDollRoutine = null;
        }

        isActive = false;

        PauseController.SetPause(true);

        await ScreenFader.instance.FadeOut();

        if (activeDoll != null)
        {
            Destroy(activeDoll);
            activeDoll = null;
        }

        dollVolume.weight = 0f;

        AmbienceManager.Instance?.ResumeAmbience();

        await ScreenFader.instance.FadeIn();

        NightManager.Instance.IsTimeFrozen = false;

        PauseController.SetPause(false);


    }

    private async Task StartDollTransition()
    {
        PauseController.SetPause(true);

        await ScreenFader.instance.FadeOut();

        AmbienceManager.Instance?.PauseAmbience();

        dollVolume.weight = 1f;

        SpawnDoll();

        await ScreenFader.instance.FadeIn();

        PauseController.SetPause(false);

        if (basementOnly)
        {
            DialogueManager.Instance.ShowSubtitle(
                "Something is waiting for me in the basement...",
                5f
            );
        }
        else
        {
            DialogueManager.Instance.ShowSubtitle(
                "The air is cold... The clock has stopped ticking.",
                5f
            );
        }


    }



    private void SpawnDoll()
    {

        AmbienceManager.Instance.PauseAmbience();

        Transform[] points = basementOnly
            ? basementSpawnPoints
            : houseSpawnPoints;

        if (points.Length == 0) return;

        Transform point;

        do
        {
            point = points[Random.Range(0, points.Length)];
        }
        while (point == lastSpawnPoint && points.Length > 1);

        lastSpawnPoint = point;

        if (activeDoll == null)
        {
            activeDoll = Instantiate(
                dollPrefab,
                point.position,
                Quaternion.identity
            );

            

        }
        else
        {
            activeDoll.transform.position = point.position;
            

        }

        activeDoll.GetComponent<Doll>().SetLight(!basementOnly);

    }


    public async void OnDollFound()
    {
        if (!isActive || isCompleting) return;

        isCompleting = true;
        interactionCount++;

        PauseController.SetPause(true);

        Debug.Log($"Doll found: {interactionCount}/{requiredInteractions}");

        await ScreenFader.instance.FadeOut(0.5f);

        if (interactionCount >= requiredInteractions)
        {
            if (basementOnly)
            {
                dollVolume.weight = 0f;
                AmbienceManager.Instance?.ResumeAmbience();
            }

            CompleteEncounter();

            await ScreenFader.instance.FadeIn(0.5f);

            DialogueManager.Instance.ShowSubtitle(
                "I can't feel its presence anymore."
            );
        }
        else
        {
            SpawnDoll();

            await ScreenFader.instance.FadeIn(0.5f);

            DialogueManager.Instance.ShowSubtitle(
                "It's gone, but I can still feel its presence."
            );
        }

        PauseController.SetPause(false);

        isCompleting = false;
    }






    private async Task FadeTransition()
    {
        PauseController.SetPause(true);
        await ScreenFader.instance.FadeOut();



        player.position = TPbackPos.position;
        await ScreenFader.instance.FadeIn();
        PauseController.SetPause(false);




    }


    public void CompleteEncounter()
    {

        StopDoll();


    }

    public void StartDoll(int required, bool basement)
    {
        if (isActive) return;

        requiredInteractions = required;
        basementOnly = basement;

        interactionCount = 0;
        lastSpawnPoint = null;
        isActive = true;

        startDollRoutine = StartCoroutine(StartDollRoutine());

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
