using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using Newtonsoft.Json;

public class BuildingManager : MonoBehaviour
{
    public static BuildingManager Instance {get; private set;}

    void Awake(){
        if(Instance == null){
            Instance = this;
            LoadBuildingData();
        }else{
            Destroy(gameObject);
        }
    }
    private void LoadBuildingData(){
        TextAsset jsonFile = Resources.Load<TextAsset>("JSON/BuildingDetails");
        if(jsonFile == null){
            Debug.LogError("Building Details JSON file not found in Resources/JSON/BuildingDetails.json");
            return;
        }
        string jsonString = jsonFile.text;
        try
        {
            List<BuildingBlueprint> loadedBlueprints = JsonConvert.DeserializeObject<List<BuildingBlueprint>>(jsonString);
            if(loadedBlueprints != null){
                GlobalHelpers.SetAllBlueprints(loadedBlueprints);
                Debug.Log($"Loaded {loadedBlueprints.Count} Blueprints.");
            }
            else
            {
                Debug.LogError("Failed to deserialize building blueprint data. Check JSON format and C# classes.");
            }
        }
        catch(System.Exception e){
            Debug.LogError($"Error parsing Building Blueprint JSON: {e.Message}");
        }
    }
}
