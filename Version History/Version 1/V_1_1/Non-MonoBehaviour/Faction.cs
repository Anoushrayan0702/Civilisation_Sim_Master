//Version 1.1
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System.Text;

public class Faction
{
    //Faction Settings
    public int FactionID { get; private set; }
    public string Name { get; private set; }
    public List<int> People { get; private set; }
    public Dictionary<ResourceType, float> Stockpile { get; private set; }
    public List<int> OwnedCells { get; private set; }
    public int Population { get; private set; }
    public int MeanLifespan;
    public int AgeOfMaturity;
    public float FoodPerPerson;
    public float WaterPerPerson;
    private Dictionary<ResourceType, float> GatherRate;
    private int MovesPerTurn = 1;
    //Useful Data
    private int oldAgeDeaths = 0;
    private int NonOldAgeDeaths = 0;
    private int TotalBorn = 0;
    //Helper Variables
    private System.Random rng = new System.Random();
    private ResourceType[] resourceTypes = (ResourceType[])System.Enum.GetValues(typeof(ResourceType));
    private Direction[] directions = (Direction[])System.Enum.GetValues(typeof(Direction));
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
        AgeOfMaturity = 18;
        FoodPerPerson = 0.5f;
        WaterPerPerson = 0.5f;
        GatherRate = new Dictionary<ResourceType, float>();
        //Sets up the initial Stockpile
        foreach (ResourceType type in resourceTypes)
        {
            Stockpile.Add(type, 0);
            if (type != ResourceType.Food && type != ResourceType.Water && type != ResourceType.None)
            {
                Stockpile[type] = UnityEngine.Random.Range(5f, 10f);
            }
        }
        Stockpile[ResourceType.Food] = 30f;
        Stockpile[ResourceType.Water] = 30f;
        Stockpile[ResourceType.None] = 0f;
        //Sets up GatherRate dictionary
        foreach (ResourceType type in resourceTypes)
        {
            if (type != ResourceType.None)
            {
                GatherRate.Add(type, 2.5f);
            }
            else
            {
                GatherRate.Add(type, 0.0f);
            }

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
                person.CurrentFactionID = FactionID;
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
                if (person.CurrentFactionID == FactionID)
                {
                    person.CurrentFactionID = -1;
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
        //Assign Workers (Function, defined elsewhere in this file)
        AssignWorkers();
        Gather();
         //Decrease Resources, Get how many will die
        int NumToKill = DecreaseResources_and_get_Deficit();
        //Kill from starvation and dehydration
        KillFromStarvation(NumToKill);
        //Will use this later
        NonOldAgeDeaths = Mathf.Max(initalPop - Population - oldAgeDeaths, 0);
        //Reproduction, only if there are enough resources
        TotalBorn = Reproduce();

        //Claim Management
        bool willClaim = false;
        willClaim = DecideWhetherToClaim();
        if (willClaim)
        {
            ClaimNewAvailableCell();
        }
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
            foreach (ResourceType type in resourceTypes)
            {
                if (Stockpile.TryGetValue(type, out float resourceAmount) && type != ResourceType.None)
                {
                    sb.AppendLine($"     ->{type}: {resourceAmount:F2}");
                }
                else if (type != ResourceType.None)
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
                sb.AppendLine($"     ->CellID: {CellID}, Cell Position: [X: {curCell.X}, Y: {curCell.Y}], Cell Terrain: {curCell.Terrain}, Resident Population: {curCell.ResidentsInCellID.Count}");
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
            if (person != null && person.isAlive)
            {
                if (person.Age < (MeanLifespan - 10))
                {
                    continue;
                }
                else if (person.Age < (MeanLifespan - 5))
                {
                    if (RandVal > 0.6f)
                    {
                        OldAgeToKill.Add(personID);
                    }
                }
                else if (person.Age < MeanLifespan)
                {
                    if (RandVal > 0.5f)
                    {
                        OldAgeToKill.Add(personID);
                    }
                }
                else if (person.Age < (MeanLifespan + 5))
                {
                    if (RandVal > 0.3f)
                    {
                        OldAgeToKill.Add(personID);
                    }
                }
                else
                {
                    OldAgeToKill.Add(personID);
                }
            }
        }
        int oldAgeDeathsTemp = OldAgeToKill.Count;
        foreach (int personID in OldAgeToKill)
        {
            Mortal person = GlobalHelpers.FindPersonFromID(personID);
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
        List<int> CurrentPop = LivingPeopleDeterminerInList(People);
        GlobalHelpers.ScrambleList(CurrentPop, rng);
        for (int i = 0; i < NumToKill; i++)
        {
            int personToKill = CurrentPop[i];
            Mortal person = GlobalHelpers.FindPersonFromID(personToKill);
            person.Die();
        }
    }
    private void AssignWorkers()
    {
        //Gets the number of resource types and builds a dictionary of their priorities
        int NumResourceTypes = resourceTypes.Length - 1;
        int OtherTypes = NumResourceTypes - 2;
        Dictionary<ResourceType, float> PriorityDict = new Dictionary<ResourceType, float>();
        foreach (ResourceType type in resourceTypes)
        {
            PriorityDict.Add(type, 0);
            if (type != ResourceType.Food && type != ResourceType.Water && type != ResourceType.None)
            {
                PriorityDict[type] = OtherTypes > 0 ? (0.5f/OtherTypes) : 0;
            }
        }
        PriorityDict[ResourceType.Food] = 0.25f;
        PriorityDict[ResourceType.Water] = 0.25f;
        PriorityDict[ResourceType.None] = 0.0f;

        //Gets the list of people and scrambles it
        List<int> TempPeopleList = LivingPeopleDeterminerInList(People);
        GlobalHelpers.ScrambleList(TempPeopleList, rng);
        //Assigns workers to gather each resource
        Mortal person;
        int TotalRemainingPop = Population;
        int AssignedCount = 0;
        int FoodGatherers = Mathf.FloorToInt(Population * PriorityDict[ResourceType.Food]);
        for (int i = 0; i < FoodGatherers; i++)
        {
            if (AssignedCount > TempPeopleList.Count - 1) { break; }
            person = GlobalHelpers.FindPersonFromID(TempPeopleList[AssignedCount]);
            if (person != null && person.isAlive)
            {
                person.ChangeState(State.isGathering);
                person.currentResource = ResourceType.Food;
                AssignedCount++;
            }
        }
        TotalRemainingPop -= FoodGatherers;

        int WaterGatherers = Mathf.FloorToInt(Population * PriorityDict[ResourceType.Water]);
        for (int i = 0; i < WaterGatherers; i++)
        {
            if (AssignedCount > TempPeopleList.Count - 1) { break; }
            person = GlobalHelpers.FindPersonFromID(TempPeopleList[AssignedCount]);
            if (person != null && person.isAlive)
            {
                person.ChangeState(State.isGathering);
                person.currentResource = ResourceType.Water;
                AssignedCount++;
            }
        }
        TotalRemainingPop -= WaterGatherers;

        foreach (ResourceType type in resourceTypes)
        {
            if (type != ResourceType.Food && type != ResourceType.Water && type != ResourceType.None)
            {
                if (TotalRemainingPop <= 0) // No more population left, stop
                {
                    break;
                }
                int DesiredNumGatherers = Mathf.FloorToInt(Population * PriorityDict[type]);
                int ActualNumGatherers = Mathf.Min(DesiredNumGatherers, TotalRemainingPop);
                if (ActualNumGatherers > 0)
                {
                    for (int i = 0; i < ActualNumGatherers; i++)
                    {
                        if (AssignedCount > TempPeopleList.Count - 1) { break; }
                        person = GlobalHelpers.FindPersonFromID(TempPeopleList[AssignedCount]);
                        if (person != null && person.isAlive)
                        {
                            person.ChangeState(State.isGathering);
                            person.currentResource = type;
                            AssignedCount++;
                        }
                    }
                    TotalRemainingPop = Mathf.Max(0, TotalRemainingPop - ActualNumGatherers);
                }
            }
        }
        if (TotalRemainingPop > 0)
        {
            for (int i = 0; i < TotalRemainingPop; i++)
            {
                if (AssignedCount > TempPeopleList.Count - 1) { break; }
                person = GlobalHelpers.FindPersonFromID(TempPeopleList[AssignedCount]);
                if (person != null && person.isAlive)
                {
                    person.ChangeState(State.isGathering);
                    person.currentResource = ResourceType.Food;
                    AssignedCount++;
                }
            }
            TotalRemainingPop = 0;
        }
    }
    private void Gather()
    {
        Mortal person;
        List<int> GatherersListTemp = LivingPeopleDeterminerInList(People);
        List<int> GatherersList = new List<int>();
        foreach (int pID in GatherersListTemp)
        {
            person = GlobalHelpers.FindPersonFromID(pID);
            if (person.currentState == State.isGathering)
            {
                GatherersList.Add(pID);
            }
        }

        bool successMove;
        int numMoves;
        int numTries;
        int curCellID;
        float remainingAmnt;
        float gatherAmount;
        foreach (int gID in GatherersList)
        {
            person = GlobalHelpers.FindPersonFromID(gID);
            gatherAmount = GatherRate[person.currentResource];
            remainingAmnt = gatherAmount;
            if (person != null && person.isAlive)
            {
                curCellID = 0;
                numMoves = 0;
                while (remainingAmnt > 0 && numMoves < MovesPerTurn)
                {
                    curCellID = person.CurrentCellID;
                    remainingAmnt = GatherFromCell(curCellID, person.currentResource, gatherAmount);
                    if (remainingAmnt > 0)
                    {
                        successMove = false;
                        numTries = 0;
                        while (!successMove && numTries <= 8)
                        {
                            Direction dir = GlobalHelpers.PickRandomDirection(rng);
                            successMove = GlobalHelpers.MoveAdjacent(gID, dir);
                            numTries++;
                        }
                    }
                    numMoves++;
                }
            }
        }
    }
    private float GatherFromCell(int cellID, ResourceType resource, float gatherAmount)
    {
        Cell curCell = GlobalHelpers.FindCellFromID(cellID);
        if (curCell != null && resource != ResourceType.None)
        {
            if (curCell.Resources[resource] >= gatherAmount)
            {
                curCell.SubtractResource(resource, gatherAmount);
                Stockpile[resource] += gatherAmount;
                return 0.0f;
            }
            else
            {
                curCell.SubtractResource(resource, curCell.Resources[resource]);
                Stockpile[resource] += curCell.Resources[resource];
                gatherAmount -= curCell.Resources[resource];
                return gatherAmount;
            }
        }
        else
        {
            return -1;
        }
    }
    private int Reproduce()
    {
        int TotalBorn = 0;
        //Checks for resources
        if ((Stockpile[ResourceType.Food] >= Population * 1.5f * FoodPerPerson) && (Stockpile[ResourceType.Water] >= Population * 1.5f * WaterPerPerson))
        {
            List<int> EligibleParentsPerCell;
            foreach (int CellID in OwnedCells)
            {
                Cell curCell = GlobalHelpers.FindCellFromID(CellID);
                EligibleParentsPerCell = FindEligibleParentsInCell(CellID);
                //Shuffles the list
                GlobalHelpers.ScrambleList(EligibleParentsPerCell, rng);

                //Forms pairs of parents, gets 0-1 children for each
                for (int i = 0; i < EligibleParentsPerCell.Count - 1; i += 2)
                {
                    int parent1ID = EligibleParentsPerCell[i];
                    int parent2ID = EligibleParentsPerCell[i + 1];

                    Mortal parent1 = GlobalHelpers.FindPersonFromID(parent1ID);
                    Mortal parent2 = GlobalHelpers.FindPersonFromID(parent2ID);
                    if (parent1 != null && parent2 != null && parent1.isAlive && parent2.isAlive && parent1.Age >= AgeOfMaturity && parent2.Age >= AgeOfMaturity && parent1.ReproductiveCooldown == 0 && parent2.ReproductiveCooldown == 0 && parent1ID != parent2ID)
                    {
                        int numBorn = rng.Next(2);
                        numBorn = Mathf.Max(0, Mathf.Min(numBorn, curCell.TotalHousingCap - (curCell.ResidentsInCellID.Count + numBorn)));
                        while (numBorn > 0)
                        {
                            //Creates and adds new child to lists
                            Mortal child = new Mortal(GlobalHelpers.GetNextPersonID(), CellID, FactionID,0);
                            GlobalHelpers.AddMortal(child);
                            GlobalHelpers.FindCellFromID(CellID).AddResident(child.ID);
                            AddPerson(child.ID);
                            numBorn--;
                            TotalBorn++;
                        }
                        parent1.ReproductiveCooldown = 3;
                        parent2.ReproductiveCooldown = 3;
                    }
                }
            }
        }
        return TotalBorn;
    }
    private List<int> FindEligibleParentsInCell(int CellID)
    {
        List<int> EligibleParentsPerCell = new List<int>();
        Cell curCell = GlobalHelpers.FindCellFromID(CellID);
        if (curCell == null)
        {
            return EligibleParentsPerCell;
        }
        else
        {
            foreach (int pID in curCell.ResidentsInCellID)
            {
                Mortal person = GlobalHelpers.FindPersonFromID(pID);
                if (person != null)
                {
                    if (person.Age <= 40 && person.isAlive)
                    {
                        EligibleParentsPerCell.Add(pID);
                    }
                }
            }
            return EligibleParentsPerCell;
        }
    }
    private bool DecideWhetherToClaim()
    {
        //Determines resource ratios: Ratio of amount in stockpile to amount required to feed everybody
        //If more than 1, just sets it to 1
        float resourceRatio = 0;
        float foodRatio;
        float waterRatio;
        if (Population > 0)
        {
            foodRatio = Mathf.Min(1.0f, (Stockpile[ResourceType.Food] / (Population * FoodPerPerson)));
            waterRatio = Mathf.Min(1.0f, (Stockpile[ResourceType.Water] / (Population * WaterPerPerson)));
        }
        else
        {
            foodRatio = 1.0f;
            waterRatio = 1.0f;
        }
        resourceRatio += foodRatio;
        resourceRatio += waterRatio;
        //Normalises the net resource ratio
        resourceRatio /= 2;
        //Inverts the value: If the ratio of food in stockpile to amount required is low, we want to know there is high need, and vice-versa
        float trueResourceRatio = 1 - resourceRatio;
        //Similar principle for housing, but Pop/Housing gives how much housing is used up, so it doesn't need inversion: High values of THR mean there is low capacity
        float trueHousingRatio = 0;
        foreach (int cID in OwnedCells)
        {
            Cell curCell = GlobalHelpers.FindCellFromID(cID);
            int PopInCell = LivingPeopleDeterminerInList(curCell.ResidentsInCellID).Count;
            if (curCell.TotalHousingCap == 0)
            {
                trueHousingRatio += (Population > 0) ? 1.0f : 0.0f;
            }
            else
            {
                trueHousingRatio += (float)PopInCell / (float)curCell.TotalHousingCap;
            }
        }
        if (OwnedCells.Count == 0) {
            trueHousingRatio = 1;
        } else {
            trueHousingRatio /= OwnedCells.Count;    
        }                
        trueHousingRatio = Mathf.Min(1.0f,trueHousingRatio);
        //Normalises the two ratios
        float TotalNeedRatio = (trueHousingRatio * 2 + trueResourceRatio) / 3;
        float randVal = (float)rng.NextDouble();
        if (randVal < TotalNeedRatio)
        {
            return true;
        }
        else
        {
            return false;
        }
    }
    private void ClaimNewAvailableCell()
    {
        //Orders the list of Owned Cells by their Need: Pop/Total Housing Cap in descending order
        int MoveCell = -1;
        int PopsInCell = 0;
        List<Cell> TempOwnedCells = new List<Cell>();
        foreach (int cID in OwnedCells)
        {
            Cell curCell = GlobalHelpers.FindCellFromID(cID);
            TempOwnedCells.Add(curCell);
        }
        List<Cell> sortedCells = TempOwnedCells.OrderByDescending(cell => cell.TotalHousingCap > 0 ? ((float)LivingPeopleDeterminerInList(cell.ResidentsInCellID).Count / (float)cell.TotalHousingCap) : 0.0f).ToList();
        //Tries to move around each cell, in order of their need
        bool moveSuccess = false;
        int numCovered = 0;
        while (!moveSuccess && numCovered < sortedCells.Count)
        {
            MoveCell = sortedCells[numCovered].CellID;
            PopsInCell = LivingPeopleDeterminerInList(sortedCells[numCovered].ResidentsInCellID).Count;
            moveSuccess = ClaimNewCellAroundCell(MoveCell, PopsInCell);
            numCovered++;
        }        
    }
    private bool ClaimNewCellAroundCell(int MoveCell, int PopsInCell)
    {   
        //Tries to move around the given cell, finding the unowned cell with the most resources
        int FoodCell = FindCellWithMaxResources(ResourceType.Food, MoveCell);
        int WaterCell = FindCellWithMaxResources(ResourceType.Water, MoveCell);
        if (MoveCell != -1 && PopsInCell != -1)
        {
            int foodReqLimit = 0;
            int waterReqLimit = 0;
            int woodReqLimit = 0;
            int totalReqLimit = 0;
            int numPeopleToMove = 0;
            //Resources are needed for claiming
            if (Stockpile[ResourceType.Food] > 0 && Stockpile[ResourceType.Water] > 0 && Stockpile[ResourceType.Wood] > 0)
            {
                foodReqLimit = Mathf.FloorToInt(Stockpile[ResourceType.Food] / (FoodPerPerson * 0.5f));
                waterReqLimit = Mathf.FloorToInt(Stockpile[ResourceType.Water] / (WaterPerPerson * 0.5f));
                woodReqLimit = Mathf.FloorToInt(Stockpile[ResourceType.Wood]);

                totalReqLimit = Mathf.Min(Mathf.Min(foodReqLimit, waterReqLimit), woodReqLimit);
                if (FoodCell == -1 && WaterCell == -1)
                {
                    return false;
                }
                else if (WaterCell == -1)
                {
                    numPeopleToMove = GlobalHelpers.ReqBasedNumDeterminer(totalReqLimit, PopsInCell, rng);
                    if (numPeopleToMove >= 2)
                    {
                        Claim(FoodCell, MoveCell, numPeopleToMove);
                        return true;
                    }
                    else
                    {
                        return false;
                    }
                }
                else if (FoodCell == -1)
                {
                    numPeopleToMove = GlobalHelpers.ReqBasedNumDeterminer(totalReqLimit, PopsInCell, rng);
                    if (numPeopleToMove >= 2)
                    {
                        Claim(WaterCell, MoveCell, numPeopleToMove);
                        return true;
                    }
                    else
                    {
                        return false;
                    }
                }
                else
                {
                    //Determines food and water ratios, as described in Claim determination
                    float foodRatio;
                    float waterRatio;
                    if (Population > 0)
                    {
                        foodRatio = Mathf.Min(1, (Stockpile[ResourceType.Food] / (Population * FoodPerPerson)));
                        waterRatio = Mathf.Min(1, (Stockpile[ResourceType.Water] / (Population * WaterPerPerson)));
                    }
                    else
                    {
                        foodRatio = 1.0f;
                        waterRatio = 1.0f;
                    }
                    //Inverted to indicate need, if food need is more than water need, the food cell is claimed, otherwise the water cell is claimed
                    if ((1 - foodRatio) > (1 - waterRatio))
                    {
                        numPeopleToMove = GlobalHelpers.ReqBasedNumDeterminer(totalReqLimit, PopsInCell, rng);
                        if (numPeopleToMove >= 2)
                        {
                            Claim(FoodCell, MoveCell, numPeopleToMove);
                            return true;
                        }
                        else
                        {
                            return false;
                        }
                    }
                    else
                    {
                        numPeopleToMove = GlobalHelpers.ReqBasedNumDeterminer(totalReqLimit, PopsInCell, rng);
                        if (numPeopleToMove >= 2)
                        {
                            Claim(WaterCell, MoveCell, numPeopleToMove);
                            return true;
                        }
                        else
                        {
                            return false;
                        }
                    }
                }
            }
            else
            {
                return false;
            }
        }
        else
        {
            return false;
        }
    }
    private int FindCellWithMaxResources(ResourceType type, int StartCell)
    {
        //Runs through the list of Cells around the given cell, to determine the cell with maximum resources
        float TypeMaxVal = float.MinValue;
        int TargetCellID = -1;
        if (StartCell != -1)
        {
            Cell homeCell = GlobalHelpers.FindCellFromID(StartCell);
            int livingPopsInHome = LivingPeopleDeterminerInList(homeCell.ResidentsInCellID).Count;
            if (livingPopsInHome > 2)
            {
                foreach (Direction dir in directions)
                {
                    int curTargetCellID = GlobalHelpers.DetermineCellIDFromDir(dir, StartCell);
                    if (curTargetCellID != -1)
                    {
                        Cell curCell = GlobalHelpers.FindCellFromID(curTargetCellID);
                        if (curCell != null && curCell.OwnerID == -1 && curCell.Terrain != TerrainType.Freshwater && curCell.Terrain != TerrainType.Ocean)
                        {
                            if (curCell.Resources[type] > TypeMaxVal)
                            {
                                TypeMaxVal = curCell.Resources[type];
                                TargetCellID = curTargetCellID;
                            }
                        }
                    }
                }
            }
            return TargetCellID;
        }
        else
        {
            return -1;
        }
    }
    private void Claim(int CellID, int OriginalCellID, int numPeopleToMove)
    {
        //Performs the actual claiming, moving a bunch of random people into the new cell and updating it's owner
        Cell curCell = GlobalHelpers.FindCellFromID(CellID);
        if (curCell.OwnerID == -1)
        {
            Cell homeCell = GlobalHelpers.FindCellFromID(OriginalCellID);
            if (homeCell != null)
            {
                //Creates a list of living people in the cell
                List<int> TempPeople = new List<int>(homeCell.ResidentsInCellID);
                TempPeople = LivingPeopleDeterminerInList(TempPeople);
                GlobalHelpers.ScrambleList(TempPeople, rng);
                if (numPeopleToMove > 0)
                {
                    for (int i = 0; i < numPeopleToMove && i < TempPeople.Count; i++)
                    {
                        int pID = TempPeople[i];
                        Mortal person = GlobalHelpers.FindPersonFromID(pID);
                        homeCell.RemoveResident(pID);
                        curCell.AddResident(pID);
                        GlobalHelpers.MoveMortal(pID, CellID);
                    }
                    Stockpile[ResourceType.Food] -= numPeopleToMove * FoodPerPerson * 0.5f;
                    Stockpile[ResourceType.Water] -= numPeopleToMove * WaterPerPerson * 0.5f;
                    Stockpile[ResourceType.Wood] -= numPeopleToMove * 1;
                    curCell.SetOwner(FactionID);
                    OwnedCells.Add(CellID);
                    Debug.Log($"   ->{numPeopleToMove} people moved from Cell {OriginalCellID} to Cell {CellID}");
                }
                else
                {
                    Debug.LogWarning("Insufficient population");
                }
            }

        }
        else
        {
            Debug.LogError("Cell is already owned!");
        }
    }
    private List<int> LivingPeopleDeterminerInList(List<int> OriginalList)
    {
        //Determines how many of the people in the given list are living
        List<int> DeterminedList = new List<int>();
        foreach (int pID in OriginalList)
        {
            Mortal person = GlobalHelpers.FindPersonFromID(pID);
            if (person != null && person.isAlive)
            {
                DeterminedList.Add(pID);
            }
        }
        return DeterminedList;
    }
}
