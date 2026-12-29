using Godot;

// Keeps the own ship flying forward or backward after that key was pressed twice
// quickly, until one of the two is pressed again. Only on the machine of the player:
// everybody else just sees a ship that thrusts.
public class Cruise
{
	// The most time between the two presses, in milliseconds
	private const ulong DoubleTime = 200;

	private int _lastWay;
	private ulong _lastPress;

	// 1 forward, -1 backward, 0 when the ship only does what is held down
	public int Way { get; private set; }

	public void Stop()
	{
		Way = 0;
		_lastWay = 0;
	}

	// On a touch screen: right away, without pressing twice
	public void Lock(int way)
	{
		Way = way;
		_lastWay = 0;
	}

	// Way is 1 for the forward key and -1 for the other one
	public void Press(int way)
	{
		if (!Settings.HasCruise)
		{
			Stop();
			return;
		}

		int before = Way;
		ulong now = Time.GetTicksMsec();
		bool isDouble = way == _lastWay && now - _lastPress <= DoubleTime;

		Way = before == 0 && isDouble ? way : 0;

		// The press that stops it doesn't start it again when it was a double one too.
		// Only the other direction can follow right away.
		_lastWay = isDouble || before == way ? 0 : way;
		_lastPress = now;
	}

	// Keys that are held down come first. Goes on while the menu is open.
	public float GetThrust(FightInput controls, bool usesKeys)
	{
		float held = usesKeys ? controls.Thrust : 0f;

		return held != 0f ? held : Way;
	}
}
