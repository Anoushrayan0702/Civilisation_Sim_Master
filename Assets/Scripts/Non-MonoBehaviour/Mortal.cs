using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum State
{
    isIdle,
    isGatherer,
    isHouseBuilder,
    isResourceBuilder,
    isResearchBuilder,
    isOtherBuilder,
    isWorker,
    isResearcher
}
public class Mortal
{

    //Self ID
    public int ID;
    //Cell IDs
    public int CurrentCellID { get; set; }
    public int HomeCellID { get; set; }
    //Faction ID
    public int CurrentFactionID { get; set; }
    //Age and Alive Status
    public int Age { get; private set; }
    public bool isAlive { get; private set; }
    //Current State and Resource
    public State currentState { get; private set; }
    public ResourceType currentResource { get; set; }
    //Reproduction Cooldown
    public int ReproductiveCooldown = 0;
    //Approval Mechanics
    public Dictionary<int,float> ApprovalDict = new Dictionary<int,float>();
    public Mortal(int id, int cell, int faction, int StartAge)
    {
        ID = id;
        CurrentCellID = cell;
        HomeCellID = cell;
        CurrentFactionID = faction;
        Age = StartAge;
        isAlive = true;
        currentState = State.isIdle;
        currentResource = ResourceType.None;
    }
    //Called by Faction
    public void AgeUp()
    {
        if (isAlive)
        {
            Age++;
            if (ReproductiveCooldown > 0)
            {
                ReproductiveCooldown--;
            }
        }
    }
    public void Die()
    {
        isAlive = false;
        GlobalHelpers.FindFactionFromID(CurrentFactionID).RemovePerson(ID);
    }
    public void ChangeState(State newState)
    {
        currentState = newState;
        if (newState == State.isIdle)
        {
            currentResource = ResourceType.None;
        }
    }
    public void ChangeCell(int CellID)
    {
        CurrentCellID = CellID;
    }
    public void ChangeHome(int CellID)
    {
        HomeCellID = CellID;
    }
    public void AddFactionApproval(int FactionID){
        ApprovalDict.Add(FactionID,0.0f);
    }
    public void UpdateApproval(int facID, float changeAmnt){
        ApprovalDict[facID] += changeAmnt;
    }
}
