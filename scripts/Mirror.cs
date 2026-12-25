using Godot;

// Plates turn around it and send every shot back. There is one gap.
public partial class Mirror : Enemy
{
	private const float PlateDistance = 168f;
	private const float PlateWidth = 20f;

	// In radians: all plates together, and how fast they turn
	private const float Covered = 4.75f;
	private const int PlateCount = 3;
	private const float TurnRate = 0.42f;
	private const float AngryRate = 0.72f;
	private const float AngryBelow = 0.5f;

	private const float KeepDistance = 560f;

	// How far from the edge of a plate a small gun stays, in radians
	private const float GapEdge = 0.12f;

	private Node2D _plates;

	private float Rate => Hull < MaxHull * AngryBelow ? -AngryRate : TurnRate;

	public override bool TakesTurns => false;

	public override void _Ready()
	{
		base._Ready();
		_plates = new Node2D();
		AddChild(_plates);

		float each = Covered / PlateCount;

		for (int i = 0; i < PlateCount; i++)
		{
			var plate = new MirrorPlate();

			plate.Setup(this, PlateDistance, PlateWidth, each * 0.94f);
			plate.Rotation = each * (i - (PlateCount - 1) / 2f);
			_plates.AddChild(plate);
		}
	}

	// Every machine has the same time, so nothing has to be sent for this
	public override void _PhysicsProcess(double delta)
	{
		_plates.GlobalRotation = (float)Run.Time * Rate;
		base._PhysicsProcess(delta);
	}

	// The plates are around the front of their node, so the gap is behind it
	public override bool SendsBack(Vector2 from, float seconds)
	{
		float angle = GlobalPosition.AngleToPoint(from) + Mathf.Pi / 2f;
		float plates = _plates.GlobalRotation + Rate * seconds;

		return Mathf.Abs(Mathf.AngleDifference(plates, angle)) < Covered / 2f + GapEdge;
	}

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		Vector2 away = (GlobalPosition - Target.GlobalPosition).Normalized();

		FlyToFight(
			Run.Encounter.KeepInside(Target.GlobalPosition + away.Rotated(0.25f) * KeepDistance),
			delta
		);
		TurnToward(-away, delta);
	}
}
