using Godot;

// A damaged patrol ship jumps in and fights on the side of the party.
public class FriendSurprise : Surprise
{
	private const double JumpTime = 1.3;
	private const double FlashInterval = 0.4;
	private const float HullShare = 0.6f;
	private const int Thanks = 75;

	private Vector2? _place;
	private double _jumpIn;
	private double _flashIn;
	private Enemy _friend;

	protected override void Start() => Come();

	public void Come()
	{
		_place = Arrivals.FindSpot(GameData.GetEnemy(Load("patrol_ship")).Size, 500f, 900f);
		_jumpIn = JumpTime;

		if (_place != null)
			Run.Say("This is a patrol ship. We are damaged, but we can still fight!", false);
	}

	public void KeepGoing(double delta) => Go(delta);

	protected override void Go(double delta)
	{
		if (_place is not Vector2 place || _friend != null)
			return;

		_jumpIn -= delta;
		_flashIn -= delta;

		if (_jumpIn <= 0.0)
		{
			Run.Flash(place, 170f, Run.JumpColor, BlastKind.Jump);
			_friend = Run.SpawnEnemy(Load("patrol_ship"), place, 0f);
			_friend.ComeDamaged(HullShare);
		}
		else if (_flashIn <= 0.0)
		{
			_flashIn = FlashInterval;
			Run.Flash(place, 70f, Run.JumpColor, BlastKind.JumpWarning);
		}
	}

	public override void Finish()
	{
		if (_friend != null && !IsGone(_friend))
			Run.GiveCredits(Thanks, $"The patrol ship thanks you with {Run.DescribePay(Thanks)} each");
	}
}
