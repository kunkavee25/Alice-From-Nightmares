using System.Threading.Tasks;
using Unity.Cinemachine;
using UnityEngine;

public class ScreenFader : MonoBehaviour
{

    public static ScreenFader instance;

    [SerializeField] CanvasGroup canvasGroup;
    [SerializeField] float fadeDuration = 0.5f;
    [SerializeField] private CinemachineCamera vcam;

    private CinemachinePositionComposer positionComposer;
    Vector3 originalDamping;

    
    private void Awake()
    {

        if (instance == null) instance = this;
        else Destroy(gameObject);

        if (vcam != null)
        {
            positionComposer = vcam.GetComponent<CinemachinePositionComposer>();
        }

        if (positionComposer == null)
        {
            Debug.LogError("CinemachinePositionComposer component is missing");
        }


        originalDamping = positionComposer.Damping;

        

    }

    async Task Fade(float targetTransparency, float duration)
    {

        float start = canvasGroup.alpha, t = 0;


        while (t < duration)
        {

            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, targetTransparency, t / duration);

            await Task.Yield();

        }

        canvasGroup.alpha = targetTransparency;


    }

    public async Task FadeOut(float? duration = null)
    {

        await Fade(1,duration ?? fadeDuration);
        SetDamping(Vector3.zero);



    }

    public async Task FadeIn(float? duration = null)
    {

        await Fade(0, duration ?? fadeDuration);
        SetDamping(originalDamping);



    }

    void SetDamping(Vector3 d)
    {

        if (!positionComposer) return;

        positionComposer.Damping = d;

    }




}
