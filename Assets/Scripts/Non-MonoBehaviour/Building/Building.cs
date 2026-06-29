using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Building
{
    //Basic Properties
    public int BuildingID {get; private set;}
    public int BlueprintID {get; private set;}
    public BuildingBlueprint Blueprint {get; private set;}
    public int CurrentCellID {get; set;}
    public int OwnerID {get; set;}
    //Properties
    public float CurrentHealth {get; set;}
    public float CurrentConstructionStatus {get;set;}
    //List of capabilities
    public List<IBuildingCapability> InstanceCapabilities {get; private set;}

    public Building(int instanceID, int blueprintID, int currentCellID, int ownerID){
        BuildingID = instanceID;
        BlueprintID = blueprintID;
        Blueprint = GlobalHelpers.FindBlueprintFromID(blueprintID);
        CurrentCellID = currentCellID;
        OwnerID = ownerID;
        CurrentHealth = Blueprint.MaxHealth;
        CurrentConstructionStatus = 0;

        InstanceCapabilities = new List<IBuildingCapability>();
        foreach(IBuildingCapability capability in Blueprint.Capabilities){
            switch(capability.type)
            {
                case BuildingCapabilityType.Production:
                    ProductionCapability prodCapBlueprint = capability as ProductionCapability;
                    InstanceCapabilities.Add(new ProductionCapability(
                        prodCapBlueprint.outputResource,
                        prodCapBlueprint.productionRatePerWorker,
                        prodCapBlueprint.maxWorkers
                    ));
                    break;
                case BuildingCapabilityType.Shelter:
                    HousingCapability houseCapBlueprint = capability as HousingCapability;
                    InstanceCapabilities.Add(new HousingCapability(
                        houseCapBlueprint.housingCapacity,
                        houseCapBlueprint.baseDeathReduction
                    ));
                    break;
                default:
                    InstanceCapabilities.Add(capability);
                    break;
            }   
        }
    }
    public bool HasCapability(BuildingCapabilityType type)
    {
        foreach (IBuildingCapability cap in InstanceCapabilities)
        {
            if (cap.type == type) return true;
        }
        return false;
    }
    public T GetCapability<T>(BuildingCapabilityType type) where T : class, IBuildingCapability
    {
        foreach (IBuildingCapability cap in InstanceCapabilities)
        {
            if (cap.type == type)
            {
                return cap as T; // Attempt to cast to the specific type
            }
        }
        return null;
    }
}
