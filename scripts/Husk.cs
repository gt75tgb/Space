using Godot;

// The insectoid shield ship. Its bubble is big enough for the others, like the one of the
// Aegis, but it also has weapons and always faces its target.
public partial class Husk : Aegis
{
	protected override void Turn(double delta)
	{
		TurnToward(Target.GlobalPosition - GlobalPosition, delta);
	}
}
