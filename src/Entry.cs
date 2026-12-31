using System;
using Newtonsoft.Json;

namespace Encore;

[Serializable]
public sealed class Entry
{
	public string Boss;

	public string Difficulty = "Attuned";

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Phase;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool Full;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool Onward;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int[] Ph;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Pa;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Pc;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Sum1;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Sum2;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Hp;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Sh1;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Sh2;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Sh3;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool Imm;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Sc1;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Sc2;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Sc3;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Sp;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int At;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Dm;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Sk;

	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public string Gr;

	/// Лечение Plasmidia, см. HealData.
	[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int[] Hl;

	internal bool IsRest => Boss == "RestScene";

	internal bool HasSummons
	{
		get
		{
			if (Sum1 == 0)
			{
				return Sum2 != 0;
			}
			return true;
		}
	}

	internal bool HasHp => Hp > 0;

	internal bool HasSummonHp
	{
		get
		{
			if (Sh1 <= 0 && Sh2 <= 0)
			{
				return Sh3 > 0;
			}
			return true;
		}
	}

	internal bool HasImmortal => Imm;

	internal bool HasChance
	{
		get
		{
			if (Sc1 == 0 && Sc2 == 0 && Sc3 == 0)
			{
				return Sp != 0;
			}
			return true;
		}
	}

	internal bool HasAttacks => At != 0;

	internal bool HasHeal => Hl != null;

	internal bool HasPractice
	{
		get
		{
			if (Dm == 0 && Sk == 0)
			{
				return !string.IsNullOrEmpty(Gr);
			}
			return true;
		}
	}

	internal bool HasSettings
	{
		get
		{
			if (Phase == 0 && !Full && !Onward && Ph == null && Pc == 0 && Pa == 0 && !HasSummons && !HasHp && !HasSummonHp && !Imm && !HasChance && !HasAttacks && !HasHeal)
			{
				return HasPractice;
			}
			return true;
		}
	}
}
