using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BuildingBlueprint
{
    //Basic properties
    public int BlueprintID {get; private set;}
    public string Name {get; private set;}
    public string Description {get; private set;}
    //Construction Costs
    public Dictionary<ResourceType, float> ConstructionCosts {get; private set;}
    //Prerequisites
    public List<int> prereqTechIDs {get; private set;}
    public int TechLevel {get; private set;}
    //Size
    public int Size {get; private set;}
    //Max Health
    public int MaxHealth {get; private set;}
    //Construction Points
    public int ConstructionPoints {get; private set;}
    //Capabilities
    public List<IBuildingCapability> Capabilities {get; private set;}

    //Upgrades to and from
    public int UpgradesTo {get; private set;}
    public int UpgradesFrom {get; private set;}
    //Constructor
    public BuildingBlueprint(int ID, string name, string description, Dictionary<ResourceType, float> constructionCosts, int size, int maxHealth, int constructionPoints, List<IBuildingCapability> capabilities, List<int> prereqs, int techLevel, int upgradesTo, int upgradesFrom){
        BlueprintID = ID;
        Name = name;
        Description = description;
        ConstructionCosts = constructionCosts ?? new Dictionary<ResourceType, float>();
        Size = size;
        MaxHealth = maxHealth;
        ConstructionPoints = constructionPoints;
        Capabilities = capabilities?? new List<IBuildingCapability>();
        prereqTechIDs = prereqs?? new List<int>();
        TechLevel = techLevel;
        UpgradesTo = upgradesTo;
        UpgradesFrom = upgradesFrom;
    }
    public void AddCapability(IBuildingCapability capability){
        Capabilities.Add(capability);
    }
    public bool HasCapability(BuildingCapabilityType type){
        foreach(IBuildingCapability Cap in Capabilities){
            if(Cap.type == type){
                return true;
            }
        }
        return false;
    }
    public T GetCapability<T>(BuildingCapabilityType type) where T : class, IBuildingCapability
    {
        foreach (IBuildingCapability cap in Capabilities)
        {
            if (cap.type == type)
            {
                return cap as T;
            }
        }
        return null;
    }
}
