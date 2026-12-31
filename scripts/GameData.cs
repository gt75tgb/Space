using System.Collections.Generic;
using System.Linq;
using Godot;

// Looks up everything that is sent over the network as an ID.
public static class GameData
{
	// Every ship has these besides its gun mounts. The utility mounts are 101,
	// 102 and so on.
	public const int EngineMount = 99;
	public const int ShieldMount = 100;
	public const int UtilityMount = 101;

	// After the utility mounts, and the one that every ship comes with
	public const int ReactorMount = 106;
	public const int BasicReactor = 400;

	// How many utility items a ship can have
	// The most that any ship has, see ShipData.UtilitySlots
	public const int UtilitySlots = 5;

	// An upgraded item has the ID of the normal one plus this for each level. For
	// utility items it isn't a number of levels, but which of their two options they have, and
	// for weapons one bit for each Upgrade that the augments of their mount give them.
	private const int LevelStep = 1000;

	// And this for every shot that its ammo is missing. That way the ammo stays
	// with the weapon wherever it goes.
	private const int SpentStep = 100_000;

	// What is set in the scene of an enemy. Size is about how far it reaches
	// from its middle.
	public readonly record struct EnemyInfo(
		string Name,
		string Tip,
		Texture2D Picture,
		float Size,
		int Cost,
		int FirstRow,
		int LastRow,
		EnemyRole Role,
		bool Counts,
		bool IsDrone,
		bool IsFriendly,

		// The rest is for the tricks of prime enemies, see PrimeTricks
		float MaxHull,
		bool HasGuns,
		bool HasLasers,
		bool EndsWithBang,
		bool CanHaveImages,
		bool IsPair,

		// For the cards of the invaders
		float Speed,
		float MaxArmor,
		float MaxShield);

	// For things without a hitbox of their own
	private const float NormalBodySize = 100f;

	// Per second while it hits, how far its shots fly, and how fast. Beams and
	// lightning have no speed, because they are there right away. Per shot and
	// interval are 0 for what does damage all the time.
	public readonly record struct WeaponStats(
		float Damage,
		float Range,
		float Speed = 0f,
		float PerShot = 0f,
		float Interval = 0f,

		// How many bullets a shot has, and how far its blast reaches
		int Bullets = 1,
		float Blast = 0f,

		// Of growing beams: per second when it starts, and how long it grows
		float StartDamage = 0f,
		float GrowTime = 0f,
		float ShotsPerSecond = 0f,

		// Of growing beams whose power keeps growing at full strength: by this part of
		// the power at the end, every second
		float PowerGrowth = 0f,

		// Of a ball that grows until the button is let go: seconds until it is full
		float ChargeTime = 0f,

		// Makes a target weaker instead of hurting it
		bool Marks = false,
		float MarkPart = 0f,

		// How much faster shields charge, as a part of their normal speed
		float ShieldBoost = 0f,

		// How often a shot comes again, after how many seconds, and whether it flies back
		// to its ship and hits once more on the way
		int Echoes = 0,
		float EchoPause = 0f,
		bool ComesBack = false,

		// What a shot takes, and how far it looks for targets by itself
		float PowerCost = 0f,
		float AutoRange = 0f);

	private static ShipDatabase _ships;
	private static WeaponDatabase _weapons;
	private static ItemDatabase _otherItems;
	private static EncounterDatabase _encounters;
	private static EventDatabase _events;

	// Scene path -> what is set in that scene
	private static readonly Dictionary<string, EnemyInfo> _enemies = new();

	private static readonly Dictionary<(WeaponData, Upgrade), WeaponStats> _weaponStats = new();

	// Ship ID -> all of its gun mounts
	private static readonly Dictionary<int, List<(int Id, SlotType Type, bool Enabled)>> _mounts =
		new();

	public static ShipDatabase Ships =>
		_ships ??= GD.Load<ShipDatabase>("res://data/ShipDatabase.tres");

	public static WeaponDatabase Weapons =>
		_weapons ??= GD.Load<WeaponDatabase>("res://data/WeaponDatabase.tres");

	public static EncounterDatabase Encounters =>
		_encounters ??= GD.Load<EncounterDatabase>("res://data/EncounterDatabase.tres");

	public static EventDatabase Events =>
		_events ??= GD.Load<EventDatabase>("res://data/EventDatabase.tres");

	private static ItemDatabase OtherItems =>
		_otherItems ??= GD.Load<ItemDatabase>("res://data/ItemDatabase.tres");

	// Weapons, shields and utility items
	public static IEnumerable<ItemData> Items =>
		Weapons.Weapons.Concat(OtherItems.Items);

	public static EncounterData GetEncounter(int encounterId)
	{
		return Encounters.Encounters.FirstOrDefault(data => data.EncounterId == encounterId);
	}

	public static LayoutData GetLayout(int layoutId)
	{
		return Encounters.Layouts.FirstOrDefault(data => data.LayoutId == layoutId);
	}

	public static EventData GetEvent(int eventId)
	{
		return Events.Events.FirstOrDefault(data => data.EventId == eventId);
	}

	public static EnemyInfo GetEnemy(PackedScene scene)
	{
		if (_enemies.TryGetValue(scene.ResourcePath, out EnemyInfo info))
			return info;

		// The numbers are part of the scene, so open it once to look
		Enemy enemy = scene.Instantiate<Enemy>();
		var parts = enemy.FindChildren("*", "Node2D", true, false);

		info = new EnemyInfo(
			Enemy.GetName(scene.ResourcePath),
			enemy.Tip,
			enemy.GetNodeOrNull<Sprite2D>("Sprite2D")?.Texture,
			GetBodySize(enemy),
			enemy.Cost,
			enemy.FirstRow,
			enemy.LastRow,
			enemy.Role,
			enemy.Counts,
			enemy is Drone,
			enemy.IsFriendly,
			enemy.MaxHull,
			parts.OfType<GunMountScript>().Any(),
			enemy.HasNode("Lasers") || parts.OfType<GrowingBeamGun>().Any(),
			enemy is Splitter or Cairn or FireShip or Dart,
			enemy is Gunship or AssaultGunship or Flint,
			enemy is TetherShip,
			enemy.Speed,
			enemy.MaxArmor,
			enemy.MaxShield
		);
		enemy.Free();
		_enemies[scene.ResourcePath] = info;
		return info;
	}

	// The body of the Hauler, which has a mass of 1
	private const float NormalBodyArea = 148f * 285f;

	private const float ShotMass = 0.02f;

	// How heavy something is, where the Hauler is 1. For collisions, pushes and everything
	// that pulls. Every ship and every enemy says it by itself. Otherwise it comes from the
	// size, and grows slower than that, because big ships are mostly empty inside. What
	// can't move counts as a wall in a collision, whatever its mass is.
	public static float GetMass(Node2D body)
	{
		switch (body)
		{
			case Ship ship:
				return ship.Data.Mass;

			case Enemy { Mass: > 0f } enemy:
				return enemy.Mass;

			case IShot:
				return ShotMass;
		}

		Vector2? size = body.GetNodeOrNull<CollisionShape2D>("CollisionShape2D")
			?.Shape?.GetRect().Size;

		return size is { } found ? Mathf.Sqrt(found.X * found.Y / NormalBodyArea) : 1f;
	}

	// About how far a ship, an enemy or a rock reaches from its middle
	public static float GetBodySize(Node2D body)
	{
		Vector2? size = body.GetNodeOrNull<CollisionShape2D>("CollisionShape2D")
			?.Shape?.GetRect().Size;

		return size is { } found ? Mathf.Max(found.X, found.Y) / 2f : NormalBodySize;
	}

	// =========================
	// SHIPS
	// =========================

	public static ShipData GetShip(int shipId)
	{
		return Ships.Ships.FirstOrDefault(ship => ship.ShipId == shipId);
	}

	// The one that a ship comes with
	public static EngineData GetBuiltInEngine(int shipId)
	{
		return (EngineData)GetItem(GetShip(shipId).EngineId);
	}

	// Mount ID -> slot type, for everything a ship can hold from the start.
	public static SortedDictionary<int, SlotType> GetMounts(int shipId)
	{
		var mounts = new SortedDictionary<int, SlotType>
		{
			[EngineMount] = SlotType.Engine,
			[ShieldMount] = SlotType.Shield,
			[ReactorMount] = SlotType.Reactor
		};

		for (int i = 0; i < GetShip(shipId).UtilitySlots; i++)
			mounts[UtilityMount + i] = SlotType.Utility;

		foreach (var mount in GetGunMounts(shipId))
		{
			if (mount.Enabled)
				mounts[mount.Id] = mount.Type;
		}

		return mounts;
	}

	// The large mount that a player can win, null when there is none.
	public static int? GetLockedMount(int shipId)
	{
		foreach (var mount in GetGunMounts(shipId))
		{
			if (!mount.Enabled && mount.Type == SlotType.Large)
				return mount.Id;
		}

		return null;
	}

	private static List<(int Id, SlotType Type, bool Enabled)> GetGunMounts(int shipId)
	{
		if (_mounts.TryGetValue(shipId, out var mounts))
			return mounts;

		mounts = new List<(int Id, SlotType Type, bool Enabled)>();

		// The mounts are part of the ship scene, so open it once to look
		Node ship = GetShip(shipId).ShipScene.Instantiate();

		foreach (Node node in ship.FindChildren("*", "Node2D", true, false))
		{
			if (node is GunMountScript mount)
				mounts.Add((mount.MountId, mount.SlotType, mount.Enabled));
		}

		ship.Free();
		_mounts[shipId] = mounts;
		return mounts;
	}

	// =========================
	// ITEMS
	// =========================

	// Works for upgraded items too.
	public static ItemData GetItem(int itemId)
	{
		return Items.FirstOrDefault(item => item.ItemId == itemId % LevelStep);
	}

	public static WeaponStats GetWeaponStats(int itemId)
	{
		return GetWeaponStats((WeaponData)GetItem(itemId), GetUpgrades(itemId));
	}

	public static WeaponStats GetWeaponStats(WeaponData weapon, Upgrade upgrades = Upgrade.None)
	{
		if (_weaponStats.TryGetValue((weapon, upgrades), out WeaponStats stats))
			return stats;

		// The numbers are part of the scenes, so open them once to look
		Gun gun = weapon.WeaponScene.Instantiate<Gun>();

		// A shield charger has none
		Node shot = gun.BulletScene?.Instantiate();

		gun.Upgrades = upgrades;
		gun.PowerCost = weapon.PowerCost;
		WeaponUpgrades.Apply(gun);
		WeaponUpgrades.ApplyToShot(shot, upgrades);

		float bullets = WeaponUpgrades.CountShells(gun);
		float perSecond = gun.FireRate * bullets;

		stats = shot switch
		{
			SunOrb orb => new WeaponStats(orb.BurnPerSecond * bullets, orb.Reach),
			Bullet bullet => new WeaponStats(
				bullet.Damage * perSecond,
				bullet.Reach,
				bullet.Speed
			),
			ArcBolt bolt => new WeaponStats(bolt.Damage * perSecond, bolt.Range),
			MortarShell shell => new WeaponStats(shell.Damage * perSecond, shell.MaxDistance),
			StormBurst storm => new WeaponStats(storm.Damage * perSecond, storm.Range),
			OwnMine mine => new WeaponStats(mine.Damage * perSecond, mine.TriggerRadius),
			WingCraft craft when gun is Hangar hangar => new WeaponStats(
				craft.PassDamage * hangar.WingSize / Wing.PassTime,
				0f,
				Bullets: hangar.WingSize
			),
			GrowingBeam growing => new WeaponStats(
				growing.Damage * (growing.PowerGrowth > 0f ? GrowingBeam.MostGrowth : 1f),
				growing.Range,
				StartDamage: growing.StartDamage * gun.DamageFactor,
				GrowTime: (upgrades.HasFlag(Upgrade.QuickStart) ? growing.GrowTime / 2f : growing.GrowTime) +
					(growing.PowerGrowth > 0f ? (GrowingBeam.MostGrowth - 1f) / growing.PowerGrowth : 0f),
				PowerGrowth: growing.PowerGrowth
			),
			Beam beam => new WeaponStats(
				beam.Damage * perSecond,
				beam.GetNode<RayCast2D>("Ray").TargetPosition.X
			),
			_ => default
		};

		if (shot is Bullet and not SunOrb or ArcBolt or MortarShell or StormBurst or OwnMine)
		{
			stats = stats with
			{
				PerShot = stats.Damage / gun.FireRate,
				Interval = 1f / gun.FireRate,
				Bullets = WeaponUpgrades.CountShells(gun)
			};
		}

		// The other numbers are those of a full ball
		if (gun is ChargeGun charge)
		{
			stats = stats with
			{
				ChargeTime = charge.ChargeTime,
				StartDamage = stats.PerShot * ChargedBall.LeastDamage * gun.DamageFactor
			};
		}

		stats = stats with
		{
			ShotsPerSecond = gun.FireRate,
			Damage = stats.Damage * gun.DamageFactor,
			PerShot = stats.PerShot * gun.DamageFactor,
			Range = stats.Range * gun.NormalReach,
			PowerCost = gun.PowerCost * (stats.PowerGrowth > 0f ? GrowingBeam.MostGrowth : 1f),
			AutoRange = weapon.AutoRange * gun.NormalReach,
			ShieldBoost = gun is ShieldCharger charger ? charger.Boost * gun.DamageFactor : 0f,
			MarkPart = 0.15f * gun.DamageFactor,
			Marks = shot is Beam { MarkSeconds: > 0f },
			Echoes = (gun as EchoGun)?.Repeats ?? 0,
			EchoPause = (gun as EchoGun)?.Pause ?? 0f,
			ComesBack = shot is EchoBolt,
			Blast = shot switch
			{
				SunOrb orb => orb.BurnRadius,
				Bullet bullet => bullet.ExplosionRadius,
				MortarShell shell => shell.ExplosionRadius,
				OwnMine mine => mine.ExplosionRadius,
				_ => 0f
			}
		};

		shot?.Free();
		gun.Free();
		_weaponStats[(weapon, upgrades)] = stats;
		return stats;
	}

	// What is in the place of the level
	private static int GetLevelPart(int itemId) => itemId % SpentStep / LevelStep % MagazineStep;

	// Above that is how much more ammo a weapon can hold, in halves of the normal amount.
	// Its owner has an Extradimensional magazine, see RunState.FitWeapons.
	private const int MagazineStep = 16;

	private static int GetMagazine(int itemId) => itemId % SpentStep / LevelStep / MagazineStep;

	// Weapons have none. Their augments belong to the mount, see RunState.GetAugments.
	public static int GetLevel(int itemId) => GetItem(itemId) switch
	{
		WeaponData => 0,
		UtilityData => GetUtilityOption(itemId) == UtilityOption.None ? 0 : 1,
		_ => GetLevelPart(itemId)
	};

	public static UtilityOption GetUtilityOption(int itemId)
	{
		return GetItem(itemId) is UtilityData ? (UtilityOption)GetLevelPart(itemId) : UtilityOption.None;
	}

	// The name of the option that a utility item has, empty without any
	public static string DescribeUpgrades(int itemId)
	{
		return GetItem(itemId) is UtilityData utility && GetUtilityOption(itemId) is not UtilityOption.None and var option
			? UtilityUpgrades.Get(utility.Kind, option).Name
			: "";
	}

	// Only weapons have any
	public static Upgrade GetUpgrades(int itemId)
	{
		return GetItem(itemId) is WeaponData weapon
			? WeaponUpgrades.Read(weapon.FiringType, GetUpgradeBits(itemId))
			: Upgrade.None;
	}

	// The same as bits, see Augments.GetBits
	public static int GetUpgradeBits(int itemId) => GetItem(itemId) is WeaponData ? GetLevelPart(itemId) : 0;

	public static int AtLevel(int itemId, int level)
	{
		return itemId + (level - GetLevelPart(itemId)) * LevelStep;
	}

	// 0 for everything that doesn't need ammo
	public static int GetMaxAmmo(int itemId)
	{
		int normal = (GetItem(itemId) as WeaponData)?.MaxAmmo ?? 0;

		return normal + (normal * GetMagazine(itemId) + 1) / 2;
	}

	public static int GetAmmo(int itemId)
	{
		return Mathf.Max(GetMaxAmmo(itemId) - itemId / SpentStep, 0);
	}

	public static int WithAmmo(int itemId, int ammo)
	{
		int max = GetMaxAmmo(itemId);
		return itemId % SpentStep + (max - Mathf.Clamp(ammo, 0, max)) * SpentStep;
	}

	// The same weapon with room for that many times its normal ammo, in steps of a half. It
	// is as full as before, so putting a magazine on and off never makes any ammo.
	public static int WithMagazine(int itemId, float factor)
	{
		int max = GetMaxAmmo(itemId);

		if (max == 0)
			return itemId;

		int magazine = Mathf.RoundToInt((factor - 1f) * 2f);
		int changed = itemId + (magazine - GetMagazine(itemId)) * MagazineStep * LevelStep;

		return WithAmmo(changed, Mathf.RoundToInt(GetAmmo(itemId) * (float)GetMaxAmmo(changed) / max));
	}

	// The name with the ammo, for example "Mass driver +1 (120/400)"
	public static string GetItemLabel(int itemId)
	{
		int max = GetMaxAmmo(itemId);
		string name = GetItemName(itemId);

		return max > 0 ? Words.T($"{name} ({GetAmmo(itemId)}/{max})") : name;
	}

	// For example "Armor plating +1"
	public static string GetItemName(int itemId)
	{
		string name = GetItem(itemId).ItemName;
		return GetLevel(itemId) > 0 ? Words.T($"{name} +{GetLevel(itemId)}") : name;
	}

	// How much better an item is for its level: 1 is normal. Weapons have augments
	// and utility items options instead.
	public static float GetPower(int itemId)
	{
		return GetItem(itemId) is WeaponData or UtilityData ? 1f : 1f + 0.25f * GetLevel(itemId);
	}
}
