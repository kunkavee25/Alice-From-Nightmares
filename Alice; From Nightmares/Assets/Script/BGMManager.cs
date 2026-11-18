using UnityEngine;


public enum BGMType
{
    None,
    Menu,
    Maze,
    Forest,
    Lake
}

public class BGMManager : MonoBehaviour
{

    public static BGMManager Instance;

    public BGMType CurrentBGM { get; private set; }

    private AudioSource  audioSource;

    public AudioClip backgroundMusic;


    private void Awake()
    {
        
        if (Instance == null)
        {

            Instance = this;
            audioSource = GetComponent<AudioSource>();

        }
        else
        {

            Destroy(gameObject);

        }

    }

    private void Start()
    {

        //PlayBackgroundMusic(false, backgroundMusic);


    }

    public static void SetVolume(float volume)
    {

        Instance.audioSource.volume = volume;


    }

    public static void PlayBackgroundMusic(bool resetSong,AudioClip audioClip)
    {


        if (audioClip == null)
            return;

        
        if (Instance.audioSource.clip == audioClip &&
            Instance.audioSource.isPlaying)
            return;


        Instance.audioSource.Stop();
        Instance.audioSource.clip = audioClip;
        Instance.audioSource.Play();
    }

    public static void PauseBackgroundMusic()
    {

        Instance.audioSource.Pause();

    }


}






