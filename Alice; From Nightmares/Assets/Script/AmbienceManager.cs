using UnityEngine;
using UnityEngine.Audio;

public class AmbienceManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public static AmbienceManager Instance { get; private set; }

    [SerializeField] private AudioSource[] ambienceSource;


    


    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
     
        
    }

    private void Awake()
    {

        Instance = this;

    }


    public static void PlayAmbience(SoundPreset preset)
    {

        if (preset == null) return;


        Debug.Log("Where is this");

        


        for (int i = 0; i < preset.sounds.Length; i++)
        {

            if (i >= Instance.ambienceSource.Length) break;

            SoundLayer sound = preset.sounds[i];
            AudioSource source = Instance.ambienceSource[i];

            source.clip = sound.clip;
            source.volume = sound.volume;
            source.pitch = sound.pitch;
            source.loop = sound.loop;

            
            source.Play();

            



        }


    }

    public void ResumeAmbience()
    {
        foreach (AudioSource source in ambienceSource)
        {
            if (source != null)
                source.UnPause();
        }
    }


    public void PauseAmbience()
    {

        if (Instance == null) return;

        foreach ( AudioSource source in Instance.ambienceSource)
        {

            if (source != null)
            {
                source.Pause();

            }
            
        }

    }

    [SerializeField] private AudioMixerSnapshot normalSnapshot;
    [SerializeField] private AudioMixerSnapshot LeftEyeSnapshot;

    public static void SetLeftEyeAmbience(bool isLeftEye)
    {
        if (isLeftEye)
        {

            Instance.LeftEyeSnapshot.TransitionTo(0.3f);


        }
        else
        {

            Instance.normalSnapshot.TransitionTo(0.3f);

        }


    }

}
