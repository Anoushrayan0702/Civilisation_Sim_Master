//Version 1.1 (Depreceated)
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

public enum Direction
{
    N,
    NE,
    E,
    SE,
    S,
    SW,
    W,
    NW
}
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
                    cellVisual.Setup(Map[x,y]);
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

    //Global Death Manager, called by GameManager
    public static void HandleAllDeaths()
    {
        List<int> DeathList = new List<int>();
        foreach (Mortal person in AllPeople.Values)
        {
            if (!person.isAlive)
            {
                FindCellFromID(person.HomeCellID).RemoveResident(person.ID);
                FindCellFromID(person.CurrentCellID).RemovePerson(person.ID);
                DeathList.Add(person.ID);
            }
        }
        foreach (int pID in DeathList)
        {
            Mortal person = FindPersonFromID(pID);
            RemoveMortal(person);
        }
    }
    //Global People Reset, called by GameManager
    public static void ResetMortals()
    {
        foreach (int MortalID in AllPeople.Keys)
        {
            MoveToHome(MortalID);
            FindPersonFromID(MortalID).ChangeState(State.isIdle);
            FindPersonFromID(MortalID).currentResource = ResourceType.None;
        }
    }
    //Move functions
    public static void MoveMortal(int MortalID, int endCellID)
    {
        Mortal person = FindPersonFromID(MortalID);
        if (person != null && person.isAlive)
        {
            Cell curCell = FindCellFromID(person.CurrentCellID);
            Cell endCell = FindCellFromID(endCellID);

            curCell.RemovePerson(MortalID);
            endCell.AddPerson(MortalID);

            person.ChangeCell(endCellID);
        }
    }
    public static bool MoveAdjacent(int MortalID, Direction dir)
    {
        bool Moved = false;
        Mortal person = FindPersonFromID(MortalID);
        if (person != null && person.isAlive)
        {
            int newCellID = DetermineCellIDFromDir(dir, person.CurrentCellID);

            if (newCellID >= 0 && newCellID < Map.Length)
            {
                MoveMortal(MortalID, newCellID);
                Moved = true;
            }
            else
            {
                Moved = false;
            }
        }
        return Moved;
    }
    public static void MoveToHome(int MortalID)
    {
        Mortal person = FindPersonFromID(MortalID);
        if (person != null && person.isAlive)
        {
            MoveMortal(MortalID, person.HomeCellID);
        }
    }
    //Cell determination function
    public static int DetermineCellIDFromDir(Direction dir, int curCellID)
    {
        int newCellID = -1;
        int mapWidth = Map.GetLength(0);
        switch (dir)
        {
            case Direction.N:
                if (curCellID >= mapWidth)
                {
                    newCellID = curCellID - mapWidth;
                }
                else
                {
                    newCellID = -1;
                }
                break;
            case Direction.NE:
                if (curCellID >= mapWidth && curCellID % mapWidth != (mapWidth - 1))
                {
                    newCellID = curCellID - mapWidth + 1;
                }
                else
                {
                    newCellID = -1;
                }
                break;
            case Direction.E:
                if (curCellID % mapWidth != (mapWidth - 1))
                {
                    newCellID = curCellID + 1;
                }
                else
                {
                    newCellID = -1;
                }
                break;
            case Direction.SE:
                if (curCellID % mapWidth != (mapWidth - 1) && curCellID < (Map.Length - mapWidth))
                {
                    newCellID = curCellID + mapWidth + 1;
                }
                else
                {
                    newCellID = -1;
                }
                break;
            case Direction.S:
                if (curCellID < Map.Length - mapWidth)
                {
                    newCellID = curCellID + mapWidth;
                }
                else
                {
                    newCellID = -1;
                }
                break;
            case Direction.SW:
                if (curCellID < Map.Length - mapWidth && curCellID % mapWidth != 0)
                {
                    newCellID = curCellID + mapWidth - 1;
                }
                else
                {
                    newCellID = -1;
                }
                break;
            case Direction.W:
                if (curCellID % mapWidth != 0)
                {
                    newCellID = curCellID - 1;
                }
                else
                {
                    newCellID = -1;
                }
                break;
            case Direction.NW:
                if (curCellID % mapWidth != 0 && curCellID >= mapWidth)
                {
                    newCellID = curCellID - mapWidth - 1;
                }
                else
                {
                    newCellID = -1;
                }
                break;
            default:
                newCellID = -1;
                break;
        }
        return newCellID;
    }
    //Scramble function
    public static void ScrambleList<T>(List<T> listToScramble, System.Random rng)
    {
        int n = listToScramble.Count;
        while (n > 1)
        {
            n--;
            //Working backwards, so we exclude all already covered indices - the argument is the max value of the integer
            int k = rng.Next(n + 1);
            var value = listToScramble[k];
            listToScramble[k] = listToScramble[n];
            listToScramble[n] = value;
        }
    }
    //Random direction picker
    public static Direction PickRandomDirection(System.Random rng)
    {
        Direction[] directions = (Direction[])System.Enum.GetValues(typeof(Direction));
        int n = rng.Next(directions.Length);
        return directions[n];
    }
    //Number Determiner (subject to requirements)
    public static int ReqBasedNumDeterminer(int MaxLimit, int TotalNumber, System.Random rng)
    {
        int NumberLimit = Mathf.FloorToInt((float)TotalNumber / 2.0f);
        int NumberRequested = (NumberLimit > 0) ? rng.Next(2, NumberLimit + 1) : 0;
        NumberRequested = Mathf.Min(NumberRequested, MaxLimit);
        return NumberRequested;
    }
}