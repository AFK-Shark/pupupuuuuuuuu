using System;
using UnityEngine;

[Serializable]
public struct KingdomState
{
    public int church;
    public int people;
    public int army;
    public int treasury;

    public KingdomState(int church, int people, int army, int treasury)
    {
        this.church = church;
        this.people = people;
        this.army = army;
        this.treasury = treasury;
    }

    public void Apply(int churchDelta, int peopleDelta, int armyDelta, int treasuryDelta)
    {
        church += churchDelta;
        people += peopleDelta;
        army += armyDelta;
        treasury += treasuryDelta;

        church = Mathf.Clamp(church, 0, 100);
        people = Mathf.Clamp(people, 0, 100);
        army = Mathf.Clamp(army, 0, 100);
        treasury = Mathf.Clamp(treasury, 0, 100);
    }

    public bool IsDead()
    {
        return church <= 0 || people <= 0 || army <= 0 || treasury <= 0;
    }
}