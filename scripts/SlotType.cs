public enum SlotType
{
	Small,
	Medium,
	Large,
	Shield,
	Utility,
	Engine,

	// A hatch in the hull, which never turns. Scenes save the number, so new ones come
	// at the end.
	Hangar,
	Reactor
}
