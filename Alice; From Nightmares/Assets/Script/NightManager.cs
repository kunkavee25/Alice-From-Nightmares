using UnityEngine;

public class NightManager : MonoBehaviour
{

    [Header("Time Setting")]

    public NightConfig NightSetting;



    public float RemainingTime;

    public bool isTimerRunning = false;

    public int CurrentNight;

    [SerializeField] SoundPreset preset;

   
    void Start()
    {
        

        StartTimer();

        AmbienceManager.PlayAmbience(preset);
        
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


    void StartNight()
    {

        if (NightSetting != null)
        {

            RemainingTime = NightSetting.GetDuration();
            CurrentNight = NightSetting.GetNightNumber();

        }
        else
        {

            Debug.Log("Not found Config");

        }



    }

    void StartTimer()
    {

        isTimerRunning = true;


    }

    void EndNight()
    {

        isTimerRunning = false;


    }



}
