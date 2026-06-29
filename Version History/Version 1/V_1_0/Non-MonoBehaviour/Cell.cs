//Version 1.0 (Deprecated)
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
    public int CellID {get; private set;}
    public int X {get; private set;}
    public int Y {get; private set;}
    public TerrainType Terrain {get; private set;}
    public Dictionary<ResourceType,float> Resources {get; private set;}
    private Dictionary<ResourceType,float> MaxResources {get; set;}
    private Dictionary<ResourceType,float> ResourceRegenRate {get; set;}
    private List<int> _PeopleInCellID;
    public IReadOnlyList<int> PeopleInCellID => _PeopleInCellID;
    public Faction Owner {get; set;}

    //Initialisation
    public Cell (int x, int y, TerrainType terrain, (int x,int y) MapDims){
        X = x;
        Y = y;
        Terrain = terrain;
        Resources = new Dictionary<ResourceType,float>();
        ResourceRegenRate = new Dictionary<ResourceType,float>();
        _PeopleInCellID = new List<int>();
        Owner = null;
        InitialiseResources_and_Regen();
        MaxResources = new Dictionary<ResourceType,float>(Resources);
        //Determines CellID through position
        CellID = X + MapDims.x*Y;
    }
    //Initialises the Resources and Regen Rates
    public void InitialiseResources_and_Regen(){
        foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType))){
            Resources.Add(type,0);
            ResourceRegenRate.Add(type,0);
        }
        //Food, Water, Wood regenerate in different places at different rates, Minerals don't regenerate except for Mountains, because... minerals don't regenerate
        switch(Terrain){
            case TerrainType.Grassland:
            //Good deal of food, some water, little wood and minerals
                Resources[ResourceType.Food] += UnityEngine.Random.Range(5f,15f);
                ResourceRegenRate[ResourceType.Food] += 5;

                Resources[ResourceType.Water] += UnityEngine.Random.Range(5f,20f);
                ResourceRegenRate[ResourceType.Water] += 4;

                Resources[ResourceType.Wood] += UnityEngine.Random.Range(1f,6f);
                ResourceRegenRate[ResourceType.Wood] += 3;
                
                Resources[ResourceType.Minerals] += UnityEngine.Random.Range(10f,20f);
                break;
            case TerrainType.Forest:
            //Good deal of food and water, lot of wood, little minerals
                Resources[ResourceType.Food] += UnityEngine.Random.Range(5f,10f);
                ResourceRegenRate[ResourceType.Food] += 5;
                
                Resources[ResourceType.Water] += UnityEngine.Random.Range(3f,10f);
                ResourceRegenRate[ResourceType.Water] += 4;

                Resources[ResourceType.Wood] += UnityEngine.Random.Range(10f,20f);
                ResourceRegenRate[ResourceType.Wood] += 6;

                Resources[ResourceType.Minerals] += UnityEngine.Random.Range(10f,20f);
                break;
            case TerrainType.Mountain:
            //Little food and water, lots of minerals
                Resources[ResourceType.Food] += UnityEngine.Random.Range(1f,5f);
                ResourceRegenRate[ResourceType.Food] += 4;

                Resources[ResourceType.Water] += UnityEngine.Random.Range(1f,5f);
                ResourceRegenRate[ResourceType.Water] += 3;

                Resources[ResourceType.Minerals] += UnityEngine.Random.Range(30f,50f);
                ResourceRegenRate[ResourceType.Minerals] += 1.0f;
                break;
            case TerrainType.Freshwater:
            //Food (from fish) and water
                Resources[ResourceType.Food] += UnityEngine.Random.Range(5f,10f);
                ResourceRegenRate[ResourceType.Food] += 5;

                Resources[ResourceType.Water] += 30;
                ResourceRegenRate[ResourceType.Water] += 30;
                break;
            case TerrainType.Ocean:
            //Food from fishing, saltwater is unusable
            Resources[ResourceType.Food] += UnityEngine.Random.Range(5f,15f);
                ResourceRegenRate[ResourceType.Food] += 6;
                break;
            case TerrainType.Desert:
            //Very little food and water, some minerals
                Resources[ResourceType.Food] += UnityEngine.Random.Range(1f,3f);
                ResourceRegenRate[ResourceType.Food] += 3;
                
                Resources[ResourceType.Water] += UnityEngine.Random.Range(0f,2f);
                ResourceRegenRate[ResourceType.Water] += 0.50f;

                Resources[ResourceType.Minerals] += UnityEngine.Random.Range(20f,30f);
                break;
        }
    }
    //Methods for adding and removing people, called by GameManager during movement
    public void AddPerson(int personID){
        Mortal person = GlobalHelpers.FindPersonFromID(personID);
        _PeopleInCellID.Add(personID);
        person.CurrentCell = this.CellID;
    }
    public void RemovePerson(int personID){
        Mortal person = GlobalHelpers.FindPersonFromID(personID);
        _PeopleInCellID.Remove(personID);
        if(person.CurrentCell == this.CellID){
            person.CurrentCell = -1;
        }
    }
    //Method for decreasing the amount of resources, called by Faction during gathering
    public void SubtractResource(ResourceType type, float amount){
        if(Resources[type] > 0){
            Resources[type] = Mathf.Max(0, Resources[type] - amount);
        }
    }
    //Method that regenerates resources according to max limits and regen rate, called by GameManager
    public void RegenerateResource(){
        foreach(ResourceType type in System.Enum.GetValues(typeof(ResourceType))){
            Resources[type] = Mathf.Min(MaxResources[type],Resources[type] + ResourceRegenRate[type]);
        }
    }

}