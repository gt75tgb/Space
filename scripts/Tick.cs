using Godot;

// The small one of the Caretakers. Comes in groups, and all of them fire in the same moment.
// In between they only fly. Every shot comes a second time, see EchoGun.
public partial class Tick : OrbitingEnemy
{
	// Seconds between two moments, and how long each of them is
	private const double Beat = 2.5;
	private const double Moment = 0.25;

	// The clock decides, so nobody has to wait for a turn
	public override bool TakesTurns => false;

	protected override bool WantsToFire => Mathf.PosMod(Run.FightTime, Beat) < Moment;
}
