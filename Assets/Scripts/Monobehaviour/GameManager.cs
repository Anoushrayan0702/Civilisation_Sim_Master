using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public List<int> factions;
    public GameObject cellPrefab;
    public int currentTurn = 0;

    [Header("Map Settings")]
    public int mapWidth = 30;
    public int mapHeight = 30;
    public int numFactions = 5;
    private bool play = true;
    
    [Header("Turn Management")]
    public int framesPerTurn = 60; // How many Unity frames equal one simulation turn
    private int frameCounter = 0; // Tracks frames passed since last turn
    System.Random rng = new System.Random();
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        GlobalHelpers.cellPrefab = cellPrefab;
        GlobalHelpers.InitialiseMap(mapWidth, mapHeight);
        InitialiseFactions();
    }
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("Simulation Started");
        StartSimulation();
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            play = !play;
        }
        if (play)
        {
            //Regulates simulation speed
            frameCounter++;
            if (frameCounter >= framesPerTurn)
            {
                AdvanceTurn();
                frameCounter = 0;    
            }
        }
    }
    //Generates a Faction name and Start Cell
    private void InitialiseFactions()
    {
        string name;
        for (int i = 0; i < numFactions; i++)
        {
            name = generateName();
            int StartCellID;
            Cell StartCell;
            //Ensures StartCell is habitable - bit inefficient, but it should do given probabilities
            do
            {
                StartCellID = rng.Next(GlobalHelpers.Map.Length);
                StartCell = GlobalHelpers.FindCellFromID(StartCellID);
            } while (StartCell == null || StartCell.Terrain == TerrainType.Freshwater || StartCell.Terrain == TerrainType.Ocean || StartCell.Terrain == TerrainType.Desert);

            Faction newFac = new Faction(name, StartCellID);
            GlobalHelpers.AddFaction(newFac);
            factions.Add(newFac.FactionID);
            StartCell.SetOwner(newFac.FactionID);
        }
    }
    //Method to start the simulation
    private void StartSimulation()
    {
        //Loops through each Faction
        Faction curFac;
        foreach (int facID in factions)
        {
            curFac = GlobalHelpers.FindFactionFromID(facID);
            if (curFac != null)
            {
                //Randomly chooses a number of people to add to the Faction
                int startSpace = GlobalHelpers.FindCellFromID(curFac.OwnedCells[0]).BaseHousingCap;
                int numPeople = rng.Next(9, startSpace);
                Cell nextCell;
                while (numPeople > 0)
                {
                    //Randomly chooses one of the Faction's owned cells, and adds the people to it
                    nextCell = GlobalHelpers.FindCellFromID(curFac.OwnedCells[rng.Next(curFac.OwnedCells.Count)]);
                    if (nextCell != null)
                    {
                        Mortal newMortal = new Mortal(GlobalHelpers.GetNextPersonID(), nextCell.CellID, curFac.FactionID, rng.Next(18,25));
                        GlobalHelpers.AddMortal(newMortal);
                        curFac.AddPerson(newMortal.ID);
                        nextCell.AddResident(newMortal.ID);
                        nextCell.AddPerson(newMortal.ID);
                        GlobalHelpers.CreateApprovalDict(newMortal.ID);
                        numPeople--;
                    }
                }
            }
        }
        Debug.Log($"Factions: {factions.Count}");
    }
    private void AdvanceTurn()
    {
        GlobalHelpers.AgeUpMortals();
        Faction curFac;
        foreach (int facID in factions)
        {
            curFac = GlobalHelpers.FindFactionFromID(facID);
            if (curFac != null)
            {
                curFac.GeneralFactionMaintenance();
            }
        }
        GlobalHelpers.HandleAllDeaths();
        GlobalHelpers.ResetMortals();
        foreach (int facID in factions)
        {
            curFac = GlobalHelpers.FindFactionFromID(facID);
            if (curFac != null)
            {
                curFac.LogFactionData();
            }
        }
        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                Cell curCell = GlobalHelpers.Map[x, y];
                curCell.RegenerateResourceAndHandleDefaultOwner();
            }
        }
        currentTurn++;
    }
    //Generates a Name
    private string generateName()
    {
        //Randomly chooses a name length
        int NameLength = rng.Next(5, 12);
        string Vowels = "AEIOU";
        string Consonants = "BCDFGHJKLMNPQRSTVWXYZ";
        char[] VowelArr = Vowels.ToCharArray();
        char[] ConsonantArr = Consonants.ToCharArray();

        StringBuilder sb = new StringBuilder();
        //Chooses whether to start with a vowel or a consonant
        int startType = rng.Next(2) == 0 ? 0:1;

        for (int i = 0; i < NameLength; i++)
        {
            //Alternates random vowels and consonants
            bool isVowelTurn = (startType == 0 && i % 2 == 0) || (startType == 1 && i % 2 == 1);
            if (isVowelTurn)
            {
                sb.Append(VowelArr[rng.Next(VowelArr.Length)]);
            }
            else
            {
                sb.Append(ConsonantArr[rng.Next(ConsonantArr.Length)]);
            }    
        }
        return sb.ToString();
    }
}
