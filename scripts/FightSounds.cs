using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Plays everything that can be heard in a fight. Every machine does this by
// itself from what it shows, so nothing is sent for it. Part of the run scene.
public partial class FightSounds : Node
{
	// Set in default_bus_layout.tres. Both go through Combat.
	public const string EffectsBus = "Effects";
	private const string WarningsBus = "Warnings";

	// How many sounds with a place there can be, and how many of the same one
	private const int PlayerCount = 36;
	private const int WarningPlayers = 4;
	private const int MostOfOne = 4;

	// Seconds between two of the same sound. Closer together they would only
	// sound like one that is too loud.
	private const double SamePause = 0.045;

	private const float PitchChange = 0.05f;

	// How far away something can be heard, and how fast it gets quieter
	private const float MaxDistance = 2600f;
	private const float Attenuation = 1.4f;

	// Louder and quieter than in the file, in decibels
	private const float EnemyVolume = -4f;
	private const float TeammateVolume = -7f;

	// While a warning plays, everything else is this much quieter
	private const float DuckedVolume = -7f;
	private const float DuckSpeed = 60f;
	private const double DuckTime = 0.5;

	// Explosions up to these sizes are small and medium
	private const float SmallBlast = 110f;
	private const float MediumBlast = 200f;

	// When the hull counts as low, and when it is fine again
	private const float LowHull = 0.3f;
	private const float FineHull = 0.4f;

	// How close missiles and torpedoes are when they get a warning, and how
	// often that comes
	private const float MissileDistance = 480f;
	private const float TorpedoDistance = 700f;
	private const double MissilePause = 0.9;
	private const double TorpedoPause = 1.4;

	// Other warnings are only for what happens this close
	private const float WarningDistance = 1700f;

	private const double EmptyPause = 0.7;

	// Guns that take at least this many seconds between two shots can be heard
	// when they are ready again
	private const float SlowReload = 1f;

	// From the left or the right only when there is one screen. In split screen everybody hears
	// the same speakers, and what is on the left for one is on the right for another. Everything
	// comes from the middle then, and only gets quieter further away.
	public static float Panning => Seats.IsSplit ? 0f : 1f;

	private static FightSounds _instance;

	private readonly Dictionary<FightSound, AudioStream> _streams = new();
	private readonly Dictionary<AudioStream, double> _lastPlayed = new();
	private readonly List<AudioStreamPlayer2D> _players = new();
	private readonly List<AudioStreamPlayer> _warnings = new();

	private double _time;
	private double _duckLeft;
	private float _duck;

	// The ship of somebody at this PC, and what it was like in the last frame
	private sealed class OwnShip
	{
		public AudioStreamPlayer Engine;
		public Ship Ship;
		public bool WasBroken;
		public bool IsLow;
		public int LastHull;
		public int LastArmor;
		public float Thrust;
		public double EmptyIn;
		public readonly HashSet<Gun> Reloading = new();
	}

	private readonly Dictionary<Seat, OwnShip> _own = new();

	// These are for all of them together, or everybody would hear the same warning twice
	private double _missileIn;
	private double _torpedoIn;
	private int _lastSecond;

	public override void _Ready()
	{
		_instance = this;

		foreach (FightSound sound in Enum.GetValues<FightSound>())
			_streams[sound] = Load(sound.ToString().ToSnakeCase());

		for (int i = 0; i < PlayerCount; i++)
		{
			var player = new AudioStreamPlayer2D
			{
				Bus = EffectsBus,
				MaxDistance = MaxDistance,
				Attenuation = Attenuation,
				PanningStrength = Panning
			};

			_players.Add(player);
			AddChild(player);
		}

		for (int i = 0; i < WarningPlayers; i++)
		{
			var player = new AudioStreamPlayer { Bus = WarningsBus };

			_warnings.Add(player);
			AddChild(player);
		}
	}

	private OwnShip Find(Seat seat)
	{
		if (_own.TryGetValue(seat, out OwnShip own))
			return own;

		own = _own[seat] = new OwnShip { Engine = CreateLoop("engine_loop") };
		return own;
	}

	private AudioStreamPlayer CreateLoop(string file)
	{
		var player = new AudioStreamPlayer
		{
			Bus = EffectsBus,
			Stream = MakeLoop(Load(file)),
			VolumeDb = -80f
		};

		AddChild(player);
		return player;
	}

	public override void _ExitTree()
	{
		_instance = null;
		SetDuck(0f);
	}

	private static AudioStream Load(string file)
	{
		return GD.Load<AudioStream>($"res://audio/fight/{file}.wav");
	}

	// The same sound, but it starts over when it ends
	public static AudioStream MakeLoop(AudioStream stream)
	{
		if (stream is AudioStreamWav wav)
		{
			wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
			wav.LoopBegin = 0;
			wav.LoopEnd = Mathf.RoundToInt(wav.GetLength() * wav.MixRate);
		}

		return stream;
	}

	// =========================
	// PLAYING
	// =========================

	// Works from anywhere, and does nothing outside of a run.
	public static void Play(FightSound sound, Vector2 position, float volume = 0f)
	{
		_instance?.Start(_instance._streams[sound], position, volume);
	}

	// For the shot of a gun. Owner is the player, 0 for enemies.
	public static void PlayShot(AudioStream sound, Vector2 position, long ownerId)
	{
		if (_instance == null || sound == null)
			return;

		_instance.Start(sound, position, GetVolume(ownerId));
	}

	public static float GetVolume(long ownerId)
	{
		if (ownerId == 0)
			return EnemyVolume;

		return Seats.IsHere(ownerId) ? 0f : TeammateVolume;
	}

	public static void PlayBlast(BlastKind kind, float radius, Vector2 position, float volume)
	{
		FightSound? sound = kind switch
		{
			BlastKind.Bump => FightSound.Bump,
			BlastKind.JumpWarning => FightSound.JumpWarning,
			BlastKind.Jump => FightSound.Jump,
			BlastKind.Collect => FightSound.Collect,
			BlastKind.Silent => null,
			_ => radius <= SmallBlast
				? FightSound.ExplosionSmall
				: radius <= MediumBlast ? FightSound.ExplosionMedium : FightSound.ExplosionLarge
		};

		if (sound is { } found)
			Play(found, position, volume);
	}

	// For what concerns everybody, no matter where it is
	public static void PlayWarning(FightSound sound)
	{
		_instance?.Warn(sound);
	}

	// An enemy shows where it is going to attack
	public static void PlayAttackWarning(Enemy enemy)
	{
		if (_instance?.IsCloseToOwn(enemy) != true)
			return;

		// There are too many of those for a real warning
		if (enemy is Dart)
		{
			Play(FightSound.EnemyMissile, enemy.GlobalPosition);
			return;
		}

		_instance.Warn(enemy is Lancer or TorpedoBomber or Reaver or HiveHead ? FightSound.WarnAim : FightSound.WarnCharge);
	}

	private bool IsCloseToOwn(Enemy enemy)
	{
		return _own.Values.Any(own =>
			IsInstanceValid(own.Ship) && enemy.GlobalPosition.DistanceTo(own.Ship.GlobalPosition) <= WarningDistance);
	}

	private void Start(AudioStream stream, Vector2 position, float volume)
	{
		if (_time - _lastPlayed.GetValueOrDefault(stream, -1.0) < SamePause)
			return;

		AudioStreamPlayer2D[] same = _players
			.Where(other => other.Playing && other.Stream == stream)
			.ToArray();

		// The one that has played the longest stops for a new one
		AudioStreamPlayer2D player = same.Length >= MostOfOne
			? same.MaxBy(other => other.GetPlaybackPosition())
			: _players.Find(other => !other.Playing) ??
				_players.MaxBy(other => other.GetPlaybackPosition());

		_lastPlayed[stream] = _time;
		player.Stream = stream;
		player.Position = position;
		player.VolumeDb = volume;
		player.PitchScale = 1f + (float)GD.RandRange(-PitchChange, PitchChange);
		player.Play();
	}

	// These have no place, because they are about the own ship
	private void Warn(FightSound sound)
	{
		StartOwn(sound);
		_duckLeft = DuckTime;
	}

	private void StartOwn(FightSound sound)
	{
		AudioStreamPlayer player =
			_warnings.Find(other => !other.Playing) ??
			_warnings.MaxBy(other => other.GetPlaybackPosition());

		player.Stream = _streams[sound];
		player.Play();
	}

	public override void _Process(double delta)
	{
		_time += delta;
		_duckLeft -= delta;
		_missileIn -= delta;
		_torpedoIn -= delta;
		SetDuck(Mathf.MoveToward(_duck, _duckLeft > 0.0 ? DuckedVolume : 0f, DuckSpeed * (float)delta));
	}

	private void SetDuck(float volume)
	{
		_duck = volume;
		AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(EffectsBus), volume);
		MusicPlayer.SetDuck(volume * 0.7f);
	}

	// =========================
	// THE OWN SHIP
	// =========================

	// Called every frame during a fight, for everybody at this PC. Ship is null without one,
	// and active is the gun that the player fires.
	public void Watch(
		Seat seat,
		Run run,
		Ship ship,
		int hull,
		int maxHull,
		int armor,
		Gun active,
		bool wantsToFire,
		float thrust,
		double delta)
	{
		OwnShip own = Find(seat);

		HearEngine(own, ship == null || run.IsPaused ? 0f : thrust, ship != null, delta);

		if (ship != own.Ship)
		{
			own.Ship = ship;
			own.LastHull = hull;
			own.LastArmor = armor;
			own.WasBroken = false;
			own.IsLow = hull < maxHull * LowHull;
			own.Reloading.Clear();
		}

		HearCountdown(run.Encounter);

		if (ship == null)
			return;

		HearShield(own, ship);
		HearHull(own, ship, hull, maxHull, armor);
		HearGuns(own, ship, active, wantsToFire && !run.IsPaused, delta);
		HearMissiles(run, ship);
	}

	// After a fight
	public void Stop()
	{
		foreach (OwnShip own in _own.Values)
			Silence(own);

		_lastSecond = int.MaxValue;
	}

	// Somebody doesn't play any more
	public void Forget(Seat seat)
	{
		if (!_own.Remove(seat, out OwnShip own))
			return;

		own.Engine.QueueFree();
	}

	private static void Silence(OwnShip own)
	{
		own.Ship = null;
		own.Engine.Stop();
	}

	// Several engines at once are quieter, because all of them are heard as if they were close
	private float EngineQuieter => (_own.Count - 1) * -2.5f;

	private void HearEngine(OwnShip own, float thrust, bool hasShip, double delta)
	{
		AudioStreamPlayer engine = own.Engine;

		if (hasShip && !engine.Playing)
			engine.Play();

		// Gets going and quiet again slowly, like a heavy ship
		own.Thrust = Mathf.MoveToward(own.Thrust, Mathf.Abs(thrust), (float)delta * 1.6f);
		engine.VolumeDb = hasShip ? Mathf.Lerp(-30f, -11f, own.Thrust) + EngineQuieter : -80f;
		engine.PitchScale = Mathf.Lerp(0.75f, 1.1f, own.Thrust);
	}

	private void HearShield(OwnShip own, Ship ship)
	{
		bool isBroken = ship.Shield?.IsBroken == true;

		if (isBroken != own.WasBroken)
			Warn(isBroken ? FightSound.WarnShieldBroken : FightSound.WarnShieldBack);

		own.WasBroken = isBroken;
	}

	private void HearHull(OwnShip own, Ship ship, int hull, int maxHull, int armor)
	{
		if (hull < own.LastHull)
			Play(FightSound.HurtHull, ship.GlobalPosition);
		else if (armor < own.LastArmor)
			Play(FightSound.HurtArmor, ship.GlobalPosition);

		own.LastHull = hull;
		own.LastArmor = armor;

		if (!own.IsLow && hull < maxHull * LowHull)
		{
			own.IsLow = true;
			Warn(FightSound.WarnLowHull);
		}
		else if (hull > maxHull * FineHull)
		{
			own.IsLow = false;
		}
	}

	private void HearGuns(OwnShip own, Ship ship, Gun active, bool wantsToFire, double delta)
	{
		foreach (GunMountScript mount in ship.Mounts)
		{
			if (mount.Weapon is not { IsAutomatic: false } || mount.Gun is not { } gun)
				continue;

			if (gun.CooldownLeft > 0.0 && 1f / gun.FireRate >= SlowReload)
				own.Reloading.Add(gun);
			else if (own.Reloading.Remove(gun) && gun.HasAmmo)
				StartOwn(FightSound.Reloaded);
		}

		own.EmptyIn -= delta;

		bool isEmpty =
			active != null &&
			(!active.HasAmmo || !ship.Power.Has(active.NeededPower));

		if (!wantsToFire || !isEmpty || active.CooldownLeft > 0.0 || own.EmptyIn > 0.0)
			return;

		own.EmptyIn = EmptyPause;
		StartOwn(FightSound.Empty);
	}

	private void HearMissiles(Run run, Ship ship)
	{
		foreach (Enemy enemy in run.Enemies)
		{
			if (enemy is not Missile || !enemy.IsAlive)
				continue;

			float distance = enemy.GlobalPosition.DistanceTo(ship.GlobalPosition);

			// Stays where it is, so it is only dangerous for those next to it
			if (enemy is TrebuchetBomb bomb && distance > bomb.ExplosionRadius * 1.5f)
				continue;

			if (enemy is Torpedo)
			{
				if (_torpedoIn <= 0.0 && distance < TorpedoDistance)
				{
					_torpedoIn = TorpedoPause;
					Warn(FightSound.WarnTorpedo);
				}
			}
			else if (_missileIn <= 0.0 && distance < MissileDistance)
			{
				_missileIn = MissilePause;
				Warn(FightSound.WarnMissile);
			}
		}
	}

	// The last seconds of a fight with a time limit
	private void HearCountdown(CombatEncounter encounter)
	{
		int second = encounter is { TimeLeft: > 0f }
			? Mathf.CeilToInt(encounter.TimeLeft)
			: int.MaxValue;

		if (second < _lastSecond && second <= 5)
			Warn(FightSound.WarnLastSeconds);

		_lastSecond = second;
	}
}
