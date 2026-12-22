using System.Collections.Generic;
using System.Linq;
using Godot;

// A big bar for every leader of the enemy.
public partial class BossBars : VBoxContainer
{
	private static readonly Vector2 BarSize = new(460f, 20f);

	// While something else protects it
	private static readonly Color ProtectedColor = new(0.75f, 0.62f, 0.3f);

	private readonly List<StatBar> _bars = new();

	public void Show(IEnumerable<Enemy> enemies)
	{
		Enemy[] leaders = enemies
			.Where(enemy => enemy.IsLeader && enemy.IsAlive)
			.OrderByDescending(enemy => enemy.Id)
			.ToArray();

		while (_bars.Count < leaders.Length)
		{
			var bar = new StatBar { CustomMinimumSize = BarSize };
			_bars.Add(bar);
			AddChild(bar);
		}

		for (int i = 0; i < _bars.Count; i++)
		{
			_bars[i].Visible = i < leaders.Length;

			if (i < leaders.Length)
				Show(_bars[i], leaders[i]);
		}
	}

	private static void Show(StatBar bar, Enemy enemy)
	{
		float shield = enemy.Shield?.Current ?? 0f;
		float max = enemy.MaxHull + enemy.MaxArmor + (enemy.Shield?.Max ?? 0f);

		if (enemy.IsProtected)
		{
			float whole = enemy.Hull + enemy.Armor + shield;
			bar.Show($"{enemy.DisplayName}, protected", max, (whole, ProtectedColor));
			return;
		}

		bar.Show(
			enemy.DisplayName,
			max,
			(enemy.Hull, UiStyle.Hull),
			(enemy.Armor, UiStyle.Armor),
			(shield, UiStyle.Shield)
		);
	}
}
