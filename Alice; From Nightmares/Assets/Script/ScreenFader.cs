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

    async Task Fade(float targetTransparency)
    {

        float start = canvasGroup.alpha, t = 0;


        while (t < fadeDuration)
        {

            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, targetTransparency, t / fadeDuration);

            await Task.Yield();

        }

        canvasGroup.alpha = targetTransparency;


    }

    public async Task FadeOut()
    {

        await Fade(1);
        SetDamping(Vector3.zero);



    }

    public async Task FadeIn()
    {

        await Fade(0);
        SetDamping(originalDamping);



    }

    void SetDamping(Vector3 d)
    {

        if (!positionComposer) return;

        positionComposer.Damping = d;

    }




}
