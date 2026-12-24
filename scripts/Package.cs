using System.Collections.Generic;

// What a package is about. The rest of it only fills it up, so that all of them are worth
// about the same.
public enum PackageKind
{
	BigGuns,
	SmallGuns,
	Systems,
	Upgrades,
	Ship,
	LargeMount,
	Repairs
}

// In an arena everybody picks one of a few before the first wave and after every one, and
// gets all parts of it.
public record Package(PackageKind Kind, List<Reward> Parts)
{
	public string Title => Kind switch
	{
		PackageKind.BigGuns => "Big guns",
		PackageKind.SmallGuns => "Small guns",
		PackageKind.Systems => "Ship systems",
		PackageKind.Upgrades => "Upgrades",
		PackageKind.Ship => "Another ship",
		PackageKind.LargeMount => "Large mount",
		_ => "Repairs and armor"
	};
}
