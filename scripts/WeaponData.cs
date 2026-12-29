using System.Collections.Generic;
using System.Linq;
using Godot;

[GlobalClass]
public partial class WeaponData : ItemData
{
	// Decides which of the augments fit that change how it fires
	[Export]
	public FiringType FiringType { get; set; }

	// What it fires, always exactly one. Decides which augments go with it.
	[Export]
	public WeaponStyle Style { get; set; }

	// What its shots are good against, see DamageRules
	[Export]
	public DamageKind Kind { get; set; }

	// Shots it can hold, 0 when it doesn't need any ammo
	[Export]
	public int MaxAmmo { get; set; }

	// What every shot takes from the power of the ship
	[Export]
	public float PowerCost { get; set; }

	// Fires by itself at everything that is this close, 0 when the player has
	// to aim and fire it
	[Export]
	public float AutoRange { get; set; }

	// How fast it turns while it does that, in radians per second
	[Export]
	public float TurnSpeed { get; set; } = 6f;

	// How far a shot can go to either side of where the gun points
	[Export(PropertyHint.None, "suffix:°")]
	public float Inaccuracy { get; set; }

	// Goes for the biggest enemy instead of missiles and small ones
	[Export]
	public bool PrefersBig { get; set; }

	// How many of its mines can be there at once, 0 for shots
	[Export]
	public int MaxCraft { get; set; }

	// Has a wing instead of shots, see Hangar
	[Export]
	public bool IsHangar { get; set; }

	// What its craft are called
	[Export]
	public bool HasBombers { get; set; }

	private string CraftName => HasBombers ? "bombers" : "fighters";

	public bool IsAutomatic => AutoRange > 0f;

	[Export]
	public PackedScene WeaponScene { get; set; }

	[Export]
	public PackedScene PreviewScene { get; set; }

	public override string GetStats(int itemId)
	{
		GameData.WeaponStats stats = GameData.GetWeaponStats(itemId);

		if (IsHangar)
			return Words.T($"{stats.Bullets} {CraftName}, {stats.Damage:0} damage/s  ·  {GameData.GetMaxAmmo(itemId)} spare");

		string effect = stats.Marks
			? Words.T($"+{stats.MarkPart * 100f:0}% damage from everybody")
			: stats.ShieldBoost > 0f
			? Words.T($"Shields charge ×{1f + stats.ShieldBoost:0.##}")
			: stats.GrowTime > 0f
			? Words.T($"{stats.StartDamage:0} to {stats.Damage:0} damage/s")
			: stats.ChargeTime > 0f
			? Words.T($"{stats.StartDamage:0} to {stats.PerShot:0} damage")
			: stats.PerShot > 0f && !IsAutomatic
				? Words.T($"{stats.PerShot:0} damage / {stats.Interval:0.#} s")
				: Words.T($"{stats.Damage:0} damage/s");
		string supply = MaxAmmo > 0
			? Words.T($"{GameData.GetMaxAmmo(itemId)} shots")
			: stats.GrowTime > 0f ? Words.T($"up to {stats.PowerCost:0} power/s")
			: stats.ChargeTime > 0f ? Words.T($"up to {stats.PowerCost:0} power")
			: stats.PowerCost > 0f ? Words.T($"{stats.PowerCost:0.#} power") : "no ammo needed";

		return Words.T($"{effect}  ·  {supply}");
	}

	public override string Category
	{
		get
		{
			if (IsHangar)
				return Words.T($"Hangar, {CraftName}");

			if (GameData.GetWeaponStats(this).ShieldBoost > 0f)
				return Words.T($"{SlotType} tool, range {AutoRange:0}");

			string kind = Kind == DamageKind.Normal ? "tool" : Kind.ToString().ToLower();
			return IsAutomatic
				? Words.T($"{SlotType} {kind}, auto {AutoRange:0}")
				: Words.T($"{SlotType} {kind}, range {GameData.GetWeaponStats(this).Range:0}");
		}
	}

	public override Color CategoryColor => UiStyle.GetColor(Kind);

	public override string FullDescription =>
		string.Join("\n", new[]
			{
				base.FullDescription,
				IsAutomatic && GameData.GetWeaponStats(this).ShieldBoost <= 0f ? "Aims and fires by itself" : "",
				DamageRules.Describe(Kind)
			}
			.Where(line => !string.IsNullOrEmpty(line))
			.Select(line => Words.T(line)));

	// Its augments are below that, see ItemPopup.OpenMounted
	public override IEnumerable<ItemStat> GetDetails(int itemId, ShipData ship)
	{
		foreach (ItemStat stat in GetNumbers(itemId, ship))
			yield return stat;

		yield return new ItemStat("Style", AugmentTexts.GetName(Style), "decides which augments fit");
	}

	private IEnumerable<ItemStat> GetNumbers(int itemId, ShipData ship)
	{
		GameData.WeaponStats stats = GameData.GetWeaponStats(itemId);

		if (IsHangar)
		{
			yield return new ItemStat("Wing", Words.T($"{stats.Bullets} {CraftName}"), "fly by themselves, you tell them where");
			yield return new ItemStat("Damage", Words.T($"{stats.Damage:0} per second"), "to a ship, if nobody stops them");
			yield return new ItemStat("Spare", Words.T($"{GameData.GetAmmo(itemId)} of {GameData.GetMaxAmmo(itemId)}"), "replace lost ones. A part comes back after a fight");
			yield return new ItemStat("Good against", HasBombers ? "ships" : "craft and missiles", HasBombers ? "half damage to craft and missiles" : "weak against ships");
			yield return new ItemStat("Orders", KeyBindings.GetName("wing_order", true), "on an enemy: attack it. On a friend: defend");
			yield break;
		}

		if (stats.ShieldBoost > 0f)
		{
			string factor = $"×{1f + stats.ShieldBoost:0.##}";
			int allies = GameData.GetUpgrades(itemId).HasFlag(Upgrade.TwoAtOnce) ? 2 : 1;

			yield return new ItemStat("Your shield", factor, "charges that much faster");
			yield return new ItemStat(allies > 1 ? "Two allies" : "An ally", factor, allies > 1 ? "the two closest ones in range" : "the closest one in range");
			yield return new ItemStat("Range", Words.T($"{stats.AutoRange:0} px"), "to the ally");
			yield return new ItemStat("Power", "none", "the extra charge is free");
			yield break;
		}

		if (stats.Marks)
			yield return new ItemStat("Marks", Words.T($"+{stats.MarkPart * 100f:0}% damage"), "from everybody, on one enemy");

		if (MaxCraft > 0)
			yield return new ItemStat("At once", Words.T($"up to {MaxCraft}"), "the oldest one makes room for a new one");

		if (IsAutomatic)
		{
			if (stats.Damage > 0f)
				yield return new ItemStat("Damage", Words.T($"{stats.Damage:0.#} per second"), "if every shot hits");

			if (stats.ComesBack)
				yield return new ItemStat("Way back", "×2", "every bolt flies back to you and hits again");

			yield return new ItemStat("Fires by itself", Words.T($"within {stats.AutoRange:0} px"), PrefersBig ? "at the biggest enemy" : "at missiles first, then the smallest enemy");
		}
		else if (stats.GrowTime > 0f)
		{
			yield return new ItemStat("Damage", Words.T($"{stats.StartDamage:0} to {stats.Damage:0} per second"), Words.T($"grows for {stats.GrowTime:0.#} s while you fire"));
			yield return new ItemStat("Turning", "slows down to 10%", "the longer the beam is on");
		}
		else if (stats.ChargeTime > 0f)
		{
			string balls = stats.Bullets > 1 ? $"{stats.Bullets} × " : "";

			yield return new ItemStat("Damage", Words.T($"{balls}{stats.StartDamage / stats.Bullets:0} to {stats.PerShot / stats.Bullets:0}"), Words.T($"grows for {stats.ChargeTime:0.#} s, until you let go"));
			yield return new ItemStat("Lightning", Words.T($"from {ChargedBall.LightningEnergy * 100f:0}% energy"), "into enemies on its way, and more where it bursts");
		}
		else if (stats.PerShot > 0f)
		{
			string shot = stats.Bullets > 1
				? Words.T($"{stats.Bullets} × {stats.PerShot / stats.Bullets:0.#}")
				: $"{stats.PerShot:0.#}";

			yield return new ItemStat("Damage", shot, "per shot");
			yield return new ItemStat("Reload", Words.T($"{stats.Interval:0.##} s"), "between two shots");
			yield return new ItemStat(
				"Average",
				Words.T($"{stats.Damage * (1 + stats.Echoes):0} per second"),
				stats.Echoes > 0 ? "if every shot and every echo hits" : "if every shot hits"
			);

			if (stats.Echoes > 0)
				yield return new ItemStat("Echo", $"{stats.Echoes} ×", Words.T($"the same shot again every {stats.EchoPause:0.#} s, from the same place"));
		}
		else if (stats.Damage > 0f)
		{
			yield return new ItemStat("Damage", Words.T($"{stats.Damage:0} per second"), "to everything near the shot");
		}

		if (stats.Blast > 0f)
			yield return new ItemStat("Blast", Words.T($"{stats.Blast:0} px"), stats.ChargeTime > 0f ? "with a full ball" : "hits everything this close");

		yield return new ItemStat("Range", Words.T($"{stats.Range:0} px"), "how far it reaches");

		if (Kind != DamageKind.Normal)
		{
			yield return new ItemStat(
				// Without Words.T, because "Energy damage" is a text of its own. "5 damage" has other endings
				$"{Kind} damage",
				Words.T($"×{DamageRules.VersusShield(Kind)}  ×{DamageRules.VersusArmor(Kind)}  ×{DamageRules.VersusHull(Kind)}"),
				"against shields, armor and hull"
			);
		}

		if (MaxAmmo > 0)
			yield return new ItemStat("Ammo", Words.T($"{GameData.GetAmmo(itemId)} of {GameData.GetMaxAmmo(itemId)}"), "a quarter comes back after every fight");
		else if (stats.GrowTime > 0f)
			yield return new ItemStat("Power", Words.T($"up to {stats.PowerCost:0} per second"), Words.T($"little at first. Your ship holds {ship.MaxPower:0} without a better reactor"));
		else if (stats.ChargeTime > 0f)
			yield return new ItemStat("Power", Words.T($"up to {stats.PowerCost:0}"), Words.T($"more and more while it grows. Your ship holds {ship.MaxPower:0} without a better reactor"));
		else if (PowerCost > 0f)
			yield return new ItemStat("Power", $"{stats.PowerCost:0.#}", stats.PerShot > 0f ? Words.T($"per shot. Your ship holds {ship.MaxPower:0} without a better reactor") : Words.T($"per pulse, {stats.PowerCost * stats.ShotsPerSecond:0.#} per second"));
		else
			yield return new ItemStat("Ammo", "none", "it never runs out");
	}
}
