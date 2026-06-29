using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TechnologyEffect
{
    public string type;
    public ResourceType resource;
    public float amount;
    public TerrainType source;
    public string appliesTo;
    public List<int> unlockedBuildings;
}
[Serializable]
public class Technology{
    public int id;
    public string name;
    public string description;
    public List<int> prerequisites;
    public int knowledgeCost;
    public int researchPoints;
    public Dictionary<ResourceType, float> resourceCosts;
    public List<TechnologyEffect> effects;    
}