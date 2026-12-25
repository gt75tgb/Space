using Godot;

// What this player has chosen, kept between games.
public static class Settings
{
	private const string Path = "user://settings.cfg";

	private static ConfigFile _file;

	private static ConfigFile File
	{
		get
		{
			if (_file != null)
				return _file;

			// Without a file everything has its normal value
			_file = new ConfigFile();
			_file.Load(Path);
			return _file;
		}
	}

	public static string PlayerName
	{
		get => File.GetValue("player", "name", "").AsString();
		set => Save("player", "name", value);
	}

	public static string LastAddress
	{
		get => File.GetValue("player", "last_address", "").AsString();
		set => Save("player", "last_address", value);
	}

	// The server for codes, empty for the normal one. See RelayClient.
	public static string RelayServer
	{
		get => File.GetValue("player", "relay_server", "").AsString();
		set => Save("player", "relay_server", value);
	}

	public static bool IsFullscreen
	{
		get => File.GetValue("screen", "fullscreen", false).AsBool();
		set => Save("screen", "fullscreen", value);
	}

	// The Workshop pictures need four times as much memory, and phones are slower
	private static bool IsPhone => OS.HasFeature("mobile");

	// One of Words.Languages
	public static string Language
	{
		get => File.GetValue("screen", "language", Words.English).AsString();
		set => Save("screen", "language", value);
	}

	// How the pictures look, see VisualStyle
	public static string Style
	{
		get => File.GetValue("screen", "style", IsPhone ? VisualStyle.Classic : VisualStyle.Workshop).AsString();
		set => Save("screen", "style", value);
	}

	// Size of everything that is shown over a fight, 1 is normal
	public static float HudScale
	{
		get => File.GetValue("screen", "hud_scale", FightInput.IsTouch ? 1.3f : 1f).AsSingle();
		set => Save("screen", "hud_scale", value);
	}

	// The thin line from the big weapons
	public static bool ShowsAimLine
	{
		get => File.GetValue("screen", "aim_line", true).AsBool();
		set => Save("screen", "aim_line", value);
	}

	// When big weapons fire and something big explodes
	public static bool HasCameraShake
	{
		get => File.GetValue("screen", "camera_shake", true).AsBool();
		set => Save("screen", "camera_shake", value);
	}

	// Less that leaks out of ships, and no stars that bend
	public static bool HasFewerEffects
	{
		get => File.GetValue("screen", "fewer_effects", IsPhone).AsBool();
		set => Save("screen", "fewer_effects", value);
	}

	// Of one audio bus, from 0 to 1
	public static float GetVolume(string bus)
	{
		float normal = bus switch
		{
			Sounds.MasterBus => 0.8f,
			Sounds.MusicBus => 0.5f,
			_ => 1f
		};

		return File.GetValue("sound", bus.ToLower(), normal).AsSingle();
	}

	public static void SetVolume(string bus, float volume)
	{
		Save("sound", bus.ToLower(), volume);
	}

	public static bool MutesInBackground
	{
		get => File.GetValue("sound", "mutes_in_background", false).AsBool();
		set => Save("sound", "mutes_in_background", value);
	}

	// See KeyBindings. Empty for the normal key.
	public static string GetKeys(string action)
	{
		return File.GetValue(KeyBindings.Section, action, "").AsString();
	}

	public static void SetKeys(string action, string keys)
	{
		Save(KeyBindings.Section, action, keys);
	}

	// Pressing forward or backward twice quickly keeps the ship going, see Cruise
	public static bool HasCruise
	{
		get => File.GetValue(KeyBindings.Section, "double_press_cruise", true).AsBool();
		set => Save(KeyBindings.Section, "double_press_cruise", value);
	}

	// Touch screens: aim by touching the arena, and fire with a tap or a button. Otherwise with
	// a second stick.
	public static bool AimsByTouch
	{
		get => File.GetValue("touch", "aims_by_touch", true).AsBool();
		set => Save("touch", "aims_by_touch", value);
	}

	// Touch screens: how far next to an enemy a finger or the stick can point and still mean it,
	// in degrees. 0 for no help.
	public static float AimHelp
	{
		get => File.GetValue("touch", "aim_help", 7f).AsSingle();
		set => Save("touch", "aim_help", value);
	}

	// Size of the sticks, 1 is normal
	public static float TouchScale
	{
		get => File.GetValue("touch", "scale", 1f).AsSingle();
		set => Save("touch", "scale", value);
	}

	// Fly with the right thumb and aim with the left one
	public static bool HasSticksSwapped
	{
		get => File.GetValue("touch", "swapped", false).AsBool();
		set => Save("touch", "swapped", value);
	}

	// Once somebody has seen a whole fight, they know the keys
	public static bool KnowsControls
	{
		get => File.GetValue("help", "knows_controls", false).AsBool();
		set => Save("help", "knows_controls", value);
	}

	// Whether they have used the cloak of the Wraith once
	public static bool KnowsCloak
	{
		get => File.GetValue("help", "knows_cloak", false).AsBool();
		set => Save("help", "knows_cloak", value);
	}

	// Whether they have linked their guns once
	public static bool KnowsLinks
	{
		get => File.GetValue("help", "knows_links", false).AsBool();
		set => Save("help", "knows_links", value);
	}

	private static void Save(string section, string key, Variant value)
	{
		File.SetValue(section, key, value);
		File.Save(Path);
	}
}
