// Who has done some damage, and with what. Only players count, so everything that
// enemies do comes from nobody, which is the same as default.
public readonly record struct Attacker(long PlayerId, int ItemId)
{
	// For what doesn't come from an item. Those have IDs from 0, which is the Laser.
	public const int Other = -1;
	public const int Ramming = -2;
	public const int OwnFighters = -3;
}
