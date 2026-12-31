using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Everything the party can shoot: enemy ships, but also their missiles and
// mines. The host simulates them, and clients show what the host reports.
// This class by itself stays where it is.
public partial class Enemy : CharacterBody2D, IDamageable, ISlowable, IShockable
{
	private static readonly Color SlowedColor = new(0.6f, 0.85f, 1.2f);

	// Speed of a slowed enemy, as a part of its normal speed
	private const float SlowedSpeed = 0.5f;

	// Guns only fire when they point this close to the target, in radians
	private const float AimTolerance = 0.15f;

	// What variants get, as a part of their hull
	private const float PlatedPart = 0.6f;
	private const float ChargedPart = 0.6f;

	// What prime enemies get: more missiles, mines and the like. How much more hull and
	// damage says their trick, see PrimeTricks. They cost more threat for it.
	private const float PrimeLaunchRate = 1.25f;
	public const int PrimeCostFactor = 2;
	public static readonly Color PrimeColor = new(1f, 0.2f, 0.32f);

	// Seconds between looking for a better target
	private const double RetargetInterval = 1.0;

	// Shields start to recharge after this many seconds, and fill up in this many
	private const double ShieldDelay = 6.0;
	private const float ShieldFillTime = 10f;

	// Seconds between looking for obstacles, and how far it looks
	private const double LookInterval = 0.15;
	private const float LookDistance = 220f;

	// How fast it changes to another direction, in radians per second. Jumping
	// between two of them would look like shaking.
	private const float DetourTurn = 5f;

	// Seconds between looking for a way around everything that is between it and
	// its goal, and how close it has to get to a point of that way
	private const double WayInterval = 0.4;
	private const float WayReached = 45f;

	// How many other directions it tries to each side, and how far apart
	private const int DetourSteps = 5;
	private const float DetourStep = 0.45f;

	// How far enemies stay from the edge of a ship
	private const float ShipRoom = 45f;

	// How much room they leave when they fly past one, how early they turn for
	// that, and how many seconds ahead they expect the ship
	private const float PassRoom = 70f;
	private const float PassLook = 560f;
	private const float PassTime = 0.8f;

	// Seconds that it flies away before it jumps out, and how fast
	private const double FleeTime = 2.5;
	private const float FleeSpeed = 1.8f;

	// Enemies up to this size have an outline
	private const float OutlineSize = 62f;
	private static readonly Color OutlineColor = new(1f, 0.32f, 0.25f);

	// Seconds between things that are released in a row
	private const double SalvoInterval = 0.5;

	// What it takes from the threat budget of a fight, what it is there for,
	// and the first depth where it can be in a squad, see RunMap.GetDepth
	[Export]
	public int Cost = 1;

	[Export]
	public EnemyRole Role = EnemyRole.Swarm;

	[Export]
	public int FirstRow = 0;

	// And the last one, for those that only live in one sector
	[Export]
	public int LastRow = int.MaxValue;

	// Leaders always get tougher with more players. This makes others do it
	// too, when there can't be more of them instead.
	[Export]
	public bool GrowsWithParty = false;

	// How heavy it is, see GameData.GetMass. With 0 its size decides.
	[Export]
	public float Mass = 0f;

	// What to do about it, for the list before a fight
	[Export]
	public string Tip = "";

	// For one player
	[Export]
	public float MaxHull = 30f;

	// Between the shield and the hull. Never comes back. Also for one player.
	[Export]
	public float MaxArmor = 0f;

	// Also for one player, and 0 without a shield
	[Export]
	public float MaxShield = 0f;

	[Export]
	public float Speed = 100f;

	[Export]
	public float Acceleration = 80f;

	// Radians per second
	[Export]
	public float TurnSpeed = 1f;

	[Export]
	public float FireRange = 700f;

	// How much faster than normal its guns fire while they do
	[Export]
	public float FireRateFactor = 1f;

	// How many craft of the players its tiny guns destroy every second, 0 without
	// any. Big ships have more of them than small ones.
	[Export]
	public float CraftPerSecond = 0.5f;

	// How fast its shots fly, to aim ahead of moving ships. With 0 it aims
	// right at them, which makes it easier to escape.
	[Export]
	public float ShotSpeed = 0f;

	// How far it stays away from other enemies, besides not touching them
	[Export]
	public float PersonalSpace = 0f;

	// The party wins when every enemy that counts is destroyed
	[Export]
	public bool Counts = true;

	// When there is a leader, the party wins by destroying it
	[Export]
	public bool IsLeader = false;

	// Protected as long as an enemy with a lower stage is alive. 0 means it
	// neither protects nor gets protected this way.
	[Export]
	public int Stage = 0;

	// An enemy of its own that this one releases, such as a missile or mine
	[Export]
	public PackedScene Launches;

	[Export]
	public double LaunchInterval = 5.0;

	// How many it releases in a row
	[Export]
	public int LaunchCount = 1;

	// How many of those can exist at once
	[Export]
	public int MaxLaunched = 12;

	// Doesn't launch anything while it is protected
	[Export]
	public bool RestsWhileProtected = false;

	// How much closer the bold ones circle at the end of a run, and how much of their
	// pauses between two attacks is gone then
	private const float LateCloser = 0.2f;
	private const float LateHurry = 0.25f;

	// From 0 to 1, see Sectors.GetAggression. Always 0 for leaders, bosses and whatever
	// doesn't fight as a normal ship.
	protected float Boldness { get; private set; }

	// What is left of a normal distance, and of a normal pause between two attacks
	protected float CloserFactor => 1f - LateCloser * Boldness;
	public float PauseFactor => 1f - LateHurry * Boldness;

	// Size of the explosion when it is destroyed
	[Export]
	public float WreckRadius = 70f;

	// Big ships don't just disappear, see DyingShip. Not the parts of a boss.
	private const float BreaksFrom = 90f;

	public virtual bool BreaksApart =>
		Size >= BreaksFrom && (Speed > 0f || IsLeader) && !IsObstacle && !IsFriendly && (Stage == 0 || IsLeader);

	public long Id { get; private set; }

	// For example "Minefield captain", from the name of its scene
	public virtual string DisplayName => Words.T(GetName(SceneFilePath));

	public static string GetName(string scenePath)
	{
		string file = scenePath.GetFile().GetBaseName();
		return OddNames.GetValueOrDefault(file) ?? file.Replace('_', ' ').Capitalize();
	}

	// Files whose name would sound strange. tools/translations.py reads them from here, too.
	private static readonly Dictionary<string, string> OddNames = new()
	{
		["own_mine"] = "Friendly Mine",
		["captain_deputy"] = "Captain's Deputy",
		["antenna_bombers"] = "Bomber Antenna",
		["antenna_drones"] = "Drone Antenna",
		["antenna_gunships"] = "Gunship Antenna",
		["forge_bulwark"] = "Bulwark Forge",
		["forge_splitter"] = "Splitter Forge",
		["forge_welder"] = "Welder Forge"
	};

	public EnemyVariant Variant { get; private set; }

	// For enemies made of several bodies that can be there twice: those with the same
	// number belong together. The same on every machine, see Run.SendChain.
	public int Chain { get; set; }

	public bool IsPrime => Variant == EnemyVariant.Prime;

	// What is special about a prime one. Set before Setup.
	public PrimeTrick TrickKind { get; set; }

	// Does it, null for all others and for images
	public Trick Trick { get; private set; }

	// Only looks like the original: it hurts nobody, and any hit makes it disappear. Also set
	// before Setup. Only the host knows the original.
	public bool IsImage { get; set; }
	public Enemy Original { get; set; }

	// Somebody with a name, empty for all others
	public string Title { get; private set; } = "";

	public float Hull { get; private set; }

	public float Armor => _armor;

	public bool IsAlive => Hull > 0f;

	// Null without a shield
	public ShieldCharge Shield { get; private set; }

	// What is around it, also null without a shield
	public ShieldBubble Bubble { get; private set; }

	// In scene order, so the index means the same on every machine
	public List<GunMountScript> Mounts { get; } = new();

	// When its lasers burn, null without a node called Lasers in its scene
	protected LaserCycle Lasers { get; private set; }

	// About how far the body reaches from its middle
	public float Size { get; private set; }

	protected Run Run { get; private set; }

	// See Run.IsBoss
	public bool IsBoss => Run?.IsBoss(this) == true;

	// Part of the arena instead of an opponent
	public virtual bool IsObstacle => false;

	// On the side of the party, or something both sides want
	public virtual bool IsFriendly => false;

	// Whether other enemies attack it
	public virtual bool IsTarget => false;

	// Something big that never moves, so all others fly around it instead of over it
	public virtual bool IsInTheWay => false;

	// Whether a shot from there that flies for this long would come back. Small guns
	// wait then, because nobody can stop them from firing.
	public virtual bool SendsBack(Vector2 from, float seconds) => false;

	// Whether it has to wait until it may attack, see EncounterDirector
	public virtual bool TakesTurns => !IsLeader && Stage == 0;

	// Not worth a chase when it is one of the last ones. Never a leader or a part
	// of a boss.
	public virtual bool IsSmall =>
		Role == EnemyRole.Swarm && Cost <= 1 && Stage == 0 && !IsLeader;

	// So flimsy that one bump destroys it
	public virtual bool IsCrushed => false;

	// Host only: a ship that bumps into it right now flies on and is hardly hurt
	public virtual bool GivesWay => false;

	// Whether pixels leak out of it when it is damaged. Not out of rocks, smoke
	// and what is too small.
	public virtual bool Leaks => !IsObstacle && MaxHull >= 8f && Speed >= 0f;

	// Tiny guns against the craft of the players. Parts that don't count for
	// themselves have none.
	protected virtual bool HasSmallGuns => CraftPerSecond > 0f && Counts && !IsFriendly && !IsObstacle;

	// The same on every machine. Whatever shocks it also stops them.
	public bool CanUseSmallGuns =>
		HasSmallGuns && IsAlive && !IsCloaked && !IsStunned && !IsShocked;

	// Those without tiny guns sometimes use their main weapon against craft: some
	// only turn their guns, others go for a craft with everything they do
	protected virtual bool GunsFightCraft => false;
	protected virtual bool HuntsCraft => false;

	private const float CraftSight = 600f;
	private const float CraftChance = 0.4f;

	// What its guns aim at instead of the target, null most of the time
	private WingCraft _gunTarget;

	private WingCraft PickCraft()
	{
		return GD.Randf() < CraftChance ? Run.Wings.FindOwnCraft(GlobalPosition, CraftSight) : null;
	}

	// Whether it has bars above it and a normal outline
	public virtual bool HasStatus => true;

	public Vector2 BodySize { get; private set; }

	// Nobody on the party's side can see it right now. On every machine.
	public bool IsUnseen => IsCloaked || IsLostInCloud;

	// Hides by itself, and leaves a faint wake
	public virtual bool IsCloaked => false;
	public virtual bool LeavesWake => IsCloaked;

	// =========================
	// CLOUDS
	// =========================

	// Seconds in a cloud until it is gone, and that a shot shows it at full
	// strength before it fades again
	private const double CloudFade = 1.0;
	private const double ShownByShot = 0.6;
	private const double CloudCheck = 0.1;

	// Below 0 right after a shot
	private double _cloudFor;
	private double _cloudCheckIn;
	private bool _isHiddenByCloud;

	public bool IsLostInCloud => _cloudFor >= CloudFade;

	// Only ships. What flies or lies there to hit somebody can always be seen.
	private bool CanHideInClouds => !IsObstacle && !IsFriendly && this is not (Missile or Mine);

	// Called on every machine, when it fires
	public void RevealByShot()
	{
		_cloudFor = Math.Min(_cloudFor, -ShownByShot);
		_lastShot = Run.Time;
	}

	// Whoever fires shows everybody where it is, see EnemyArrows
	private const double ShotShows = 0.5;
	private double _lastShot = double.MinValue;

	public bool HasJustFired => Run.Time - _lastShot < ShotShows;

	// Close enough to any ship of the party, from its edge so that big ones
	// don't have to be rammed
	private bool IsSeenUpClose()
	{
		return Run.Ships.Any(ship =>
			ship.GlobalPosition.DistanceTo(GlobalPosition) - Size < CombatEncounter.CloudSight);
	}

	private const double SeenByFriends = 0.35;

	// Every machine works this out from what it shows, so nothing is sent
	private void HideInClouds(double delta)
	{
		if (!CanHideInClouds || Run.Encounter == null)
			return;

		_cloudCheckIn -= delta;

		if (_cloudCheckIn <= 0.0)
		{
			_cloudCheckIn = CloudCheck;
			_isHiddenByCloud = Run.Encounter.HidesEnemies(GlobalPosition) && !IsSeenUpClose();
		}

		// It is about to attack
		if (WarningLeft > 0.0)
			RevealByShot();

		_cloudFor = _isHiddenByCloud ? Math.Min(_cloudFor + delta, CloudFade) : 0.0;

		// Only the alpha, so that the color of a slowed one stays. Those on its side still see it.
		double least = Run.IsInvaderHere ? SeenByFriends : 0.0;

		Modulate = Modulate with { A = (float)Math.Clamp(1.0 - _cloudFor / CloudFade, least, 1.0) };
	}

	// Whether it shows what it is going to do by itself, instead of with a lane
	public virtual bool DrawsOwnWarning => Lasers != null;

	// Host only. This ship is suddenly somewhere else, so whatever holds it lets go.
	public virtual void LoseShip(Ship ship)
	{
	}

	// Weapons that fire by themselves never aim at it, because that is for the players to do
	public virtual bool LeftAlone => IsImage;

	// Whether something at the edge of the screen points at it
	public virtual bool HasArrow => Counts || IsFriendly || IsImage;

	// For guns whose shots land somewhere, see MortarShell
	public virtual float ShotDistance => 0f;

	// What its shield bubble is made for, normally its body. A dome is so big
	// that ships fit inside, and then their shots don't stop at it.
	protected virtual Vector2 BubbleSize =>
		GetNode<CollisionShape2D>("CollisionShape2D").Shape.GetRect().Size;
	protected virtual bool HasDome => false;

	// On its way out of the fight
	public bool IsFleeing { get; private set; }

	// Whether it finds a way around rocks and walls
	protected virtual bool AvoidsObstacles => true;

	// Whether it keeps clear of ships. Otherwise it would push them around.
	protected virtual bool AvoidsShips => true;

	// What it attacks, null when there is nothing
	protected Node2D Target { get; set; }

	public Node2D CurrentTarget => IsInstanceValid(Target) ? Target : null;

	// =========================
	// INVADERS
	// =========================

	// Host only. The invader who flies it, null while the game does.
	public EnemyPilot Pilot { get; private set; }

	// Whether an invader can take it over. Not what is no ship, what something else moves, and
	// what can neither fly nor fire.
	public virtual bool CanBeFlown =>
		Counts && IsAlive && !IsImage && !IsObstacle && !IsFriendly && !IsFleeing && !IsQueuedForDeletion() &&
		this is not (Missile or Mine or WingCraft) &&
		(Speed > 0f ? Stage == 0 : !IsLeader && Mounts.Count > 0);

	// Seconds that its guns fire, and that they rest after that, while somebody flies it. They
	// are the same as when the game does. 0 for those that fire all the time.
	protected virtual (double Fire, double Pause) FireRhythm => TakesTurns
		? (EncounterDirector.TurnTime, Run.Encounter.Director.Pause)
		: (0.0, 0.0);

	// Seconds until its main attack is ready again, below 0 when it is, and null when it only
	// has guns
	public virtual double? StrikeIn => Lasers != null ? Lasers.RestLeft : Launches != null ? LaunchIn : null;

	// Attacks that don't ask the director wait for the trigger of an invader
	protected bool MayStrike => Pilot?.HoldsTrigger != false;

	// How far the invader can aim
	public virtual float PilotReach => Mathf.Min(
		FireRange > 0f ? FireRange : float.MaxValue,
		AttackReach > 0f ? AttackReach : float.MaxValue
	) is var reach && reach < float.MaxValue ? reach : NoReach;

	private const float NoReach = 900f;

	// The name above it, empty when the game flies it or nobody may see it
	public string Flier => Run?.IsInvasion == true && (!IsUnseen || Run.IsInvaderHere) ? Run.FindFlier(this) : "";

	// The code of the invader who has launched it, see Attacker
	public int LaunchedBy { get; set; }

	// Host only. Null gives it back to the game.
	public virtual void SetPilot(EnemyPilot pilot, int code)
	{
		Pilot = pilot;
		Target = pilot?.AimPoint;
		_gunTarget = null;
		_retargetIn = 0.0;
		_waypoint = null;

		if (pilot != null)
		{
			WakeUp();
			Refuge = null;
		}

		PilotCode = code;

		// So that everybody knows whose shot has hit
		foreach (GunMountScript mount in Mounts)
		{
			if (mount.Gun != null)
				mount.Gun.ItemId = code;
		}
	}

	protected int PilotCode { get; private set; }

	// For what hurts a ship without a shot: bites, beams, blasts and rammings
	public Attacker AsAttacker => new(0, PilotCode);
	private bool _hasFlown;

	// Where the invader steers, with the same speed as always. Whoever is outside of the arena
	// comes back first.
	private void FlyByPilot(double delta)
	{
		Vector2 back = Run.Encounter.KeepInside(GlobalPosition) - GlobalPosition;
		Vector2 way = back.Length() > 1f ? back.Normalized() : Pilot.Way;

		_hasFlown = true;
		Velocity = Velocity.MoveToward(
			(way * Speed * SpeedFactor + GetPushFromOthers()).LimitLength(Speed * SpeedFactor) * SlowFactor,
			Acceleration * (float)delta
		);
		MoveAndSlide();
	}

	protected Vector2 TargetVelocity =>
		Target switch
		{
			RigidBody2D body => body.LinearVelocity,
			CharacterBody2D body => body.Velocity,
			_ => Vector2.Zero
		};

	protected float TargetDistance => GlobalPosition.DistanceTo(Target.GlobalPosition);

	// Seconds since it arrived
	protected double Age { get; private set; }

	// Changes how fast it flies for a while. 1 is normal.
	protected float SpeedFactor { get; set; } = 1f;

	// Seconds until it releases something again
	protected double LaunchIn { get; set; }

	// Size of the lane that a warning shows in front of it
	public virtual float WarningLength => 620f;
	public virtual float WarningWidth => Size * 1.1f;

	// Seconds that the warning before an attack can still be seen
	public double WarningLeft { get; private set; }

	private bool _simulated;
	private float _armor;
	private double _slowedFor;
	private float _slowedTo = SlowedSpeed;
	private double _quietFor;
	private double _shockedFor;
	private double _stunnedFor;
	private double _fleeLeft;
	private double _retargetIn;
	private double _lookIn;
	private float _detour;
	private float _steer;
	private double _wayIn;
	private Vector2? _waypoint;
	private int _launchedInRow;
	private readonly List<Enemy> _launched = new();

	// How much more hull, armor and shield normal enemies get for every player
	// after the first
	private const float HealthPerExtraPlayer = 0.25f;

	// The same for missiles, fighters and bombers
	private const float SmallHealthPerExtraPlayer = 0.2f;

	// Called before the enemy enters the tree
	public void Setup(
		Run run,
		long id,
		float healthFactor,
		EnemyVariant variant,
		bool isLeader,
		bool simulated,
		float toughness,
		string title)
	{
		Title = title;
		Run = run;
		Id = id;
		Variant = variant;
		IsLeader |= isLeader;
		_simulated = simulated;

		if (TakesTurns && !IsObstacle && !IsFriendly && Speed > 0f)
			Boldness = Sectors.GetAggression(run.Hardness);

		LaunchInterval *= PauseFactor;

		if (variant == EnemyVariant.Plated)
			MaxArmor += MaxHull * PlatedPart;
		else if (variant == EnemyVariant.Charged)
			MaxShield += MaxHull * ChargedPart;

		// Leaders and parts of bosses get a lot more for every further player, all
		// other enemies a bit. Rocks, mines and what is on the party's side don't.
		if (!IsLeader && Stage == 0 && !GrowsWithParty)
		{
			float perPlayer =
				IsFriendly || IsObstacle ? 0f
				: this is Missile or WingCraft ? SmallHealthPerExtraPlayer
				: Counts ? HealthPerExtraPlayer
				: 0f;

			healthFactor = 1f + perPlayer * (run.PlayerCount - 1);
		}

		MaxHull *= healthFactor;
		MaxShield *= healthFactor;
		MaxArmor *= healthFactor;

		if (IsPrime)
		{
			toughness *= PrimeTricks.GetHealth(TrickKind);
			LaunchInterval /= PrimeLaunchRate;
		}

		// After its hull, which has to be the same as that of the original
		if (IsImage)
		{
			Counts = false;
			Launches = null;
		}
		else if (PrimeTricks.Create(TrickKind) is { } trick)
		{
			Trick = trick;
			Trick.Setup(run, this);
		}

		MaxHull *= toughness;
		MaxShield *= toughness;
		MaxArmor *= toughness;

		Hull = MaxHull;
		_armor = MaxArmor;
		LaunchIn = LaunchInterval / 2.0;

		if (MaxShield > 0f)
			Shield = new ShieldCharge(MaxShield, ShieldDelay, MaxShield / ShieldFillTime);

		CollisionLayer = Layers.Enemies;
		CollisionMask = Layers.Obstacles;
		MotionMode = MotionModeEnum.Floating;

		Vector2 size = GetNode<CollisionShape2D>("CollisionShape2D").Shape.GetRect().Size;
		BodySize = size;
		Size = Mathf.Max(size.X, size.Y) / 2f;

		foreach (Node node in FindChildren("*", "Node2D", true, false))
		{
			if (node is GunMountScript mount)
				Mounts.Add(mount);
		}

		Lasers = GetNodeOrNull<LaserCycle>("Lasers");
	}

	public override void _Ready()
	{
		foreach (GunMountScript mount in Mounts)
		{
			mount.Gun.TargetMask = Layers.HitByEnemies;
			mount.Gun.FireRate *= FireRateFactor;

			// Times what is there, because some ships have turned their guns down
			if (IsPrime)
				mount.Gun.DamageFactor *= PrimeTricks.GetDamage(TrickKind);

			if (IsImage)
				mount.Gun.DamageFactor = 0f;
		}

		Lasers?.Setup(this, Mounts);

		// Before the outline, which has a look of its own
		if (IsPrime)
			PaintPrime();

		if (HasSmallGuns)
			AddChild(new SmallGuns(this, Run));

		if (HasStatus)
		{
			AddChild(new EnemyStatus(this));
			AddOutline();
		}

		if (Shield != null)
		{
			Bubble = new ShieldBubble(this, Shield, BubbleSize, Layers.EnemyShields)
			{
				IsDome = HasDome
			};
			AddChild(Bubble);
		}
	}

	// The same pictures in another color, also those of its turrets
	private void PaintPrime()
	{
		ShaderMaterial material = CreatePrimeMaterial();

		// The script of a gun hides that it is a sprite, so only ask for a picture
		foreach (Node node in FindChildren("*", "Sprite2D", true, false))
		{
			if (node is CanvasItem { Material: null } picture)
				picture.Material = material;
		}
	}

	public static ShaderMaterial CreatePrimeMaterial() => CreateTint(PrimeColor);

	protected static ShaderMaterial CreateTint(Color color)
	{
		var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://ui/prime.gdshader") };

		material.SetShaderParameter("tint", color);
		return material;
	}

	// Small ships are dark, and so is space
	private void AddOutline()
	{
		// Prime ones have one in their own color, however big they are
		if ((Size > OutlineSize && !IsPrime) || (!Counts && !IsImage) || IsObstacle || IsFriendly || Stage > 0 ||
			GetNodeOrNull<Sprite2D>("Sprite2D") is not { } sprite)
		{
			return;
		}

		Sprite2D outline = UiStyle.CreateOutline(
			sprite.Texture, IsPrime ? PrimeColor : OutlineColor);

		outline.ShowBehindParent = true;
		sprite.AddChild(outline);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_slowedFor > 0.0)
		{
			_slowedFor -= delta;

			if (_slowedFor <= 0.0)
				Modulate = Colors.White;
		}

		WarningLeft -= delta;
		_hurriedFor -= delta;
		_shockedFor -= delta;
		_markedFor -= delta;
		_quietFor -= delta;

		if (_weakFor > 0.0 && (_weakFor -= delta) <= 0.0)
			SetWeakness(1f);

		HideInClouds(delta);

		if (!_simulated || !IsAlive || Run.IsPaused)
			return;

		if (IsImage && !CopyOriginal())
			return;

		if (Age <= 0.0)
			Arrive();

		Age += delta;

		if (!IsShocked)
			Shield?.Recharge(delta);

		if (_stunnedFor > 0.0)
		{
			_stunnedFor -= delta;
			return;
		}

		if (_pullLeft > 0.0)
		{
			BePulled(delta);
			return;
		}

		if (IsFleeing)
		{
			FlyAway(delta);
			return;
		}

		if (LeavesTo is Vector2 exit)
		{
			Leave(exit, delta);
			return;
		}

		if (!IsAwake)
		{
			Doze(delta);
			return;
		}

		Trick?.Tick(delta);
		FindTarget(delta);

		if (Refuge is Vector2 refuge)
			Wait(refuge, delta);
		else
			Move(delta);

		// Those that found nothing to do for themselves
		if (Pilot != null && !_hasFlown && Speed > 0f && IsAlive)
			FlyByPilot(delta);

		if (Lasers != null && Lasers.Tick(delta, CanStartLasers))
			Warn(Lasers.WarnTime);

		if (Target == null || !IsAlive || !Run.Encounter.CanSee(this, Target))
			return;

		FireGuns(delta);
		LaunchMore(delta);
	}

	private void FindTarget(double delta)
	{
		if (Pilot != null)
		{
			_hasFlown = false;
			Pilot.Tick(delta);
			Target = Pilot.AimPoint;
			return;
		}

		_retargetIn -= delta;

		if (_retargetIn > 0.0 && IsInstanceValid(Target) && !Target.IsQueuedForDeletion())
			return;

		_retargetIn = RetargetInterval;

		// It has already shown where it is going to attack
		if (HuntsCraft && WarningLeft > 0.0 && IsInstanceValid(Target) && !Target.IsQueuedForDeletion())
			return;

		_gunTarget = GunsFightCraft ? PickCraft() : null;

		Node2D found = PickTarget();

		// A decoy of the players also works on those with a mind of their own
		if (found is not Decoy)
			found = Trick?.PickTarget() ?? found;

		Target = (HuntsCraft ? PickCraft() : null) ?? found;
	}

	// Null when there is nothing to attack
	protected virtual Node2D PickTarget() => Run.Encounter.Director.PickTarget(this);

	// =========================
	// TRICKS OF PRIME ENEMIES
	// =========================

	private double _hurriedFor;
	private float _hurry = 1f;

	// Host only. It fires this much faster for a moment.
	public void FireFaster(float speed, double seconds)
	{
		_hurry = speed;
		_hurriedFor = seconds;
	}

	private float FireSpeed => (_hurriedFor > 0.0 ? _hurry : 1f) * (Trick?.FireSpeed ?? 1f);

	// Host only. Whatever it launches comes right away.
	public void LaunchNow() => LaunchIn = 0.0;

	// Host only
	public void AddArmor(float amount) => _armor = Mathf.Min(_armor + amount, MaxArmor);

	// Host only. A part of the damage of another one. Nothing passes it on again, and no
	// augment works on it.
	public void TakeShare(float damage, DamageKind kind, Attacker attacker)
	{
		if (!CanBeHurt)
			return;

		float before = Life;

		attacker = attacker with { ItemId = Attacker.WithoutMount(attacker.ItemId) };
		WakeUp();
		Hurt(damage, kind, false);
		Run.CreditDamage(attacker, this, before - Life);

		if (!IsAlive)
			Run.CreditKill(attacker, this, kind);
	}

	// Host only. False when the original is gone, and the image with it.
	private bool CopyOriginal()
	{
		if (!IsInstanceValid(Original) || !Original.IsAlive || Original.IsQueuedForDeletion())
		{
			Run.RemoveImage(this);
			return false;
		}

		ShowState(Original.Hull, Original.Armor, Original.Shield?.Current ?? 0f);
		return true;
	}

	// =========================
	// HARPOONS AND MARKS
	// =========================

	// Everybody does this much more damage to a marked enemy
	private const float MarkPart = 0.15f;

	private const float HeaviestPull = 62f;
	private const float PullRoom = 60f;
	private const float CrashDamage = 20f;

	private double _markedFor;
	private float _markPower = 1f;
	private double _pullLeft;
	private float _pullSpeed;
	private Ship _puller;
	private int _pullerItem;

	public bool IsMarked => _markedFor > 0.0;

	// Called on every machine
	// Power is how much stronger than normal the painter is
	public void Mark(double seconds, float power)
	{
		_markPower = IsMarked ? Mathf.Max(_markPower, power) : power;
		_markedFor = Mathf.Max(_markedFor, seconds);
	}

	private double _weakFor;

	public bool IsWeak => _weakFor > 0.0;

	// Called on every machine. Its guns do less damage for a while. More of it only makes it
	// longer.
	public void Weaken(double seconds)
	{
		_weakFor = Mathf.Max(_weakFor, seconds);
		SetWeakness(Run.IsBoss(this) ? AugmentRules.WeakBossDamage : AugmentRules.WeakDamage);
	}

	private void SetWeakness(float factor)
	{
		foreach (GunMountScript mount in Mounts)
		{
			if (mount.Gun != null)
				mount.Gun.Weakness = factor;
		}
	}

	// Host only. Only small ones can be pulled.
	public void Pull(Ship ship, int itemId, float speed, double seconds)
	{
		if (Size > HeaviestPull || Stage > 0 || IsLeader || Speed <= 0f || !IsAlive)
			return;

		_puller = ship;
		_pullerItem = itemId;
		_pullSpeed = speed;
		_pullLeft = seconds;
	}

	private void BePulled(double delta)
	{
		_pullLeft -= delta;

		if (!IsInstanceValid(_puller) ||
			GlobalPosition.DistanceTo(_puller.GlobalPosition) < _puller.Radius + Size + PullRoom)
		{
			_pullLeft = 0.0;
			return;
		}

		Dash((_puller.GlobalPosition - GlobalPosition).Normalized() * _pullSpeed);

		// Into a rock
		if (GetSlideCollisionCount() == 0)
			return;

		_pullLeft = 0.0;
		TakeImpact(CrashDamage, new Attacker(_puller.OwnerId, _pullerItem));
	}

	// =========================
	// TWISTS
	// =========================

	// Host only, in its first tick
	protected virtual void Arrive()
	{
	}

	// Host only. It has already lost some of its hull and all of its armor.
	public virtual void ComeDamaged(float share)
	{
		Hull = Mathf.Max(MaxHull * share, 1f);
		_armor = 0f;
	}

	// Host only. Where it waits and only fires, null for its normal behaviour.
	public Vector2? Refuge { get; set; }

	private void Wait(Vector2 refuge, double delta)
	{
		FlyToward(refuge, delta);
		TurnToward(Target == null ? Velocity : Target.GlobalPosition - GlobalPosition, delta);
	}

	// =========================
	// LEAVING
	// =========================

	// Host only. Where it flies before it does anything else, for ships that
	// come out of a hangar.
	public Vector2? LeavesTo { get; set; }

	// Slow ones are pushed out
	private const float LeastExitSpeed = 126f;
	private const float ExitReached = 40f;

	private void Leave(Vector2 exit, double delta)
	{
		Vector2 way = exit - GlobalPosition;

		Dash(way.Normalized() * Mathf.Max(Speed, LeastExitSpeed));
		TurnToward(way, delta);

		if (way.Length() < ExitReached)
			LeavesTo = null;
	}

	// =========================
	// WAKING UP
	// =========================

	// Host only. Those that wait in a built arena stay where they are until they
	// see a ship, are hit, or hear another one wake up.
	public bool IsAwake { get; private set; } = true;

	// How far it sees a ship that nothing hides, and how close one is heard anyway
	private const float WakeSight = 1300f;
	private const float WakeHearing = 450f;

	// The others that wake up with it
	private const float WakeCall = 900f;

	private const double LookAroundInterval = 0.5;
	private double _lookAroundIn;

	public void FallAsleep()
	{
		IsAwake = false;
		_lookAroundIn = GD.RandRange(0.0, LookAroundInterval);
	}

	public void WakeUp()
	{
		if (IsAwake)
			return;

		IsAwake = true;

		foreach (Enemy other in Run.Enemies)
		{
			if (!other.IsAwake && other.GlobalPosition.DistanceTo(GlobalPosition) < WakeCall)
				other.WakeUp();
		}
	}

	private void Doze(double delta)
	{
		Fly(Vector2.Zero, delta);
		_lookAroundIn -= delta;

		if (_lookAroundIn > 0.0)
			return;

		_lookAroundIn = LookAroundInterval;

		foreach (Ship ship in Run.Ships)
		{
			float distance = ship.GlobalPosition.DistanceTo(GlobalPosition);

			if (distance < WakeHearing ||
				(distance < WakeSight && !ship.IsHidden && Run.Encounter.HasClearView(this, ship.GlobalPosition)))
			{
				WakeUp();
				return;
			}
		}
	}

	// Host only. Doesn't fight any more.
	public void Flee()
	{
		IsFleeing = true;
		_fleeLeft = FleeTime;
	}

	private void FlyAway(double delta)
	{
		Ship closest = Run.Ships
			.MinBy(ship => ship.GlobalPosition.DistanceSquaredTo(GlobalPosition));
		Vector2 way = closest == null
			? Vector2.Up.Rotated(Rotation)
			: (GlobalPosition - closest.GlobalPosition).Normalized();

		SpeedFactor = FleeSpeed;
		Fly(way * Speed * SpeedFactor, delta);
		TurnToward(way, delta);

		_fleeLeft -= delta;

		if (_fleeLeft <= 0.0)
			Run.JumpAway(this);
	}

	// =========================
	// MOVING
	// =========================

	// Host only, called every tick
	protected virtual void Move(double delta)
	{
	}

	// Around rocks, walls and ships
	protected void FlyToward(Vector2 goal, double delta)
	{
		if (Pilot != null)
		{
			FlyByPilot(delta);
			return;
		}

		Vector2 next = AvoidsObstacles ? FindWay(goal, delta) : goal;
		Vector2 direction = next - GlobalPosition;

		// Slows down on arrival instead of shaking around the goal, but not at
		// the points on the way there
		Vector2 velocity = next == goal
			? direction.LimitLength(Speed * SpeedFactor)
			: direction.Normalized() * Speed * SpeedFactor;

		if (AvoidsShips)
			velocity = SteerAroundShips(velocity, direction.Length());

		Fly(velocity, delta);
	}

	// How far it can hit something from. 0 for those that don't need a free line.
	protected virtual float AttackReach => FireRange;

	// Whether it keeps away from others that attack the same target
	public virtual bool SpreadsOut => true;

	// Host only, null as long as it hasn't attacked anybody
	public FiringSpot Firing { get; private set; }

	// The same for a place that it wants to fire from. When it can't do that there it
	// picks another one, see FiringSpot.
	protected void FlyToFight(Vector2 goal, double delta)
	{
		if (Pilot != null)
		{
			FlyByPilot(delta);
			return;
		}

		// Craft are somewhere else before it gets there
		if (AttackReach > 0f && Target is not (null or WingCraft))
		{
			Firing ??= new FiringSpot(this, Run);
			goal = Firing.Improve(goal, Target, AttackReach, delta);
		}

		FlyToward(goal, delta);
	}

	// Host only. For those that fly around their target: the other way, because it can't
	// fire from where it is going. False when it doesn't.
	public virtual bool TurnAround() => false;

	// The goal, or the next point of the way around what is in between
	private Vector2 FindWay(Vector2 goal, double delta)
	{
		_wayIn -= delta;

		bool isThere = _waypoint is Vector2 point &&
			point.DistanceTo(GlobalPosition) < WayReached;

		if (_wayIn <= 0.0 || isThere)
		{
			// Not all of them in the same tick
			_wayIn = WayInterval * GD.RandRange(0.8, 1.2);

			Vector2 next = Run.Encounter.Paths.FindNext(this, goal);
			_waypoint = next == goal ? null : next;
		}

		return _waypoint ?? goal;
	}

	// Turns early enough to fly past a ship instead of into it. Distance is how
	// far it wants to go in that direction.
	private Vector2 SteerAroundShips(Vector2 velocity, float distance)
	{
		if (velocity.Length() < 1f)
			return velocity;

		Vector2 direction = velocity.Normalized();

		foreach (var (place, radius) in GetBigOnes(PassTime))
		{
			Vector2 way = place - GlobalPosition;
			float room = radius + Size + PassRoom;
			float length = way.Length();
			float ahead = way.Dot(direction);

			// Behind it, far away, or behind the goal. Very close ones push it
			// away, see GetPushFromOthers.
			if (ahead <= 0f || length > room + PassLook || length <= room || ahead - room > distance)
				continue;

			float angle = direction.AngleTo(way);
			float needed = Mathf.Asin(room / length);

			if (Mathf.Abs(angle) >= needed)
				continue;

			// Past the side that is closer already. The same one every time when
			// it flies exactly at the middle.
			float side = Mathf.Abs(angle) > 0.02f ? Mathf.Sign(angle) : Id % 2 == 0 ? 1f : -1f;

			direction = direction.Rotated(-side * (needed - Mathf.Abs(angle)));
		}

		return direction * velocity.Length();
	}

	// Ships where they will be in some seconds, and what stands in the way
	private IEnumerable<(Vector2 Position, float Radius)> GetBigOnes(float seconds)
	{
		foreach (Ship ship in Run.Ships)
			yield return (ship.GlobalPosition + ship.LinearVelocity * seconds, ship.Radius);

		foreach (Enemy other in Run.Enemies)
		{
			if (other.IsInTheWay && other != this && other.IsAlive)
				yield return (other.GlobalPosition, other.Size);
		}
	}

	protected void Fly(Vector2 velocity, double delta)
	{
		// Standing still belongs to an attack, so that also counts for an invader
		if (Pilot != null && velocity != Vector2.Zero)
		{
			FlyByPilot(delta);
			return;
		}

		_hasFlown = true;
		velocity = (velocity + GetPushFromOthers()).LimitLength(Speed * SpeedFactor);

		if (AvoidsObstacles)
		{
			_steer = Mathf.MoveToward(_steer, FindDetour(velocity, delta), DetourTurn * (float)delta);
			velocity = velocity.Rotated(_steer);
		}

		velocity *= SlowFactor;

		Velocity = Velocity.MoveToward(velocity, Acceleration * (float)delta);
		MoveAndSlide();
	}

	// At full speed right away, and without looking where it goes
	protected void Dash(Vector2 velocity)
	{
		_hasFlown = true;
		Velocity = velocity;
		MoveAndSlide();
	}

	// How far it has to turn to get past what is in the way, in radians. Only for
	// what is close, the way around everything else comes from FindWay.
	private float FindDetour(Vector2 velocity, double delta)
	{
		_lookIn -= delta;

		if (_lookIn > 0.0 || velocity.Length() < 1f)
			return _detour;

		_lookIn = LookInterval;

		Vector2 direction = velocity.Normalized();

		// Stays on the side it has chosen, or takes the one that it already flies
		// to. Otherwise it would shake in front of the middle of a rock.
		float drift = Velocity.Length() > 1f ? direction.AngleTo(Velocity) : 0f;
		float side = _detour != 0f
			? Mathf.Sign(_detour)
			: Mathf.Abs(drift) > 0.05f ? Mathf.Sign(drift) : Id % 2 == 0 ? 1f : -1f;

		for (int i = 0; i <= DetourSteps; i++)
		{
			foreach (float angle in new[] { side * i * DetourStep, -side * i * DetourStep })
			{
				if (!IsWayClear(direction.Rotated(angle)))
					continue;

				_detour = angle;
				return _detour;
			}
		}

		return _detour;
	}

	// Looks along both edges of the body
	private bool IsWayClear(Vector2 direction)
	{
		Vector2 edge = direction.Orthogonal() * Size * 0.9f;
		Vector2 ahead = direction * (Size + LookDistance);
		PhysicsDirectSpaceState2D space = GetWorld2D().DirectSpaceState;

		foreach (Vector2 start in new[] { GlobalPosition + edge, GlobalPosition - edge })
		{
			var ray = PhysicsRayQueryParameters2D.Create(start, start + ahead, Layers.Obstacles);

			if (space.IntersectRay(ray).Count > 0)
				return false;
		}

		return true;
	}

	// Keeps enemies from sitting on top of each other, or on ships
	private Vector2 GetPushFromOthers()
	{
		Vector2 push = Vector2.Zero;

		if (AvoidsShips)
		{
			foreach (var (place, radius) in GetBigOnes(0f))
				push += GetPush(GlobalPosition - place, Size + radius + ShipRoom);
		}

		foreach (Enemy other in Run.Enemies)
		{
			if (other == this || !other.Counts)
				continue;

			push += GetPush(
				GlobalPosition - other.GlobalPosition,
				Size + other.Size + PersonalSpace
			);
		}

		return push;
	}

	// Stronger the more of the room is taken, full speed at half of it
	private Vector2 GetPush(Vector2 away, float room)
	{
		float overlap = Mathf.Max(room - away.Length(), 0f);
		return away.Normalized() * Speed * SpeedFactor * Mathf.Min(overlap / (room / 2f), 1f);
	}

	protected void TurnToward(Vector2 direction, double delta)
	{
		// Some look where they fly, and an invader can stand still
		if (Pilot != null && direction.LengthSquared() < 1f)
			return;

		// Drawn pointing up
		float angle = direction.Angle() + Mathf.Pi / 2f;
		Rotation = Mathf.RotateToward(Rotation, angle, TurnSpeed * (float)delta);
	}

	// =========================
	// FIGHTING
	// =========================

	// Enemies that don't fire all the time change these
	protected virtual bool WantsToFire => true;
	protected virtual bool WantsToLaunch => true;

	// Whether an invader decides when it launches. Not when the attack has begun before that.
	protected virtual bool WaitsForTrigger => true;

	// The same for a single gun, when they don't all fire together
	protected virtual bool MayFire(int mount) => true;

	// Host only, asked when its lasers have rested. Asking the director takes the turn.
	protected virtual bool CanStartLasers()
	{
		return Target != null &&
			!IsQuiet &&
			TargetDistance < FireRange &&
			Run.Encounter.CanSee(this, Target) &&
			Run.Encounter.Director.MayAttack(this);
	}

	// Host only, called when something hurts it
	protected virtual void OnHit()
	{
	}

	// Shows everyone which way it is going to attack
	protected void Warn(double seconds)
	{
		Run.SendWarning(this, seconds);
	}

	// Called on every machine
	public void ShowWarning(double seconds)
	{
		WarningLeft = seconds;
		Lasers?.OnWarned();
	}

	private void FireGuns(double delta)
	{
		bool isAtCraft = IsInstanceValid(_gunTarget) && _gunTarget.IsAlive && !_gunTarget.IsQueuedForDeletion();
		Vector2 aim = isAtCraft ? _gunTarget.GlobalPosition : Target.GlobalPosition;
		float distance = GlobalPosition.DistanceTo(aim);
		bool wantsToFire = distance < FireRange && WantsToFire && !IsQuiet && Pilot?.MayShoot != false;
		bool isBusy = false;

		if (ShotSpeed > 0f)
			aim += (isAtCraft ? _gunTarget.Velocity : TargetVelocity) * distance / ShotSpeed;

		for (int i = 0; i < Mounts.Count; i++)
		{
			GunMountScript mount = Mounts[i];
			mount.AimAt(aim, delta);

			float wanted = mount.GlobalPosition.AngleToPoint(aim) + Mathf.Pi / 2f;
			bool isAimed =
				Mathf.Abs(Mathf.AngleDifference(mount.GlobalRotation, wanted)) < AimTolerance;

			// Asked last, because asking takes the turn. A laser has already asked, and
			// once it is on it stays on, also when the ship has flown out of it.
			bool fires = Lasers != null && mount.Gun is GrowingBeamGun
				? Lasers.IsBurning(mount) && !IsQuiet
				: wantsToFire && isAimed && MayFire(i) && Run.Encounter.Director.MayAttack(this);

			isBusy |= mount.Gun is not GrowingBeamGun && (fires || mount.Gun.CooldownLeft > 0.0);

			// Lasers count their own time
			if (mount.Gun.TryFire(fires, mount.Gun is GrowingBeamGun ? delta : delta * FireSpeed))
			{
				Run.FireGun(Id, Mounts, i);
				Trick?.OnFired();
			}
		}

		Pilot?.CountFire(isBusy, FireRhythm, delta);
	}

	// What an invader launches flies at whoever they aim at, and its hits are theirs
	protected void HandOver(Enemy launched)
	{
		if (Pilot == null)
			return;

		launched.LaunchedBy = PilotCode;

		if (launched is Missile missile)
			missile.Chosen = Pilot.FindPrey();
	}

	private void LaunchMore(double delta)
	{
		if (Launches == null || IsQuiet || (RestsWhileProtected && IsProtected))
			return;

		LaunchIn -= delta * FireSpeed;

		if (LaunchIn > 0.0 || !WantsToLaunch)
			return;

		// The rest of a salvo comes by itself
		if (_launchedInRow == 0 && WaitsForTrigger && !MayStrike)
			return;

		_launchedInRow++;
		LaunchIn = SalvoInterval;

		if (_launchedInRow >= LaunchCount)
		{
			_launchedInRow = 0;
			LaunchIn = LaunchInterval;
		}

		_launched.RemoveAll(enemy => !IsInstanceValid(enemy));

		// Ships only come when there is room for them, missiles always
		bool hasRoom = !GameData.GetEnemy(Launches).Counts || Run.Encounter.HasRoom;

		if (_launched.Count < MaxLaunched && hasRoom)
		{
			Enemy launched = Run.SpawnEnemy(Launches, GlobalPosition, Rotation);

			if (launched is Missile missile && Target is WingCraft craft)
				missile.Prey = craft;

			HandOver(launched);
			_launched.Add(launched);
		}
	}

	protected bool IsStunned => _stunnedFor > 0.0;

	// Something keeps it from firing for a moment
	protected bool IsQuiet => _quietFor > 0.0 || Trick?.MayFire == false;

	// Host only. It does nothing at all for a while.
	public virtual void Stun(double seconds)
	{
		// A short one never ends a long one
		_stunnedFor = Mathf.Max(_stunnedFor, seconds);
		Velocity = Vector2.Zero;
		Lasers?.Break();
	}

	public void TakeDamage(
		float damage,
		DamageKind kind = DamageKind.Normal,
		Attacker attacker = default,
		bool ignoresShields = false)
	{
		if (IsImage)
		{
			Run.RemoveImage(this);
			return;
		}

		bool wasAlive = IsAlive;
		float before = Life;
		float shield = Shield?.Current ?? 0f;
		ShipAugments augments = Run.FindAugments(attacker.PlayerId);

		if (augments != null)
			damage *= augments.GetFactor(attacker.ItemId, this);

		WakeUp();

		if (Trick != null && CanBeHurt)
			damage = Trick.Share(damage * Trick.GetFactor(kind), kind, attacker);

		if (IsMarked)
			damage *= 1f + MarkPart * _markPower;

		// Asked before the hit, which can break the shield
		float bypass = augments?.GetBypass(attacker.ItemId, this) ?? 0f;

		Hurt(damage * (1f - bypass), kind, ignoresShields);

		if (bypass > 0f && CanBeHurt)
			HurtHull(damage * bypass, kind);

		Run.CreditDamage(attacker, this, before - Life);
		TellTrick(before - Life, kind, attacker);

		if (augments != null)
		{
			shield -= Shield?.Current ?? 0f;
			augments.OnHit(attacker.ItemId, this, shield, before - Life - shield);
		}

		if (wasAlive && !IsAlive)
			Run.CreditKill(attacker, this, kind);
	}

	// From a collision. Goes right to the hull, past shield and armor.
	public void TakeImpact(float damage, Attacker attacker)
	{
		if (IsImage)
		{
			Run.RemoveImage(this);
			return;
		}

		WakeUp();

		if (!CanBeHurt)
			return;

		float before = Life;

		HurtHull(damage, DamageKind.Normal);
		Run.CreditDamage(attacker, this, before - Life);
		TellTrick(before - Life, DamageKind.Normal, attacker);

		if (!IsAlive)
			Run.CreditKill(attacker, this);
	}

	private void TellTrick(float lost, DamageKind kind, Attacker attacker)
	{
		if (IsAlive && lost > 0f)
			Trick?.OnHurt(lost, kind, attacker);
	}

	// Everything that is between it and its end
	private float Life => Hull + _armor + (Shield?.Current ?? 0f);

	// The same as a part of what it has at the start
	public float LifePart => Life / Mathf.Max(MaxHull + MaxArmor + (Shield?.Max ?? 0f), 1f);

	// Host only: the damage of the last hit that was more than it needed
	public float Overkill { get; private set; }

	protected virtual void Hurt(float damage, DamageKind kind, bool ignoresShields)
	{
		if (!CanBeHurt)
			return;

		if (Shield != null && !ignoresShields)
			damage = Shield.Absorb(damage, kind);

		HurtHull(HurtArmor(damage, kind), kind);
	}

	protected bool CanBeHurt => IsAlive && !IsProtected;

	// Returns the damage that gets through.
	protected float HurtArmor(float damage, DamageKind kind)
	{
		return DamageRules.Absorb(ref _armor, damage, DamageRules.VersusArmor(kind));
	}

	protected void HurtHull(float damage, DamageKind kind)
	{
		float factor = DamageRules.VersusHull(kind);

		Overkill = Mathf.Max(damage - Hull / factor, 0f);
		Hull = Mathf.Max(Hull - damage * factor, 0f);

		if (IsAlive)
			OnHit();
		else
			Run.DestroyEnemy(this);
	}

	public bool IsDamaged => Hull < MaxHull || _armor < MaxArmor;

	// Host only. First the armor and then the hull.
	public void Mend(float amount)
	{
		float armor = Mathf.Min(amount, MaxArmor - _armor);

		_armor += armor;
		Hull = Mathf.Min(Hull + amount - armor, MaxHull);
	}

	// Host only, when its hull is gone
	public virtual void OnDestroyed()
	{
	}

	// Clients only
	public void ShowState(float hull, float armor, float shield)
	{
		Hull = hull;
		_armor = armor;

		if (Shield != null)
			Shield.Current = shield;
	}

	// What is left of its speed
	protected float SlowFactor => _slowedFor > 0.0 ? _slowedTo : 1f;

	// Called on every machine
	public void Slow(double seconds) => Slow(seconds, SlowedSpeed);

	// Factor is what is left of its speed
	public void Slow(double seconds, float factor)
	{
		_slowedTo = _slowedFor > 0.0 ? Mathf.Min(_slowedTo, factor) : factor;
		_slowedFor = Mathf.Max(_slowedFor, seconds);
		Modulate = SlowedColor;
	}

	// How small an enemy has to be to be pushed around or kept from firing
	private const float SmallSize = 62f;

	// Seconds until the same one can be kept from firing again
	private const double QuietPause = 4.0;
	private double _lastQuiet = -QuietPause;

	// Host only. Small ones can't fire for a moment.
	public void KeepQuiet(double seconds)
	{
		if (Size > SmallSize || Age - _lastQuiet < QuietPause)
			return;

		_lastQuiet = Age;
		_quietFor = seconds;
	}

	// Host only, again and again for as long as something keeps it from firing
	public void Silence(double seconds)
	{
		if (Size <= SmallSize)
			_quietFor = Mathf.Max(_quietFor, seconds);
	}

	// Host only
	public void BreakShield() => Shield?.Drain();

	// Up to this mass a push works at its full strength. What is heavier hardly moves, or
	// a fast gun could hold a Cruiser where it is.
	private const float ShoveMass = 0.28f;

	// Whether something from outside can move it a bit. Not what belongs to a boss, to
	// another ship or to the party.
	private bool CanBeMoved =>
		IsAlive && !IsFriendly && !IsObstacle && Stage == 0 && !IsLeader && this is not CruiserPart &&
		(Speed > 0f || this is Mine);

	// Host only. Away from where a shot came from.
	public void Shove(Vector2 push)
	{
		if (!CanBeMoved)
			return;

		float part = Mathf.Min(ShoveMass / GameData.GetMass(this), 1f);
		Velocity += push * part * part;
	}

	// Host only. Moves it a bit besides its own flying, and never into a wall.
	public void Drag(Vector2 motion)
	{
		if (CanBeMoved)
			MoveAndCollide(motion);
	}

	// Its shield doesn't recharge
	public bool IsShocked => _shockedFor > 0.0;

	// Called on every machine
	public void Shock(double seconds)
	{
		_shockedFor = Mathf.Max(_shockedFor, seconds);

		if (Shield == null)
			return;

		ClingingEffect.AddTo(
			this,
			Effects.Load("res://weapons/effects/shocked.tscn"),
			_shockedFor
		);
	}

	// =========================
	// PROTECTION
	// =========================

	// Worked out on every machine, so nothing is sent for it
	public bool IsProtected =>
		IsShut || Run.Enemies.Any(other => other != this && other.IsAlive && other.Protects(this));

	// Those that have to be destroyed before this one can be hurt
	public IEnumerable<ShieldTender> Tenders =>
		Run.Enemies.OfType<ShieldTender>().Where(tender => tender.IsAlive && tender.Protects(this));

	// Protects itself for a while, without anybody else
	protected virtual bool IsShut => false;

	public virtual bool Protects(Enemy other)
	{
		return Stage > 0 && other.Stage > Stage;
	}
}
