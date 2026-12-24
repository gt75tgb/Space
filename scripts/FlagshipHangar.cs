using System.Linq;

// One of the three hangars of the Flagship. Without it its wing makes one last run and
// flees. Its number is its Chain.
public partial class FlagshipHangar : CruiserPart
{
	protected override void Move(double delta)
	{
		Body ??= Run.Enemies.OfType<Flagship>().FirstOrDefault();
		Place = Flagship.HangarPlaces[Chain];
		base.Move(delta);
	}

	public override void OnDestroyed()
	{
		if (IsInstanceValid(Body) && Body.IsAlive)
			Run.Say(Chain == Flagship.Middle ? "The hangar of the bombers is gone" : "A hangar of the fighters is gone", false);
	}
}
