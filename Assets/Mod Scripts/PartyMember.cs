using AdventurePlan;
using KModkit;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PartyMember    // Watch me be very jank. >:3
{
    public string ID { get; private set; }
    public int HP { get; private set; }
    public int Stamina { get; private set; }

    public PartyMember(string id, KMBombInfo bomb)
    {
        ID = id;
        switch (id)
        {
            case "you":
                HP = 5;
                Stamina = 5;
                break;
            case "red":
                HP = 4 + (bomb.GetBatteryCount() % 2 == 1 ? 1 : 0);
                Stamina = 1;
                break;
            case "green":
                var indBonus = bomb.GetIndicators().Count() % 2 == 1 ? 1 : 0;
                HP = 3 + indBonus;
                Stamina = 3 + indBonus;
                break;
            case "blue":
                HP = 1;
                Stamina = 4 + (bomb.GetBatteryCount() % 2 == 1 ? 1 : 0);
                break;
            case "stoneskin":
                HP = 7 + bomb.GetSerialNumberLetters().Where(x => "AEIOU".Contains(x)).Count();
                Stamina = 1;
                break;
            case "speedy":
                HP = 1;
                Stamina = 7 + bomb.GetSerialNumberNumbers().Where(x => x % 2 == 1).Count();
                break;
            case "wee":
                var weeBonus = bomb.GetSerialNumberNumbers().Contains(2) ? 1 : 0;
                HP = 2 + weeBonus;
                Stamina = 2 + weeBonus;
                break;
            case "golden":
                var aaBats = bomb.GetBatteryCount() - bomb.GetBatteryHolderCount();
                var dBats = bomb.GetBatteryCount() - (aaBats * 2);
                HP = 6 + (dBats > 0 ? 1 : 0);
                Stamina = 6 + (aaBats > 0 ? 1 : 0);
                break;
            default:
                throw new NotImplementedException();
        }
    }

    public PartyMember(PartyMember original)
    {
        ID = original.ID;
        HP = original.HP;
        Stamina = original.Stamina;
    }

    public TraversalCost GetAsCost => new TraversalCost(HP, Stamina);
}
