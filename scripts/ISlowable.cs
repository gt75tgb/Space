// Anything the cryo beam can slow down. Called on every machine, so that it
// looks frozen everywhere. Being slowed again starts the time over.
public interface ISlowable
{
	void Slow(double seconds);
}
