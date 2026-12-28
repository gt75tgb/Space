// How enemies keep coming in a fight that isn't about destroying them, so that it is never
// over before the party has done what it is here for. See CombatEncounter.More.
//
// Threat is how much of the normal threat every squad gets. First is how many seconds it
// takes until the first one, and Longest until the next. That gets shorter every time, down
// to Shortest, so it pays to hurry.
//
// With waits for quiet they fill the time after the planned waves: none come before those
// are all there, and then only when most of what has come is gone.
public record MoreEnemies(float Threat, double First, double Longest, double Shortest, bool WaitsForQuiet = false)
{
	// For all fights that already have enough enemies until the party has beaten those
	public static readonly MoreEnemies WhenQuiet = new(0.2f, 2.0, 9.0, 4.0, true);
}
