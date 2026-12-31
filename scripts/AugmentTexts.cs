using System;
using System.Collections.Generic;
using System.Linq;

// Everything that players read about augments and the styles of weapons. The numbers come
// from AugmentRules.
public static class AugmentTexts
{
	public static string GetName(Augment augment) => augment switch
	{
		Augment.PlasmaFire => "Plasma fire",
		Augment.Electrified => "Electrified",
		Augment.HighVelocity => "High velocity",
		Augment.DeepFrost => "Deep frost",
		Augment.Siphon => "Siphon",
		Augment.Grudge => "Grudge",
		Augment.PointBlank => "Point blank",
		Augment.Ambush => "Ambush",
		Augment.Overkill => "Overkill",
		Augment.ChainReaction => "Chain reaction",
		Augment.Undertow => "Undertow",
		Augment.Recycler => "Recycler",
		Augment.Finisher => "Finisher",
		Augment.BlindSide => "Blind side",
		Augment.Rampage => "Rampage",
		Augment.Suppression => "Suppression",
		Augment.Bypass => "Bypass",
		Augment.BeamSustainer => "Beam sustainer",
		Augment.HeavyProjectiles => "Heavy projectiles",
		Augment.HeavyRounds => "Heavy rounds",
		Augment.Piercing => "Piercing",
		Augment.Ranging => "Ranging",
		Augment.StoppingPower => "Stopping power",
		Augment.BigBlast => "Big blast",
		Augment.DirectHit => "Direct hit",
		Augment.MoreShells => "More shells",
		Augment.Cloud => "Cloud",
		Augment.BigWarheads => "Big warheads",
		Augment.Homing => "Homing",
		Augment.FastLoading => "Fast loading",
		Augment.FastStart => "Fast start",
		Augment.QuickStart => "Quick start",
		Augment.Focus => "Focus",
		Augment.Sweep => "Sweep",
		Augment.Efficient => "Efficient",
		Augment.HighVoltage => "High voltage",
		Augment.MoreBolts => "More bolts",
		Augment.Discharge => "Discharge",
		Augment.Paralysis => "Paralysis",
		Augment.HotLoads => "Hot loads",
		Augment.SharpEyes => "Sharp eyes",
		Augment.Interceptor => "Interceptor",
		Augment.RapidFire => "Rapid fire",
		Augment.StrongBeam => "Strong beam",
		Augment.LongArm => "Long arm",
		Augment.TwoAtOnce => "Two at once",
		Augment.Afterglow => "Afterglow",
		Augment.BiggerWing => "Bigger wing",
		Augment.Dogfighters => "Dogfighters",
		Augment.FirstStrike => "First strike",
		Augment.QuickDeck => "Quick deck",
		_ => ""
	};

	// Always about the weapon that it is on
	public static string Describe(Augment augment)
	{
		switch (augment)
		{
			case Augment.PlasmaFire:
				return Words.T($"{AugmentRules.BurnPart * 100f:0}% of the damage that gets past the shield burns on, right on the hull");

			case Augment.Electrified:
				return Words.T($"{AugmentRules.SparkPart * 100f:0}% of the damage jumps to each of {AugmentRules.SparkTargets} enemies close by, every {AugmentRules.SparkTime:0.#} s");

			case Augment.HighVelocity:
				return Words.T($"Shots are twice as fast and do {(AugmentRules.VelocityDamage - 1f) * 100f:0}% more damage");

			case Augment.DeepFrost:
				return Words.T($"Hits slow enemies by {(1f - AugmentRules.ColdSpeed) * 100f:0}%, and cold ones burst when they are destroyed");

			case Augment.Siphon:
				return Words.T($"Your shield gets {AugmentRules.SiphonFromShield * 100f:0}% of the damage to shields, and {AugmentRules.SiphonFromRest * 100f:0}% of the rest");

			case Augment.Grudge:
				return Words.T($"{AugmentRules.GrudgePerSecond * 100f:0}% more damage for every second on the same enemy, up to {AugmentRules.GrudgeMost * 100f:0}%");

			case Augment.PointBlank:
				return Words.T($"Up to {AugmentRules.PointBlankMost * 100f:0}% more damage, the closer the enemy is");

			case Augment.Ambush:
				return Words.T($"{AugmentRules.AmbushDamage * 100f:0}% more damage to enemies that are still almost whole");

			case Augment.Overkill:
				return Words.T($"{AugmentRules.OverkillPart * 100f:0}% of the damage that was too much goes on into the next enemy");

			case Augment.ChainReaction:
				return Words.T($"Enemies that are destroyed blow up, for {AugmentRules.ChainPart * 100f:0}% of their hull and armor");

			case Augment.Undertow:
				return "Pulls other enemies to the one that was hit";

			case Augment.Recycler:
				return Words.T($"{AugmentRules.RecyclerPower:0} power for each destroyed missile or craft, and ammo for every {AugmentRules.RecyclerKills}");

			case Augment.Finisher:
				return Words.T($"{AugmentRules.FinisherDamage * 100f:0}% more damage to enemies with less than {AugmentRules.FinisherHull * 100f:0}% hull");

			case Augment.BlindSide:
				return Words.T($"{AugmentRules.BlindSideDamage * 100f:0}% more damage to enemies that face away from you");

			case Augment.Rampage:
				return Words.T($"Each destroyed enemy adds {AugmentRules.RampagePerKill * 100f:0}% damage for {AugmentRules.RampageTime:0} s, up to {AugmentRules.RampageMost * 100f:0}%");

			case Augment.Suppression:
				return Words.T($"Guns of enemies that it hits do {(1f - AugmentRules.WeakDamage) * 100f:0}% less damage for {AugmentRules.WeakTime:0} s");

			case Augment.Bypass:
				return Words.T($"{AugmentRules.BypassPart * 100f:0}% of its damage skips shield and armor");

			case Augment.BeamSustainer:
				return Words.T($"{(1f - AugmentRules.SustainerPower) * 100f:0}% less power, but {(1f - AugmentRules.SustainerDamage) * 100f:0}% less damage");

			case Augment.HeavyProjectiles:
				return Words.T($"Every shot does ×{AugmentRules.HeavyDamage:0.#} damage, but loading takes twice as long");

			case Augment.HeavyRounds:
			case Augment.HotLoads:
			case Augment.BigWarheads:
			case Augment.HighVoltage:
				return "50% more damage";

			case Augment.Piercing:
				return "Shots fly on through the first enemy";

			case Augment.Ranging:
				return "Every hit in a row adds 10%, up to 60%";

			case Augment.StoppingPower:
				return "Hits push small enemies back and slow them";

			case Augment.BigBlast:
				return "The blast reaches 50% further";

			case Augment.DirectHit:
				return "Double damage in the middle of the blast";

			case Augment.MoreShells:
				return "Two more shells at the sides, but each is a bit weaker";

			case Augment.Cloud:
				return "Leaves a cloud that hurts, and destroys missiles and craft";

			case Augment.Homing:
				return "Turns toward enemies in front of it";

			case Augment.FastLoading:
				return "Loads 30% faster, and half of the shots are free";

			case Augment.FastStart:
				return "At full speed right away, and can't be shot down";

			case Augment.QuickStart:
				return "The beam grows twice as fast";

			case Augment.Focus:
				return "Up to 80% stronger the longer it stays on one enemy";

			case Augment.Sweep:
				return "Goes through everything in its line";

			case Augment.Efficient:
				return "30% less power";

			case Augment.MoreBolts:
				return "Hits two more enemies";

			case Augment.Discharge:
				return "Bolts without a target hit the closest enemy";

			case Augment.Paralysis:
				return "Small enemies can't fire for a second";

			case Augment.SharpEyes:
				return "Aims exactly, and reaches 25% further";

			case Augment.Interceptor:
				return "Double damage to missiles and craft";

			case Augment.RapidFire:
				return "Fires 50% faster";

			case Augment.StrongBeam:
				return "Works 50% better";

			case Augment.LongArm:
				return "Reaches 50% further";

			case Augment.TwoAtOnce:
				return "Also works on whoever is closest to the first one";

			case Augment.Afterglow:
				return "Goes on for 4 seconds after the beam is gone";

			case Augment.BiggerWing:
				return "40% more craft";

			case Augment.Dogfighters:
				return "Double damage to craft and missiles";

			case Augment.FirstStrike:
				return "The first run on every new target does double damage";

			case Augment.QuickDeck:
				return "Builds craft twice as fast, and half of them cost no spare";

			default:
				return "";
		}
	}

	// The styles of the weapons that it goes on
	public static string GetStyles(Augment augment)
	{
		WeaponStyle styles = Augments.Get(augment).Styles;

		return styles == WeaponStyle.Any ? "All styles" : Words.T($"Styles: {JoinNames(styles)}");
	}

	// The styles, and which type the weapon has to be
	public static string GetTarget(Augment augment)
	{
		string need = augment switch
		{
			Augment.Electrified or Augment.HeavyProjectiles => "only weapons that do damage, no steady beams",
			Augment.PlasmaFire or Augment.DeepFrost or Augment.Siphon or Augment.Grudge or Augment.PointBlank or
				(>= Augment.Finisher and <= Augment.Bypass) =>
				"only weapons that do damage",
			Augment.HighVelocity => "only kinetic weapons and missiles",
			>= Augment.HeavyRounds and <= Augment.FastStart => "only medium and large",
			Augment.BeamSustainer or (>= Augment.QuickStart and <= Augment.Efficient) => "only steady beams",
			>= Augment.HighVoltage and <= Augment.Paralysis => "only lightning",
			>= Augment.HotLoads and <= Augment.RapidFire => "only small",
			>= Augment.StrongBeam and <= Augment.Afterglow => "only weapons that help others",
			_ => ""
		};

		return need == "" ? GetStyles(augment) : Words.T($"{GetStyles(augment)}  ·  {need}");
	}

	// All of that in one short line, for cards that have no room for more
	public static string GetShortTarget(Augment augment)
	{
		// All missiles, but only some of the others
		if (augment == Augment.HighVelocity)
			return "Missile, kinetic Bullet and Artillery";

		// Four styles are too long for one line
		if (augment == Augment.HeavyProjectiles)
			return "Does damage, no steady beams or Craft";

		WeaponStyle styles = Augments.Get(augment).Styles;
		string names = styles == WeaponStyle.Any ? "All styles" : JoinNames(styles);
		string need = augment switch
		{
			Augment.Electrified => "damage, no steady beams",
			Augment.PlasmaFire or Augment.DeepFrost or Augment.Siphon or Augment.Grudge or Augment.PointBlank or
				(>= Augment.Finisher and <= Augment.Bypass) => "does damage",
			>= Augment.HeavyRounds and <= Augment.FastStart => "only medium and large",
			Augment.BeamSustainer or (>= Augment.QuickStart and <= Augment.Efficient) => "only steady beams",
			>= Augment.HighVoltage and <= Augment.Paralysis => "only lightning",
			>= Augment.HotLoads and <= Augment.RapidFire => "only small",
			>= Augment.StrongBeam and <= Augment.Afterglow => "only ones that help",
			_ => ""
		};

		return need == "" ? names : Words.T($"{names}  ·  {need}");
	}

	private static string JoinNames(WeaponStyle styles)
	{
		return string.Join(", ", Enum.GetValues<WeaponStyle>()
			.Where(style => GetName(style) != "" && styles.HasFlag(style))
			.Select(style => Words.T(GetName(style))));
	}

	// On which weapons of the ship it could go
	public static (string Text, bool Fits) DescribeFit(RunState.PlayerState player, Augment augment)
	{
		int[] mounts = RunState.FindAugmentMounts(player, augment);
		int[] free = mounts.Where(mountId => RunState.CountFreeSlots(player, mountId) > 0).ToArray();

		if (mounts.Length == 0)
			return ("Fits on nothing that you have right now", false);

		string[] names = (free.Length > 0 ? free : mounts)
			.Select(mountId => GameData.GetItem(player.Equipped[mountId]))
			.OrderByDescending(weapon => weapon.SlotType)
			.Select(weapon => Words.T(weapon.ItemName))
			.Distinct()
			.ToArray();

		return free.Length > 0
			? (Words.T($"Fits: {string.Join(", ", names)}"), true)
			: (Words.T($"Takes the place of another one: {string.Join(", ", names)}"), true);
	}

	// All of it for whoever points at one
	public static string GetTip(Augment augment)
	{
		return string.Join("\n", new[] { GetName(augment), Describe(augment), GetTarget(augment) }.Select(line => Words.T(line)));
	}

	// Changes when anything about them does, for screens that only build again then
	public static string GetSign(RunState.PlayerState player)
	{
		return string.Join(",", player.Augments.Select(pair => $"{pair.Key}:{string.Join("+", pair.Value)}")) +
			$"|{string.Join(",", player.StoredAugments)}|{string.Join(",", player.MarketAugments)}";
	}

	// Everything on the weapons of somebody, one line for each, for the others
	public static string DescribeAll(RunState.PlayerState player)
	{
		IEnumerable<string> lines = player.Augments
			.Where(pair => pair.Value.Count > 0 && player.Equipped.ContainsKey(pair.Key))
			.OrderBy(pair => pair.Key)
			.Select(pair => Words.T($"{GameData.GetItem(player.Equipped[pair.Key]).ItemName}: {JoinNames(pair.Value)}"));

		return string.Join("\n", lines);
	}

	private static string JoinNames(IEnumerable<Augment> augments) =>
		string.Join(", ", augments.Select(augment => Words.T(GetName(augment))));

	// =========================
	// STYLES OF WEAPONS
	// =========================

	public static string GetName(WeaponStyle style) => style switch
	{
		WeaponStyle.Beam => "Beam",
		WeaponStyle.Missile => "Missile",
		WeaponStyle.Bullet => "Bullet",
		WeaponStyle.Artillery => "Artillery",
		WeaponStyle.Craft => "Craft",
		_ => ""
	};
}
