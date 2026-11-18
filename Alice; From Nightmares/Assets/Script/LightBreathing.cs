using UnityEngine;
using UnityEngine.Rendering.Universal;

public class LightBreathing : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    private Light2D light2d;
    

    void Start()
    {



        light2d = GetComponent<Light2D>();
        

    }

    // Update is called once per frame

    [SerializeField] float minValue = 0.26f;
    [SerializeField] float maxValue = 0.28f;
    [SerializeField] float speed = 1f;


    void Update()
    {

        float norm = 0.5f + 0.5f * Mathf.Sin(Time.time * speed);
        float breahtingVal = Mathf.Lerp(minValue, maxValue, norm);

        if (light2d != null)
        {

            light2d.intensity = breahtingVal;

        }
        
    }
}
