//Version 1.0 (Deprecated)
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Mortal
{

    public int ID;
    public int CurrentCell { get; set; }
    public Faction CurrentFaction { get; set; }
    public int Age { get; private set; }
    public bool isAlive;

    public Mortal(int id, int cell, Faction faction)
    {
        ID = id;
        CurrentCell = cell;
        CurrentFaction = faction;
        Age = 0;
        isAlive = true;
    }
    //Called by Faction
    public void AgeUp()
    {
        if (isAlive)
        {
            Age++;
        }
    }
    public void Die()
    {
        isAlive = false;
        GlobalHelpers.FindCellFromID(CurrentCell).RemovePerson(ID);
        GlobalHelpers.RemoveMortal(this);
    }
}
