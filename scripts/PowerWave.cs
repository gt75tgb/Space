using Godot;

// All the power of a ship at once. Starts narrow and strong, and gets wider and
// weaker as it flies.
public partial class PowerWave : ShieldWave
{
	private const float StartAngle = 0.25f;
	private const float EndAngle = 0.7f;

	protected override float HalfAngle => Mathf.Lerp(StartAngle, EndAngle, Flown);
	protected override float Speed => 1150f;
	protected override float EndDamage => 0.4f;

	// Yellow, so that nobody takes it for a shield wave
	protected override Color WaveColor => new(2.6f, 2.1f, 0.5f);

	// One thick front with a bright edge
	public override void _Draw()
	{
		float strength = Mathf.Lerp(1f, EndDamage, Flown);

		DrawFront(Radius - 45f, 90f, 0.16f * strength);
		DrawFront(Radius - 18f, 36f, 0.35f * strength);
		DrawFront(Radius, 10f, strength);
	}
}
