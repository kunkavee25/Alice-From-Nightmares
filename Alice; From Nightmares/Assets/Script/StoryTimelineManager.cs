using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public class StoryTimelineManager : MonoBehaviour
{

    public static StoryTimelineManager Instance;

    [SerializeField] private PlayableDirector mioStory1;
    [SerializeField] private PlayableDirector mioStory2;
    [SerializeField] private Dialogue[] dialogues;

    private PlayableDirector director;

    private void Awake()
    {
        Instance = this;
    }

    public async Task PlayStory(int storyIndex)
    {
        director = storyIndex switch
        {
            1 => mioStory1,
            2 => mioStory2,
            _ => null
        };

        if (director == null) return;

        var completion = new TaskCompletionSource<bool>();

        void OnStopped(PlayableDirector d)
        {
            completion.TrySetResult(true);
        }

        director.stopped += OnStopped;

        director.time = 0;
        director.Play();

        await completion.Task;

        director.stopped -= OnStopped;
    }

    public void PlayDialogue(int index)
    {
        if (index < 0 || index >= dialogues.Length)
            return;

        director.Pause();

        DialogueManager.Instance.StartDialogue(
            dialogues[index],
            ResumeTimeline
        );
    }

    private void ResumeTimeline()
    {
        PauseController.SetPause(true);
        director.Resume();
    }






}
