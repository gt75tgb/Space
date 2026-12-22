using Godot;

// A reactor that is about to explode, for both sides.
public class OverloadSurprise : Surprise
{
	protected override void Start()
	{
		if (Arrivals.FindSpot(70f, 380f, 700f) is not Vector2 place)
			return;

		Run.Flash(place, 130f, Run.JumpColor, BlastKind.Jump);
		Run.SpawnEnemy(Load("overloaded_reactor"), place, 0f);
		Run.Say("A reactor is going to explode! Get away from it, or lure them there", true);
	}
}
