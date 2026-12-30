using System.Linq;
using Godot;

// What everybody sees when an augment works. Runs on every machine with the same values,
// and only the shots of the host do damage. What changes the ship itself was already done
// by ShipAugments.
public static class AugmentEffects
{
	private const double GlowSeconds = 1.0;

	// A bit longer than until the next message about it
	private const double FlameSeconds = 1.2;

	private static readonly Color IceColor = new(0.2f, 0.7f, 1.7f);
	private static readonly Color FireColor = new(2.4f, 0.9f, 0.3f);

	// Quieter than the utility items that have these sounds
	private const float Quieter = -5f;

	public static void Show(Run run, Ship ship, Augment augment, float strength, Vector2 position, long[] targets)
	{
		float volume = FightSounds.GetVolume(ship.OwnerId) + Quieter;

		switch (augment)
		{
			// For most of them strength is the damage, see ShipAugments
			case Augment.PlasmaFire:
				foreach (Enemy enemy in FindTargets(run, targets))
					ClingingEffect.AddTo(enemy, Effects.Load("res://weapons/effects/burning.tscn"), FlameSeconds);

				break;

			case Augment.Electrified:
				FightSounds.Play(FightSound.Zap, position, volume + Quieter);
				ThrowLightning(run, ship, strength, position, targets);
				break;

			case Augment.DeepFrost when targets.Length > 0:
				foreach (Enemy enemy in FindTargets(run, targets))
				{
					enemy.Slow(AugmentRules.ColdTime, AugmentRules.ColdSpeed);
					ClingingEffect.AddTo(enemy, Effects.Load("res://weapons/effects/frost.tscn"));
				}

				break;

			case Augment.DeepFrost:
				Burst(run, ship, strength, position, AugmentRules.SplinterRadius, DamageKind.Kinetic, IceColor);
				break;

			case Augment.ChainReaction:
				Burst(run, ship, strength, position, AugmentRules.ChainRadius, DamageKind.Normal, FireColor);
				break;

			case Augment.Overkill:
				foreach (Enemy enemy in FindTargets(run, targets))
					run.AddEffect(new Streak(position, enemy.Position));

				break;

			case Augment.Undertow:
				run.AddEffect(new PullRing(position, AugmentRules.PullRange));
				break;

			// Only this makes them weaker, also for the host
			case Augment.Suppression:
				foreach (Enemy enemy in FindTargets(run, targets))
					enemy.Weaken(AugmentRules.WeakTime);

				break;

			case Augment.Rampage:
				// Only the weapon itself, the targets are its mount
				foreach (GunMountScript mount in ship.Mounts.Where(mount => mount.Gun != null && targets.Contains(mount.MountId)))
					RampageOutline.Show(mount.Gun, strength / AugmentRules.RampageMost);

				break;

			case Augment.Recycler:
				FightSounds.Play(FightSound.Collect, position, volume);
				ClingingEffect.AddTo(ship, Effects.Load("res://weapons/effects/charging.tscn"), GlowSeconds);
				break;
		}
	}

	// On other machines somebody can be gone already
	private static Enemy[] FindTargets(Run run, long[] ids) =>
		ids.Select(run.FindEnemy).Where(enemy => enemy != null).ToArray();

	private static void Burst(
		Run run,
		Ship ship,
		float damage,
		Vector2 position,
		float radius,
		DamageKind kind,
		Color color)
	{
		Explosion explosion = Explosion.Create(position, radius, color);

		explosion.Damage = damage;
		explosion.Kind = kind;
		explosion.OwnerId = ship.OwnerId;
		explosion.ItemId = Attacker.Augment;
		explosion.CollisionMask = Layers.HitByPlayers & ~Layers.Gas;
		explosion.DealsDamage = run.Multiplayer.IsServer();
		explosion.Volume = Quieter;
		run.AddEffect(explosion);
	}

	private static void ThrowLightning(Run run, Ship ship, float damage, Vector2 position, long[] targets)
	{
		var burst = Effects.Load("res://weapons/storm_burst.tscn").Instantiate<StormBurst>();

		burst.Position = position;
		burst.Damage = damage;
		burst.Kind = DamageKind.Energy;
		burst.OwnerId = ship.OwnerId;
		burst.ItemId = Attacker.Augment;
		burst.DealsDamage = run.Multiplayer.IsServer();
		burst.Chosen = FindTargets(run, targets);
		run.AddEffect(burst);
	}
}
