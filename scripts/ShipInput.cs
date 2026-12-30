using Godot;

// What a player is pressing. Thrust and Turn go from -1 to 1, Aim is a point
// in the world. Weapon is the index of the mount that fires. Utilities has one
// bit for each slot. ChargesShield is whether that is on, not the key, because
// a single key press could get lost. Special is
// the same for what only some ships have, see ShipData.SpecialName. With Focuses
// all small weapons go for what is closest to the aim. Linked has one bit for every mount
// that fires together with others, and 0 means only Weapon. JumpWay is where a teleporter goes,
// as a direction from the ship that this player sees. It is only there while the key for one is
// held, and zero means toward the aim.
public readonly record struct ShipInput(
	float Thrust,
	float Turn,
	Vector2 Aim,
	bool Fire,
	int Weapon,
	int Utilities,
	bool ChargesShield,
	bool Special = false,
	bool Focuses = false,
	int Linked = 0,
	Vector2 JumpWay = default);
