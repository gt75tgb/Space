using Godot;
using System.Collections.Generic;
public class ShipLoadout
{
	public ShipData Ship;

	public Dictionary<int, WeaponData> Weapons = new();
}
