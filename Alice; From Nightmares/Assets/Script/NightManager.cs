using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public class NightManager : MonoBehaviour
{

    [ContextMenu("DEBUG - Defeat Child")]
    private void DebugDefeatChild()
    {
        if (!Application.isPlaying) return;

        OnChildDefeated();
    }

    [ContextMenu("DEBUG - Skip Current Night")]
    private void DebugSkipNight()
    {
        if (!Application.isPlaying)
            return;

        if (!isTimerRunning)
            return;

        EndNight();
    }


    [Header("Time Setting")]

    public static NightManager Instance;

    

    [SerializeField] private NightConfig[] nightConfigs;


    [SerializeField] private Dialogue endingDialogue;
    private NightConfig currentConfig;
    private static bool skipNightIntro = false;
    private int currentNightNumber;
    private int currentCycleNumber;

    private List<GameObject> activeGhosts = new();
    private Coroutine spawnRoutine;



    [SerializeField] private Node[] ghostSpawnNodes;

    [SerializeField] private Transform[] ghostSpawnPoint;

    [SerializeField] private Transform player;

    [SerializeField] private SpiritEye playerSpiritEye;

    [SerializeField] private Transform AliceSpawnPoint;

    [SerializeField] private PlayerMovement movement;

    [SerializeField] private AudioSource Gameoversource;

    [SerializeField] private GameObject childSystem;

    [SerializeField] private Volume TheChildVolume;

    public NightConfig CurrentConfig => currentConfig;

    [SerializeField] private GameObject gameOverPanel;

    private bool isGameOver;


    [field: SerializeField]
    public bool IsTimeFrozen { get; set; }


    public int CurrentNightNumber =>
        SaveController.Instance.Data.currentNight;

    public int CurrentCycleNumber =>
        SaveController.Instance.Data.currentCycle;



    public float RemainingTime;

    public bool isTimerRunning = false;

    

    [SerializeField] SoundPreset preset;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }


    void Start()
    {

        StartNight();

        PauseController.SetPause(true);

        //StartTimer();

        //AmbienceManager.PlayAmbience(preset);
        
    }

    void Update()
    {

        if (isTimerRunning && !IsTimeFrozen)
        {

            if (RemainingTime > 0)
            {

                RemainingTime -= Time.deltaTime;

            }
            else
            {
                RemainingTime = 0;
                EndNight();

            }


        }

        
    }


    public void StartNight()
    {


        var data = SaveController.Instance.Data;

        Debug.Log($"Saved Night: {data.currentNight}");
        Debug.Log($"Runtime Night: {currentNightNumber}");

        PrepareNight(data.currentNight, data.currentCycle);


    }

    public void PrepareNight(int night, int cycle)
    {


        
        IsTimeFrozen = false;


        isTimerRunning = false;

        currentNightNumber = night;
        currentCycleNumber = cycle;

        currentConfig = null;

        foreach (NightConfig config in nightConfigs)
        {
            if (config.nightNumber == night &&
                config.nightCycle == cycle)
            {
                currentConfig = config;
                break;
            }
        }

        if (currentConfig == null)
        {
            Debug.LogError($"Night config not found: {night}, {cycle}");
            return;
        }

        RemainingTime = currentConfig.duration;

        Debug.Log($"Preparing Night {night}, Cycle {cycle}");
        Debug.Log($"Config: {currentConfig.name}");
        Debug.Log($"Duration: {currentConfig.duration}");
        Debug.Log($"Remaining Time: {RemainingTime}");

        Debug.Log($"Night {night} prepared: {RemainingTime}s");


        player.position = AliceSpawnPoint.position;

        movement.SetFacing(FacingDirection.Down);

        bool isRetry = skipNightIntro;
        skipNightIntro = false;

        NightIntro.Instance.PlayIntro(night, cycle, isRetry);
    }


    public void StartTimer()
    {

        if (isTimerRunning) return;

        IsTimeFrozen = false;

        if (currentConfig.enableChild)
        {
            IsTimeFrozen = true;
            AmbienceManager.Instance?.PauseAmbience();
            childSystem.SetActive(true);
            StartCoroutine(FadeChildVolume(3f));
        }

        isTimerRunning = true;



        isTimerRunning = true;

        StartCoroutine(SpawnGhosts());

        


        if (currentConfig.enablePainter)
        {


            PainterManager.Instance.StartPainter();
        }

        if (currentConfig.enableDoll)
        {
            DollManager.Instance.StartDoll(
                currentConfig.dollRequiredInteractions,
                currentConfig.dollBasementOnly
            );
        }


        Debug.Log($"Starting timer with {RemainingTime} seconds");

    }

    private IEnumerator FadeChildVolume(float duration)
    {
        float elapsed = 0f;
        float startWeight = TheChildVolume.weight;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            TheChildVolume.weight = Mathf.Lerp(
                startWeight,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            yield return null;
        }

        TheChildVolume.weight = 1f;
    }

    private IEnumerator SpawnGhosts()
    {
        foreach (GhostSpawnConfig ghost in currentConfig.ghosts)
        {
            StartCoroutine(SpawnGhost(ghost));
        }

        yield break;
    }

    private IEnumerator SpawnGhost(GhostSpawnConfig config)
    {
        yield return new WaitForSeconds(config.spawnDelay);

        if (!isTimerRunning) yield break;

        if (ghostSpawnPoint.Length == 0) yield break;

        Node spawnNode = ghostSpawnNodes[
        Random.Range(0, ghostSpawnNodes.Length)
];

        GameObject ghost = Instantiate(
            config.ghostPrefab,
            spawnNode.transform.position,
            Quaternion.identity
        );

        NPC_Controller npc = ghost.GetComponent<NPC_Controller>();

        if (npc != null)
        {
            npc.player = player;
            npc.spiritEye = playerSpiritEye;
            npc.currentNode = spawnNode;
            npc.nodeSet = spawnNode.nodeSet;
        }
        else if (ghost.TryGetComponent<Seeker>(out var seeker))
        {
            seeker.player = player;
            seeker.playerSpiritEye = playerSpiritEye;
            seeker.nodeSet = spawnNode.nodeSet;
        }

        activeGhosts.Add(ghost);


    }


    private void DespawnAllGhosts()
    {
        StopAllCoroutines();

        foreach (GameObject ghost in activeGhosts)
        {
            if (ghost != null)
                Destroy(ghost);
        }

        activeGhosts.Clear();
    }

    public void GameOver()
    {
        if (isGameOver) return;

        isGameOver = true;

        Gameoversource.Play();

        isTimerRunning = false;
        IsTimeFrozen = true;
        playerSpiritEye.ForceCloseEye();
        playerSpiritEye.RefillGauge();

        AmbienceManager.Instance.PauseAmbience();

        PauseController.SetPause(true);

        Time.timeScale = 0f;
        gameOverPanel.SetActive(true);
    }

    public void RetryNight()
    {
        Time.timeScale = 1f;
        skipNightIntro = true;
        PauseController.SetPause(false);
        playerSpiritEye.ForceCloseEye();

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        PauseController.SetPause(false);

        SceneManager.LoadScene("MainMenu");
    }



    public void OnChildDefeated()
    {
        EndNight();
    }

    async void EndNight()
    {
        Debug.Log("END NIGHT CALLED");


        playerSpiritEye.ForceCloseEye();

        playerSpiritEye.RefillGauge();

        isTimerRunning = false;

        DespawnAllGhosts();

        PainterManager.Instance.StopPainter();
        DollManager.Instance.StopDoll();

        Task fadeoutTask = ScreenFader.instance.FadeOut(5f);
        Task FadevisualBarTask = NightIntro.Instance.FadeVisualBar(0f);

        await Task.WhenAll(fadeoutTask, FadevisualBarTask);
        PauseController.SetPause(true);

        AmbienceManager.Instance.PauseAmbience();

        var data = SaveController.Instance.Data;

        Debug.Log($"Saved Night: {data.currentNight}");

        if (data.currentNight < 5)
        {

            

            data.currentNight++;

            Debug.Log($"Next Night: {data.currentNight}");

            SaveController.Instance.Savegame();

            PrepareNight(data.currentNight, data.currentCycle);

            
        }
        else
        {

            data.isGameComplete = true;
            SaveController.Instance.Savegame();
            PlayEnding();
        }


    }

    private void PlayEnding()
    {

        SaveController.Instance.Data.isGameComplete = true;
        SaveController.Instance.Savegame();

        DialogueManager.Instance.StartDialogue(
            endingDialogue,
            ReturnToMainMenu
        );




    }



}
