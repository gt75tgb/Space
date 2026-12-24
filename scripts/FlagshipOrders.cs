using System;
using Godot;

// Shows what the wings of the Flagship are going to do in a moment: a red line to the ship
// that is attacked, a thin one to the craft that are hunted, and a white ring around the
// Flagship when a wing stays at home. On every machine.
public partial class FlagshipOrders : Node2D
{
	private const float AttackWidth = 7f;
	private const float HuntWidth = 2.5f;
	private const float SignSize = 34f;
	private const float RingRoom = 130f;
	private const int RingParts = 28;

	private static readonly Color AttackColor = new(2.4f, 0.45f, 0.3f);
	private static readonly Color HomeColor = new(1.1f, 1.15f, 1.25f);

	private readonly Flagship _ship;
	private readonly Run _run;

	public FlagshipOrders(Flagship ship, Run run)
	{
		_ship = ship;
		_run = run;
		ZIndex = 2;
	}

	// Godot creates one of these without arguments when it loads the script
	public FlagshipOrders()
	{
	}

	public override void _Process(double delta)
	{
		GlobalRotation = 0f;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_ship == null)
			return;

		bool hasRing = false;

		for (int i = 0; i < Flagship.HangarPlaces.Length; i++)
		{
			if (_ship.FindWing(i) is not { PlanLeft: > 0.0, Count: > 0 } wing || _ship.FindHangar(i) == null)
				continue;

			if (wing.Plan == WingOrder.Defend)
			{
				// One is enough for two wings
				if (!hasRing)
					DrawRing();

				hasRing = true;
				continue;
			}

			Vector2 from = Flagship.HangarPlaces[i].Rotated(_ship.GlobalRotation);
			float blink = 0.7f + 0.3f * MathF.Sin((float)wing.PlanLeft * 14f);

			if (wing.Plan == WingOrder.Attack)
				DrawAttack(from, wing.PlanTarget, blink, i);
			else
				DrawHunt(from, wing.PlanTarget, blink);
		}
	}

	private void DrawAttack(Vector2 from, long targetId, float blink, int number)
	{
		if (_run.FindBody(targetId) is not { } target)
			return;

		Vector2 to = ToLocal(target.GlobalPosition);
		float room = target is Ship ship ? ship.Radius * 0.7f : 40f;

		// Beside each other, so that one can count them
		Vector2 side = (to - from).Normalized().Orthogonal() * (number - 1) * 26f;

		DrawLine(from, to + side + (from - to).Normalized() * room, new Color(AttackColor, 0.75f * blink), AttackWidth);
		WingMarks.DrawSwords(this, to, SignSize, new Color(AttackColor, 0.9f * blink), 5f);
	}

	private void DrawHunt(Vector2 from, long playerId, float blink)
	{
		foreach (Wing wing in _run.Wings.All)
		{
			if (wing.OwnerId != playerId || wing.Count == 0)
				continue;

			Vector2 to = ToLocal(wing.Center);

			DrawLine(from, to, new Color(AttackColor, 0.6f * blink), HuntWidth);
			DrawArc(to, 60f, 0f, Mathf.Tau, 32, new Color(AttackColor, 0.6f * blink), HuntWidth);
		}
	}

	private void DrawRing()
	{
		float radius = _ship.Size + RingRoom;
		float turn = (float)_run.Time * 0.15f;

		for (int i = 0; i < RingParts; i++)
		{
			float start = turn + i * Mathf.Tau / RingParts;
			DrawArc(Vector2.Zero, radius, start, start + Mathf.Tau / RingParts * 0.6f, 6, new Color(HomeColor, 0.7f), 4f);
		}

		WingMarks.DrawShield(this, Vector2.Up * radius, SignSize, new Color(HomeColor, 0.9f), 5f);
	}
}
