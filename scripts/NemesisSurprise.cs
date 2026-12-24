using Godot;

// The Nemesis comes back, stronger and for the last time.
public class NemesisSurprise : Surprise
{
	private const double JumpTime = 1.3;
	private const double FlashInterval = 0.35;
	private const float Toughness = 1.05f;
	private const int Bounty = 200;

	private Vector2? _place;
	private double _jumpIn = JumpTime;
	private double _flashIn;
	private Enemy _enemy;
	private bool _isOver;

	public override bool KeepsFightOpen => HasStarted && !_isOver;

	protected override void Start()
	{
		_place = Arrivals.FindSpot(90f, 700f, 1000f);
		_isOver = _place == null;

		if (!_isOver)
			Run.Say($"The Nemesis is back! It has learned: {Run.NemesisKind.ToString().ToLower()} weapons hurt it less", true);
	}

	protected override void Go(double delta)
	{
		if (_isOver)
			return;

		if (_enemy == null)
		{
			_jumpIn -= delta;
			_flashIn -= delta;

			if (_jumpIn <= 0.0)
			{
				Run.Flash(_place.Value, 170f, Run.JumpColor, BlastKind.Jump);
				_enemy = Run.SpawnEnemy(
					Effects.Load(Nemesis.ScenePath), _place.Value, 0f, EnemyVariant.None, false, Toughness, "The Nemesis"
				);
				((Nemesis)_enemy).Resists = Run.NemesisKind;
			}
			else if (_flashIn <= 0.0)
			{
				_flashIn = FlashInterval;
				Run.Flash(_place.Value, 80f, Run.JumpColor, BlastKind.JumpWarning);
			}

			return;
		}

		if (!IsGone(_enemy))
			return;

		_isOver = true;
		Run.GiveCredits(Bounty, $"The Nemesis is gone for good. {Run.DescribePay(Bounty)} for everyone");
	}
}
