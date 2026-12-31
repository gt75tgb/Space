using System.Collections.Generic;
using System.Linq;
using Godot;

// The elite "Bad (name of a player)": the ship that somebody in the party had before the last
// market, in red. Its scene only has numbers. The body, the picture and the guns come from the
// ship of the player, and every machine builds them by itself from RunState.BadShip.
//
// Small guns fire in short rounds, the medium ones take turns, and a line shows where the
// large ones are going to fire. Lasers warn, burn and rest like those of the insectoids. With
// hangars it has craft, and with shields and armor it has those too.
public partial class BadShip : HangarShip
{
	public const string SceneName = "bad_ship";

	private static readonly Color Tint = new(1f, 0.13f, 0.1f);

	// These do nothing without a player who aims or lets go of the button, look for enemies
	// of the party, or would be unfair, such as torpedoes and what stops a shield from
	// charging. The gun looks like the real one and fires like another.
	private static readonly Dictionary<int, int> FiresLike = new()
	{
		// Shield charger, Ion blaster, Target painter -> Pulse blaster
		[10] = 8, [18] = 8, [30] = 8,

		// Micro missile rack -> Light flak cannon, Static coil -> Needle gun
		[28] = 16, [29] = 17,

		// Arc emitter -> Scatter cannon, Nova cannon -> Plasma caster
		[5] = 3, [37] = 2,

		// Salvo cannon, Mine launcher -> Flak gun, Harpoon, Proton torpedo -> Mass driver
		[24] = 7, [25] = 7, [26] = 1, [38] = 1,

		// Torpedo tube -> Railgun, Storm array -> Sun cannon
		[13] = 11, [22] = 20,

		// Echo cannon -> Mass driver, Echo battery -> Railgun
		[41] = 1, [42] = 11
	};

	// Damage per second of a gun. The more of them there are, the less each one does, so that
	// a ship with eleven guns isn't four times as strong as one with three.
	private const float SmallPower = 1.3f;
	private const float MediumPower = 2.3f;
	private const float LargePower = 2.8f;
	private const float WantedPower = 11f;
	private const float LeastFactor = 0.7f;
	private const float MostFactor = 1.8f;
	private const float PowerPerUpgrade = 0.08f;

	// Lasers are off for more than half of the time, and start weak
	private const float LaserFactor = 2.8f;

	// The hull in the scene is for a ship with this much. Bigger ones get less than their
	// share, and small ones more.
	private const float NormalHull = 100f;
	private const float HullPower = 0.6f;
	private const float ArmorFactor = 4f;
	private const float ShieldFactor = 2.5f;

	// Its speed and turning, as a part of what the player has
	private const float SpeedPart = 0.85f;
	private const float TurnPart = 0.55f;
	private const float SlowestTurn = 0.35f;
	private const float FastestTurn = 0.8f;

	// They should not all start at the end of their reach
	private const float ReachPart = 0.9f;
	private const float ClosestOrbit = 340f;
	private const float FurthestOrbit = 560f;

	private const int CraftPerHangar = 3;
	private const int MostFighters = 6;
	private const int MostBombers = 4;

	private const double SmallRound = 3.4;
	private const double SmallTime = 2.0;
	private const double MediumTime = 2.5;
	private const double LargePause = 5.5;
	private const double AimTime = 1.8;

	// The large ones can fire this long after the line is gone
	private const double LargeTime = 0.6;

	private const float LineLength = 1300f;
	private static readonly Color LineColor = new(2.2f, 0.5f, 0.35f);

	private readonly Dictionary<GunMountScript, float> _reach = new();
	private GunMountScript[] _medium;
	private GunMountScript[] _large;

	private string _name;
	private double _largeIn = LargePause;
	private bool _showsSide;

	public override string DisplayName => _name ?? base.DisplayName;

	public override double? StrikeIn => _large?.Length > 0 && Lasers == null ? _largeIn - AimTime : base.StrikeIn;

	public override bool DrawsOwnWarning => true;

	// Flak and shells explode where the ship is
	public override float ShotDistance => CurrentTarget == null ? 0f : TargetDistance;

	// On every machine, before Setup looks at the body and the guns
	public void Build(ShipCopy copy)
	{
		ShipData data = GameData.GetShip(copy.ShipId);
		Node ship = data.ShipScene.Instantiate();

		_name = copy.Title;

		foreach (string part in new[] { "CollisionShape2D", "Sprite2D" })
		{
			Node old = GetNode(part);
			Node real = ship.GetNode(part);

			RemoveChild(old);
			old.Free();
			ship.RemoveChild(real);
			real.Owner = null;
			AddChild(real);
		}

		ship.Free();
		AddGuns(copy);
		SetNumbers(copy, data);
		Paint();
	}

	// =========================
	// WHAT IT IS MADE OF
	// =========================

	private void AddGuns(ShipCopy copy)
	{
		var guns = new List<(GunMountScript Mount, int ItemId)>();

		foreach (GunMountScript mount in FindChildren("*", "Node2D", true, false).OfType<GunMountScript>().ToArray())
		{
			if (copy.Equipped.TryGetValue(mount.MountId, out int itemId) && GameData.GetItem(itemId) is WeaponData weapon)
			{
				if (!weapon.IsHangar)
				{
					guns.Add((mount, itemId));
					continue;
				}

				AddHangar(mount, weapon);
			}

			// Everything that is a mount has to have a gun, see Enemy._Ready
			mount.GetParent().RemoveChild(mount);
			mount.Free();
		}

		float all = guns.Sum(gun => GetPower(gun.Mount.SlotType));
		float factor = Mathf.Clamp(WantedPower / Mathf.Max(all, 1f), LeastFactor, MostFactor);

		foreach ((GunMountScript mount, int itemId) in guns)
			AddGun(mount, itemId, factor);

		_medium = guns.Select(gun => gun.Mount).Where(mount => mount.SlotType == SlotType.Medium && !IsLaser(mount)).ToArray();
		_large = guns.Select(gun => gun.Mount).Where(mount => mount.SlotType == SlotType.Large && !IsLaser(mount)).ToArray();

		// Everything with a line shares one warning, so that there is time enough for the large ones
		if (guns.Any(gun => IsLaser(gun.Mount)))
			AddChild(new LaserCycle { Name = "Lasers", WarnTime = AimTime, BurnTime = 3.5, RestTime = 4.5 });
	}

	private static float GetPower(SlotType size) => size switch
	{
		SlotType.Small => SmallPower,
		SlotType.Medium => MediumPower,
		_ => LargePower
	};

	private static bool IsLaser(GunMountScript mount) => mount.GetChildren().OfType<GrowingBeamGun>().Any();

	private void AddGun(GunMountScript mount, int itemId, float factor)
	{
		var weapon = (WeaponData)GameData.GetItem(itemId);
		int firesLike = FiresLike.GetValueOrDefault(weapon.ItemId, weapon.ItemId);
		int upgrades = System.Numerics.BitOperations.PopCount((uint)GameData.GetUpgrades(itemId));
		float power = GetPower(mount.SlotType) * factor * (1f + PowerPerUpgrade * upgrades);

		if (((WeaponData)GameData.GetItem(firesLike)).FiringType == FiringType.Beam)
			power *= LaserFactor;

		_reach[mount] = ReaverShip.PutWeapon(mount, firesLike, power) * ReachPart;
		mount.RotationSpeed = mount.SlotType switch
		{
			SlotType.Small => 1.6f,
			SlotType.Medium => 0.9f,
			_ => 0.4f
		};

		if (firesLike != weapon.ItemId)
			PutOnPicture(mount.GetChildren().OfType<Gun>().First(), weapon);
	}

	// The script of a gun hides that it is a sprite
	private static void PutOnPicture(Node gun, WeaponData weapon)
	{
		Node real = weapon.WeaponScene.Instantiate();

		gun.Set("texture", real.Get("texture"));
		gun.Set("offset", real.Get("offset"));
		real.Free();
	}

	private void AddHangar(GunMountScript mount, WeaponData weapon)
	{
		Node real = weapon.WeaponScene.Instantiate();
		var hatch = new Sprite2D
		{
			Texture = real.Get("texture").As<Texture2D>(),
			Position = mount.Position,
			Rotation = mount.Rotation
		};

		var craft = ((Gun)real).BulletScene.Instantiate<WingCraft>();

		if (craft.IsBomber)
			Bombers = Mathf.Min(Bombers + CraftPerHangar, MostBombers);
		else
			Fighters = Mathf.Min(Fighters + CraftPerHangar, MostFighters);

		craft.Free();
		real.Free();
		mount.GetParent().AddChild(hatch);
	}

	private void SetNumbers(ShipCopy copy, ShipData data)
	{
		int engineId = copy.Equipped.GetValueOrDefault(GameData.EngineMount, data.EngineId);
		var engine = GameData.GetItem(engineId) as EngineData;

		MaxHull *= Mathf.Pow(data.MaxHull / NormalHull, HullPower);
		MaxArmor = copy.Armor * ArmorFactor;
		Mass = data.Mass;
		Speed = data.MaxSpeed * (engine?.Speed ?? 1f) * SpeedPart;
		TurnSpeed = Mathf.Clamp(
			Mathf.DegToRad(data.TurnSpeed) * (engine?.Turning ?? 1f) * TurnPart,
			SlowestTurn,
			FastestTurn
		);
		Fighters = Mathf.Min(Fighters + data.Fighters, MostFighters);

		if (copy.Equipped.TryGetValue(GameData.ShieldMount, out int shieldId) &&
			GameData.GetItem(shieldId) is ShieldData shield)
		{
			MaxShield = shield.Capacity * GameData.GetPower(shieldId) * ShieldFactor;
		}

		if (_reach.Count > 0)
		{
			FireRange = _reach.Values.Max();
			OrbitDistance = Mathf.Clamp(_reach.Values.Average() * 0.75f, ClosestOrbit, FurthestOrbit);
		}

		// Its guns only point to the sides
		_showsSide = data.FiresTogether && _reach.Keys.Any(mount => mount.ArcHalf > 0f);
	}

	// The guns and the hatches too. Whatever has a look of its own keeps it.
	private void Paint()
	{
		ShaderMaterial material = CreateTint(Tint);

		foreach (Node node in FindChildren("*", "Sprite2D", true, false))
		{
			if (node is CanvasItem { Material: null } picture)
				picture.Material = material;
		}
	}

	public static ShaderMaterial CreatePaint() => CreateTint(Tint);

	// =========================
	// HOW IT FIGHTS
	// =========================

	protected override Vector2 GetFacing(Vector2 toTarget)
	{
		return _showsSide ? toTarget.Rotated(-Mathf.Pi / 2f * Side) : toTarget;
	}

	protected override bool MayFire(int index)
	{
		GunMountScript mount = Mounts[index];

		if (mount.GlobalPosition.DistanceTo(Target.GlobalPosition) > _reach[mount])
			return false;

		switch (mount.SlotType)
		{
			case SlotType.Small:
				// Not all of them in the same moment
				return Mathf.PosMod(Age + index * 0.8, SmallRound) < SmallTime;

			case SlotType.Medium:
				// One after the other, with a break after the last one
				int turn = System.Array.IndexOf(_medium, mount);
				return Mathf.PosMod(Age - turn * MediumTime, (_medium.Length + 1) * MediumTime) < MediumTime;

			default:
				return Lasers?.IsBurningNow ?? _largeIn <= 0.0;
		}
	}

	protected override void Move(double delta)
	{
		base.Move(delta);

		// With lasers their warning is also the one of the large guns
		if (Target != null && _large.Length > 0 && Lasers == null)
			AimLarge(delta);
	}

	private void AimLarge(double delta)
	{
		bool wasWaiting = _largeIn > AimTime;

		// Nobody should get a warning when it can't reach them
		if (wasWaiting && _largeIn - delta <= AimTime && (TargetDistance > FireRange || !MayStrike))
			return;

		_largeIn -= delta;

		if (wasWaiting && _largeIn <= AimTime)
			Warn(AimTime);

		if (_largeIn <= -LargeTime)
			_largeIn = LargePause;
	}

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		if (WarningLeft <= 0.0 || _large == null)
			return;

		float part = 1f - (float)(WarningLeft / AimTime);

		foreach (GunMountScript mount in _large)
		{
			Vector2 from = ToLocal(mount.GlobalPosition);
			Vector2 ahead = Vector2.Up.Rotated(mount.GlobalRotation - GlobalRotation);

			DrawLine(from, from + ahead * LineLength, new Color(LineColor, 0.15f + 0.6f * part), 2f + 4f * part);
			DrawArc(from, 46f - 24f * part, 0f, Mathf.Tau, 32, new Color(LineColor, 0.9f), 3f);
		}
	}
}
