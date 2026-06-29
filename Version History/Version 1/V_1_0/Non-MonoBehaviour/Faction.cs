//Version 1.0 (Deprecated)
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System.Text;

public class Faction
{
    public int FactionID { get; private set; }
    public string Name { get; private set; }
    public List<int> People { get; private set; }
    public Dictionary<ResourceType, float> Stockpile { get; private set; }
    public List<int> OwnedCells { get; private set; }
    public int Population { get; private set; }
    public int MeanLifespan;
    public float FoodPerPerson;
    public float WaterPerPerson;
    private Dictionary<ResourceType, float> GatherRate;

    private int oldAgeDeaths = 0;
    private int NonOldAgeDeaths = 0;
    private int TotalBorn = 0;

    //Initialisation
    public Faction(string name, int StartCellID)
    {
        FactionID = GlobalHelpers.GetNextFactionID();
        Name = name;
        People = new List<int>();
        Stockpile = new Dictionary<ResourceType, float>();
        OwnedCells = new List<int>();
        OwnedCells.Add(StartCellID);
        Population = 0;
        MeanLifespan = 60;
        FoodPerPerson = 0.5f;
        WaterPerPerson = 0.5f;
        GatherRate = new Dictionary<ResourceType, float>();
        //Sets up the initial Stockpile
        foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
        {
            Stockpile.Add(type, 0);
            if (type != ResourceType.Food && type != ResourceType.Water)
            {
                Stockpile[type] = UnityEngine.Random.Range(5f, 10f);
            }
        }
        Stockpile[ResourceType.Food] = 30f;
        Stockpile[ResourceType.Water] = 30f;
        //Sets up GatherRate dictionary
        foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
        {
            GatherRate.Add(type, 2.0f);
        }
    }
    //Methods to safely add and remove people
    public void AddPerson(int personID)
    {
        Mortal person = GlobalHelpers.FindPersonFromID(personID);
        if (person != null)
        {
            if (!People.Contains(personID))
            {
                People.Add(personID);
                person.CurrentFaction = this;
                Population++;
            }
        }
    }
    public void RemovePerson(int personID)
    {
        Mortal person = GlobalHelpers.FindPersonFromID(personID);
        if (person != null)
        {
            if (People.Remove(personID))
            {
                if (person.CurrentFaction == this)
                {
                    person.CurrentFaction = null;
                }
                Population--;
            }
        }
    }
    //General Faction Maintenance method, called by GameManager
    public void GeneralFactionMaintenance()
    {
        int initalPop = Population;

        //Call OldAgeDeath
        oldAgeDeaths = OldAgeDeath();

        //Decrease Resources, Get how many will die
        int NumToKill = DecreaseResources_and_get_Deficit();

        //Kill from starvation and dehydration
        KillFromStarvation(NumToKill);
        //Will use this later
        NonOldAgeDeaths = Mathf.Max(initalPop - Population - oldAgeDeaths, 0);

        //Assign Workers (Function, defined elsewhere in this file)
        AssignWorkers();

        //Reproduction, only if there are enough resources
        TotalBorn = Reproduce();

    }
    public void LogFactionData()
    {
        StringBuilder sb = new StringBuilder();

        sb.AppendLine($"-> Turn {GameManager.Instance.currentTurn}: [{Name} Data]:");
        sb.AppendLine($"   ->Number of deaths due to old age: {oldAgeDeaths}");
        sb.AppendLine($"   ->Number of deaths due to other reasons: {NonOldAgeDeaths}");
        sb.AppendLine($"   ->Total number of deaths: {oldAgeDeaths + NonOldAgeDeaths}");
        sb.AppendLine($"   ->Total number of births: {TotalBorn}");
        sb.AppendLine($"   ->Total population: {Population}");

        sb.AppendLine($"   ->Stockpile:");
        if (Stockpile.Count == 0)
        {
            sb.AppendLine("   ->Stockpile is empty.");
        }
        else
        {
            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
            {
                if (Stockpile.TryGetValue(type, out float resourceAmount))
                {
                    sb.AppendLine($"     ->{type}: {resourceAmount:F2}");
                }
                else
                {
                    sb.AppendLine($"     ->{type}: 0.00");
                }
            }
        }
        sb.AppendLine("   ->Owned Cells:");
        foreach (int CellID in OwnedCells)
        {
            Cell curCell = GlobalHelpers.FindCellFromID(CellID);
            if (curCell != null)
            {
                sb.AppendLine($"     ->CellID: {CellID}, Cell Position: [X: {curCell.X}, Y: {curCell.Y}], Cell Terrain: {curCell.Terrain}");
            }
        }
        Debug.Log(sb.ToString());
        sb.Clear();
    }
    private int OldAgeDeath()
    {
        //Kill everybody who's too old
        List<int> OldAgeToKill = new List<int>();
        foreach (int personID in People)
        {
            //Each person has a chance of dying, based on their age relative to the Mean Lifespan. If more than 5 years older than the Mean Lifespan, they will always be killed
            float RandVal = UnityEngine.Random.Range(0f, 1f);
            Mortal person = GlobalHelpers.FindPersonFromID(personID);
            if (person.Age < (MeanLifespan - 10))
            {
                continue;
            }
            else if (person.Age < (MeanLifespan - 5))
            {
                if (RandVal > 0.5f)
                {
                    OldAgeToKill.Add(personID);
                }
            }
            else if (person.Age < MeanLifespan)
            {
                if (RandVal > 0.4f)
                {
                    OldAgeToKill.Add(personID);
                }
            }
            else if (person.Age < (MeanLifespan + 5))
            {
                if (RandVal > 0.2f)
                {
                    OldAgeToKill.Add(personID);
                }
            }
            else
            {
                OldAgeToKill.Add(personID);
            }
        }
        int oldAgeDeathsTemp = OldAgeToKill.Count;
        foreach (int personID in OldAgeToKill)
        {
            Mortal person = GlobalHelpers.FindPersonFromID(personID);
            RemovePerson(personID);
            person.Die();
        }
        return oldAgeDeathsTemp;
    }
    private int DecreaseResources_and_get_Deficit()
    {
        //Reduce food and water according to population
        Stockpile[ResourceType.Food] -= Population * FoodPerPerson;
        Stockpile[ResourceType.Water] -= Population * WaterPerPerson;
        float deficitFood = 0;
        float deficitWater = 0;
        if (Stockpile[ResourceType.Food] < 0)
        {
            deficitFood = Stockpile[ResourceType.Food];
            Stockpile[ResourceType.Food] = 0;
        }
        if (Stockpile[ResourceType.Water] < 0)
        {
            deficitWater = Stockpile[ResourceType.Water];
            Stockpile[ResourceType.Water] = 0;
        }

        //Work out how many to kill based on deficit - 1 person killed per 5 points of deficit
        float NumPeopleToKill = 0;
        NumPeopleToKill += Mathf.Max(0, (-1f) * deficitFood * (0.2f));
        NumPeopleToKill += Mathf.Max(0, (-1f) * deficitWater * (0.2f));
        NumPeopleToKill = Mathf.Min(NumPeopleToKill, People.Count);
        int _NumPeopleToKill = Mathf.FloorToInt(NumPeopleToKill);
        return _NumPeopleToKill;
    }
    private void KillFromStarvation(int NumToKill)
    {
        //Gets list of people, shuffles it, then kills the first NumToKill people
        List<int> CurrentPop = new List<int>(People);
        System.Random rng = new System.Random();
        int n = CurrentPop.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            int value = CurrentPop[k];
            CurrentPop[k] = CurrentPop[n];
            CurrentPop[n] = value;
        }
        for (int i = 0; i < NumToKill; i++)
        {
            int personToKill = CurrentPop[i];
            Mortal person = GlobalHelpers.FindPersonFromID(personToKill);
            RemovePerson(personToKill);
            person.Die();
        }
    }
    private void AssignWorkers()
    {
        //Gets the number of resource types and builds a dictionary of their priorities
        int NumResourceTypes = System.Enum.GetValues(typeof(ResourceType)).Length;
        int OtherTypes = NumResourceTypes - 2;
        Dictionary<ResourceType, float> PriorityDict = new Dictionary<ResourceType, float>();
        foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
        {
            PriorityDict.Add(type, 0);
            if (type != ResourceType.Food && type != ResourceType.Water)
            {
                PriorityDict[type] = OtherTypes > 0 ? 0.5f / (NumResourceTypes - 2) : 0;
            }
        }
        PriorityDict[ResourceType.Food] = 0.25f;
        PriorityDict[ResourceType.Water] = 0.25f;

        //Assigns workers to gather each resource
        int TotalRemainingPop = Population;
        int FoodGatherers = Mathf.FloorToInt(Population * PriorityDict[ResourceType.Food]);
        TotalRemainingPop -= FoodGatherers;
        int WaterGatherers = Mathf.FloorToInt(Population * PriorityDict[ResourceType.Water]);
        TotalRemainingPop -= WaterGatherers;
        Gather(ResourceType.Food, FoodGatherers);
        Gather(ResourceType.Water, WaterGatherers);
        foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
        {
            if (type != ResourceType.Food && type != ResourceType.Water)
            {
                if (TotalRemainingPop <= 0) // No more population left, stop
                {
                    break;
                }
                int DesiredNumGatherers = Mathf.FloorToInt(Population * PriorityDict[type]);
                int ActualNumGatherers = Mathf.Min(DesiredNumGatherers, TotalRemainingPop);
                if (ActualNumGatherers > 0)
                {
                    Gather(type, ActualNumGatherers);
                    TotalRemainingPop = Mathf.Max(0, TotalRemainingPop - ActualNumGatherers);
                }
            }
        }
        if (TotalRemainingPop > 0)
        {
            Gather(ResourceType.Food, TotalRemainingPop);
            TotalRemainingPop = 0;
        }
    }
    private void Gather(ResourceType resource, int NumAssigned)
    {
        float GatherAmount = NumAssigned * UnityEngine.Random.Range(GatherRate[resource] - 0.3f, GatherRate[resource] + 0.3f);
        foreach (int CellID in OwnedCells)
        {
            Cell curCell = GlobalHelpers.FindCellFromID(CellID);
            if (curCell.Resources[resource] >= GatherAmount)
            {
                Stockpile[resource] += GatherAmount;
                curCell.SubtractResource(resource, GatherAmount);
                break;
            }
            else
            {
                Stockpile[resource] += curCell.Resources[resource];
                curCell.SubtractResource(resource, curCell.Resources[resource]);
                GatherAmount -= curCell.Resources[resource];
            }
        }
    }
    private int Reproduce()
    {
        int TotalBorn = 0;
        //Checks for resources
        if ((Stockpile[ResourceType.Food] >= Population * 2 * FoodPerPerson) && (Stockpile[ResourceType.Water] >= Population * 2 * WaterPerPerson))
        {
            //Creates a list of eligible parents
            List<int> EligibleParents = new List<int>();
            foreach (int ID_o in People)
            {
                Mortal person = GlobalHelpers.FindPersonFromID(ID_o);
                if (person.Age <= 40)
                {
                    EligibleParents.Add(ID_o);
                }
            }
            //Shuffles the list
            System.Random rng = new System.Random();
            int n = EligibleParents.Count;
            while (n > 1)
            {
                n--;
                //Working backwards, so we exclude all already covered indices - the argument is the max value of the integer
                int k = rng.Next(n + 1);
                int value = EligibleParents[k];
                EligibleParents[k] = EligibleParents[n];
                EligibleParents[n] = value;
            }
            //Forms pairs of parents, gets 0-1 children for each
            for (int i = 0; i < EligibleParents.Count - 1; i += 2)
            {
                int parent1ID = EligibleParents[i];
                int parent2ID = EligibleParents[i + 1];

                Mortal parent1 = GlobalHelpers.FindPersonFromID(parent1ID);
                Mortal parent2 = GlobalHelpers.FindPersonFromID(parent2ID);
                if (parent1 != null && parent2 != null && parent1.isAlive && parent2.isAlive && parent1ID != parent2ID)
                {
                    int numBorn = UnityEngine.Random.Range(0, 2);
                    while (numBorn > 0)
                    {
                        //Creates and adds new child to lists
                        float Rand = UnityEngine.Random.Range(0f, 1f);
                        int newCell = Rand < 0.5f ? parent1.CurrentCell : parent2.CurrentCell;
                        Mortal child = new Mortal(GlobalHelpers.GetNextPersonID(), newCell, this);
                        GlobalHelpers.AddMortal(child);
                        GlobalHelpers.FindCellFromID(newCell).AddPerson(child.ID);
                        AddPerson(child.ID);
                        numBorn--;
                        TotalBorn++;
                    }
                }
            }
        }
        return TotalBorn;
    }
}
