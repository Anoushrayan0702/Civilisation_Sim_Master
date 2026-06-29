using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using Newtonsoft.Json;

public class TechManager : MonoBehaviour
{
    public static TechManager Instance {get; private set;}

    // Start is called before the first frame update
    void Awake()
    {
        if(Instance == null){
            Instance = this;
            LoadTechnologyData();
        }else{
            Destroy(gameObject);
        }
    }
    private void LoadTechnologyData(){
        TextAsset jsonFile = Resources.Load<TextAsset>("JSON/TechTree");
        if(jsonFile == null){
            Debug.LogError("Technology Tree JSON file not found in Resources/JSON/TechTree.json");
            return;
        }
        string jsonString = jsonFile.text;
        try
        {
            List<Technology> loadedTechs = JsonConvert.DeserializeObject<List<Technology>>(jsonString);
            if(loadedTechs != null){
                GlobalHelpers.SetAllTechs(loadedTechs);
                Debug.Log($"Loaded {loadedTechs.Count} Technologies.");
            }
            else
            {
                Debug.LogError("Failed to deserialize technology data. Check JSON format and C# classes.");
            }
        }
        catch(System.Exception e){
            Debug.LogError($"Error parsing Technology JSON: {e.Message}");
        }
    }
}
