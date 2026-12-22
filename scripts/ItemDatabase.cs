using Godot;

// Shields and utility items. Weapons are in the WeaponDatabase.
[GlobalClass]
public partial class ItemDatabase : Resource
{
	[Export]
	public Godot.Collections.Array<ItemData> Items { get; set; } = new();
}
