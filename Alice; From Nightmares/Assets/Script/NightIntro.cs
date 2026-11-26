using UnityEngine;

public class NightIntro : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] private NightIntroData[] nightIntros;

    private NightIntroData currentNightIntro;
    private int currentIdx;




    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }


    public void PlayIntro(int night, int cycle)
    {
        foreach (NightIntroData intro in nightIntros)
        {
            if (intro.nightNumber == night && intro.cybleNumber == cycle)
            {

                currentNightIntro = intro;
                currentIdx = 0;

                

            }

        }


    }

    


}
