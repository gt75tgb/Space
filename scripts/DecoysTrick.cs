using Godot;

// Once, two images of it appear beside it. They fly and fire like it does, but their shots do
// nothing, and any hit makes one disappear. Small weapons never aim at them.
public class DecoysTrick : Trick
{
	private const float Below = 0.6f;
	private const float Gap = 60f;
	private const float FlashSize = 90f;

	private static readonly Color FlashColor = new(1.6f, 0.4f, 0.5f);

	public override void Tick(double delta)
	{
		if (State != 0 || Enemy.Hull > Enemy.MaxHull * Below)
			return;

		SetState(1);

		Vector2 side = Vector2.Right.Rotated(Enemy.Rotation) * (Enemy.Size * 2f + Gap);

		foreach (float way in new[] { -1f, 1f })
		{
			Vector2 place = Run.Encounter.KeepInside(Enemy.Position + side * way);

			// Not inside of a rock
			if (!Run.Encounter.HasClearView(Enemy, place))
				place = Enemy.Position;

			Run.SpawnImage(Enemy, place);
			Run.Flash(place, FlashSize, FlashColor, BlastKind.Silent);
		}

		// So that nobody can tell from the flash which one is real
		Run.Flash(Enemy.Position, FlashSize, FlashColor, BlastKind.Silent);
	}
}
