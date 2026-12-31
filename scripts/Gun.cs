using Godot;

public partial class Gun : Node2D
{
	[Export]
	public PackedScene BulletScene;

	// What every shot sounds like, or for beams a sound that goes on
	[Export]
	public AudioStream FireSound;

	// Shots per second
	[Export]
	public float FireRate = 5.0f;

	// How many bullets leave the barrel at once, and how wide they fan out
	[Export]
	public int BulletsPerShot = 1;

	[Export(PropertyHint.None, "suffix:°")]
	public float SpreadDegrees = 0.0f;

	// The layers that its shots hit
	[Export(PropertyHint.Layers2DPhysics)]
	public uint TargetMask = Layers.HitByPlayers;

	// Only energy makes gas explode, everything else flies through it
	protected uint ShotMask => Kind == DamageKind.Energy ? TargetMask : TargetMask & ~Layers.Gas;

	// For the line that shows where it points
	public uint AimMask => ShotMask;

	// Some don't fire in a direction, or over everything that is in between
	public bool HasAimLine => _aim.HasLine;
	public bool LandsAtMouse => _aim.LandsAtMouse;

	// Lightning shows how far it goes with a circle
	public bool HasRangeCircle => _aim.HasCircle;

	// What kind of shot it has doesn't change, so it only looks once
	private (bool HasLine, bool LandsAtMouse, bool HasCircle) _aim;

	// How far a big gun jumps back with every shot, in pixels, and how much of that the
	// camera of its owner feels. Only the picture moves, never the end of the barrel.
	private const float LargeKick = 7f;
	private const float MediumKick = 4f;
	private const float KickReturn = 9f;
	private const float MediumFeel = 0.5f;

	// Medium guns that fire faster than this don't have one
	private const float FastestKick = 1.5f;

	private float _kickSize;
	private float _kick;
	private Vector2 _restOffset;

	private void LookAtShot()
	{
		Node shot = BulletScene.Instantiate();

		_aim = (
			shot is not (StormBurst or OwnMine or WingCraft),
			shot is MortarShell,
			shot is ArcBolt or StormBurst
		);
		_kickSize = shot is not (Bullet or MortarShell) || IsSmall ? 0f
			: SlotType == SlotType.Large ? LargeKick
			: FireRate <= FastestKick ? MediumKick : 0f;
		_restOffset = Get("offset").AsVector2();
		shot.Free();
	}

	private void KickBack(float rotation)
	{
		if (_kickSize <= 0f)
			return;

		_kick = 1f;

		if (Seats.Find(OwnerId) is { } seat)
			seat.Shake.Kick(seat, -Vector2.FromAngle(rotation) * _kickSize * (SlotType == SlotType.Large ? 1f : MediumFeel));
	}

	private void ReturnFromKick(double delta)
	{
		if (_kick <= 0f)
			return;

		_kick *= Mathf.Exp(-KickReturn * (float)delta);

		if (_kick < 0.02f)
			_kick = 0f;

		Set("offset", _restOffset + Vector2.Down * _kickSize * _kick);
	}

	// What its shots are good against. Most enemy guns keep the normal kind.
	[Export]
	public DamageKind Kind = DamageKind.Normal;

	// The player it belongs to, 0 for enemies
	public long OwnerId;

	// What it is and on which mount, for its augments and the log of the run, see Attacker
	public int ItemId;

	// How much stronger than normal it is, from upgrades
	public float DamageFactor = 1.0f;

	// What is left of its damage right now, see Enemy.Weaken
	public float Weakness = 1.0f;

	// How much faster its shots live: they fly and turn faster, but not further. See
	// ShipAugments.
	public float Pace = 1.0f;

	// What its augments have given it, see WeaponUpgrades
	public Upgrade Upgrades;

	// How often a shot costs nothing, no ammo and no power, from 0 to 1
	public float FreeShots;

	// 0 when it doesn't need any ammo, like all enemy guns
	public int MaxAmmo;

	// Clients set this to what the host reports
	public int Ammo;

	// How much ammo every shot really takes, from the ship. Parts of a shot add
	// up.
	public float AmmoUse = 1.0f;
	private float _ammoUsed;

	// How much further its shots fly for a while, and all the time
	public float ReachFactor = 1.0f;
	public float NormalReach = 1.0f;

	// Host only, while Fire at will with an iron wall works: never misses, and does more
	// to missiles and craft
	public bool IsSharp;

	// A small weapon of a player, see DamageRules.VersusTarget
	public bool IsSmall;

	// Host only, see Volley
	public Node2D RangedOn;
	public int HitsInRow;

	// Shells that normally fly alone need some room beside each other
	private const float ShellSpread = 9f;

	// What every shot takes from the power of the ship
	public float PowerCost;

	// In degrees to each side, 0 for a gun that hits exactly where it points
	public float Inaccuracy;

	// Seconds until the next shot, to show it. Every machine counts by itself.
	public double CooldownLeft { get; protected set; }

	// An empty gun finds a few more shots after a while. Otherwise a ship
	// without ammo could never win.
	private const double EmptyReloadTime = 12.0;
	private const float EmptyReloadPart = 0.1f;

	private double _emptyFor;

	private double _fireCooldown = 0.0;
	private Node2D _muzzle;
	[Export]
	public SlotType SlotType { get; set; }

	public Vector2 MuzzlePosition => _muzzle.GlobalPosition;

	// Guns are drawn pointing up, bullets fly along their own right side
	public float FireRotation => _muzzle.GlobalRotation - Mathf.Pi / 2;

	// Host only. The direction of one shot, which is sent to everyone.
	public float PickRotation()
	{
		return IsSharp
			? FireRotation
			: FireRotation + Mathf.DegToRad((float)GD.RandRange(-Inaccuracy, Inaccuracy));
	}

	public override void _Ready()
	{
		_muzzle = GetNode<Node2D>("Muzzle");

		if (OwnerId > 0 && BulletScene != null)
			LookAtShot();
	}

	// Whether its shots land somewhere, for enemies
	public bool HitsPlace => _hitsPlace ??= Shows<MortarShell>();
	private bool? _hitsPlace;

	private bool Shows<T>()
	{
		Node shot = BulletScene.Instantiate();
		bool isOne = shot is T;

		shot.Free();
		return isOne;
	}

	// Everything between two shots takes this many times as long
	public virtual void LoadSlower(float factor) => FireRate /= factor;

	// Whether it can fire together with others. Not when something happens as it is let go.
	public virtual bool CanBeLinked => true;

	// Several shells at once, which go apart
	public virtual bool FansOut => WeaponUpgrades.CountShells(this) > 1;

	public bool HasAmmo => MaxAmmo == 0 || Ammo > 0;

	public override void _Process(double delta)
	{
		CooldownLeft -= delta;
		ReturnFromKick(delta);
	}

	// What clients have to know about it, all the time
	public virtual int State
	{
		get => Ammo;
		set => Ammo = value;
	}

	// Host only, after a shot
	public virtual void SpendAmmo() => SpendAmmo(1);

	// Host only, once for every shot. The others have ammo that this counts for.
	public bool IsLuckyShot() => MaxAmmo == 0 && FreeShots > 0f && GD.Randf() < FreeShots;

	protected void SpendAmmo(int shots)
	{
		if (MaxAmmo <= 0 || GD.Randf() < FreeShots)
			return;

		_ammoUsed += AmmoUse * shots;

		// Not exactly 1, because parts don't add up to it
		int used = Mathf.FloorToInt(_ammoUsed + 0.01f);

		_ammoUsed -= used;
		Ammo = Mathf.Max(Ammo - used, 0);
	}

	// Host only. What is sent with a shot, normally how far away the owner
	// points.
	public virtual float GetShotValue(float distance) => distance;

	// How fast its mount can turn right now, as a part of the normal speed
	public virtual float TurnFactor => 1f;

	// What the ship has to have for the next shot
	public virtual float NeededPower => PowerCost;

	// Host only, every tick: whether the owner wants it to fire, also when it can't
	public virtual void SeeTrigger(bool isHeld)
	{
	}

	// Host only. What a shot takes from the ship right away, and what it takes after that,
	// asked every tick.
	public virtual float GetStartPower(bool isFree) => isFree ? 0f : PowerCost;
	public virtual float TakePower(double delta) => 0f;

	// Host only, called every tick
	public void ReloadWhenEmpty(double delta)
	{
		_emptyFor = HasAmmo ? 0.0 : _emptyFor + delta;

		if (_emptyFor >= EmptyReloadTime)
			Ammo = Mathf.CeilToInt(MaxAmmo * EmptyReloadPart);
	}

	// Host only, called every tick. True when a shot leaves the barrel now.
	public virtual bool TryFire(bool triggerHeld, double delta)
	{
		_fireCooldown -= delta;
		if (!triggerHeld || _fireCooldown > 0.0)
			return false;

		_fireCooldown = 1.0 / FireRate;
		return true;
	}

	// Distance is how far away the owner points, for shots that land there.
	public virtual void SpawnBullet(
		Node parent,
		Vector2 position,
		float rotation,
		bool dealsDamage,
		float distance = 0f)
	{
		CooldownLeft = 1.0 / FireRate;
		FightSounds.PlayShot(FireSound, position, OwnerId);
		KickBack(rotation);
		FireShells(parent, position, rotation, dealsDamage, distance, DamageFactor * Weakness, FindBody());
	}

	// The ship that it is on, of either side
	private Node2D FindBody()
	{
		Node node = GetParent();

		while (node is not (null or Ship or Enemy))
			node = node.GetParent();

		return node as Node2D;
	}

	// The fan is always the same, so it looks the same on every machine. From is the ship, and
	// null for an echo, which comes when the gun may already be gone.
	protected void FireShells(
		Node parent,
		Vector2 position,
		float rotation,
		bool dealsDamage,
		float distance,
		float power,
		Node2D from)
	{
		int count = WeaponUpgrades.CountShells(this);
		float spread = Mathf.DegToRad(SpreadDegrees > 0f || count < 2 ? SpreadDegrees : ShellSpread);
		Volley volley = dealsDamage && Upgrades.HasFlag(Upgrade.Ranging) ? new Volley(this, count) : null;

		for (int i = 0; i < count; i++)
		{
			float angle = count > 1
				? spread * ((float)i / (count - 1) - 0.5f)
				: 0f;

			Node2D bullet = BulletScene.Instantiate<Node2D>();
			var shot = (IShot)bullet;
			shot.DealsDamage = dealsDamage;
			shot.Damage *= power;
			shot.Kind = Kind;
			shot.OwnerId = OwnerId;
			shot.ItemId = ItemId;
			shot.CollisionMask = ShotMask;
			shot.Upgrades = IsSharp ? Upgrades | Upgrade.Interceptor : Upgrades;
			shot.IsSmall = IsSmall;
			WeaponUpgrades.ApplyToShot(bullet, Upgrades);
			bullet.Position = position;
			bullet.Rotation = rotation + angle;

			if (bullet is MortarShell shell)
			{
				shell.Distance = distance;
				shell.Speed *= Pace;

				// Shells of enemies always show where they land
				shell.ShowsWarning |= OwnerId == 0;
			}
			else if (bullet is Bullet { BurstsAtTarget: true } fused)
				fused.Lifetime = Mathf.Min(fused.Lifetime, distance / fused.Speed);
			else if (bullet is SwarmMissile missile)
				missile.Index = i;
			else if (bullet is ChargedBall ball)
				ball.Energy = distance;
			else if (bullet is SweepBeam beam)
				beam.Side = distance < 0f ? -1f : 1f;

			if (bullet is IFromShip held)
				held.From = from;

			if (bullet is Bullet far)
			{
				far.Lifetime *= ReachFactor;
				far.Volley = volley;
				far.Pace = Pace;
			}

			parent.AddChild(bullet);
		}
	}
}
