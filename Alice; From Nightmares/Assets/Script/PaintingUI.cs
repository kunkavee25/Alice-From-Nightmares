using UnityEngine;
using UnityEngine.UI;

public class PaintingUI : MonoBehaviour
{


    public static PaintingUI Instance;

    [SerializeField] private GameObject panel;
    [SerializeField] private Image pictureImage;

    public static bool isPaintingActive = false;

    


    private void Awake()
    {
        Instance = this;
        panel.SetActive(false);
    }

    public void ShowPicture(Sprite picture)
    {

       

        isPaintingActive = true;

        pictureImage.sprite = picture;
        panel.SetActive(true);


        

        
    }

    public void ClosePicture()
    {


        isPaintingActive = false;
        panel.SetActive(false);

        

        
    }


}
