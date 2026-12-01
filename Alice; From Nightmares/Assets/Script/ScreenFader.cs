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
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        if (vcam != null)
        {
            positionComposer =
                vcam.GetComponent<CinemachinePositionComposer>();
        }

        if (positionComposer != null)
        {
            originalDamping = positionComposer.Damping;
        }
        else
        {
            Debug.LogError(
                "CinemachinePositionComposer component is missing"
            );
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }




    async Task Fade(float targetTransparency, float duration)
    {

        if (this == null || canvasGroup == null)
            return;

        float start = canvasGroup.alpha;
        float t = 0f;

        while (t < duration)
        {
            if (this == null || canvasGroup == null)
                return;

            t += Time.unscaledDeltaTime;

            canvasGroup.alpha = Mathf.Lerp(
                start,
                targetTransparency,
                t / duration
            );

            await Task.Yield();
        }

        if (this == null || canvasGroup == null)
            return;

        canvasGroup.alpha = targetTransparency;



    }

    public async Task FadeOut(float? duration = null)
    {
        await Fade(1f, duration ?? fadeDuration);

        if (this == null) return;

        SetDamping(Vector3.zero);
    }

    public async Task FadeIn(float? duration = null)
    {
        await Fade(0f, duration ?? fadeDuration);

        if (this == null) return;

        SetDamping(originalDamping);
    }



    void SetDamping(Vector3 d)
    {

        if (!positionComposer) return;

        positionComposer.Damping = d;

    }




}
