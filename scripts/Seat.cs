using System.Collections.Generic;

// One person in front of this PC. Normally there is only one, and in split screen up to four,
// each with a controller, a part of the screen and a player of their own in the party.
public class Seat
{
	private readonly long _id;

	// Only the first one has no ID of its own: it is whatever the connection says
	public Seat(long id = 0)
	{
		_id = id;
		Pad = new SeatPad(this);
		Controls = new FightInput(this);
		Ship = LobbyManager.Starters[0];
	}

	// Who this is in the party
	public long Id => _id != 0 ? _id : Seats.NetworkId;

	public string Name { get; set; } = "";

	// The controller that belongs to this person in split screen, -1 when it is gone
	public int Device { get; set; } = -1;

	public SeatPad Pad { get; }
	public FightInput Controls { get; }
	public CameraShake Shake { get; } = new();

	// =========================
	// LOADOUT
	// =========================

	public ShipData Ship { get; set; }

	// Mount ID -> item. Without a shield in here they get the basic one.
	public Dictionary<int, ItemData> Items { get; } = new();

	// Decides what the loadout offers, so that changing the ship doesn't
	// offer something new every time
	public int LoadoutSeed { get; set; }
}
