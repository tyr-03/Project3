using System;
using System.Collections.Generic;
using UnityEngine;

public class CCriticalModifier : IDamageModifier
{
    public int Priority => 100;

    public void Modify(ref DamageContext context)
    {
        if ((context.Tags & EDamageTag.CanCrit) == 0)
        {
            return;
        }

        if (UnityEngine.Random.value <= context.CritChance)
        {
            context.IsCritical = true;
            context.FinalDamage *= context.CritDamageMultiplier;
        }
    }
}