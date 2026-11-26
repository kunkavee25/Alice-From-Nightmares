using System.IO;


using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class SaveController : MonoBehaviour
{
    private string savelocate;

    

    public static SaveController Instance { get; private set; }


    public Savedata Data { get; private set; }



    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);

            return;
            
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        savelocate = Path.Combine(Application.persistentDataPath, "saveData.json");

    }


    void Start()
    {
        

        if (GameObject.FindGameObjectWithTag("Player") == null)
            return;

        if (Gamemanage.Continue)
        {
            Loadsave();

            Debug.Log("LOAD");

        }
        else
        {
            Debug.Log("SAVE");
            Savegame();

        }
        
        

    }





    
    public void Savegame()
    {
        File.WriteAllText(savelocate, JsonUtility.ToJson(Data, true));



    
        
    }





    public void Loadsave()
    {
        if (File.Exists(savelocate))
        {

            Data = JsonUtility.FromJson<Savedata>(File.ReadAllText(savelocate));


            

            
        }
        else
        {
            Data = new Savedata();
            Savegame();
        }
    }




    public void NewGame()
    {

        Data = new Savedata();

        Savegame();

        SceneManager.LoadScene("SampleScene");




    }

    public void ContinueGame()
    {

        Loadsave();

        SceneManager.LoadScene("SampleScene");


    }
}