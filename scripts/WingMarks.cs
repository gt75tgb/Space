using System.Linq;
using Godot;

// Small marks above every wing, because single craft are hard to see from far away:
// a dot for each one that is left. After an order also what that was.
public partial class WingMarks : Node2D
{
	private const double ShownTime = 1.3;
	private const float DotRadius = 2.4f;
	private const float DotGap = 8f;
	private const float MarkRoom = 30f;
	private const float NormalZoom = 0.6f;

	private static readonly Color EnemyColor = new(1f, 0.42f, 0.34f);

	private readonly Run _run;

	public WingMarks(Run run)
	{
		_run = run;
		ZIndex = 2;
	}

	// Godot creates one of these without arguments when it loads the script
	public WingMarks()
	{
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_run?.Encounter == null)
			return;

		// As big as always when the camera is far away
		float scale = NormalZoom / (GetViewport().GetCamera2D()?.Zoom.X ?? NormalZoom);

		foreach (Wing wing in _run.Wings.All)
		{
			// No dots for craft that are lost in a cloud
			WingCraft[] shown = wing.Craft
				.Where(craft => IsInstanceValid(craft) && craft.IsAlive && !craft.IsUnseen)
				.ToArray();
			int count = shown.Length;

			if (count == 0)
				continue;

			Vector2 center = shown.Aggregate(Vector2.Zero, (sum, craft) => sum + craft.GlobalPosition) / count;
			Color color = wing.IsOwn ? _run.GetPlayerColor(wing.OwnerId) : EnemyColor;
			Vector2 place = center + Vector2.Up * MarkRoom * scale;

			for (int i = 0; i < count; i++)
			{
				DrawCircle(
					place + Vector2.Right * (i - (count - 1) / 2f) * DotGap * scale,
					DotRadius * scale,
					new Color(color, 0.85f)
				);
			}

			if (wing.IsOwn && wing.Order != WingOrder.Land && wing.OrderAge < ShownTime)
				DrawOrder(wing, center, color, scale);
		}
	}

	private void DrawOrder(Wing wing, Vector2 center, Color color, float scale)
	{
		if (_run.FindBody(wing.TargetId) is not { } target)
			return;

		float strength = 1f - (float)(wing.OrderAge / ShownTime);
		Vector2 place = target.GlobalPosition;

		DrawLine(center, place, new Color(color, 0.35f * strength), 1.5f * scale);
		color = new Color(color, 0.8f * strength);

		if (wing.Order == WingOrder.Attack)
			DrawSwords(this, place, 26f * scale, color, 3f * scale);
		else
			DrawShield(this, place, 24f * scale, color, 3f * scale);
	}

	public static void DrawSwords(CanvasItem canvas, Vector2 place, float size, Color color, float width)
	{
		foreach (float side in new[] { -1f, 1f })
		{
			Vector2 tip = place + new Vector2(side * size, -size);
			Vector2 end = place + new Vector2(-side * size, size);
			Vector2 guard = place + new Vector2(-side * size, size) * 0.5f;
			Vector2 across = new Vector2(side, 1f).Normalized() * size * 0.32f;

			canvas.DrawLine(tip, end, color, width);
			canvas.DrawLine(guard - across, guard + across, color, width);
		}
	}

	public static void DrawShield(CanvasItem canvas, Vector2 place, float size, Color color, float width)
	{
		canvas.DrawPolyline(
			new[]
			{
				place + new Vector2(0f, -size),
				place + new Vector2(size * 0.8f, -size * 0.65f),
				place + new Vector2(size * 0.7f, size * 0.3f),
				place + new Vector2(0f, size),
				place + new Vector2(-size * 0.7f, size * 0.3f),
				place + new Vector2(-size * 0.8f, -size * 0.65f),
				place + new Vector2(0f, -size)
			},
			color,
			width
		);
	}
}
