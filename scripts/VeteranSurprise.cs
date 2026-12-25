using System.Linq;
using Godot;

// Somebody with a name, twice the hull and a variant jumps in.
public class VeteranSurprise : Surprise
{
	private const double JumpTime = 1.3;
	private const double FlashInterval = 0.4;
	private const float Toughness = 2f;
	private const int Bounty = 100;

	// From the first map row on that each of them can come
	private static readonly (string Scene, int FirstRow)[] Options =
	{
		("gunship", 0), ("splitter", 2), ("bulwark", 4), ("torpedo_bomber", 5),
		("screener", 7), ("phantom", 13)
	};

	private static readonly string[] Names =
	{
		"Old Marrow", "Captain Vesk", "Red Ilona", "The Widow", "Sable Quint",
		"Brother Rust", "Lady Cinder", "Two-Tooth Orrin"
	};

	private Vector2 _place;
	private double _jumpIn;
	private double _flashIn;
	private PackedScene _scene;
	private string _name;
	private Enemy _enemy;
	private bool _isOver;

	public override bool KeepsFightOpen => HasStarted && !_isOver;

	protected override void Start()
	{
		// One of the two that come the latest
		string[] options = Options
			.Where(option => option.FirstRow <= Run.Depth)
			.Select(option => option.Scene)
			.TakeLast(2)
			.ToArray();

		_scene = Load(options[Run.Luck.Randi() % (uint)options.Length]);
		_name = Names[Run.Luck.Randi() % (uint)Names.Length];

		if (Arrivals.FindSpot(GameData.GetEnemy(_scene).Size, 700f, 1100f) is not Vector2 place)
		{
			_isOver = true;
			return;
		}

		_place = place;
		_jumpIn = JumpTime;
		Run.Say($"{_name} is here. {Run.DescribePay(Bounty)} for everyone who flies with you", true);
	}

	protected override void Go(double delta)
	{
		if (_isOver)
			return;

		if (_enemy == null)
		{
			Jump(delta);
			return;
		}

		if (!IsGone(_enemy))
			return;

		_isOver = true;
		Run.GiveCredits(Bounty, $"{_name} is destroyed. {Run.DescribePay(Bounty)} for everyone");
	}

	private void Jump(double delta)
	{
		_jumpIn -= delta;
		_flashIn -= delta;

		if (_jumpIn > 0.0)
		{
			if (_flashIn > 0.0)
				return;

			_flashIn = FlashInterval;
			Run.Flash(_place, 70f, Run.JumpColor, BlastKind.JumpWarning);
			return;
		}

		Run.Flash(_place, 150f, Run.JumpColor, BlastKind.Jump);
		_enemy = Run.SpawnEnemy(
			_scene,
			_place,
			0f,
			(EnemyVariant)(Run.Luck.Randi() % 3 + 1),
			false,
			Toughness,
			_name
		);
	}
}
