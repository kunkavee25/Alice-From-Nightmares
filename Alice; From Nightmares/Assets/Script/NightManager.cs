using System.Threading.Tasks;
using UnityEngine;

public class NightManager : MonoBehaviour
{

    [Header("Time Setting")]

    public static NightManager Instance;

    

    [SerializeField] private NightConfig[] nightConfigs;

    private NightConfig currentConfig;

    private int currentNightNumber;
    private int currentCycleNumber;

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

        if (isTimerRunning)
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

        NightIntro.Instance.PlayIntro(night, cycle);
    }


    public void StartTimer()
    {

        isTimerRunning = true;
        Debug.Log($"Starting timer with {RemainingTime} seconds");

    }

    async void EndNight()
    {
        Debug.Log("END NIGHT CALLED");

        isTimerRunning = false;

        

        Task fadeoutTask = ScreenFader.instance.FadeOut(5f);
        Task FadevisualBarTask = NightIntro.Instance.FadeVisualBar(0f);

        await Task.WhenAll(fadeoutTask, FadevisualBarTask);
        PauseController.SetPause(true);

        AmbienceManager.PauseAmbience();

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

        }


    }



}
