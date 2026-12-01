using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SmallHedge.SoundManager;
using System.Threading.Tasks;

public class NightIntro : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public static NightIntro Instance;

    [SerializeField] private NightIntroData[] nightIntros;
    [SerializeField] private CanvasGroup VisualBar;

    [SerializeField] private Image CinematicPanel;
    [SerializeField] private TextMeshProUGUI CinematicText;


    private int currentNightNumber;
    private int currentCycleNumber;

    private float VisualBarRevealTime = 2f;

    private NightIntroData currentNightIntro;
    private int currentIdx;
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

        //PlayIntro(1,1);

    }

    // Update is called once per frame
    void Update()
    {
        
    }


    public void PlayIntro(int night, int cycle, bool skipIntro = false)
    {

        currentNightNumber = night;
        currentCycleNumber = cycle;

        foreach (NightIntroData intro in nightIntros)
        {
            if (intro.nightNumber == night &&
                intro.cybleNumber == cycle)
            {
                currentNightIntro = intro;
                currentIdx = 0;

                if (skipIntro)
                {
                    FinishIntro(true);
                }
                else
                {
                    DialogueManager.Instance.StartDialogue(
                        intro.dialogue,
                        () => FinishIntro(false)
                    );
                }

                return;
            }
        }



    }

     private async void FinishIntro(bool skipStory = false)
    {


        PauseController.SetPause(true);

        var config = NightManager.Instance.CurrentConfig;

        if (!skipStory && config.storyIndex != 0)
        {
            await StoryTimelineManager.Instance
                .PlayStory(config.storyIndex);
        }

        await IntroCinematic();

        AmbienceManager.PlayAmbience(preset);

        await ScreenFader.instance.FadeIn(skipStory ? 1f : 7f);
        await FadeVisualBar(1f);

        PauseController.SetPause(false);

        NightManager.Instance.StartTimer();







    }

    public async Task FadeVisualBar(float transparencyTarget)
    {
        if (VisualBar == null) return;

        float start = VisualBar.alpha;
        float t = 0f;

        while (t < VisualBarRevealTime)
        {
            if (VisualBar == null) return;

            t += Time.deltaTime;
            VisualBar.alpha = Mathf.Lerp(start, transparencyTarget, t / VisualBarRevealTime);
            await Task.Yield();
        }

        if (VisualBar != null)
            VisualBar.alpha = transparencyTarget;
    }

    private async Task IntroCinematic()
    {

        CinematicPanel.gameObject.SetActive(true);

        CinematicText.text = "ALICE; FROM NIGHTMARES";

        SoundManager.PlaySound(SoundType.clocktick);


        await Task.Delay(2000);

        CinematicText.text = $"NIGHT {currentNightNumber}";

        SoundManager.PlaySound(SoundType.clocktick);

        await Task.Delay(2000);

        CinematicText.text = "23:59";

        SoundManager.PlaySound(SoundType.clocktick);

        await Task.Delay(3500);

        CinematicText.text = "00:00";

        SoundManager.PlaySound(SoundType.bell);

        await Task.Delay(1500);

        CinematicPanel.gameObject.SetActive(false);




    }




}
