using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Never attacks. It turns the enemy that has lost the most back to what it was some seconds
// ago. A line shows which one, long before it happens, and enough damage to the Hourglass
// breaks it off. It can't turn back what is destroyed already, nor another Hourglass.
public partial class Hourglass : Enemy
{
	private const double Pause = 12.0;
	private const double FirstPause = 5.0;
	private const double TurnTime = 2.5;

	// How far back, in seconds, and how far away from it
	private const int Back = 6;
	private const float Reach = 600f;

	// Not worth it for less
	private const float LeastLost = 15f;

	// This much damage while the line is there breaks it off
	private const float BreaksAt = 60f;

	private const float FollowDistance = 260f;
	private const float DodgeDistance = 420f;

	private static readonly Color LineColor = new(2.4f, 0.55f, 0.35f);
	private static readonly Color TurnColor = new(2.2f, 0.8f, 0.5f);

	// Host only: what everybody had in the last seconds, the oldest first
	private readonly Dictionary<long, Queue<float>> _past = new();
	private double _noteIn;
	private double _nextIn = FirstPause;
	private Enemy _patient;
	private float _before;

	public override bool DrawsOwnWarning => true;
	protected override float AttackReach => 0f;
	protected override bool WantsToFire => false;
	public override double? StrikeIn => _nextIn;

	private static float GetLife(Enemy enemy) => enemy.Hull + enemy.Armor;

	protected override void Move(double delta)
	{
		Remember(delta);
		Turn(delta);

		if (Target == null)
			return;

		// Beside whoever is worth the most, and never close to a ship
		Enemy friend = Run.Enemies
			.Where(enemy => enemy.Counts && enemy.IsAlive && enemy is not Hourglass && !enemy.IsFriendly)
			.OrderByDescending(enemy => enemy.Cost)
			.ThenBy(enemy => enemy.GlobalPosition.DistanceSquaredTo(GlobalPosition))
			.FirstOrDefault();
		Vector2 fromShip = GlobalPosition - Target.GlobalPosition;

		if (friend == null || fromShip.Length() < DodgeDistance)
		{
			FlyToward(Run.Encounter.KeepInside(GlobalPosition + fromShip.Normalized().Rotated(Id % 2 == 0 ? 0.5f : -0.5f) * 400f), delta);
		}
		else
		{
			Vector2 away = (friend.GlobalPosition - Target.GlobalPosition).Normalized();
			FlyToward(Run.Encounter.KeepInside(friend.GlobalPosition + away * FollowDistance), delta);
		}

		TurnToward(-fromShip, delta);
	}

	private void Remember(double delta)
	{
		_noteIn -= delta;

		if (_noteIn > 0.0)
			return;

		_noteIn = 1.0;

		foreach (Enemy enemy in Run.Enemies)
		{
			if (!enemy.Counts || enemy.IsFriendly || enemy is Hourglass)
				continue;

			if (!_past.TryGetValue(enemy.Id, out Queue<float> past))
				_past[enemy.Id] = past = new Queue<float>();

			past.Enqueue(GetLife(enemy));

			while (past.Count > Back + 1)
				past.Dequeue();
		}
	}

	// What it would get back
	private float GetLost(Enemy enemy)
	{
		return _past.TryGetValue(enemy.Id, out Queue<float> past) ? past.Peek() - GetLife(enemy) : 0f;
	}

	private bool CanTurn(Enemy enemy)
	{
		return IsInstanceValid(enemy) && !enemy.IsQueuedForDeletion() && enemy.IsAlive &&
			enemy.GlobalPosition.DistanceTo(GlobalPosition) - enemy.Size < Reach;
	}

	private void Turn(double delta)
	{
		_nextIn -= delta;

		if (_patient == null)
		{
			if (_nextIn > 0.0 || IsQuiet)
				return;

			Enemy picked = Run.Enemies
				.Where(enemy => _past.ContainsKey(enemy.Id) && CanTurn(enemy))
				.MaxBy(GetLost);

			if (picked == null || GetLost(picked) < LeastLost)
				return;

			_patient = picked;
			_nextIn = TurnTime;
			_before = GetLife(this);
			Run.SendChain(this, (int)-picked.Id);
			Warn(TurnTime);
			return;
		}

		bool isBroken = _before - GetLife(this) >= BreaksAt;

		if (_nextIn > 0.0 && !isBroken && CanTurn(_patient))
			return;

		if (!isBroken && CanTurn(_patient) && GetLost(_patient) > 0f)
		{
			_patient.Mend(GetLost(_patient));
			Run.Flash(_patient.GlobalPosition, _patient.Size + 30f, TurnColor, BlastKind.Jump);
		}

		LetGo();
	}

	private void LetGo()
	{
		_patient = null;
		_nextIn = Pause;
		Run.SendChain(this, 0);
	}

	public override void Stun(double seconds)
	{
		if (_patient != null)
			LetGo();

		base.Stun(seconds);
	}

	public override void _Process(double delta) => QueueRedraw();

	// To the enemy whose number everybody knows from the Chain
	public override void _Draw()
	{
		if (Chain == 0 || WarningLeft <= 0.0 || Run.FindEnemy(-Chain) is not { } patient)
			return;

		float part = 1f - (float)(WarningLeft / TurnTime);
		Vector2 end = ToLocal(patient.GlobalPosition);

		DrawDashedLine(Vector2.Zero, end, new Color(LineColor, 0.35f + 0.5f * part), 2f + 3f * part, 14f);

		// Runs backward around it
		DrawArc(end, patient.Size + 14f, 0f, -Mathf.Tau * part, 48, LineColor, 3f, true);
	}
}
