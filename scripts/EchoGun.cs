using Godot;

// A gun whose shots happen more than once: after a while the same shot comes again, from
// the same place and in the same direction. Every machine repeats what it has seen by
// itself, so nothing is sent for that. An echo costs nothing, and it comes even when the
// ship is gone by then. The Caretakers have such guns too.
public partial class EchoGun : Gun
{
	// How often a shot comes again, and the seconds between two of them
	[Export]
	public int Repeats = 1;

	[Export]
	public float Pause = 2f;

	// What an echo does of the damage of the real one
	[Export]
	public float EchoPower = 1f;

	// Whether the afterimage of its ship stays there. Only for enemies, and off for all
	// but one of the guns that fire together.
	[Export]
	public bool LeavesImage = true;

	// Enemies show for this long where an echo is going to fly, 0 for shots that show it
	// by themselves
	[Export]
	public float WarnTime = 0f;

	// Several shots in the same moment have one afterimage
	private ulong _imageAt;

	public bool TakesImage()
	{
		ulong now = Engine.GetPhysicsFrames();
		bool isFirst = _imageAt != now;

		_imageAt = now;
		return LeavesImage && (OwnerId > 0 || isFirst);
	}

	public override void SpawnBullet(
		Node parent,
		Vector2 position,
		float rotation,
		bool dealsDamage,
		float distance = 0f)
	{
		base.SpawnBullet(parent, position, rotation, dealsDamage, distance);

		// What is true now, because an ambush or an upgrade may be over by then
		float power = DamageFactor * Weakness * EchoPower;

		for (int i = 1; i <= Repeats; i++)
		{
			parent.AddChild(new Echo(
				this,
				position,
				rotation,
				Pause * i,
				() => Repeat(parent, position, rotation, dealsDamage, distance, power)
			));
		}
	}

	// The gun can be gone by then, so nothing here may ask Godot about it
	private void Repeat(Node parent, Vector2 position, float rotation, bool dealsDamage, float distance, float power)
	{
		FightSounds.PlayShot(FireSound, position, OwnerId);
		FireShells(parent, position, rotation, dealsDamage, distance, power, null);
	}
}
