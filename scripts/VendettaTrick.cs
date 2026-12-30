using System.Collections.Generic;
using System.Linq;
using Godot;

// Only goes for the player who has hurt it the most, and a line shows who that is. The state
// is the lower part of the ID of that player, 0 for nobody.
public class VendettaTrick : Trick
{
	// At most this often it changes its mind
	private const double Interval = 10.0;
	private const float Memory = 0.4f;

	// IDs of players over IP are too big to send with the rest
	private const int IdPart = 0xFFFFF;

	private readonly Dictionary<long, float> _taken = new();
	private double _looksIn;

	private static int Shorten(Ship ship) => (int)(ship.OwnerId & IdPart) + 1;

	private Ship Prey => State == 0 ? null : Run.Ships.FirstOrDefault(ship => Shorten(ship) == State && !ship.IsQueuedForDeletion());

	public override void OnHurt(float damage, DamageKind kind, Attacker attacker)
	{
		if (attacker.PlayerId > 0)
			_taken[attacker.PlayerId] = _taken.GetValueOrDefault(attacker.PlayerId) + damage;
	}

	public override void Tick(double delta)
	{
		_looksIn -= delta;

		if ((_looksIn > 0.0 && Prey != null) || _taken.Count == 0)
			return;

		_looksIn = Interval;

		Ship worst = Run.Ships
			.Where(ship => !ship.IsQueuedForDeletion() && _taken.ContainsKey(ship.OwnerId) && Run.Encounter.MayTarget(Enemy, ship))
			.MaxBy(ship => _taken[ship.OwnerId]);

		SetState(worst == null ? 0 : Shorten(worst));

		foreach (long id in _taken.Keys.ToArray())
			_taken[id] *= Memory;
	}

	public override Node2D PickTarget() => Prey;

	public override void Draw(EnemyStatus canvas)
	{
		if (Prey is { } prey)
			DrawLineTo(canvas, prey, prey.Radius, 0.45f, 2f);
	}
}
