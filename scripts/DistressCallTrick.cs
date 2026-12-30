using Godot;

// Once, when it is hurt, it calls for help. When it is still there after a while, a small squad
// comes. The state is 1 while it calls, and 2 after that.
public class DistressCallTrick : Trick
{
	// How much of the normal threat comes. The planner takes it from the fight before.
	public const float Help = 0.2f;

	private const float Below = 0.6f;
	private const double CallTime = 5.0;

	private const int Calling = 1;
	private const int Done = 2;

	private const float RingSize = 90f;

	private double _callLeft;
	private double _shownSince;

	public override void Tick(double delta)
	{
		if (State == 0 && Enemy.Hull < Enemy.MaxHull * Below)
		{
			_callLeft = CallTime;
			SetState(Calling);
			Run.Say("A prime enemy calls for help. Destroy it before anybody comes", true);
		}
		else if (State == Calling)
		{
			_callLeft -= delta;

			if (_callLeft > 0.0)
				return;

			SetState(Done);
			Run.Encounter.CallHelp(Help);
		}
	}

	protected override void OnChanged(int before) => _shownSince = Run.Time;

	// A ring that closes until they come, and waves that go out
	public override void Draw(EnemyStatus canvas)
	{
		if (State != Calling)
			return;

		float time = (float)(Run.Time - _shownSince);
		float left = Mathf.Clamp(1f - time / (float)CallTime, 0f, 1f);
		float wave = Mathf.PosMod(time, 1f);

		canvas.DrawArc(Vector2.Zero, Enemy.Size * 1.2f, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * left, 48, new Color(SignColor, 0.9f), 5f);
		canvas.DrawArc(Vector2.Zero, Enemy.Size * 1.2f + RingSize * wave, 0f, Mathf.Tau, 48, new Color(SignColor, 0.5f * (1f - wave)), 2f);
	}
}
