using System.Collections.Generic;
using Godot;

// Plays the music. Every machine does that by itself from what it shows, so
// nothing is sent. It is an autoload.
//
// In a fight there is only one piece at a time, but it sounds dull and far away
// while everything is calm, and opens up when it gets dangerous.
public partial class MusicPlayer : Node
{
	private enum Mood
	{
		Silent,
		Menu,
		Travel,
		Stop,
		Fight,
		Elite,
		Boss
	}

	// File, and how much louder than it is so that all of them sound the same, in
	// decibels
	private readonly record struct Piece(string File, float Volume);

	private static readonly Dictionary<Mood, Piece[]> Pieces = new()
	{
		[Mood.Menu] = new Piece[] { new("menu.ogg", -5f) },
		[Mood.Travel] = new Piece[] { new("travel.ogg", 6.5f) },
		[Mood.Stop] = new Piece[] { new("stop.ogg", -4.5f) },
		[Mood.Fight] = new Piece[]
		{
			new("fight_1.ogg", -5f), new("fight_2.ogg", 1f), new("fight_3.ogg", -4f)
		},
		[Mood.Elite] = new Piece[] { new("elite.ogg", 2f) },
		[Mood.Boss] = new Piece[] { new("boss.wav", -10f) }
	};

	private const string Folder = "res://audio/music/";

	// Below the effects, in decibels
	private const float BaseVolume = -5f;
	private const float MenuOpenVolume = -9f;
	private const float Silence = -60f;

	// Decibels per second, and seconds at the end of a piece that fade into its
	// own start
	private const float FadeSpeed = 26f;
	private const double LoopFade = 2.5;

	// The filter, in Hertz: while nothing happens, and when it is dangerous
	private const float CalmCutoff = 1100f;
	private const float OpenCutoff = 20000f;
	private const float FilterSpeed = 1.6f;

	// Once it is tense it stays like that for a moment
	private const double TenseTime = 10.0;

	// How long nothing else plays after a short ending
	private const double EndingPause = 4.5;

	private static MusicPlayer _instance;

	private class Voice
	{
		public AudioStreamPlayer Player;
		public float Volume = Silence;
		public float Wanted = Silence;
		public float Gain;
		public Mood Mood;
	}

	private readonly Voice[] _voices = { new(), new(), new() };
	private readonly Dictionary<Mood, double> _positions = new();
	private AudioStreamPlayer _ending;
	private AudioEffectLowPassFilter _filter;
	private float _cutoff = OpenCutoff;
	private Voice _current;
	private Mood _mood = Mood.Silent;
	private int _fight = -1;
	private double _tenseLeft;
	private double _pauseLeft;
	private float _duck;

	private RunManager _run;
	private PauseMenu _menu;

	// Quieter for a moment, while a warning plays
	public static void SetDuck(float volume)
	{
		if (_instance != null)
			_instance._duck = volume;
	}

	// Something has happened that everybody should feel
	public static void MakeTense()
	{
		if (_instance != null)
			_instance._tenseLeft = TenseTime;
	}

	// After a fight or a run. Everything else is quiet for that.
	public static void PlayEnding(bool isRun, bool isWon)
	{
		if (_instance == null || (!isRun && !isWon))
			return;

		string file = !isRun ? "fight_won.ogg" : isWon ? "run_won.wav" : "run_lost.wav";

		_instance._ending.Stream = GD.Load<AudioStream>(Folder + file);
		_instance._ending.VolumeDb = isRun ? -3f : -11f;
		_instance._ending.Play();
		_instance._pauseLeft = isRun ? EndingPause * 2.0 : EndingPause;
	}

	public override void _Ready()
	{
		_instance = this;
		ProcessMode = ProcessModeEnum.Always;
		_run = GetNode<RunManager>("/root/RunManager");
		_menu = GetNode<PauseMenu>("/root/PauseMenu");

		foreach (Voice voice in _voices)
		{
			voice.Player = new AudioStreamPlayer { Bus = Sounds.MusicBus, VolumeDb = Silence };
			AddChild(voice.Player);
		}

		// Not through the filter, see below
		_ending = new AudioStreamPlayer { Bus = Sounds.MusicBus };
		AddChild(_ending);

		_filter = new AudioEffectLowPassFilter { CutoffHz = OpenCutoff };
		AudioServer.AddBusEffect(AudioServer.GetBusIndex(Sounds.MusicBus), _filter);
	}

	public override void _ExitTree()
	{
		_instance = null;
	}

	private Run OpenRun => GetTree().CurrentScene as Run;

	private Mood FindMood()
	{
		switch (_run.CurrentPhase)
		{
			case RunManager.Phase.Map when _run.IsLocalBack:
				return Mood.Stop;

			case RunManager.Phase.Loadout or RunManager.Phase.Loading or RunManager.Phase.Map:
				return Mood.Travel;

			case RunManager.Phase.Market or RunManager.Phase.Event or RunManager.Phase.Reward:
				return Mood.Stop;

			case RunManager.Phase.Encounter:
				return OpenRun?.Encounter?.Data.Type switch
				{
					NodeType.Boss => Mood.Boss,
					NodeType.Elite => Mood.Elite,
					null => _mood,

					// The party has won the arena already, so now it is only about how far it gets
					_ when _run.State?.HasWonArena == true => Mood.Boss,
					_ => Mood.Fight
				};

			default:
				return Mood.Menu;
		}
	}

	public override void _Process(double delta)
	{
		_pauseLeft -= delta;
		_tenseLeft -= delta;

		ChangeMood(_pauseLeft > 0.0 ? Mood.Silent : FindMood());
		KeepLooping();
		Filter((float)delta);

		float volume = BaseVolume + _duck + (_menu.IsOpen ? MenuOpenVolume : 0f);

		foreach (Voice voice in _voices)
		{
			voice.Volume = Mathf.MoveToward(voice.Volume, voice.Wanted, FadeSpeed * (float)delta);
			voice.Player.VolumeDb = voice.Volume + voice.Gain + volume;

			if (voice.Volume <= Silence + 1f && voice.Wanted <= Silence && voice.Player.Playing)
				voice.Player.Stop();
		}
	}

	private void ChangeMood(Mood mood)
	{
		if (mood == _mood)
			return;

		// Calm pieces go on later where they stopped
		if (_current != null)
		{
			_positions[_mood] = _current.Player.GetPlaybackPosition();
			_current.Wanted = Silence;
			_current = null;
		}

		_mood = mood;

		if (mood == Mood.Silent)
			return;

		Piece[] pieces = Pieces[mood];

		if (mood == Mood.Fight)
			_fight = _fight < 0 ? (int)(GD.Randi() % (uint)pieces.Length) : (_fight + 1) % pieces.Length;

		Piece piece = pieces[mood == Mood.Fight ? _fight : 0];
		AudioStream stream = GD.Load<AudioStream>(Folder + piece.File);
		double start = mood is Mood.Travel or Mood.Stop or Mood.Menu
			? _positions.GetValueOrDefault(mood)
			: 0.0;

		if (start > stream.GetLength() - LoopFade * 2.0)
			start = 0.0;

		_current = Start(stream, piece.Volume, mood, start);
	}

	private Voice Start(AudioStream stream, float gain, Mood mood, double position)
	{
		// The quietest one is free the soonest
		Voice voice = _voices[0];

		foreach (Voice other in _voices)
		{
			if (other != _current && (voice == _current || other.Volume < voice.Volume))
				voice = other;
		}

		voice.Player.Stream = stream;
		voice.Gain = gain;
		voice.Mood = mood;
		voice.Volume = Silence * 0.5f;
		voice.Wanted = 0f;
		voice.Player.VolumeDb = Silence;
		voice.Player.Play((float)position);
		return voice;
	}

	// The end of a piece fades into its own start, because not all of them fit
	// exactly
	private void KeepLooping()
	{
		if (_current == null)
			return;

		double length = _current.Player.Stream.GetLength();

		if (_current.Player.Playing && _current.Player.GetPlaybackPosition() < length - LoopFade)
			return;

		Voice old = _current;

		_current = Start(old.Player.Stream, old.Gain, old.Mood, 0.0);
		old.Wanted = Silence;
	}

	private void Filter(float delta)
	{
		Run run = OpenRun;
		bool isFight = _mood is Mood.Fight or Mood.Elite or Mood.Boss;

		if (isFight && run?.IsTense == true)
			_tenseLeft = TenseTime;

		float wanted = isFight && _tenseLeft <= 0.0 && _pauseLeft <= 0.0 ? CalmCutoff : OpenCutoff;

		// Ears hear pitch in steps that multiply
		_cutoff = Mathf.Exp(Mathf.MoveToward(Mathf.Log(_cutoff), Mathf.Log(wanted), FilterSpeed * delta));
		_filter.CutoffHz = _cutoff;
	}
}
