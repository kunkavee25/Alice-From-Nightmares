using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class SpiritEye : MonoBehaviour
{

    

    public bool isLeftEye;

    [SerializeField] private Volume LeftEyeVolume;
    [SerializeField] private float TransitionSpeed;

    [SerializeField] private float VisionDrainSpeed;
    [SerializeField] private float VisionRecoverySpeed;
    [SerializeField] private float CooldownDuration;


    


    private float CoolDownTimer = 0f;
    private bool isCooldown = false;

    public float VisionGauge = 100f;
    public float OriginalGauge = 100f;
    

    [Header("UI SETTING")]

    [SerializeField] private Image VisionGaugeFill;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color cooldownColor = Color.red;




    void Start()
    {
        
        isLeftEye = false;
        VisionGauge = OriginalGauge;
        UpdateVision();
    }

 
    void Update()
    {

        if (PauseController.IsGamePaused) return;


        float targetWeight = isLeftEye ? 1f : 0f;

        LeftEyeVolume.weight = Mathf.MoveTowards(LeftEyeVolume.weight, targetWeight, TransitionSpeed * Time.deltaTime);

        

        if (isCooldown)
        {

            CoolDownTimer -= Time.deltaTime;

            if (CoolDownTimer <= 0f)
            {

                isCooldown = false;

            }

            


        }

        






        float direction = isLeftEye ? -VisionDrainSpeed : VisionRecoverySpeed;

        VisionGauge += direction * Time.deltaTime;

        VisionGauge = Mathf.Clamp(VisionGauge, 0f, OriginalGauge);

            
        if (VisionGauge <= 0 && isLeftEye)
        {

            isLeftEye = false;
            AmbienceManager.SetLeftEyeAmbience(false);
            StartCooldown();

            

        }

        UpdateVision();






    }

    public void RefillGauge()
    {


        VisionGauge = OriginalGauge;

        isCooldown = false;
        CoolDownTimer = 0f;

        UpdateVision();



    }


    public void ForceCloseEye()
    {
        isLeftEye = false;

        LeftEyeVolume.weight = 0f;

        AmbienceManager.SetLeftEyeAmbience(false);
    }


    private void StartCooldown()
    {
        isCooldown = true;
        CoolDownTimer = CooldownDuration;


    }

    private void UpdateVision()
    {


        VisionGaugeFill.fillAmount = VisionGauge / OriginalGauge;

        VisionGaugeFill.color = isCooldown
            ? cooldownColor
            : normalColor;



    }

    

    

    


    public void ShiftEye(InputAction.CallbackContext context)
    {

        if (PauseController.IsGamePaused) return;

        if (isCooldown) return;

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
