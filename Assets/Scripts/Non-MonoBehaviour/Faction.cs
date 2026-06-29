using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System.Text;

public class Faction
{
    //Faction Data
    public int FactionID { get; private set; }
    public string Name { get; private set; }
    //Cells owned    
    public List<int> OwnedCells { get; private set; }
    //Population Management
    public List<int> People { get; private set; }
    public int Population { get; private set; }
    int totalHousing;
    public int AgeOfMaturity;
    //Resource Management
    public Dictionary<ResourceType, float> Stockpile { get; private set; }    
    //Knowledge
    private float knowledge = 0f;
    private float MaxKnowledge = 20f;
    //Useful Data
    private int oldAgeDeaths = 0;
    private int NonOldAgeDeaths = 0;
    private int TotalBorn = 0;
    //Technology Lists and Variables
    private HashSet<int> AvailableTechs;
    public HashSet<int> UnlockedTechs;
    List<int> currentlyResearching = new List<int>();
    private Dictionary<int,int> researchProgress = new Dictionary<int,int>();
    private Dictionary<int,bool> alreadyChecked = new Dictionary<int,bool>();
    //Building Management
    private List<int> AvailableBuildings;
    private List<int> OwnedBuildingIDs;
    private List<int> InProgressBuildingIDs;
    private Queue<(int,int)> QueuedToBeBuilt;
    //Technology Modifiable Properties
    private float knowledgePerPerson;
    private int researchProgressPerPerson;
    private float ConstructionPerPerson;
    private float maxTechsAtOnce;
    private int MovesPerTurn;
    private int MeanLifespan;
    private float FoodPerPerson;
    private float WaterPerPerson;
    private Dictionary<ResourceType, float> GatherRate;
    private Dictionary<ResourceType, float> MaxStockpile;
    private float spoilChance;
    private float baseDeathChance;
    private bool canFish;
    //Helper Variables
    private System.Random rng = new System.Random();
    private ResourceType[] resourceTypes = (ResourceType[])System.Enum.GetValues(typeof(ResourceType));
    private Direction[] directions = (Direction[])System.Enum.GetValues(typeof(Direction));
    //Initialisation
    public Faction(string name, int StartCellID)
    {
        //Initial setup
        FactionID = GlobalHelpers.GetNextFactionID();
        Name = name;
        People = new List<int>();
        OwnedCells = new List<int>();
        OwnedCells.Add(StartCellID);
        Population = 0;
        totalHousing = 0;
        totalHousing += GlobalHelpers.FindCellFromID(StartCellID).BaseHousingCap;
        //Initial values for technology modifiables
        MeanLifespan = 60;
        AgeOfMaturity = 18;
        FoodPerPerson = 1.5f;
        WaterPerPerson = 1.5f;
        knowledgePerPerson = 1f;
        researchProgressPerPerson = 1;
        ConstructionPerPerson = 1f;
        maxTechsAtOnce = 3;
        MovesPerTurn = 1;
        baseDeathChance = 0.03f;
        spoilChance = 0.1f;
        canFish = false;
        //Sets up the initial Stockpile
        Stockpile = new Dictionary<ResourceType, float>();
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
        //Sets up the initial Max Stockpile
        MaxStockpile = new Dictionary<ResourceType, float>();
        foreach (ResourceType type in resourceTypes)
        {
            MaxStockpile.Add(type, 0);
            if (type != ResourceType.Food && type != ResourceType.Water && type != ResourceType.None)
            {
                MaxStockpile[type] = 100f;
            }
        }
        MaxStockpile[ResourceType.Food] = 150f;
        MaxStockpile[ResourceType.Water] = 150f;
        MaxStockpile[ResourceType.None] = 0f;
        //Sets up GatherRate dictionary
        GatherRate = new Dictionary<ResourceType, float>();
        foreach (ResourceType type in resourceTypes)
        {
            if (type != ResourceType.None)
            {
                GatherRate.Add(type, 5.0f);
            }
            else
            {
                GatherRate.Add(type, 0.0f);
            }

        }
        //Technology Management
        AvailableTechs = new HashSet<int>();
        UnlockedTechs = new HashSet<int>();
        PopulateInitialTechnologies();
        //Sets up building variables
        AvailableBuildings = new List<int>();
        OwnedBuildingIDs = new List<int>();
        InProgressBuildingIDs = new List<int>();
        QueuedToBeBuilt = new Queue<(int,int)>();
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
    //Methods to Populate and Manage the TechLists
    private void PopulateInitialTechnologies(){
        foreach(Technology tech in GlobalHelpers.AllTechs.Values){
            if(tech.prerequisites.Count == 0){
                AvailableTechs.Add(tech.id);
            }
        }
    }
    private void CheckForNewAvailableTechs(){
        foreach(Technology tech in GlobalHelpers.AllTechs.Values){
            //Continue if already unlocked
            if(UnlockedTechs.Contains(tech.id)){
                continue;
            }
            if(AvailableTechs.Contains(tech.id)){
                continue;
            }
            //Check for Prerequisites
            bool prereqsMet = true;
            foreach(int prereqID in tech.prerequisites){
                if(!UnlockedTechs.Contains(prereqID)){
                    prereqsMet = false;
                    break;
                }
            }
            if(prereqsMet){
                AvailableTechs.Add(tech.id);
            }
        }
    }
    //General Faction Maintenance method, called by GameManager
    public void GeneralFactionMaintenance()
    {
        //Apply preliminary effects
        ApplyTechEffects();
        findAvailableBuildings();

        int initalPop = Population;

        //Call OldAgeDeath
        oldAgeDeaths = OldAgeDeath();
        //Assign Workers (Function, defined elsewhere in this file)
        AssignAllPeople();
        //Run through the list, getting people to do things based on their state
        Gather();
        DoResearch();
        BuildFromQueue();
        AddToBuildingsInProgress();
         //Decrease Resources, Get how many will die
        int NumToKill = DecreaseResources_and_get_Deficit();
        //Kill from starvation and dehydration
        KillFromStarvation(NumToKill);
        //Get number of non-old age deaths and use it to update approval
        NonOldAgeDeaths = Mathf.Max(initalPop - Population - oldAgeDeaths, 0);
        Mortal person;
        foreach(int pID in People){
            person = GlobalHelpers.FindPersonFromID(pID);
            if(person != null && person.isAlive){
                person.UpdateApproval(FactionID,(-0.01f * (float)NonOldAgeDeaths));
            }
        }
        //Reproduction, only if there are enough resources
        TotalBorn = Reproduce();
        foreach(int pID in People){
            person = GlobalHelpers.FindPersonFromID(pID);
            if(person != null && person.isAlive){
                person.UpdateApproval(FactionID,(0.03f * (float)TotalBorn));
            }
        }
        //Claim Management
        bool willClaim = false;
        willClaim = DecideWhetherToClaim();
        if (willClaim)
        {
            ClaimNewAvailableCell();
        }
        CheckForNewAvailableTechs();
        ClearAllEmptyCells();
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
        sb.AppendLine($"   -> Knowledge:{knowledge}");
        sb.AppendLine($"   ->Owned Cells:{OwnedCells.Count}");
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
        int numRandomKilled = 0;
        foreach (int personID in People)
        {
            //Each person has a chance of dying, based on their age relative to the Mean Lifespan. If more than 5 years older than the Mean Lifespan, they will always be killed
            float RandVal = UnityEngine.Random.Range(0f, 1f);
            Mortal person = GlobalHelpers.FindPersonFromID(personID);
            if (person != null && person.isAlive)
            {
                if (person.Age < (MeanLifespan - 10))
                {
                    if(RandVal < baseDeathChance){
                        OldAgeToKill.Add(personID);
                        numRandomKilled++;
                    }
                }
                else if (person.Age < (MeanLifespan - 5))
                {
                    if (RandVal > 0.6f - baseDeathChance)
                    {
                        OldAgeToKill.Add(personID);
                    }
                }
                else if (person.Age < MeanLifespan)
                {
                    if (RandVal > 0.5f - baseDeathChance)
                    {
                        OldAgeToKill.Add(personID);
                    }
                }
                else if (person.Age < (MeanLifespan + 5))
                {
                    if (RandVal > 0.3f - baseDeathChance)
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
        int oldAgeDeathsTemp = OldAgeToKill.Count - numRandomKilled;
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
        float willSpoilLimit = (float)rng.NextDouble();
        float percentSpoiled = ((float)rng.NextDouble())/5;
        if(willSpoilLimit < spoilChance){
            Stockpile[ResourceType.Food] -= Stockpile[ResourceType.Food] * percentSpoiled;
        }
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
    private void AssignAllPeople(){
        //Calculates true population
        List<int> AllLivingPeopleList = LivingPeopleDeterminerInList(People);
        int truePop =  AllLivingPeopleList.Count;
        //Calculates resource need
        float resourceRatio = 0;
        //Helper declarations
        float tempResRatio;
        Cell curCell;
        
        if (truePop > 0)
        {
            foreach(ResourceType resource in resourceTypes){
                if(resource != ResourceType.None){
                    tempResRatio = Mathf.Min(1.0f, (Stockpile[resource] / (float)Population));
                    resourceRatio += tempResRatio;
                }                
            }
            resourceRatio /= (resourceTypes.Length - 1);
            
        }
        else
        {
            resourceRatio = 1.0f;
        }
        //Inverts the value: If the ratio of food in stockpile to amount required is low, we want to know there is high need, and vice-versa
        float trueResourceNeed = 1 - resourceRatio;

        //Calculates knowledge need
        float trueKnowledgeNeed = 1 - (knowledge/MaxKnowledge);

        //Calculates housing need
        float housingNeed = (float)truePop/(float)totalHousing;

        //Calculates Net Need
        float netNeed = 0.4f * housingNeed + 0.4f * trueResourceNeed + 0.2f * trueKnowledgeNeed;
        //-------------------------------------------------------------------------------------------
        //Calculates inventor ratio and number of inventors
        float inventorRatio = trueKnowledgeNeed/netNeed;
        int numInventors = Mathf.Min(Mathf.FloorToInt(inventorRatio * (float) truePop),Mathf.FloorToInt((float)truePop * 0.15f));
        HashSet<int> inventorList = new HashSet<int>();
        
        //Dictionary of buildings and cells
        Dictionary<int,int> CellBuildingDict = QueueHouses();
        Building curBuilding;
        int curCellID;
        int totalNumHouses = 0;
        foreach(int buildingID in InProgressBuildingIDs){
            curBuilding = GlobalHelpers.FindBuildingFromID(buildingID);
            if(curBuilding.HasCapability(BuildingCapabilityType.Shelter)){
                totalNumHouses++;
                curCellID = curBuilding.CurrentCellID;
                if(CellBuildingDict.ContainsKey(curCellID)){
                    CellBuildingDict[curCellID]++;
                }else{
                    CellBuildingDict.Add(curCellID, 1);
                }
            }
        }
        foreach(int numHouses in CellBuildingDict.Values){
            totalNumHouses += numHouses;
        }
        //Calculates housing ratio and number of house-builders
        float houseBuilderRatio = housingNeed/netNeed;
        int numHouseBuilders = Mathf.Max(Mathf.Min(Mathf.FloorToInt(houseBuilderRatio * (float) truePop),Mathf.FloorToInt((float)truePop * 0.2f)),totalNumHouses);
        int numPeoplePerBuilding = Mathf.FloorToInt((float)numHouseBuilders/(float)totalNumHouses);
        HashSet<int> houseBuildersList = new HashSet<int>();
        //-------------------------------------------------------------------------------------------
        //Complex loop to assign house-builders, based on cell
        List<int> scrambledPplInCell;
        List<int> cellsInDict = CellBuildingDict.Keys.ToList();
        Dictionary<int,List<int>> ScrambledPeopleDict = new Dictionary<int,List<int>>();
        Dictionary<int,int> CellAssignedCountDict = new Dictionary<int,int>();
        int numPeopleLeft = numHouseBuilders;

        foreach(int cellID in cellsInDict){
            curCell = GlobalHelpers.FindCellFromID(cellID);
            if(curCell != null){
                scrambledPplInCell = LivingPeopleDeterminerInList(curCell.PeopleInCellID);
                GlobalHelpers.ScrambleList(scrambledPplInCell,rng);
                ScrambledPeopleDict.Add(cellID, scrambledPplInCell);
                CellAssignedCountDict.Add(cellID, 0);
                for(int i = 0; i < numPeoplePerBuilding*CellBuildingDict[cellID]; i++){
                    if(CellAssignedCountDict[cellID] >= ScrambledPeopleDict[cellID].Count){
                        break;
                    }
                    houseBuildersList.Add(ScrambledPeopleDict[cellID][CellAssignedCountDict[cellID]]);
                    CellAssignedCountDict[cellID]++;
                    numPeopleLeft--;
                }
            }            
        }
        if(cellsInDict.Count != 0 && numPeopleLeft > 0){
            int curCellListIndex = 0;
            curCellID = 0;
            int numTimesLooped = 0;
            while(numPeopleLeft > 0 && numTimesLooped < 6){
                curCellID = cellsInDict[curCellListIndex];
                for(int i = 0; i < CellBuildingDict[curCellID]; i++){
                    if(numPeopleLeft <= 0){
                        break;
                    }
                    if(CellAssignedCountDict[curCellID] >= ScrambledPeopleDict[curCellID].Count){
                        break;
                    }
                    houseBuildersList.Add(ScrambledPeopleDict[curCellID][CellAssignedCountDict[curCellID]]);
                    CellAssignedCountDict[curCellID]++;
                    numPeopleLeft--;
                }
                curCellListIndex++;
                if(curCellListIndex == cellsInDict.Count){
                    curCellListIndex = 0;
                    numTimesLooped++;
                }
            }
        }
        Debug.Log($"{Name} NumBuilders: {houseBuildersList.Count}");
        //------------------------------------------------------------------------------------------- 
        //Finds remaining population and assigns them to gathering
        int numResourcePeople = truePop - numInventors - houseBuildersList.Count;
        List<int> resourcePeopleList = new List<int>();      
        //Finds all other living people, scrambles the list, then assigns them jobs
        List<int>LivingPeopleList = new List<int>();

        foreach(int pID in AllLivingPeopleList){
            if(houseBuildersList.Contains(pID)){
                continue;
            }
            LivingPeopleList.Add(pID);
        }
        GlobalHelpers.ScrambleList(LivingPeopleList, rng);

        Mortal person;
        int AssignedCount = 0;

        for (int i = 0; i < numInventors; i++)
        {
            if (AssignedCount > LivingPeopleList.Count - 1) { break; }
            person = GlobalHelpers.FindPersonFromID(LivingPeopleList[AssignedCount]);
            if (person != null && person.isAlive && person.currentState == State.isIdle)
            {
                inventorList.Add(LivingPeopleList[AssignedCount]);
                AssignedCount++;
            }
        }
        for (int i = 0; i < numResourcePeople; i++)
        {
            if (AssignedCount > LivingPeopleList.Count - 1) { break; }
            person = GlobalHelpers.FindPersonFromID(LivingPeopleList[AssignedCount]);
            if (person != null && person.isAlive && person.currentState == State.isIdle)
            {
                resourcePeopleList.Add(LivingPeopleList[AssignedCount]);
                AssignedCount++;
            }
        }
        AssignInventors(inventorList);
        AssignHouseBuilders(houseBuildersList);
        AssignGatherers(resourcePeopleList);
    }
    //------------------------------------------------------------------------------------------------------------------------------
    //Research-related methods
    private void AssignInventors(HashSet<int> inventorList){
        Mortal person;
        foreach(int pID in inventorList){ 
            person = GlobalHelpers.FindPersonFromID(pID);
            if (person != null && person.isAlive && person.currentState == State.isIdle)
            {
                person.ChangeState(State.isResearcher);
            }
        }
    }
    private void DoResearch(){
        Mortal person;
        //Finds all inventors and scrambles the list
        List<int> InventorsListTemp = LivingPeopleDeterminerInList(People);
        List<int> InventorsList = new List<int>();
        foreach (int pID in InventorsListTemp)
        {
            person = GlobalHelpers.FindPersonFromID(pID);
            if (person != null && person.isAlive && person.currentState == State.isResearcher)
            {
                InventorsList.Add(pID);
            }
        }
        GlobalHelpers.ScrambleList(InventorsList,rng);
        //Creates a list of Tech Researchers, based on knowledge ratio and knowledge need
        HashSet<int> TechResearchersList = new HashSet<int>();

        float knowledgeRatio = (float)knowledge/(float)MaxKnowledge;
        float knowledgeNeed = (knowledgeRatio - 0.25f)/0.75f;
        
        int numTechResearchers = Mathf.FloorToInt(knowledgeNeed * InventorsList.Count);
        int numKnowledgeWorkers = InventorsList.Count - numTechResearchers;

        int AssignedCount = 0;
        for(int i = 0; i < numTechResearchers; i++){
            TechResearchersList.Add(InventorsList[AssignedCount]);
            AssignedCount++;
        }
        //Starts doing Tech Research
        DoTechResearch(TechResearchersList);
        //Increases Knowledge by number of knowledge workers
        knowledge += knowledgePerPerson * numKnowledgeWorkers;
        //Increases MaxKnowledge if sufficient knowledge is obtained
        if(knowledgeRatio > 0.75f){
            MaxKnowledge += MaxKnowledge * 0.3f;
        }
    }
    //------------------------------------------------------------------------------------------------------------------------------
    //Technology-Related Methods
    private void FillCurrentlyResearching(){
        int numTries = 0;
        //Tries to fill the currentlyResearching list and the researchProgress dictionary
        if(AvailableTechs.Count < maxTechsAtOnce){
            foreach(int curTechID in AvailableTechs){
                if(currentlyResearching.Count == maxTechsAtOnce){
                    break;
                }
                if(!currentlyResearching.Contains(curTechID)){
                    currentlyResearching.Add(curTechID);
                    researchProgress.Add(curTechID,0);
                }
            }
        }else{
            while(currentlyResearching.Count < maxTechsAtOnce && numTries < 10){   
                int randTech = PickRandomAvailableTech();
                if(!currentlyResearching.Contains(randTech)){
                    currentlyResearching.Add(randTech);
                    researchProgress.Add(randTech,0);
                }
                numTries++;
            }
        }
        
    }
    private void DoTechResearch(HashSet<int> TechResearchersList){
        FillCurrentlyResearching();
        //If there are no currentlyResearching techs, stop
        if(currentlyResearching.Count == 0){
            return;
        }
        int totalNumResearchers = TechResearchersList.Count;
        int numResearchersPerTech = Mathf.FloorToInt((float)totalNumResearchers/(float)currentlyResearching.Count);
        Technology curTech;
        int firstTechID;
        if(knowledge == 0){
            return;
        }
        //If there are too few Tech Researchers, assign them to a single tech, if there are none stop
        if(numResearchersPerTech == 0){
            if(totalNumResearchers == 0){
                return;
            }else{
                firstTechID = currentlyResearching[0];
                adjustTechProgress(firstTechID,totalNumResearchers);
            }
        }else{
            //Increase tech progress for each currently-researching tech
            foreach(int techID in currentlyResearching){
                adjustTechProgress(techID,numResearchersPerTech);
                totalNumResearchers -= numResearchersPerTech;
            }
            if(totalNumResearchers > 0){
                firstTechID = currentlyResearching[0];
                adjustTechProgress(firstTechID,totalNumResearchers);
                totalNumResearchers = 0;
            }
        }
        //Unlocks techs if sufficient progress has been completely
        List<int> toUnlockList = new List<int>();
        string curTechName;
        foreach(int techID in currentlyResearching){
            curTech = GlobalHelpers.FindTechFromID(techID);
            if(researchProgress[techID] == curTech.researchPoints){
                AvailableTechs.Remove(techID);
                toUnlockList.Add(techID);
                researchProgress.Remove(techID);
                UnlockedTechs.Add(techID);   
                alreadyChecked.Add(techID, false);
                curTechName = GlobalHelpers.FindTechFromID(techID).name;
                Debug.Log($"Faction {Name} unlocked Technology {curTechName}."); 
            }
        }
        foreach(int toRemoveID in toUnlockList){
            currentlyResearching.Remove(toRemoveID);
        }
    }
    //Helper method to adjust tech progress
    private void adjustTechProgress(int techID, int numResearchers){
        Technology curTech = GlobalHelpers.FindTechFromID(techID);
        //Calculates Knowledge Progress for a technology in each turn
        float knowledgeProgressThisTurn = ((float)curTech.knowledgeCost) * (float)(numResearchers * researchProgressPerPerson)/(float)curTech.researchPoints;
        //Checks knowledge and resources
        bool enoughResources;
        if(knowledgeProgressThisTurn <= knowledge){
            enoughResources = ReduceResources(curTech.resourceCosts);
            if(enoughResources){
                researchProgress[techID] += numResearchers * researchProgressPerPerson;
                researchProgress[techID] = Mathf.Min(researchProgress[techID],curTech.researchPoints);
                knowledge -= knowledgeProgressThisTurn;
                knowledge = Mathf.Max(0,knowledge);
            }            
        }        
    }
    //Pick a random available tech
    private int PickRandomAvailableTech(){
        List<int> TempTechsList = AvailableTechs.ToList();
        int randNum = rng.Next(0,TempTechsList.Count);
        return TempTechsList[randNum];
    }
    //Add effects if not already checked
    private void ApplyTechEffects(){
        //Tech classes, declared to prevent redeclaration
        Technology currentTech;
        List<TechnologyEffect> allTechEffects;
        //Tech Details, declared to prevent redeclaration
        string effectType;
        ResourceType resource;
        float amount;
        string appliesTo;
        TerrainType source;
        List<int> unlockedBuildings;
        foreach(int techID in UnlockedTechs){
            if(!alreadyChecked[techID]){
                alreadyChecked[techID] = true;
                currentTech = GlobalHelpers.FindTechFromID(techID);
                allTechEffects = currentTech.effects;
                foreach(TechnologyEffect techEffect in allTechEffects){
                    effectType = techEffect.type;
                    switch(effectType){
                        case "GatherRateBoost":
                            resource = techEffect.resource;
                            amount = techEffect.amount;
                            GatherRate[resource] *= (1.0f + amount);
                            break;
                        case "BaseDeathChanceModification":
                            amount = techEffect.amount;
                            baseDeathChance *= (1.0f + amount);
                            break;
                        case "ResourceRequirementModification":
                            resource = techEffect.resource;
                            amount = techEffect.amount;
                            switch(resource){
                                case ResourceType.Food:
                                    FoodPerPerson *= (1.0f + amount);
                                    break;
                                case ResourceType.Water:
                                    WaterPerPerson *= (1.0f + amount);
                                    break;
                                default:
                                    break;
                            }
                            break;
                        case "MaxResourceCapModification":
                            resource = techEffect.resource;
                            amount = techEffect.amount;
                            MaxStockpile[resource] *= (1.0f + amount);
                            break;
                        case "SpoilChanceModification":
                            amount = techEffect.amount;
                            spoilChance /= (1.0f + amount);
                            break;
                        case "ResourceSourceUnlock":
                            resource = techEffect.resource;
                            source = techEffect.source;
                            if(resource == ResourceType.Food && source == TerrainType.Freshwater){
                                canFish = true;
                            }
                            break;
                        case "BuildingUnlock":
                            unlockedBuildings = techEffect.unlockedBuildings;
                            foreach(int bID in unlockedBuildings){
                                AvailableBuildings.Add(bID);
                            }
                            break;
                        default:
                            break;
                    }
                }
            }
        }
    }
    //------------------------------------------------------------------------------------------------------------------------------
    //Building methods
    private void AssignHouseBuilders(HashSet<int> houseBuildersList){
        Mortal person;
        foreach(int pID in houseBuildersList){ 
            person = GlobalHelpers.FindPersonFromID(pID);
            if (person != null && person.isAlive && person.currentState == State.isIdle)
            {
                person.ChangeState(State.isHouseBuilder);
            }
        }
    }
    private Dictionary<int, int> QueueHouses(){
        //Declaration to prevent redeclaration in loop
        BuildingBlueprint blueprint;
        HousingCapability houseCap;
        

        //Loop and variables to generate a list
        List<BuildingBlueprint> HouseStructures = new List<BuildingBlueprint>();
        foreach(int blueprintID in AvailableBuildings){
            blueprint = GlobalHelpers.FindBlueprintFromID(blueprintID);
            if(blueprint.Capabilities.Count > 0 && blueprint.Capabilities.Count < 2 && blueprint.HasCapability(BuildingCapabilityType.Shelter)){
                HouseStructures.Add(blueprint);
            }
        }
        HouseStructures = HouseStructures.OrderBy(houseBlueprint => houseBlueprint.TechLevel).ToList();
        //----------------------------------------------------------------------------
        //Dictionary declaration
        Dictionary<int,int> CellBuildingDict = new Dictionary<int,int>();
        //Declaration to prevent redeclaration in loop
        int futurePop;
        int popInCell;
        int housingInCell;
        int potentialHousingInCell;
        int excess;
        //Variables to manage loop
        int houseTypeCounter;
        Cell curCell;
        int remainingSpace;
        foreach(int cellID in OwnedCells){
            curCell = GlobalHelpers.FindCellFromID(cellID);
            if(curCell != null){
                popInCell = LivingPeopleDeterminerInList(curCell.PeopleInCellID).Count;
                futurePop = Mathf.FloorToInt((float)popInCell * 1.5f);
                housingInCell = CalculateHousingInCell(cellID);
                potentialHousingInCell = CalculatePotentialHousingInCell(cellID);
                excess = futurePop - potentialHousingInCell - housingInCell;
                houseTypeCounter = HouseStructures.Count - 1;
                while(excess > 0 && houseTypeCounter >= 0){
                    remainingSpace = curCell.totalCellSize - curCell.curCellSize;
                    blueprint = HouseStructures[houseTypeCounter];
                    houseCap = blueprint.GetCapability<HousingCapability>(BuildingCapabilityType.Shelter);
                    if(houseCap != null && remainingSpace >= blueprint.Size && houseCap.housingCapacity > 0){
                        QueuedToBeBuilt.Enqueue((curCell.CellID, blueprint.BlueprintID));
                        excess -= houseCap.housingCapacity;
                        if(CellBuildingDict.ContainsKey(curCell.CellID)){
                            CellBuildingDict[curCell.CellID]++;
                        }else{
                            CellBuildingDict.Add(curCell.CellID, 1);
                        }
                    }else{
                        houseTypeCounter--;
                    }
                }
            }            
        }
        return CellBuildingDict;
    }
    private void BuildFromQueue(){
        int curCellID;
        int curBlueprintID;
        int curBuildingID;
        Building newBuilding;
        while(QueuedToBeBuilt.Count > 0){
            (curCellID,curBlueprintID) = QueuedToBeBuilt.Dequeue();
            newBuilding = new Building(GlobalHelpers.GetNextBuildingID(),curBlueprintID,curCellID,FactionID);
            GlobalHelpers.AddBuilding(newBuilding);
            curBuildingID = newBuilding.BuildingID;
            InProgressBuildingIDs.Add(curBuildingID);
            if(QueuedToBeBuilt.Count > 0){
                Debug.Log($"Faction {Name} began construction of Building {curBuildingID}");
            }            
        }
    }
    private void AddToBuildingsInProgress(){
        //Declarations to avoid Re-declaration in Loop
        Building curBuilding;
        int curCellID;
        Mortal person;
        float contributionThisTurn;
        float totalConPoints;

        List<int> buildingsToClear = new List<int>();
        Dictionary<int,List<int>> HouseBuildersInCellsIDs = new Dictionary<int,List<int>>();
        foreach(int pID in People){
            person = GlobalHelpers.FindPersonFromID(pID);
            if(person != null){
                switch(person.currentState){
                    case State.isHouseBuilder:
                        curCellID = person.CurrentCellID;
                        if(HouseBuildersInCellsIDs.ContainsKey(curCellID)){
                            HouseBuildersInCellsIDs[curCellID].Add(person.ID); 
                        }else{
                            HouseBuildersInCellsIDs.Add(curCellID, new List<int>());
                            HouseBuildersInCellsIDs[curCellID].Add(person.ID);
                        }
                        break;
                    default:
                        break;
                }
            }
        }
        //Houses
        foreach(int buildingID in InProgressBuildingIDs){
            curBuilding = GlobalHelpers.FindBuildingFromID(buildingID);
            if(curBuilding != null){             
                curCellID = curBuilding.CurrentCellID;
                totalConPoints = (float)curBuilding.Blueprint.ConstructionPoints;
                if(totalConPoints != 0){
                    if(HouseBuildersInCellsIDs.ContainsKey(curCellID)){
                        contributionThisTurn = HouseBuildersInCellsIDs[curCellID].Count * ConstructionPerPerson;
                        curBuilding.CurrentConstructionStatus += contributionThisTurn;
                        ReduceResources(GlobalHelpers.MultiplyDict(curBuilding.Blueprint.ConstructionCosts,(contributionThisTurn/totalConPoints)));
                    }                
                    if(curBuilding.CurrentConstructionStatus >= totalConPoints){
                        curBuilding.CurrentConstructionStatus = totalConPoints;
                        buildingsToClear.Add(buildingID);
                        Debug.Log($"Faction {Name} finished construction of Building {buildingID}");
                    }
                }                
            }
        }
        foreach(int buildingID in buildingsToClear){
            InProgressBuildingIDs.Remove(buildingID);
            OwnedBuildingIDs.Add(buildingID);
        }
    }
    //------------------------------------------------------------------------------------------------------------------------------
    //Gathering methods
    //Assigns Gatherers
    private void AssignGatherers(List<int> gathererList)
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

        //Assigns workers to gather each resource
        Mortal person;        
        int AssignedCount = 0;
        int numPeople = gathererList.Count;

        int WaterGatherers = Mathf.FloorToInt(numPeople * PriorityDict[ResourceType.Water]);
        for (int i = 0; i < WaterGatherers; i++)
        {
            if (AssignedCount > gathererList.Count - 1) { break; }
            person = GlobalHelpers.FindPersonFromID(gathererList[AssignedCount]);
            if (person != null && person.isAlive && person.currentState == State.isIdle)
            {
                person.ChangeState(State.isGatherer);
                person.currentResource = ResourceType.Water;
                AssignedCount++;
            }
        }
        numPeople -= WaterGatherers;
        
        int FoodGatherers = Mathf.FloorToInt(numPeople * PriorityDict[ResourceType.Food]);
        for (int i = 0; i < FoodGatherers; i++)
        {
            if (AssignedCount > gathererList.Count - 1) { break; }
            person = GlobalHelpers.FindPersonFromID(gathererList[AssignedCount]);
            if (person != null && person.isAlive && person.currentState == State.isIdle)
            {
                person.ChangeState(State.isGatherer);
                person.currentResource = ResourceType.Food;
                AssignedCount++;
            }
        }
        numPeople -= FoodGatherers;   

        foreach (ResourceType type in resourceTypes)
        {
            if (type != ResourceType.Food && type != ResourceType.Water && type != ResourceType.None)
            {
                if (numPeople <= 0) // No more population left, stop
                {
                    break;
                }
                int DesiredNumGatherers = Mathf.FloorToInt(numPeople * PriorityDict[type]);
                int ActualNumGatherers = Mathf.Min(DesiredNumGatherers, numPeople);
                if (ActualNumGatherers > 0)
                {
                    for (int i = 0; i < ActualNumGatherers; i++)
                    {
                        if (AssignedCount > gathererList.Count - 1) { break; }
                        person = GlobalHelpers.FindPersonFromID(gathererList[AssignedCount]);
                        if (person != null && person.isAlive && person.currentState == State.isIdle)
                        {
                            person.ChangeState(State.isGatherer);
                            person.currentResource = type;
                            AssignedCount++;
                        }
                    }
                    numPeople = Mathf.Max(0, numPeople - ActualNumGatherers);
                }
            }
        }
        bool currentParity = false;
        if (numPeople > 0)
        {
            for (int i = 0; i < numPeople; i++)
            {
                if (AssignedCount > gathererList.Count - 1) { break; }
                person = GlobalHelpers.FindPersonFromID(gathererList[AssignedCount]);
                if (person != null && person.isAlive && person.currentState == State.isIdle)
                {
                    person.ChangeState(State.isGatherer);
                    AssignedCount++;
                    if(currentParity){
                        person.currentResource = ResourceType.Water;
                        currentParity = !currentParity;
                    }else{
                        person.currentResource = ResourceType.Food;
                        currentParity = !currentParity;
                    }
                }
            }
            numPeople = 0;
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
            if (person.currentState == State.isGatherer)
            {
                GatherersList.Add(pID);
            }
        }
        //Declarations to prevent redeclaration in loop
        bool successMove;
        bool isWater;
        int numMoves;
        int numTries;
        int curCellID;
        int newCellID;
        float remainingAmnt;
        float gatherAmount;
        Direction dir;
        foreach (int gID in GatherersList)
        {
            person = GlobalHelpers.FindPersonFromID(gID);
            gatherAmount = GatherRate[person.currentResource];
            remainingAmnt = gatherAmount;
            if (person != null && person.isAlive)
            {
                curCellID = 0;
                numMoves = 0;
                if(person.currentResource == ResourceType.Water){

                }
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
                            dir = GlobalHelpers.PickRandomDirection(rng);
                            newCellID = GlobalHelpers.DetermineCellIDFromDir(dir,curCellID);
                            isWater = GlobalHelpers.CheckAdjacentForWater(curCellID,dir);
                            if(isWater){
                                if(person.currentResource == ResourceType.Food && canFish){
                                    remainingAmnt = GatherFromCell(newCellID, person.currentResource, gatherAmount);
                                    successMove = true;
                                }
                                if(person.currentResource == ResourceType.Water && GlobalHelpers.FindCellFromID(newCellID).Terrain == TerrainType.Freshwater){
                                    remainingAmnt = GatherFromCell(newCellID, person.currentResource, gatherAmount);
                                    successMove = true;
                                }                                
                            }else{
                                successMove = GlobalHelpers.MoveAdjacent(gID, dir);
                            }                            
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
                Stockpile[resource] = Mathf.Min(Stockpile[resource], MaxStockpile[resource]);
                return 0.0f;
            }
            else
            {
                curCell.SubtractResource(resource, curCell.Resources[resource]);
                Stockpile[resource] += curCell.Resources[resource];
                Stockpile[resource] = Mathf.Min(Stockpile[resource], MaxStockpile[resource]);
                gatherAmount -= curCell.Resources[resource];
                return gatherAmount;
            }
        }
        else
        {
            return -1;
        }
    }
    //------------------------------------------------------------------------------------------------------------------------------
    //Reproduction methods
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
                int spaceInCell = CalculateHousingInCell(CellID) - curCell.ResidentsInCellID.Count;
                Debug.Log($"Space in Cell {CellID} of Faction {Name} is {spaceInCell}");
                if(spaceInCell > 0){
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
                        if (parent1 != null && parent2 != null && parent1.isAlive && parent2.isAlive && parent1.Age >= AgeOfMaturity && parent2.Age >= AgeOfMaturity && parent1.ReproductiveCooldown == 0 && parent2.ReproductiveCooldown == 0 && parent1ID != parent2ID && spaceInCell > 0)
                        {
                            int numBorn = rng.Next(2);
                            numBorn = Mathf.Max(0, Mathf.Min(numBorn, spaceInCell));
                            while (numBorn > 0)
                            {
                                //Creates and adds new child to lists
                                Mortal child = new Mortal(GlobalHelpers.GetNextPersonID(), CellID, FactionID,0);
                                GlobalHelpers.AddMortal(child);
                                GlobalHelpers.FindCellFromID(CellID).AddResident(child.ID);
                                GlobalHelpers.FindCellFromID(CellID).AddPerson(child.ID);
                                AddPerson(child.ID);
                                GlobalHelpers.CreateApprovalDict(child.ID);
                                numBorn--;
                                TotalBorn++;
                                spaceInCell--;
                            }
                            parent1.ReproductiveCooldown = 1;
                            parent2.ReproductiveCooldown = 1;
                        }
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
                    if (person.Age <= 50 && person.isAlive)
                    {
                        EligibleParentsPerCell.Add(pID);
                    }
                }
            }
            return EligibleParentsPerCell;
        }
    }
    //------------------------------------------------------------------------------------------------------------------------------
    //Helper Methods
    //Method to find Available Buildings
    private void findAvailableBuildings(){
        AvailableBuildings.Clear();
        BuildingBlueprint curBlueprint;
        foreach(int blueprintID in GlobalHelpers.AllBlueprints.Keys){
            curBlueprint = GlobalHelpers.FindBlueprintFromID(blueprintID);
            if(curBlueprint != null){
                bool prereqsComplete = true;
                foreach(int techID in curBlueprint.prereqTechIDs){
                    prereqsComplete = UnlockedTechs.Contains(techID);
                    if(!prereqsComplete){
                        break;
                    }
                }
                if(SufficientResources(curBlueprint.ConstructionCosts) && prereqsComplete){
                    AvailableBuildings.Add(curBlueprint.BlueprintID);
                }
            }            
        }
    }
    //Method to determine if sufficient resources are present
    public bool SufficientResources(Dictionary<ResourceType,float> reqResource){
        bool sufficient = true;
        foreach(ResourceType resource in reqResource.Keys){
            if(reqResource[resource] > Stockpile[resource]){
                sufficient = false;
                break;
            }
        }
        return sufficient;
    }
    //Method to subtract resources
    public bool ReduceResources(Dictionary<ResourceType,float> reqResource){
        bool sufficient = SufficientResources(reqResource);
        if(sufficient){
            foreach(ResourceType resource in reqResource.Keys){
                Stockpile[resource] -= reqResource[resource];
                Stockpile[resource] = Mathf.Max(Stockpile[resource],0);
            }
        }
        return sufficient;
    }
    //Method to return the living people in a given list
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
    //Method to calculate the total housing in a cell
    private int CalculateHousingInCell(int cellID){
        int totalHousing = 0;
        Cell cell = GlobalHelpers.FindCellFromID(cellID);
        totalHousing += cell.BaseHousingCap;
        Building curBuilding;
        foreach(int buildingID in cell.BuildingsInCell){
            curBuilding = GlobalHelpers.FindBuildingFromID(buildingID);
            if(curBuilding.HasCapability(BuildingCapabilityType.Shelter)){
                totalHousing += curBuilding.GetCapability<HousingCapability>(BuildingCapabilityType.Shelter).housingCapacity;
            }
        }
        return totalHousing;
    }
    //Method to calculate the potential housing in a cell
    private int CalculatePotentialHousingInCell(int cellID){
        int potentialHousing = 0;
        Cell cell = GlobalHelpers.FindCellFromID(cellID);
        Building curBuilding;
        foreach(int buildingID in InProgressBuildingIDs){
            curBuilding = GlobalHelpers.FindBuildingFromID(buildingID);
            if(curBuilding.HasCapability(BuildingCapabilityType.Shelter) && curBuilding.CurrentCellID == cellID){
                potentialHousing += curBuilding.GetCapability<HousingCapability>(BuildingCapabilityType.Shelter).housingCapacity;
            }
        }
        return potentialHousing;
    }
    //Method to clear all empty cells
    private void ClearAllEmptyCells(){
        Cell curCell;
        List<int> toBeRemoved = new List<int>();
        foreach(int CellID in OwnedCells){
            curCell = GlobalHelpers.FindCellFromID(CellID);
            if(curCell.ResidentsInCellID.Count == 0){
                toBeRemoved.Add(CellID);
                curCell.SetOwner(-1);
            }
        }
        foreach(int CellID in toBeRemoved){
            OwnedCells.Remove(CellID);
        }
    }
    //------------------------------------------------------------------------------------------------------------------------------
    //Claim methods
    //Decides whether to claim a new cell
    private bool DecideWhetherToClaim()
    {
        //Determines resource ratios: Ratio of amount in stockpile to amount required to feed everybody
        //If more than 1, just sets it to 1
        float resourceRatio = 0;
        float foodRatio;
        float waterRatio;
        float totalFood = 0;
        float totalWater = 0;
        Cell nextCell;
        foreach(int cID in OwnedCells){
            nextCell = GlobalHelpers.FindCellFromID(cID);
            totalFood += nextCell.Resources[ResourceType.Food];
            totalWater += nextCell.Resources[ResourceType.Water];
        }
        if (Population > 0)
        {
            foodRatio = Mathf.Min(1.0f, (totalFood / (float)(Population * FoodPerPerson)));
            waterRatio = Mathf.Min(1.0f, (totalWater / (float)(Population * WaterPerPerson)));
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
        float totalCellHousing = 0;
        foreach (int cID in OwnedCells)
        {
            Cell curCell = GlobalHelpers.FindCellFromID(cID);
            int PopInCell = LivingPeopleDeterminerInList(curCell.ResidentsInCellID).Count;
            totalCellHousing = CalculateHousingInCell(cID);
            if (totalCellHousing == 0)
            {
                trueHousingRatio += (Population > 0) ? 1.0f : 0.0f;
            }
            else
            {
                trueHousingRatio += (float)PopInCell / (float)totalCellHousing;
            }
        }
        if (OwnedCells.Count == 0) {
            trueHousingRatio = 1;
        } else {
            trueHousingRatio /= OwnedCells.Count;    
        }                
        trueHousingRatio = Mathf.Min(1.0f,trueHousingRatio);
        //Normalises the two ratios
        float TotalNeedRatio = (trueHousingRatio + trueResourceRatio * 4) / 5;
        
        if(TotalNeedRatio < 0.1f){
            TotalNeedRatio = 0;
        }
        float randVal = (1.0f - (float)rng.NextDouble());
        if (randVal < TotalNeedRatio)
        {
            return true;
        }
        else
        {
            return false;
        }
    }
    //Method to claim new cells around one of the owned cells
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
        List<Cell> sortedCells = TempOwnedCells.OrderByDescending(cell => cell.BaseHousingCap > 0 ? ((float)LivingPeopleDeterminerInList(cell.ResidentsInCellID).Count / (float)cell.BaseHousingCap) : 0.0f).ToList();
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
    //Method to claim new cell around a particular cell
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
                foodReqLimit = Mathf.FloorToInt(Stockpile[ResourceType.Food] / (FoodPerPerson * 50f));
                waterReqLimit = Mathf.FloorToInt(Stockpile[ResourceType.Water] / (WaterPerPerson * 50f));
                woodReqLimit = Mathf.FloorToInt(Stockpile[ResourceType.Wood]/30f);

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
    //Method to find the cell with maximum resources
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
    //Method to actually claim a cell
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
                    Dictionary<ResourceType,float> ResDict = new Dictionary<ResourceType,float>{
                        {ResourceType.Food, numPeopleToMove * FoodPerPerson * 50f},
                        {ResourceType.Water, numPeopleToMove * WaterPerPerson * 50f},
                        {ResourceType.Wood, numPeopleToMove * 30f}
                    };
                    if(ReduceResources(ResDict)){
                        curCell.SetOwner(FactionID);
                        OwnedCells.Add(CellID);
                        totalHousing += curCell.BaseHousingCap;
                        Debug.Log($"   ->{numPeopleToMove} people moved from Cell {OriginalCellID} to Cell {CellID}");
                    }else{
                        Debug.LogWarning("Insufficient population");
                    }
                    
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
}
