using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// The host simulates every ship from its owner's input. On clients ships are
// frozen, and Run moves them to where the host says they are.
public partial class Ship : RigidBody2D, IDamageable
{
	// Let go of the controls if the owner's input stops arriving
	private const double InputTimeout = 0.5;

	// The zoom of the camera that the name is made for
	private const float NameZoom = 0.6f;

	public ShipData Data { get; private set; }

	// Set before Setup
	public long OwnerId { get; set; }
	public Run Run { get; set; }

	// Of its owner. Set before Setup.
	public Color PlayerColor { get; set; } = Colors.White;

	// Host only, with the index of the mount
	public event Action<int> GunFired;

	// Host only, with the amount. Armor and hull are part of the run's state.
	public event Action<float, DamageKind> Damaged;
	public event Action<float> Repaired;

	// Damage that goes right to the hull
	public event Action<float> Crashed;

	// In scene order with the hangars at the end, so the index means the same on
	// every machine
	public List<GunMountScript> Mounts { get; } = new();

	// Host only: the owner used the utility item in this slot
	public event Action<int> UtilityUsed;

	// Host only: hit something solid, with the place and how fast
	public event Action<Node2D, Vector2, float> Bumped;

	// Host only, null when its weapons have none that needs it
	public ShipAugments Augments { get; set; }

	// Null without a shield
	public ShieldCharge Shield { get; private set; }

	// What is around it, also null without a shield
	public ShieldBubble Bubble { get; private set; }
	public ShieldData ShieldItem { get; private set; }

	// They also help teammates, see ShieldCharger
	public List<ShieldCharger> Chargers { get; } = new();

	public EngineData Engine { get; private set; }
	public ReactorData Reactor { get; private set; }

	// For energy weapons, the shield and utility items
	public PowerReserve Power { get; private set; }

	private double _powerSlowedFor;
	private float _powerPart = 1f;

	// Host only, again and again for as long as something keeps its power from coming back.
	// Part is what is left of it.
	public void SlowPower(float part, double seconds)
	{
		_powerPart = part;
		_powerSlowedFor = seconds;
	}

	// The shield of a teammate that also protects this ship. Can be over
	// already.
	public ShieldLink Link { get; set; }

	// Null where a slot is empty
	public UtilitySlot[] Utilities { get; } = new UtilitySlot[GameData.UtilitySlots];

	// Null without a directed shield. Several of them share it.
	public ShieldProjector Projector { get; private set; }

	// Near a jammer. Every machine works this out by itself.
	public bool IsJammed { get; set; }

	// Clients set this to what the host reports
	public ShieldMode ShieldMode { get; set; }

	// Host only: nothing moves or works before the fight starts
	public bool IsPaused { get; set; }

	// Where the owner points at. Host only.
	public Vector2 Aim => _input.Aim;

	// Where a teleporter goes, see ShipInput
	public Vector2 JumpWay => _input.JumpWay;

	// What all small weapons go for while the owner holds the focus key, null
	// without it. Host only.
	public Enemy FocusTarget { get; private set; }

	// Seconds since the last shot
	public double SinceShot { get; private set; } = 100.0;

	// How fast an afterburner speeds up, and how fast the extra speed fades
	private const float BoostForce = 110f;
	private const float SpeedLoss = 70f;

	// Small weapons that need power only fire by themselves with more than this
	// part of the maximum. The rest is for what the player does.
	private const float AutoPowerPart = 0.3f;

	// How full a broken shield has to be before it is back
	private const float ShieldReturnsAt = 0.25f;

	// Far enough that explosions on a directed shield don't reach the hull
	private const float ProjectorDistance = 95f;

	// How fast an anchor stops a ship
	private const float AnchorBrake = 170f;

	private const float WillReach = 1.3f;

	// What the options of utility items do, see UtilityUpgrades
	private const float GeneratorPower = 1.5f;

	// How many of all shots are free with that option of the Extradimensional magazine
	private const float EchoPart = 0.25f;
	private const float KickStartPower = 40f;
	private const float DugInDamage = 0.6f;
	private const float SteadySpeed = 2f;
	private const double LastStandTime = 6.0;
	private const float LastStandSpeed = 2f;

	// Seconds without any weapons until enemies lose sight of it, how long after
	// that the first shot is stronger, and how much
	private const double SilenceTime = 3.0;
	private const double AmbushTime = 4.0;
	private const float AmbushFactor = 2f;
	private const float HiddenAlpha = 0.4f;

	// Seconds until a lost fighter of a hangar that is built in is replaced
	private const double FighterTime = 12.0;

	private double _chargeLeft;
	private float _chargePerSecond;
	private double _anchorLeft;
	private float _anchorTurning = 1f;
	private bool _digsIn;
	private bool _isSteady;
	private double _willLeft;
	private bool _isIronWall;
	private double _lastStandLeft;
	private bool _slipsAway;
	private bool _hasFuse;
	private bool _firesFree;
	private float _willFactor = 1f;
	private double _safeLeft;
	private double _silentFor;
	private double _ambushLeft;

	// Enemies can't see it from far away. Clients set this to what the host
	// reports.
	public bool IsHidden { get; set; }

	// Null for all ships that can't go back
	public TimeTrail Trail { get; private set; }

	// Host only: its own key was pressed and it wants to go back
	public event Action TurnedBack;

	// The key only says on or off, so every change is one press
	private bool _lastSpecial;

	// Host only, null without a hangar that is built in
	private HangarBay _ownHangar;

	// Host only, for the hangars on its mounts
	private FlightDeck _flightDeck;

	private double _overchargeLeft;
	private float _overchargeFactor = 1f;

	private double _boostLeft;
	private float _boostSpeed;
	private float _speedLimit;

	// What the ship and its engine make together
	private float _maxSpeed;
	private float _acceleration;
	private float _reverse;
	private float _braking;
	private float _turnForce;

	// From the level of the engine
	private float _engineFactor = 1f;

	// Seconds until the same thing can be bumped into again, because ships
	// often keep touching what they hit
	private const double BumpInterval = 1.0;

	private readonly List<(Node2D Body, Vector2 Point, float Speed)> _bumps = new();
	private readonly Dictionary<Node2D, double> _bumpedAgo = new();
	private Vector2 _lastVelocity;
	private CpuParticles2D _flame;

	// Host only: mount index -> who aims the weapon there
	private readonly Dictionary<int, AutoGunner> _gunners = new();

	public IEnumerable<AutoGunner> Gunners => _gunners.Values;

	private bool _simulated;

	// The shield charges until the owner says something else
	private ShipInput _input = new() { ChargesShield = true };

	private double _inputAge;
	private Label _nameLabel;
	private TeammateStatus _status;
	private float _nameDistance;

	// Called before the ship enters the tree
	public void Setup(
		string ownerName,
		bool simulated,
		int[] mountIds,
		int[] itemIds,
		float fireRateFactor,
		ShipData data)
	{
		_simulated = simulated;
		Data = data;
		Freeze = !simulated;

		_nameLabel = GetNode<Label>("NameLabel");
		_nameLabel.Text = ownerName;
		_nameLabel.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
		_nameLabel.ThemeTypeVariation = "SpaceLabel";
		_nameLabel.Modulate = PlayerColor;
		_nameLabel.AddThemeConstantOverride("outline_size", 8);
		_nameLabel.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.8f));
		AddOutline();

		if (data.TurnsBack)
			Trail = new TimeTrail();

		FindMounts(this);

		// In the scenes hangars come first, so that guns turn above them. But nobody
		// wants to start a fight with one as the active weapon.
		List<GunMountScript> hangars = Mounts.FindAll(mount => mount.SlotType == SlotType.Hangar);

		Mounts.RemoveAll(hangars.Contains);
		Mounts.AddRange(hangars);

		for (int i = 0; i < mountIds.Length; i++)
			Equip(mountIds[i], itemIds[i], fireRateFactor);

		if (Array.Exists(Utilities, slot => slot?.Has(UtilityKind.ExtradimensionalMagazine, UtilityOption.Second) == true))
		{
			// On top of what an upgrade of the weapon does. Those that need power don't profit.
			foreach (GunMountScript mount in Mounts)
			{
				if (mount.Gun is { MaxAmmo: > 0 } gun)
					gun.FreeShots = 1f - (1f - gun.FreeShots) * (1f - EchoPart);
			}
		}

		Engine ??= GameData.GetBuiltInEngine(data.ShipId);
		Reactor ??= (ReactorData)GameData.GetItem(GameData.BasicReactor);

		float battery = Utilities
			.Where(slot => slot?.Data.Kind == UtilityKind.ReserveBattery)
			.Sum(slot => slot.Numbers.Strength);
		int generators = Utilities.Count(slot =>
			slot?.Has(UtilityKind.ReserveBattery, UtilityOption.Second) == true);

		Power = new PowerReserve(
			data.MaxPower * Reactor.Capacity + battery,
			(data.PowerPerSecond * Engine.Power * Reactor.Recharge + generators * GeneratorPower) * Run.Unlocks.Power
		);

		float flying = _engineFactor * Run.Unlocks.Flying;

		_maxSpeed = data.MaxSpeed * Engine.Speed * flying;
		_acceleration = data.Acceleration * Engine.Acceleration * flying;
		_reverse = data.Acceleration * Engine.Reverse * flying;
		_braking = data.Braking * Engine.Braking * _engineFactor;
		_turnForce = data.TurnForce * Engine.Turning * flying;

		_speedLimit = _maxSpeed;
		_nameDistance = GetBodySize().Y / 2f + 37f;

		if (Shield != null)
		{
			Bubble = new ShieldBubble(this, Shield, GetBodySize(), Layers.PlayerShields);
			AddChild(Bubble);
		}

		if (data.ProjectorShare > 0f ||
			Array.Exists(Utilities, slot => slot?.Data.Kind == UtilityKind.DirectedShield))
		{
			Projector = new ShieldProjector(GetBodySize().Y / 2f + ProjectorDistance);
			AddChild(Projector);
			Mounts.Add(Projector);

			// Without a main shield there is nothing to take a part of
			if (data.ProjectorShare > 0f && Shield != null)
			{
				float charge = Shield.Max * data.ProjectorShare;
				Projector.KeepUp(charge, charge / data.ProjectorSeconds * Run.Unlocks.ShieldRecharge);
			}
		}

		if (simulated)
		{
			ContactMonitor = true;
			MaxContactsReported = 8;
		}
	}

	// Tells the ships of the party apart
	private void AddOutline()
	{
		Sprite2D outline =
			UiStyle.CreateOutline(GetNode<Sprite2D>("Sprite2D").Texture, PlayerColor);

		// Behind everything else
		AddChild(outline);
		MoveChild(outline, 0);
	}

	public Shape2D BodyShape => GetNode<CollisionShape2D>("CollisionShape2D").Shape;

	// How far the body reaches from its middle. Every enemy asks for it all the
	// time.
	public float Radius => _radius ??= GameData.GetBodySize(this);
	private float? _radius;

	private Vector2 GetBodySize()
	{
		return BodyShape.GetRect().Size;
	}

	private void FindMounts(Node node)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is GunMountScript mount)
				Mounts.Add(mount);

			FindMounts(child);
		}
	}

	private void Equip(int mountId, int itemId, float fireRateFactor)
	{
		float power = GameData.GetPower(itemId);

		switch (GameData.GetItem(itemId))
		{
			case WeaponData weapon:
				EquipWeapon(mountId, itemId, weapon, power, fireRateFactor);
				break;

			case ShieldData shield:
				ShieldItem = shield;
				Shield = new ShieldCharge(
					shield.Capacity * power,
					0.0,
					shield.RechargeRate * power,
					shield.FlatBlock,
					shield.BlockShare,
					ShieldReturnsAt
				);
				break;

			case EngineData engine:
				Engine = engine;
				_engineFactor = EngineData.GetFactor(power);
				break;

			case ReactorData reactor:
				Reactor = reactor;
				break;

			case UtilityData utility:
				Utilities[mountId - GameData.UtilityMount] =
					new UtilitySlot(utility, GameData.GetUtilityOption(itemId), Data.CooldownFactor);
				break;
		}
	}

	private void EquipWeapon(
		int mountId,
		int itemId,
		WeaponData weapon,
		float power,
		float fireRateFactor)
	{
		GunMountScript mount = Mounts.Find(m => m.MountId == mountId);

		// Whether the mount can be used yet was checked when it was equipped
		if (mount == null || mount.SlotType != weapon.SlotType)
		{
			GD.PrintErr($"{weapon.ItemName} can't go on mount {mountId}!");
			return;
		}

		mount.Equip(weapon);

		if (mount.Gun is ShieldCharger charger)
		{
			charger.Ship = this;
			charger.Mount = mount;
			Chargers.Add(charger);
		}

		mount.Gun.OwnerId = OwnerId;
		mount.Gun.ItemId = Attacker.WithMount(weapon.ItemId, mountId);
		mount.Gun.DamageFactor = power;
		mount.Gun.FireRate *= fireRateFactor;
		mount.Gun.MaxAmmo = GameData.GetMaxAmmo(itemId);
		mount.Gun.Ammo = GameData.GetAmmo(itemId);
		mount.Gun.PowerCost = weapon.PowerCost * (Run.Encounter?.Condition?.EnergyCost ?? 1f);
		mount.Gun.Inaccuracy = weapon.Inaccuracy;
		mount.Gun.AmmoUse = Data.AmmoUse;
		mount.Gun.Upgrades = GameData.GetUpgrades(itemId);
		WeaponUpgrades.Apply(mount.Gun);

		if (_simulated && weapon.IsAutomatic)
			_gunners[Mounts.IndexOf(mount)] = new AutoGunner(this, mount);
	}

	// Whether there is enough power for a weapon that fires by itself
	public bool HasPowerToSpare(Gun gun)
	{
		return gun.PowerCost <= 0f || Power.Current >= Power.Max * AutoPowerPart;
	}

	// Host only. Where the weapon on this mount is supposed to hit.
	public Vector2 GetAim(int mountIndex)
	{
		return !_gunners.TryGetValue(mountIndex, out AutoGunner gunner)
			? _input.Aim
			: gunner.Aim ?? _input.Aim;
	}

	// Host only. The number of the invader who has hit it last, below 0 when it was the game.
	public int LastInvader { get; private set; } = -1;

	public void TakeDamage(
		float damage,
		DamageKind kind = DamageKind.Normal,
		Attacker attacker = default,
		bool ignoresShields = false)
	{
		if (_safeLeft > 0.0)
			return;

		// Nobody is behind it, so it comes from an enemy
		if (_anchorLeft > 0.0 && _digsIn)
			damage *= DugInDamage;

		if (attacker.PlayerId == 0)
			damage *= Run.EnemyDamage;

		LastInvader = attacker.Invader;

		if (Run.IsInvasion && attacker.PlayerId == 0)
			Run.CreditEnemy(attacker, damage);

		if (!ignoresShields)
		{
			if (IsInstanceValid(Link) && Link.IsActive)
			{
				float left = Link.From.AbsorbWithShield(damage, kind);

				Run.CreditBlocked(Link.From.OwnerId, damage - left);
				damage = left;
			}

			damage = AbsorbWithShield(damage, kind);
		}

		if (damage > 0f)
			Damaged?.Invoke(damage, kind);
	}

	// From a collision. Shield and armor don't help against that.
	public void TakeImpact(float damage, Attacker attacker = default)
	{
		if (_safeLeft > 0.0)
			return;

		LastInvader = attacker.Invader;

		if (Run.IsInvasion)
			Run.CreditEnemy(attacker, damage);

		Crashed?.Invoke(damage);
	}

	// Returns the damage that gets through.
	public float AbsorbWithShield(float damage, DamageKind kind)
	{
		return Shield?.Absorb(damage, kind) ?? damage;
	}

	// Host only, called every tick. Takes the power that it needs, but only
	// while the owner wants that. One that needs no power can't be turned off.
	// Never takes charge away.
	public void ChargeShield(double delta, float speed)
	{
		if (Shield == null)
			return;

		bool isOn = _input.ChargesShield || !ShieldItem.NeedsPower;

		if (!isOn || IsJammed)
		{
			ShieldMode = isOn ? ShieldMode.Jammed : ShieldMode.Off;
			return;
		}

		// What chargers and the faction add costs no power, so it also helps when there is
		// little
		float boost = 1f + Run.Ships.Sum(ship => ship.Chargers.Sum(charger => charger.GetBoost(this)));
		boost *= Run.Unlocks.ShieldRecharge;

		float cost = ShieldItem.PowerPerPoint / boost;

		speed *= boost;

		// One that needs no power is never held back by it
		float most = ShieldItem.NeedsPower ? Power.Current / cost : float.MaxValue;

		ShieldMode = Shield.GetWanted(delta, speed) > most
			? ShieldMode.NoPower
			: ShieldMode.Charging;

		float got = Shield.Recharge(delta, speed, most);

		Power.Use(got * cost);

		// Only the part that is there because of the chargers of the others
		if (got <= 0f)
			return;

		foreach (Ship other in Run.Ships)
		{
			if (other != this && other.Chargers.Sum(charger => charger.GetBoost(this)) is > 0f and var part)
				Run.CreditShield(other.OwnerId, got * part * Run.Unlocks.ShieldRecharge / boost);
		}
	}

	// Called on every machine. Guns fire faster, and the shield is gone after.
	public void Overcharge(double seconds, float factor, UtilityOption option)
	{
		_hasFuse = option == UtilityOption.First;
		_firesFree = option == UtilityOption.Second;
		_overchargeLeft = seconds;
		_overchargeFactor = factor;
	}

	// Called on every machine, but only the host has the real power
	public void ChargeFast(double seconds, float perSecond, UtilityOption option)
	{
		_chargeLeft = seconds;
		_chargePerSecond = perSecond;

		if (_simulated && option == UtilityOption.Second)
			Power.Give(KickStartPower);
	}

	// Called on every machine. All small weapons fire faster and reach further.
	public void FireAtWill(double seconds, float factor, UtilityOption option)
	{
		_isIronWall = option == UtilityOption.Second;
		_willLeft = seconds;
		_willFactor = factor;
	}

	// Stops at once and turns faster
	public void DropAnchor(double seconds, float turning, UtilityOption option)
	{
		_digsIn = option == UtilityOption.First;
		_isSteady = option == UtilityOption.Second;
		_anchorLeft = seconds;
		_anchorTurning = turning;
	}

	// Called on every machine. Its bulkheads have saved it and are gone, and nothing can
	// hurt it for a moment.
	public void UseBulkheads(int slot, double seconds)
	{
		UtilityOption option = Utilities[slot]?.Option ?? UtilityOption.None;

		Utilities[slot] = null;
		_safeLeft = seconds;

		if (option == UtilityOption.First)
			Shield?.Give(Shield.Max);
		else if (option == UtilityOption.Second)
			_lastStandLeft = LastStandTime;
	}

	// Missiles can't follow it
	public bool IsSlippery => _boostLeft > 0.0 && _slipsAway;

	// A Breacher holds on to the gun there, or the ship carries something that
	// is in the way of its big ones
	public bool IsBlocked(GunMountScript mount)
	{
		if (mount.Weapon is { IsAutomatic: false } &&
			Run.Enemies.Any(enemy => enemy is BlackBox box && box.IsCarriedBy(this)))
		{
			return true;
		}

		return Run.Enemies.Any(enemy => enemy is Breacher breacher && breacher.Blocks(mount));
	}

	// Called on every machine. Clients only see the flame.
	public void Boost(double seconds, float topSpeed, bool slipsAway)
	{
		_slipsAway = slipsAway;
		_boostLeft = seconds;
		_boostSpeed = topSpeed;

		if (_flame == null)
		{
			_flame = Effects.Load("res://weapons/effects/afterburner.tscn")
				.Instantiate<CpuParticles2D>();
			_flame.Position = new Vector2(0f, GetBodySize().Y / 2f);
			AddChild(_flame);
		}

		_flame.Emitting = true;
	}

	// Only called for the ships of teammates. Hull and armor are parts of the
	// maximum.
	public void ShowLife(float hull, float armor)
	{
		if (_status == null)
		{
			_status = new TeammateStatus(this);
			AddChild(_status);

			// In split screen everybody else sees it
			if (SplitScreen.Open?.Parts.FirstOrDefault(part => part.Seat.Id == OwnerId) is { } own)
				_status.VisibilityLayer = SeatView.AllOwnLayers & ~own.OwnLayer;
		}

		_status.Show(hull, armor);
	}

	public void Repair(float amount)
	{
		Repaired?.Invoke(amount);
	}

	public void SetInput(ShipInput input)
	{
		_input = input;
		_inputAge = 0.0;
	}

	public override void _Process(double delta)
	{
		// Keep the name upright and below the ship, and as big as always when the
		// camera is far away
		float zoom = Run?.Zoom is > 0f and { } now ? now : NameZoom;
		float scale = NameZoom / zoom;

		Modulate = new Color(1f, 1f, 1f, !IsHidden ? 1f : Run?.IsInvaderHere == true ? 0f : HiddenAlpha);
		_nameLabel.Rotation = -Rotation;
		_nameLabel.Scale = Vector2.One * scale;
		_nameLabel.Position =
			new Vector2(-_nameLabel.Size.X * scale / 2f, _nameDistance).Rotated(-Rotation);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (IsPaused)
			return;

		// A jammer stops the cooldowns
		if (!IsJammed)
		{
			foreach (UtilitySlot slot in Utilities)
				slot?.Tick(delta);
		}

		Trail?.Tick(this, Run.GetHull(OwnerId), Run.GetArmor(OwnerId), delta);

		_boostLeft -= delta;
		_anchorLeft -= delta;
		_safeLeft -= delta;
		_willLeft -= delta;
		_lastStandLeft -= delta;

		foreach (GunMountScript mount in Mounts)
		{
			if (mount.Weapon is not { IsAutomatic: true })
				continue;

			mount.Gun.ReachFactor = mount.Gun.NormalReach * (_willLeft > 0.0 ? WillReach : 1f);
			mount.Gun.IsSharp = _willLeft > 0.0 && _isIronWall;
		}

		if (_boostLeft <= 0.0 && _flame != null)
			_flame.Emitting = false;

		if (!_simulated)
			return;

		FocusTarget = _input.Focuses ? Run.FindFocus(_input.Aim) : null;
		HandleBumps(delta);
		HandleSilence(delta);
		HandleTrail();
		HandleHangars(delta);
		Projector?.Recharge(delta);
		_powerSlowedFor -= delta;
		Power.Refill(_powerSlowedFor > 0.0 ? delta * _powerPart : delta);

		if (_chargeLeft > 0.0)
		{
			Power.Give(_chargePerSecond * (float)Mathf.Min(delta, _chargeLeft));
			_chargeLeft -= delta;
		}

		HandleOvercharge(delta);

		_inputAge += delta;
		SinceShot += delta;

		if (_inputAge > InputTimeout)
		{
			_input = new ShipInput(
				0f,
				0f,
				_input.Aim,
				false,
				_input.Weapon,
				0,
				_input.ChargesShield,
				_input.Special
			);
		}

		HandleRotation(delta);
		HandleGrip(delta);
		HandleThrust(delta);
		HandleBoost(delta);
		ClampMaxSpeed();
		HandleDrag(delta);
		HandleGuns(delta);

		for (int i = 0; i < Utilities.Length; i++)
		{
			bool isPressed = (_input.Utilities & (1 << i)) != 0;

			if (isPressed && Utilities[i] is { IsReady: true })
				UtilityUsed?.Invoke(i);
		}

		_lastVelocity = LinearVelocity;
	}

	// =========================
	// COLLISIONS
	// =========================

	// Right after the physics has moved everything. Only takes notes, because
	// nothing may be added or removed here.
	public override void _IntegrateForces(PhysicsDirectBodyState2D state)
	{
		for (int i = 0; i < state.GetContactCount(); i++)
		{
			if (state.GetContactColliderObject(i) is not Node2D body || _bumpedAgo.ContainsKey(body))
				continue;

			// How fast they came together. The speed before the impact,
			// because now it is already gone.
			Vector2 speed = _lastVelocity - GetSpeedOf(body);
			float impact = -speed.Dot(state.GetContactLocalNormal(i));

			_bumpedAgo[body] = 0.0;

			LoseGrip(BumpSlide);

			if (impact > 0f)
				_bumps.Add((body, state.GetContactColliderPosition(i), impact));
		}
	}

	private static Vector2 GetSpeedOf(Node2D body)
	{
		return body switch
		{
			Ship ship => ship._lastVelocity,
			CharacterBody2D character => character.Velocity,
			BulwarkPlate plate => plate.Bulwark.Velocity,
			_ => Vector2.Zero
		};
	}

	private void HandleBumps(double delta)
	{
		foreach (Node2D body in new List<Node2D>(_bumpedAgo.Keys))
		{
			_bumpedAgo[body] += delta;

			if (_bumpedAgo[body] >= BumpInterval)
				_bumpedAgo.Remove(body);
		}

		foreach (var bump in _bumps)
		{
			if (IsInstanceValid(bump.Body) && _draggedFor <= 0.0)
				Bumped?.Invoke(bump.Body, bump.Point, bump.Speed);
		}

		_bumps.Clear();
	}

	// Host only, for Bumped: as if nothing had been in the way
	public void FlyOn()
	{
		LinearVelocity = _lastVelocity;
		_slidesFor = 0.0;
	}

	private bool IsSilent => Data.CanHide && _input.Special;

	private void HandleSilence(double delta)
	{
		_silentFor = IsSilent ? _silentFor + delta : 0.0;
		_ambushLeft = IsHidden ? AmbushTime : _ambushLeft - delta;
		IsHidden = IsSilent && _silentFor >= SilenceTime;
	}

	private void HandleTrail()
	{
		if (_input.Special == _lastSpecial)
			return;

		_lastSpecial = _input.Special;

		if (Trail is { IsReady: true, Oldest: not null })
			TurnedBack?.Invoke();
	}

	// Host only
	public void GoBack(TimeTrail.Moment moment, Vector2 place)
	{
		Position = place;
		Rotation = moment.Rotation;
		LinearVelocity = _lastVelocity = moment.Velocity;
		AngularVelocity = 0f;

		if (Shield == null)
			return;

		Shield.Give(Mathf.Max(moment.Shield - Shield.Current, 0f));
		Shield.IsBroken &= !moment.IsShieldUp;
	}

	private void HandleHangars(double delta)
	{
		if (Data.Fighters > 0)
		{
			_ownHangar ??= new HangarBay(
				Run,
				this,
				OwnerId,
				-1,
				Data.FighterScene,
				Data.Fighters,
				FighterTime,
				itemId: Attacker.OwnFighters
			);
			_ownHangar.Tick(delta);
		}

		_flightDeck ??= new FlightDeck(this);
		_flightDeck.Tick(delta);
	}

	// Host only. Its hangar gets an order, so its wing has to be outside.
	public void CallWing(int mountIndex) => _flightDeck?.Call(mountIndex);

	private void HandleBoost(double delta)
	{
		if (_boostLeft > 0.0)
		{
			// A fast engine doesn't get slower from it
			_speedLimit = Mathf.Max(_boostSpeed, _maxSpeed);
			ApplyForce(Vector2.Up.Rotated(Rotation) * BoostForce);
			return;
		}

		// Slows down little by little instead of hitting a wall
		_speedLimit = Mathf.Max(_speedLimit - SpeedLoss * (float)delta, _maxSpeed);
	}

	private void HandleRotation(double delta)
	{
		float minimumRotationDrag = 0.03f;

		// Input accelerates rotation
		AngularVelocity +=
			_input.Turn * _turnForce * (_anchorLeft > 0.0 ? _anchorTurning : 1f) * (float)delta;

		// Drag scales with current angular velocity
		float drag = Mathf.Max(
			Mathf.Abs(AngularVelocity) * ShipData.TurnDrag,
			minimumRotationDrag
		);

		AngularVelocity = Mathf.MoveToward(
			AngularVelocity,
			0f,
			drag * (float)delta
		);
	}

	// How much of what it slides less turns into speed ahead
	private const float GripTurnsAhead = 0.5f;

	// Seconds that it slides after a collision, or it would hardly be pushed away
	private const double BumpSlide = 1.0;

	private double _slidesFor;

	// Host only. Something pushes or pulls it, so for that long nothing holds it back.
	public void LoseGrip(double seconds)
	{
		_slidesFor = Math.Max(_slidesFor, seconds);
	}

	// How long a ship that was pulled along doesn't get hurt by what it is pulled into
	private const double DragSafety = 0.4;

	private Vector2? _dragged;
	private double _draggedFor;

	// Host only. Something holds it and pulls it along, however fast its engine is. That
	// only counts for one tick, so whoever does it calls this in every one.
	public void BeDragged(Vector2 velocity)
	{
		_dragged = velocity;
		_draggedFor = DragSafety;
		LoseGrip(DragSafety);
	}

	private void HandleDrag(double delta)
	{
		_draggedFor -= delta;

		if (_dragged is Vector2 velocity)
			LinearVelocity = velocity;

		_dragged = null;
	}

	// Takes away speed to the side, so that a ship flies where it points. A part of it
	// becomes speed ahead, because otherwise every turn would make a ship slow.
	private void HandleGrip(double delta)
	{
		_slidesFor -= delta;

		if (_slidesFor > 0.0)
			return;

		Vector2 ahead = Vector2.Up.Rotated(Rotation);
		Vector2 side = ahead.Orthogonal();
		float before = LinearVelocity.Length();
		float slides = LinearVelocity.Dot(side);
		float lost = slides * (1f - Mathf.Exp(-Data.Grip * (float)delta));
		float way = LinearVelocity.Dot(ahead) < 0f ? -1f : 1f;

		// Never faster than it was
		LinearVelocity = (LinearVelocity - side * lost + ahead * way * Mathf.Abs(lost) * GripTurnsAhead)
			.LimitLength(before);
	}

	private void HandleThrust(double delta)
	{
		if (_anchorLeft > 0.0)
		{
			LinearVelocity = LinearVelocity.MoveToward(Vector2.Zero, AnchorBrake * (float)delta);
			return;
		}

		if (_input.Thrust == 0f)
		{
			LinearVelocity = LinearVelocity.MoveToward(
				Vector2.Zero,
				_braking * (float)delta
			);
			return;
		}

		// Every ship has a mass of 1, so force and acceleration are the same
		float force = _input.Thrust > 0f ? _acceleration : _reverse;
		Vector2 way = Vector2.Up.Rotated(Rotation) * Mathf.Sign(_input.Thrust);

		ApplyForce(way * force * Mathf.Abs(_input.Thrust));

		// Stopping with the engine is never slower than letting go
		float wrongWay = -LinearVelocity.Dot(way);

		if (wrongWay > 0f)
			LinearVelocity += way * Mathf.Min(_braking * (float)delta, wrongWay);
	}

	private void ClampMaxSpeed()
	{
		LinearVelocity = LinearVelocity.LimitLength(_speedLimit);
	}

	private void HandleOvercharge(double delta)
	{
		if (_overchargeLeft <= 0.0)
			return;

		_overchargeLeft -= delta;

		if (_overchargeLeft > 0.0)
			return;

		_overchargeFactor = 1f;

		if (!_hasFuse)
			Shield?.Drain();
		else if (Shield != null)
			Shield.Take(Mathf.Max(Shield.Current - Shield.Max / 2f, 0f));
	}

	// How far off a linked gun may point, so that a slow one doesn't waste its shot
	private const float LinkedTolerance = 0.25f;

	// Which of the big guns the fire button is for
	private bool IsFired(int index)
	{
		GunMountScript mount = Mounts[index];

		if (Data.FiresTogether)
			return mount.CanPointAt(_input.Aim);

		if (_input.Linked == 0 || mount.Gun?.CanBeLinked != true)
			return index == _input.Weapon;

		// A beam turns slower and slower, so it stays on once it burns
		return (_input.Linked & (1 << index)) != 0 &&
			(mount.Gun is GrowingBeamGun { IsFiring: true } || mount.PointsAt(_input.Aim, LinkedTolerance));
	}

	private void HandleGuns(double delta)
	{
		for (int i = 0; i < Mounts.Count; i++)
		{
			// All of them aim and reload. The player fires the chosen one, and
			// small ones fire by themselves.
			bool wantsToFire = _gunners.TryGetValue(i, out AutoGunner gunner)
				? AimSmallOne(Mounts[i], gunner, delta)
				: _input.Fire && IsFired(i);

			Gun gun = Mounts[i].Gun;

			// A hangar is a part of the hull
			if (gunner == null && gun is not Hangar)
				Mounts[i].AimAt(_input.Aim, delta);

			if (gun == null)
				continue;

			bool isFree = _overchargeLeft > 0.0 && _firesFree;
			float taken = gun.TakePower(delta);

			gun.ReloadWhenEmpty(delta);

			if (!isFree)
				Power.Use(taken);

			if (IsSilent || IsBlocked(Mounts[i]))
			{
				// For a loaded salvo or a ball that would be the same as letting go
				if (gun is SalvoGun or ChargeGun)
					continue;

				wantsToFire = false;
			}

			gun.SeeTrigger(wantsToFire);

			bool fires = wantsToFire && (isFree || (gun.HasAmmo && Power.Has(gun.NeededPower)));

			float speed =
				_overchargeFactor *
				(gunner != null && _willLeft > 0.0 ? _willFactor : 1f) *
				(gunner == null && _anchorLeft > 0.0 && _isSteady ? SteadySpeed : 1f) *
				(_lastStandLeft > 0.0 ? LastStandSpeed : 1f);

			if (!gun.TryFire(fires, delta * speed))
				continue;

			if (!isFree)
				gun.SpendAmmo();

			Power.Use(gun.GetStartPower(isFree || gun.IsLuckyShot()));

			SinceShot = 0.0;

			// Out of the dark
			bool isAmbush = gunner == null && _ambushLeft > 0.0;

			if (isAmbush)
				gun.DamageFactor *= AmbushFactor;

			GunFired?.Invoke(i);

			if (!isAmbush)
				continue;

			gun.DamageFactor /= AmbushFactor;
			_ambushLeft = 0.0;
		}
	}

	// Returns whether it should fire now.
	private bool AimSmallOne(GunMountScript mount, AutoGunner gunner, double delta)
	{
		gunner.Tick(delta);

		// With nothing to do it looks where the ship flies
		Vector2 ahead = mount.GlobalPosition + Vector2.Up.Rotated(GlobalRotation) * 100f;

		mount.AimAt(gunner.Aim ?? ahead, delta);
		return gunner.IsOnTarget && HasPowerToSpare(mount.Gun);
	}
}
