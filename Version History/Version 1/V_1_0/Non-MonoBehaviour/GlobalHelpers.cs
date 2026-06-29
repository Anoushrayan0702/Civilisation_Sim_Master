//Version 1.0 (Deprecated)
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
public static class GlobalHelpers
{
    public static GameObject cellPrefab;
    //Filled by GameManager during Start
    public static Dictionary<int, Mortal> AllPeople = new Dictionary<int, Mortal>();
    public static Dictionary<int, Faction> AllFactions = new Dictionary<int, Faction>();
    //Properly created and filled by GameManager
    public static Cell[,] Map;
    public static int nextPersonID = 0;
    public static int nextFactionID = 0;
    public static int GetNextPersonID()
    {
        int currentID = nextPersonID;
        nextPersonID++;
        return currentID;
    }
    public static int GetNextFactionID()
    {
        int currentID = nextFactionID;
        nextFactionID++;
        return currentID;
    }
    //Called by GameManager
    public static void InitialiseMap(int mapWidth, int mapHeight)
    {
        Map = new Cell[mapWidth, mapHeight];
        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                TerrainType terrain = GenerateRandomTerrain();
                Map[x, y] = new Cell(x, y, terrain, (mapWidth, mapHeight));
                //Display
                Vector3 spawnPos = new Vector3(x, y, 0);
                GameObject cellVisualGameObject = Object.Instantiate(cellPrefab, spawnPos, Quaternion.identity);
                cellVisualGameObject.name = $"Cell_{x}_{y}";
                CellVisual cellVisual = cellVisualGameObject.GetComponent<CellVisual>();
                if (cellVisual != null)
                {
                    cellVisual.UpdateVisual(terrain);
                }
                else
                {
                    Debug.LogError("CellVisual script not found on instantiated prefab!");
                }
            }
        }
    }
    //Helpers
    public static Mortal FindPersonFromID(int ID)
    {
        if (AllPeople.TryGetValue(ID, out Mortal person))
        {
            return person;
        }
        else
        {
            Debug.LogError("PersonID not found!");
            return null;
        }
    }
    public static Faction FindFactionFromID(int ID)
    {
        if (AllFactions.TryGetValue(ID, out Faction faction))
        {
            return faction;
        }
        else
        {
            Debug.LogError("FactionID not found!");
            return null;
        }
    }
    public static Cell FindCellFromID(int ID)
    {
        int mapX = Map.GetLength(0);
        int mapY = Map.GetLength(1);
        int posX = ID % mapX;
        int posY = ID / mapX;
        if (posX >= 0 && posX < mapX && posY >= 0 && posY < mapY)
        {
            return Map[posX, posY];
        }
        else if (ID == -1)
        {
            return null;
        }
        else
        {
            Debug.LogError("CellID not found!");
            return null;
        }
    }
    private static TerrainType GenerateRandomTerrain()
    {
        float RandVal = UnityEngine.Random.Range(0f, 1f);
        //Really simple Terrain generation - Will update it later
        switch (RandVal)
        {
            case < 0.3f:
                return TerrainType.Grassland;
            case > 0.3f and < 0.6f:
                return TerrainType.Forest;
            case > 0.6f and < 0.8f:
                return TerrainType.Mountain;
            case > 0.8f and < 0.9f:
                return TerrainType.Freshwater;
            case > 0.9f and < 0.95f:
                return TerrainType.Desert;
            default:
                return TerrainType.Ocean;
        }
    }
    public static void AddMortal(Mortal person)
    {
        int newID = person.ID;
        AllPeople.Add(newID, person);
    }
    public static void RemoveMortal(Mortal person)
    {
        AllPeople.Remove(person.ID);
    }
    public static void AddFaction(Faction faction)
    {
        int newID = faction.FactionID;
        AllFactions.Add(newID, faction);
    }
    public static void RemoveFaction(Faction faction)
    {
        AllFactions.Remove(faction.FactionID);
    }
    //Called by Game Manager before Faction Maintenance
    public static void AgeUpMortals()
    {
        //Age-up people
        foreach (Mortal person in AllPeople.Values)
        {
            person.AgeUp();
        }
    }
}