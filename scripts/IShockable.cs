// Anything whose shield lightning can stop from recharging. Called on every
// machine, so that it can be seen everywhere. Being shocked again starts the
// time over.
public interface IShockable
{
	void Shock(double seconds);
}
