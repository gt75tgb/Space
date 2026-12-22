using System.Collections.Generic;
using Godot;

// Short lines during a fight about what happens, one after the other.
public partial class RadioLine : Label
{
	private const double ShowTime = 4.5;
	private const double FadeTime = 0.6;

	// When more of them wait, each one is shorter
	private const double HurryTime = 2.2;
	private const int MostWaiting = 3;

	private static readonly Color NormalColor = new(0.72f, 0.86f, 1f);
	private static readonly Color WarningColor = new(1f, 0.62f, 0.45f);

	private readonly Queue<(string Text, bool IsWarning)> _waiting = new();
	private double _age = double.MaxValue;

	public override void _Ready()
	{
		HorizontalAlignment = HorizontalAlignment.Center;
		MouseFilter = MouseFilterEnum.Ignore;
		AddThemeFontSizeOverride("font_size", 17);
		AddThemeConstantOverride("outline_size", 6);
		AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.85f));
		Text = "";
	}

	public void Add(string text, bool isWarning)
	{
		// What is urgent doesn't wait, and old news aren't news
		if (isWarning)
		{
			_waiting.Clear();
			Show(text, true);
			return;
		}

		while (_waiting.Count >= MostWaiting)
			_waiting.Dequeue();

		_waiting.Enqueue((text, false));
	}

	public void Clear()
	{
		_waiting.Clear();
		_age = double.MaxValue;
		Text = "";
	}

	private void Show(string text, bool isWarning)
	{
		_age = 0.0;
		Text = $"« {text} »";
		AddThemeColorOverride("font_color", isWarning ? WarningColor : NormalColor);
		Sounds.Play(Sound.Radio);
	}

	public override void _Process(double delta)
	{
		_age += delta;

		double time = _waiting.Count > 0 ? HurryTime : ShowTime;

		if (_age >= time && _waiting.TryDequeue(out var next))
			Show(next.Text, next.IsWarning);
		else if (_age >= ShowTime)
			Text = "";

		Modulate = new Color(1f, 1f, 1f, (float)Mathf.Clamp((ShowTime - _age) / FadeTime, 0.0, 1.0));
	}
}
