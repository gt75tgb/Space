// The same questions about the upgrades of weapons and of utility items. Bits is what
// somebody has of that item, one for every upgrade. A place is which one it is, counted
// from 0.
public static class ItemUpgrades
{
	public static bool CanUpgrade(ItemData item) => GetMaxLevel(item) > 0;

	public static int GetMaxLevel(ItemData item) => item switch
	{
		WeaponData => WeaponUpgrades.MaxLevel,
		UtilityData => UtilityUpgrades.MaxLevel,
		_ => 0
	};

	public static int CountPlaces(ItemData item) => item switch
	{
		WeaponData => WeaponUpgrades.PerType,
		UtilityData => UtilityUpgrades.PerItem,
		_ => 0
	};

	public static bool IsFull(ItemData item, int bits)
	{
		return WeaponUpgrades.CountLevels(bits) >= GetMaxLevel(item);
	}

	public static (string Name, string Text) Get(ItemData item, int place)
	{
		if (item is UtilityData utility)
		{
			UtilityUpgrades.Info option = UtilityUpgrades.Get(utility.Kind, (UtilityOption)(1 << place));
			return (option.Name, option.Text);
		}

		WeaponUpgrades.Info info = WeaponUpgrades.Get(((WeaponData)item).FiringType, place);
		return (info.Name, info.Text);
	}

	// The names of what it has, empty when it has nothing yet
	public static string Describe(ItemData item, int bits)
	{
		string text = "";

		for (int place = 0; place < CountPlaces(item); place++)
		{
			if ((bits & (1 << place)) != 0)
				text += (text == "" ? "" : ", ") + Words.T(Get(item, place).Name);
		}

		return text;
	}
}
