// The insectoid frigate. Its two lasers burn one after the other, so there is hardly a
// break, and it keeps its missiles for the time when none of them is on.
public partial class Pincer : OrbitingEnemy
{
	protected override bool WantsToLaunch => !Lasers.IsBurningNow;
}
