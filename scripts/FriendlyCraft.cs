using System.Linq;
using Godot;

// A sentry turret that fights for a player. Simulated by the host like an enemy,
// only on the other side.
public partial class FriendlyCraft : Enemy
{
	private static readonly Color LineColor = new(0.5f, 1f, 0.7f);

	// Seconds until it is gone, 0 when it stays
	[Export]
	public double Lifetime = 0.0;

	// Without one nothing can hit it
	[Export]
	public bool HasHitbox = true;

	// Host only. The ship that it belongs to.
	public Ship Home { get; private set; }

	public override bool IsFriendly => true;
	public override bool HasArrow => false;
	public override bool TakesTurns => false;

	// Charges the shields of the party that are this close, for the one with that option
	[Export]
	public float ShieldPerSecond = 0f;

	private const float ChargeReach = 350f;
	private static readonly Color ChargeColor = new(0.5f, 1.2f, 2.2f);

	private double _age;

	public override void _Ready()
	{
		base._Ready();

		// Enemy shots hit it, and ships fly over it
		CollisionLayer = HasHitbox ? Layers.Decoys : 0;

		foreach (GunMountScript mount in Mounts)
		{
			mount.Gun.TargetMask = Layers.HitByPlayers;
			mount.Gun.Kind = DamageKind.Kinetic;
		}

		if (GetNodeOrNull<Sprite2D>("Sprite2D") is not { } sprite)
			return;

		Sprite2D outline = UiStyle.CreateOutline(sprite.Texture, LineColor);

		outline.ShowBehindParent = true;
		sprite.AddChild(outline);
	}

	// Host only. Power is how much stronger than normal it is, and the item is what it
	// came from, see Attacker.
	public void BelongTo(Ship home, float power, int itemId)
	{
		Home = home;

		foreach (GunMountScript mount in Mounts)
		{
			mount.Gun.OwnerId = home.OwnerId;
			mount.Gun.ItemId = itemId;
			mount.Gun.DamageFactor = power;
		}
	}

	protected override Node2D PickTarget()
	{
		if (!IsInstanceValid(Home))
			return null;

		Enemy[] options = Run.Enemies
			.Where(enemy =>
				enemy.IsAlive &&
				!enemy.IsFriendly &&
				!enemy.IsObstacle &&
				!enemy.IsProtected &&
				!enemy.IsUnseen &&
				enemy.GlobalPosition.DistanceTo(GlobalPosition) < FireRange)
			.ToArray();

		return Home.FocusTarget is { } focus && options.Contains(focus)
			? focus
			: options.MinBy(enemy => enemy.GlobalPosition.DistanceSquaredTo(GlobalPosition));
	}

	protected override void Move(double delta)
	{
		_age += delta;

		if (!IsInstanceValid(Home) || (Lifetime > 0.0 && _age > Lifetime))
		{
			Run.JumpAway(this);
			return;
		}

		if (ShieldPerSecond <= 0f)
			return;

		foreach (Ship ship in Run.Ships)
		{
			if (!Charges(ship))
				continue;

			float got = ship.Shield.Give(ShieldPerSecond * (float)delta);

			if (ship != Home)
				Run.CreditShield(Home.OwnerId, got);
		}
	}

	private bool Charges(Ship ship)
	{
		return ship.Shield != null && ship.GlobalPosition.DistanceTo(GlobalPosition) < ChargeReach;
	}

	public override void _Process(double delta)
	{
		if (ShieldPerSecond > 0f)
			QueueRedraw();
	}

	// How far it reaches, and whom
	public override void _Draw()
	{
		if (ShieldPerSecond <= 0f)
			return;

		DrawArc(Vector2.Zero, ChargeReach, 0f, Mathf.Tau, 72, new Color(ChargeColor, 0.18f), 2f);

		foreach (Ship ship in Run.Ships)
		{
			if (Charges(ship))
				DrawLine(Vector2.Zero, ToLocal(ship.GlobalPosition), new Color(ChargeColor, 0.3f), 3f);
		}
	}
}
