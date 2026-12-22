// Guards a siege platform. A class of its own, so that the platform can find it.
public partial class FlakTurret : Enemy
{
	public override bool TakesTurns => false;
}
