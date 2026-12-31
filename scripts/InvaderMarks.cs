using Godot;

// In the arena, only for the invader: a ring around the enemy that they fly and a line that
// shows how far it can aim, or a ring around the one that they could take over.
public partial class InvaderMarks : Node2D
{
	private static readonly Color OwnColor = new(1f, 0.55f, 0.6f, 0.75f);
	private static readonly Color FreeColor = new(1f, 1f, 1f, 0.8f);
	private static readonly Color LineColor = new(1f, 0.75f, 0.75f, 0.22f);

	private const float Room = 16f;
	private const float DotRadius = 2.4f;

	private readonly FightView _view;

	public InvaderMarks(FightView view)
	{
		_view = view;
		ZIndex = 1;
	}

	// Godot creates one of these without arguments when it loads the script
	public InvaderMarks()
	{
	}

	private bool _wasDrawn;

	public override void _Process(double delta)
	{
		bool isThere = _view?.IsInvader == true && _view.Run.Encounter != null;

		if (isThere || _wasDrawn)
			QueueRedraw();

		_wasDrawn = isThere;
	}

	public override void _Draw()
	{
		if (_view?.IsInvader != true || _view.Run.Encounter == null)
			return;

		if (_view.OwnEnemy is { } own)
		{
			DrawRing(own, OwnColor, 0f);

			if (_view.CanControl && Settings.ShowsAimLine)
				DrawAim(own);
		}
		else if (_view.Candidate is { } free)
		{
			DrawRing(free, FreeColor, 4f * Mathf.Sin(Time.GetTicksMsec() / 180f));
		}
	}

	// Four parts of a circle, so that it doesn't look like a shield
	private void DrawRing(Enemy enemy, Color color, float more)
	{
		const float part = Mathf.Pi / 3.2f;
		float radius = enemy.Size + Room + more;

		for (int i = 0; i < 4; i++)
		{
			float middle = Mathf.Pi / 4f + i * Mathf.Pi / 2f;

			DrawArc(enemy.Position, radius, middle - part / 2f, middle + part / 2f, 14, color, 2.5f, true);
		}
	}

	private void DrawAim(Enemy own)
	{
		Vector2 way = _view.Aim - own.Position;

		if (way.Length() < own.Size)
			return;

		Vector2 from = own.Position + way.Normalized() * (own.Size + Room);
		Vector2 to = own.Position + way.LimitLength(own.PilotReach);

		// Below 0 it is always one pixel wide, no matter how far away
		DrawLine(from, to, LineColor, -1f);
		DrawCircle(to, DotRadius, new Color(LineColor, 0.6f));
	}
}
