using Godot;

[GlobalClass]
public partial class WeaponDatabase : Resource
{
	[Export]
	public Godot.Collections.Array<WeaponData> Weapons { get; set; } = new();
}
