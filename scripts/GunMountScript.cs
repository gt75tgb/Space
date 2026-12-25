using System.Linq;
using Godot;

public partial class GunMountScript : Node2D
{
	// How fast the weapons turn that the player aims, in radians per second.
	// Bigger ones are heavier.
	private const float MediumTurnSpeed = 1.05f;
	private const float LargeTurnSpeed = 0.6f;

	[Export]
	public float RotationSpeed = 1.0f;
	
	[Export]
	public int MountId = 0;

	[Export]
	public SlotType SlotType { get; set; }
	
	[Export]
	public bool Enabled = false;

	// Where it can point, from straight ahead and to each side of that. With 0 it
	// can turn all around.
	[Export(PropertyHint.None, "suffix:°")]
	public float ArcMiddle = 0.0f;

	[Export(PropertyHint.None, "suffix:°")]
	public float ArcHalf = 0.0f;

	// The equipped weapon, null when the mount is empty
	public Gun Gun { get; private set; }

	// What it is, null on enemies and empty mounts
	public WeaponData Weapon { get; private set; }

	public override void _EnterTree()
	{
		// Enemies already have their guns in their scene
		Gun ??= GetChildren().OfType<Gun>().FirstOrDefault();
	}

	public bool Fits(WeaponData weapon)
	{
		return Enabled && weapon.SlotType == SlotType;
	}

	public void Equip(WeaponData weapon)
	{
		Weapon = weapon;
		Gun = weapon.WeaponScene.Instantiate<Gun>();
		Gun.Kind = weapon.Kind;
		Gun.IsSmall = weapon.IsAutomatic;

		RotationSpeed = weapon.IsAutomatic
			? weapon.TurnSpeed
			: weapon.SlotType == SlotType.Large ? LargeTurnSpeed : MediumTurnSpeed;

		AddChild(Gun);
	}

	private float ArcRotation =>
		GetParent<Node2D>().GlobalRotation + Mathf.DegToRad(ArcMiddle);

	// Whether its arc reaches that far
	public bool CanPointAt(Vector2 point)
	{
		float wanted = GlobalPosition.AngleToPoint(point) + Mathf.Pi / 2f;

		return ArcHalf <= 0f ||
			Mathf.Abs(Mathf.AngleDifference(ArcRotation, wanted)) <= Mathf.DegToRad(ArcHalf);
	}

	// Whether it already points there, or nearly
	public bool PointsAt(Vector2 point, float tolerance)
	{
		float wanted = GlobalPosition.AngleToPoint(point) + Mathf.Pi / 2f;

		return Mathf.Abs(Mathf.AngleDifference(GlobalRotation, wanted)) <= tolerance;
	}

	// Host only: turns toward the point as fast as the mount allows
	public void AimAt(Vector2 point, double delta)
	{
		float targetAngle =
			GlobalPosition.AngleToPoint(point);

		// Your gun points 90 degrees away from Godot's default direction
		targetAngle += Mathf.Pi / 2;

		if (ArcHalf > 0f)
		{
			float half = Mathf.DegToRad(ArcHalf);
			targetAngle = ArcRotation +
				Mathf.Clamp(Mathf.AngleDifference(ArcRotation, targetAngle), -half, half);
		}

		float difference =
			Mathf.AngleDifference(GlobalRotation, targetAngle);

		float rotationAmount =
			RotationSpeed * (Gun?.TurnFactor ?? 1f) * (float)delta;

		GlobalRotation += Mathf.Clamp(
			difference,
			-rotationAmount,
			rotationAmount
		);
	}
}
