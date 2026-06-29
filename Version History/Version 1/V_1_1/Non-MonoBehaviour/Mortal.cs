//Version 1.1
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum State
{
    isIdle,
    isGathering,
    isBuilding,
    isWorking
}
public class Mortal
{

    public int ID;
    public int CurrentCellID { get; set; }
    public int HomeCellID { get; set; }
    public int CurrentFactionID { get; set; }
    public int Age { get; private set; }
    public bool isAlive { get; private set; }
    public State currentState { get; private set; }
    public ResourceType currentResource { get; set; }
    public int ReproductiveCooldown = 0;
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
}
