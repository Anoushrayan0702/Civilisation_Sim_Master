//Version 1.1
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum TerrainType
{
    Grassland,
    Forest,
    Mountain,
    Freshwater,
    Ocean,
    Desert
}
[System.Serializable]
public class Cell
{
    public int CellID { get; private set; }
    public int X { get; private set; }
    public int Y { get; private set; }
    public TerrainType Terrain { get; private set; }
    public Dictionary<ResourceType, float> Resources { get; private set; }
    private Dictionary<ResourceType, float> MaxResources { get; set; }
    private Dictionary<ResourceType, float> ResourceRegenRate { get; set; }
    //Residents are Mortals whose HomeCell is set to this cell
    public List<int> ResidentsInCellID { get; private set; }
    //This list stores Mortals who are currently in this cell
    public List<int> PeopleInCellID;
    public int OwnerID { get; private set; }
    public CellVisual AssociatedCellVisual { get; set; }
    private int BaseHousingCap;
    public int TotalHousingCap { get; private set; }

    //Initialisation
    public Cell(int x, int y, TerrainType terrain, (int x, int y) MapDims)
    {
        X = x;
        Y = y;
        Terrain = terrain;
        Resources = new Dictionary<ResourceType, float>();
        ResourceRegenRate = new Dictionary<ResourceType, float>();
        ResidentsInCellID = new List<int>();
        PeopleInCellID = new List<int>();
        OwnerID = -1;
        //Just setting BaseHousingCap to a default
        BaseHousingCap = 0;
        InitialiseResources_and_Regen();
        MaxResources = new Dictionary<ResourceType, float>(Resources);
        //Determines CellID through position
        CellID = X + MapDims.x * Y;
        TotalHousingCap = BaseHousingCap;
    }
    //Initialises the Resources and Regen Rates
    public void InitialiseResources_and_Regen()
    {
        foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
        {
            Resources.Add(type, 0);
            ResourceRegenRate.Add(type, 0);
        }
        //Food, Water, Wood regenerate in different places at different rates, Minerals don't regenerate except for Mountains, because... minerals don't regenerate
        switch (Terrain)
        {
            case TerrainType.Grassland:
                //Good deal of food, some water, little wood and minerals
                Resources[ResourceType.Food] += UnityEngine.Random.Range(250f, 400f);
                ResourceRegenRate[ResourceType.Food] += 80f;

                Resources[ResourceType.Water] += UnityEngine.Random.Range(200f, 400f);
                ResourceRegenRate[ResourceType.Water] += 60f;

                Resources[ResourceType.Wood] += UnityEngine.Random.Range(50f, 120f);
                ResourceRegenRate[ResourceType.Wood] += 40f;

                Resources[ResourceType.Minerals] += UnityEngine.Random.Range(300f, 500f);

                //High housing
                BaseHousingCap = 120;
                break;
            case TerrainType.Forest:
                //Good deal of food and water, lot of wood, little minerals
                Resources[ResourceType.Food] += UnityEngine.Random.Range(250f, 400f);
                ResourceRegenRate[ResourceType.Food] += 80f;

                Resources[ResourceType.Water] += UnityEngine.Random.Range(200f, 400f);
                ResourceRegenRate[ResourceType.Water] += 60f;

                Resources[ResourceType.Wood] += UnityEngine.Random.Range(100f, 200f);
                ResourceRegenRate[ResourceType.Wood] += 60f;

                Resources[ResourceType.Minerals] += UnityEngine.Random.Range(300f, 500f);

                //High housing
                BaseHousingCap = 120;
                break;
            case TerrainType.Mountain:
                //Little food and water, lots of minerals
                Resources[ResourceType.Food] += UnityEngine.Random.Range(150f, 300f);
                ResourceRegenRate[ResourceType.Food] += 60f;

                Resources[ResourceType.Water] += UnityEngine.Random.Range(150f, 300f);
                ResourceRegenRate[ResourceType.Water] += 60f;

                Resources[ResourceType.Minerals] += UnityEngine.Random.Range(600f, 1000f);
                ResourceRegenRate[ResourceType.Minerals] += 20f;

                //Moderate housing
                BaseHousingCap = 80;
                break;
            case TerrainType.Freshwater:
                //Food (from fish) and water
                Resources[ResourceType.Food] += UnityEngine.Random.Range(100f, 250f);
                ResourceRegenRate[ResourceType.Food] += 70f;

                Resources[ResourceType.Water] += 300f;
                ResourceRegenRate[ResourceType.Water] += 300f;

                //No housing
                break;
            case TerrainType.Ocean:
                //Food from fishing, saltwater is unusable
                Resources[ResourceType.Food] += UnityEngine.Random.Range(150f, 300f);
                ResourceRegenRate[ResourceType.Food] += 90f;

                //No housing
                break;
            case TerrainType.Desert:
                //Very little food and water, some minerals
                Resources[ResourceType.Food] += UnityEngine.Random.Range(40f, 100f);
                ResourceRegenRate[ResourceType.Food] += 50f;

                Resources[ResourceType.Water] += UnityEngine.Random.Range(30f, 70f);
                ResourceRegenRate[ResourceType.Water] += 10.0f;

                Resources[ResourceType.Minerals] += UnityEngine.Random.Range(400f, 600f);

                //Low housing
                BaseHousingCap = 30;
                break;
        }
    }
    //Methods for adding and removing residents (people who live here permanently), called by GameManager during movement
    public void AddResident(int personID)
    {
        Mortal person = GlobalHelpers.FindPersonFromID(personID);
        if (person != null)
        {
            ResidentsInCellID.Add(personID);
            person.HomeCellID = CellID;    
        }    
    }
    public void RemoveResident(int personID)
    {
        Mortal person = GlobalHelpers.FindPersonFromID(personID);
        if (person != null && ResidentsInCellID.Contains(personID))
        {
            ResidentsInCellID.Remove(personID);
            if (person.HomeCellID == CellID)
            {
                person.HomeCellID = -1;
            }
        }        
    }
    //Methods for adding and removing people currently in the cell
    public void AddPerson(int personID)
    {
        Mortal person = GlobalHelpers.FindPersonFromID(personID);
        if (person != null)
        {
            PeopleInCellID.Add(personID);
            person.CurrentCellID = CellID;
        }
    }
    public void RemovePerson(int personID)
    {
        Mortal person = GlobalHelpers.FindPersonFromID(personID);
        if (person != null && PeopleInCellID.Contains(personID))
        {
            PeopleInCellID.Remove(personID);
            if (person.CurrentCellID == CellID)
            {
                person.CurrentCellID = -1;
            }    
        }        
    }
    //Method for decreasing the amount of resources, called by Faction during gathering
    public void SubtractResource(ResourceType type, float amount)
    {
        if (Resources[type] > 0)
        {
            Resources[type] = Mathf.Max(0, Resources[type] - amount);
        }
    }
    //Method that regenerates resources according to max limits and regen rate, called by GameManager
    public void RegenerateResourceAndHandleDefaultOwner()
    {
        foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
        {
            Resources[type] = Mathf.Min(MaxResources[type], Resources[type] + ResourceRegenRate[type]);
        }
        if (ResidentsInCellID.Count == 0 && OwnerID != -1)
        {
            SetOwner(-1);
        }
    }
    public void SetOwner(int FactionID)
    {
        if (OwnerID != FactionID)
        {
            OwnerID = FactionID;    
            if (AssociatedCellVisual != null)
            {
                AssociatedCellVisual.UpdateOwnerOverlay(OwnerID);
            }
        }        
    }

}