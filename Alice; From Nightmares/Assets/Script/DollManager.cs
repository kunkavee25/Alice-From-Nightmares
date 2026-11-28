using System.Collections;
using UnityEngine;

public class DollManager : MonoBehaviour
{

    public static DollManager Instance;

    [SerializeField] private float MinDelay;
    [SerializeField] private float MaxDelay;
    [SerializeField] private GameObject dollPrefab;
    [SerializeField] private Transform[] houseSpawnPoints;
    [SerializeField] private Transform[] basementSpawnPoints;
    

    private Coroutine startDollRoutine;

    private GameObject activeDoll;
    private Transform lastSpawnPoint;

    private int interactionCount;
    private int requiredInteractions;
    private bool isActive;

    private bool basementOnly;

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

        NightManager.Instance.IsTimeFrozen = true;

        yield return new WaitForSeconds(delay);

        SpawnDoll();

        startDollRoutine = null;

    }

    public void StopDoll()
    {
        if (startDollRoutine != null)
        {
            StopCoroutine(startDollRoutine);
            startDollRoutine = null;
        }

        isActive = false;

        NightManager.Instance.IsTimeFrozen = false;

        if (activeDoll != null)
        {
            Destroy(activeDoll);
            activeDoll = null;
        }
    }


    private void SpawnDoll()
    {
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
    }

    public void OnDollFound()
    {

        Debug.Log($"Doll active: {isActive}");

        if (!isActive) return;

        interactionCount++;

        Debug.Log($"Doll found: {interactionCount}/{requiredInteractions}");

        if (interactionCount >= requiredInteractions)
        {
            CompleteEncounter();
            return;
        }

        SpawnDoll();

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
