using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Plays the sounds of menus and screens. It finds every button by itself, so a
// new one needs nothing to sound like the others. It is an autoload.
public partial class Sounds : Node
{
	// Set in default_bus_layout.tres. All of the others go through Master.
	public const string MasterBus = "Master";
	public const string UiBus = "UI";
	public const string CombatBus = "Combat";
	public const string MusicBus = "Music";

	private static readonly string[] Buses = { MasterBus, UiBus, CombatBus, MusicBus };

	// How many can play at the same time
	private const int PlayerCount = 6;

	// Nothing sounds exactly the same twice, as a part of the pitch
	private const float PitchChange = 0.03f;

	// Seconds after any other sound without one for hovering
	private const double HoverPause = 0.08;

	private const string KnownButton = "has_sounds";

	private static Sounds _instance;

	private readonly Dictionary<Sound, AudioStream> _streams = new();
	private readonly List<AudioStreamPlayer> _players = new();

	// What plays at the end of this frame
	private Sound? _next;

	private double _sinceSound;
	private Vector2 _hoveredAt;
	private int _readyCount;
	private LobbyManager _lobby;
	private AudioStreamPlayer _fightTest;

	// Can be called from anywhere, also several times in a frame
	public static void Play(Sound sound)
	{
		if (_instance == null)
			return;

		// Loading can take so long that several of these are in one frame
		if (sound >= Sound.Travel)
			_instance.Start(sound);
		else if (_instance._next == null || sound > _instance._next)
			_instance._next = sound;
	}

	// After a setting has changed
	public static void ApplyVolumes()
	{
		foreach (string name in Buses)
		{
			int bus = AudioServer.GetBusIndex(name);
			float volume = Settings.GetVolume(name);

			// Ears don't hear in a straight line, and this is closer to it
			AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Mathf.Max(volume * volume, 0.0001f)));
			AudioServer.SetBusMute(bus, volume <= 0f);
		}
	}

	// For the options, where there is no fight to listen to
	public static void TryFight()
	{
		_instance?._fightTest.Play();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationApplicationFocusOut && Settings.MutesInBackground)
			AudioServer.SetBusMute(AudioServer.GetBusIndex(MasterBus), true);
		else if (what == NotificationApplicationFocusIn)
			ApplyVolumes();
	}

	public override void _Ready()
	{
		_instance = this;

		foreach (Sound sound in Enum.GetValues<Sound>())
		{
			string file = sound.ToString().ToSnakeCase();
			_streams[sound] = GD.Load<AudioStream>($"res://audio/ui/{file}.wav");
		}

		for (int i = 0; i < PlayerCount; i++)
		{
			var player = new AudioStreamPlayer { Bus = UiBus };

			_players.Add(player);
			AddChild(player);
		}

		_fightTest = new AudioStreamPlayer
		{
			Bus = CombatBus,
			Stream = GD.Load<AudioStream>("res://audio/fight/gun_kinetic.wav")
		};
		AddChild(_fightTest);

		_lobby = GetNode<LobbyManager>("/root/LobbyManager");
		_lobby.LobbyUpdated += OnLobbyUpdated;
		GetTree().NodeAdded += OnNodeAdded;
		KeyBindings.Load();
		ApplyVolumes();
	}

	public override void _ExitTree()
	{
		_lobby.LobbyUpdated -= OnLobbyUpdated;
		GetTree().NodeAdded -= OnNodeAdded;
		_instance = null;

		// The game is closing. What .NET still wants to clean up has to go while
		// the engine is there, or it can crash right at the end.
		GC.Collect();
		GC.WaitForPendingFinalizers();
	}

	public override void _Process(double delta)
	{
		_sinceSound += delta;

		if (_next is not { } sound)
			return;

		_next = null;

		if (sound != Sound.Hover || _sinceSound >= HoverPause)
			Start(sound);
	}

	private void Start(Sound sound)
	{
		_sinceSound = 0.0;

		// When all of them are busy, the one that is furthest takes over
		AudioStreamPlayer player =
			_players.Find(other => !other.Playing) ??
			_players.MaxBy(other => other.GetPlaybackPosition());

		player.Stream = _streams[sound];
		player.PitchScale = 1f + (float)GD.RandRange(-PitchChange, PitchChange);
		player.Play();
	}

	// =========================
	// BUTTONS
	// =========================

	private void OnNodeAdded(Node node)
	{
		// A button can leave the tree and come back
		if (node is not BaseButton button || button.HasMeta(KnownButton))
			return;

		button.SetMeta(KnownButton, true);
		button.Pressed += () => Play(Sound.Click);
		button.MouseEntered += () => OnHovered(button);
		button.GuiInput += @event => OnInput(button, @event);
	}

	private void OnHovered(BaseButton button)
	{
		// Lists are often built again, and then the mouse enters a new button
		// without moving
		Vector2 mouse = button.GetViewport().GetMousePosition();

		if (button.Disabled || mouse == _hoveredAt)
			return;

		_hoveredAt = mouse;
		Play(Sound.Hover);
	}

	private static void OnInput(BaseButton button, InputEvent @event)
	{
		if (button.Disabled &&
			@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
		{
			Play(Sound.Denied);
		}
	}

	// =========================
	// PARTY
	// =========================

	// Everyone hears when somebody is ready
	private void OnLobbyUpdated()
	{
		int ready = _lobby.Players.Values.Count(player => player.Ready);

		if (ready > _readyCount)
			Play(ready == _lobby.Players.Count ? Sound.AllReady : Sound.Ready);

		_readyCount = ready;
	}
}
