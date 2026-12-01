using UnityEngine;

public class EndingSequenc : MonoBehaviour
{

    [SerializeField] private Dialogue endingDialogue;
    [SerializeField] private GameObject endingCG;
    [SerializeField] private GameObject creditsPanel;

    private bool isPlaying;

    public async void PlayEnding()
    {
        if (isPlaying) return;
        isPlaying = true;

        PauseController.SetPause(true);
        NightManager.Instance.IsTimeFrozen = true;

        AmbienceManager.Instance?.PauseAmbience();

        await ScreenFader.instance.FadeOut(2f);

        endingCG.SetActive(true);

        await ScreenFader.instance.FadeIn(2f);

        DialogueManager.Instance.StartDialogue(
            endingDialogue, FinishEnding
        );
    }

    private async void FinishEnding()
    {
        PauseController.SetPause(true);

        await ScreenFader.instance.FadeOut(3f);

        endingCG.SetActive(false);
        creditsPanel.SetActive(true);

        await ScreenFader.instance.FadeIn(2f);
    }


}
