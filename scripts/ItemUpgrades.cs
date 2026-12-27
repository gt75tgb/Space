// The questions about the upgrades of utility items. A place is one of their two options,
// counted from 0. Weapons have augments instead.
public static class ItemUpgrades
{
	public static (string Name, string Text) Get(ItemData item, int place)
	{
		UtilityUpgrades.Info option = UtilityUpgrades.Get(((UtilityData)item).Kind, (UtilityOption)(1 << place));

		return (option.Name, option.Text);
	}
}
