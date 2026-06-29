using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;

public enum BuildingCapabilityType
{
    Shelter,
    Production,
    Defensive,
    Storage,
    UnitProduction,
    Cultural
}
[JsonConverter(typeof(BuildingCapabilityConverter))]
public interface IBuildingCapability
{
    BuildingCapabilityType type {get;}
}
[System.Serializable]
public class HousingCapability: IBuildingCapability
{
    [JsonIgnore]
    public BuildingCapabilityType type => BuildingCapabilityType.Shelter;
    
    public int housingCapacity {get; set;}
    public float baseDeathReduction {get; set;}

    public HousingCapability(){

    }
    public HousingCapability(int housingCapacity, float baseDeathReduction){
        this.housingCapacity = housingCapacity;
        this.baseDeathReduction = baseDeathReduction;
    }
}
[System.Serializable]
public class ProductionCapability: IBuildingCapability
{
    [JsonIgnore]
    public BuildingCapabilityType type => BuildingCapabilityType.Production;
    
    public ResourceType outputResource {get; set;}
    public float productionRatePerWorker {get; set;}
    public int maxWorkers {get; set;}
    public List<int> CurrentWorkers {get; private set;}

    public ProductionCapability(){

    }    
    public ProductionCapability(ResourceType output, float prodRate, int maxWorkers){
        this.outputResource = output;
        this.productionRatePerWorker = prodRate;
        this.maxWorkers = maxWorkers;
        CurrentWorkers = new List<int>();
    }

    public bool AddWorker(int mortalID){
        Mortal person = GlobalHelpers.FindPersonFromID(mortalID);
        if (CurrentWorkers.Count < maxWorkers && !CurrentWorkers.Contains(mortalID) && person.isAlive)
        {
            CurrentWorkers.Add(mortalID);
            return true;
        }
        return false;
    }
    public bool RemoveWorker(int mortalID){
        return CurrentWorkers.Remove(mortalID);
    }
}