using Godot;

// Every 20 seconds a few lanes light up, and then rocks fly through them. They
// hurt both sides.
public partial class MeteorShower : FightCondition
{
	private const double Pause = 20.0;
	private const double FirstPause = 9.0;
	private const int Lanes = 2;
	private const int PerLane = 4;

	// Between two rocks in the same lane
	private const float Gap = 330f;
	private const float Outside = 220f;

	// How far from a ship the first lane passes
	private const float Miss = 170f;

	private double _nextIn = FirstPause;

	public override void Tick(double delta)
	{
		_nextIn -= delta;

		if (_nextIn > 0.0)
			return;

		_nextIn = Pause;

		// All of them fly nearly the same way, like a real shower
		float angle = Run.Luck.Randf() * Mathf.Tau;
		int lanes = Lanes + (Run.PlayerCount - 1) / 2;

		for (int i = 0; i < lanes; i++)
			SendLane(angle + Run.Luck.RandfRange(-0.12f, 0.12f), i == 0);
	}

	private void SendLane(float angle, bool isClose)
	{
		Vector2 way = Vector2.FromAngle(angle);
		Vector2 half = Encounter.ArenaSize / 2f;
		var through = new Vector2(
			Run.Luck.RandfRange(-half.X, half.X) * 0.8f,
			Run.Luck.RandfRange(-half.Y, half.Y) * 0.8f
		);

		// The first one is always a reason to move
		if (isClose)
		{
			foreach (Ship ship in Run.Ships)
			{
				through = ship.Position + way.Orthogonal() * Run.Luck.RandfRange(-Miss, Miss);

				if (Run.Luck.Randf() < 0.5f)
					break;
			}
		}

		// Back to the edge of the arena
		Vector2 start = through;

		for (int i = 0; i < 200 && Encounter.IsInside(start); i++)
			start -= way * 60f;

		start -= way * Outside;

		for (int i = 0; i < PerLane; i++)
		{
			var meteor = (Meteor)Run.SpawnEnemy(
				Effects.Load("res://enemies/meteor.tscn"),
				start - way * Gap * i,
				angle + Mathf.Pi / 2f
			);

			meteor.Begin(i == 0);
		}
	}
}
