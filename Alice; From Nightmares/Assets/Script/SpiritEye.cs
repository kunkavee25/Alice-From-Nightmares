using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class SpiritEye : MonoBehaviour
{

    

    public bool isLeftEye;

    [SerializeField] private Volume LeftEyeVolume;
    [SerializeField] private float TransitionSpeed;

    
    void Start()
    {
        isLeftEye = false;
    }

 
    void Update()
    {

        float targetWeight = isLeftEye ? 2f : 0f;

        LeftEyeVolume.weight = Mathf.MoveTowards(LeftEyeVolume.weight, targetWeight, TransitionSpeed * Time.deltaTime);

        
    }

    

    


    public void ShiftEye(InputAction.CallbackContext context)
    {

        if (context.performed)
        {

            

            if (!isLeftEye)
            {

                isLeftEye = true;
                Debug.Log("Left Eye");

                AmbienceManager.SetLeftEyeAmbience(isLeftEye);


            }
            else
            {

                isLeftEye = false;

                Debug.Log("Right Eye");

                AmbienceManager.SetLeftEyeAmbience(isLeftEye);

            }







        }


    }

}
