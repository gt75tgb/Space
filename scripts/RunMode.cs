// Chosen by the host in the lobby. A run is a route with all kinds of stops, and an arena
// is one hard wave after the other, see RunMap.GenerateArena. A daily run is a run that is
// the same for everybody on one day, see DailyRun. In an invasion some of the players fly the
// enemies of a normal run, see RunStateInvasion.
public enum RunMode
{
	Run,
	Arena,
	Daily,
	Invasion
}
