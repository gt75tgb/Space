using Godot;

// A destroyed freighter drifts through with something worth having.
public class WreckSurprise : Surprise
{
	protected override void Start()
	{
		if (Arrivals.FindSpot(90f, 800f, 1400f) is not Vector2 place)
			return;

		Run.Flash(place, 150f, Run.JumpColor, BlastKind.Jump);
		Run.SpawnEnemy(Load("supply_wreck"), place, Run.Luck.Randf() * Mathf.Tau);
		Run.Say("A wreck drifts by, and its cargo is still in there. Fly to it", false);
	}
}
