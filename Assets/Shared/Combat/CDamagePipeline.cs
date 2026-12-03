using System;
using System.Collections.Generic;
using UnityEngine;

public class CDamagePipeline
{
	#region Fields
	private readonly List<IDamageModifier> _modifiers = new List<IDamageModifier>();
	#endregion

	public event Action<DamageContext> OnDamageApplied;

	public void AddModifier(IDamageModifier modifier)
	{
		if (modifier == null)
		{
			return;
		}

		_modifiers.Add(modifier);
		_modifiers.Sort((a, b) => a.Priority.CompareTo(b.Priority));
	}

	public void Execute(ref DamageContext context)
	{
		if (context.Target == null || !context.Target.IsAlive)
		{
			return;
		}

		context.FinalDamage = context.BaseDamage * context.DamageMultiplier;

		for (int i = 0; i < _modifiers.Count; i++)
		{
			_modifiers[i].Modify(ref context);
		}

		context.FinalDamage = Mathf.Max(1.0f, context.FinalDamage);
		context.Target.ApplyDamage(in context);
		OnDamageApplied?.Invoke(context);
	}
}
