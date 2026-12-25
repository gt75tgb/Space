using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// A ship made out of wrecks, with weapons that once belonged to players. Its
// scene only has empty mounts. Every machine fills them by itself with the same
// weapons, so nothing has to be sent for that.
public abstract partial class ReaverShip : OrbitingEnemy
{
	// IDs of weapons that work without a player: no beams, hangars or mines, and
	// nothing that would be unfair, such as torpedoes or what stops a shield from
	// charging
	private static readonly Dictionary<SlotType, int[]> Loot = new()
	{
		// Pulse blaster, Point defense turret, Light flak cannon, Needle gun,
		// Plasma spitter
		[SlotType.Small] = new[] { 8, 9, 16, 17, 27 },

		// Mass driver, Plasma caster, Scatter cannon, Gatling gun, Flak gun
		[SlotType.Medium] = new[] { 1, 2, 3, 4, 7 },

		// Railgun, Sun cannon, Main battery
		[SlotType.Large] = new[] { 11, 20, 21 }
	};

	// The weapons are made for enemies with a lot more hull than a ship has, so
	// they are turned down to this much damage per second
	private static float GetPower(SlotType size) => size switch
	{
		SlotType.Small => 1.3f,
		SlotType.Medium => 2.3f,
		_ => 2.8f
	};

	// They should not all start at the end of their reach
	private const float ReachPart = 0.9f;

	private float[] _reach;

	// Flak and shells explode where the ship is
	public override float ShotDistance => CurrentTarget == null ? 0f : TargetDistance;

	// Before the mounts enter the tree, because they look for their gun then
	public override void _EnterTree()
	{
		base._EnterTree();

		var random = new Random(unchecked(Run.FightSeed * 31 + (int)Id));
		var left = Loot.ToDictionary(
			pair => pair.Key,
			pair => new Queue<int>(pair.Value.OrderBy(_ => random.Next()).ToArray())
		);

		_reach = Mounts.Select(mount => AddWeapon(mount, left[mount.SlotType])).ToArray();
	}

	// No weapon comes twice as long as there are others. Returns how far it
	// shoots.
	private static float AddWeapon(GunMountScript mount, Queue<int> left)
	{
		int weaponId = left.Dequeue();

		left.Enqueue(weaponId);
		return PutWeapon(mount, weaponId, GetPower(mount.SlotType)) * ReachPart;
	}

	// A weapon of the players on a mount of an enemy, turned down to that much damage per
	// second. Call it on every machine, before the mount enters the tree. Returns how far
	// it shoots.
	public static float PutWeapon(GunMountScript mount, int weaponId, float damage)
	{
		var weapon = (WeaponData)GameData.GetItem(weaponId);
		GameData.WeaponStats stats = GameData.GetWeaponStats(weaponId);
		Gun gun = weapon.WeaponScene.Instantiate<Gun>();

		// The beams of enemies don't grow to the end, see GrowingBeam.Growth
		float normal = stats.PowerGrowth > 0f ? stats.Damage / GrowingBeam.MostGrowth : stats.Damage;

		gun.DamageFactor = damage / normal;
		gun.Inaccuracy = weapon.Inaccuracy;
		mount.AddChild(gun);
		return stats.Range;
	}

	protected override bool MayFire(int mount)
	{
		return Mounts[mount].GlobalPosition.DistanceTo(Target.GlobalPosition) < _reach[mount];
	}

	protected bool IsMount(int mount, SlotType size) => Mounts[mount].SlotType == size;
}
