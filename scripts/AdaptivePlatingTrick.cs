using System.Collections.Generic;
using System.Linq;
using Godot;

// Every few seconds it gets used to the kind of damage that has hurt it the most, and takes
// less of that. The state is that kind, and the ring around it has its color.
public class AdaptivePlatingTrick : Trick
{
	private const double Interval = 8.0;
	private const float Factor = 0.7f;

	// What is left of the damage of the time before when it looks again
	private const float Memory = 0.3f;

	private const int Corners = 8;

	private readonly Dictionary<DamageKind, float> _taken = new();
	private double _looksIn = Interval;

	private DamageKind Known => (DamageKind)State;

	public override float GetFactor(DamageKind kind) => State != 0 && kind == Known ? Factor : 1f;

	// As much as it would have been without this, or it would change all the time
	public override void OnHurt(float damage, DamageKind kind, Attacker attacker)
	{
		if (kind != DamageKind.Normal)
			_taken[kind] = _taken.GetValueOrDefault(kind) + damage / GetFactor(kind);
	}

	public override void Tick(double delta)
	{
		_looksIn -= delta;

		if (_looksIn > 0.0)
			return;

		_looksIn = Interval;

		if (_taken.Count == 0)
			return;

		SetState((int)_taken.MaxBy(pair => pair.Value).Key);

		foreach (DamageKind kind in _taken.Keys.ToArray())
			_taken[kind] *= Memory;
	}

	public override void Draw(EnemyStatus canvas)
	{
		Color color = State == 0 ? new Color(SignColor, 0.15f) : new Color(UiStyle.GetColor(Known), 0.9f);
		var points = new Vector2[Corners + 1];

		for (int i = 0; i <= Corners; i++)
			points[i] = Vector2.FromAngle((i + 0.5f) * Mathf.Tau / Corners) * Enemy.Size * 1.2f;

		canvas.DrawPolyline(points, color, State == 0 ? 2f : 4f, true);
	}
}
