using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Godot;

// The languages. English is written in the code, the data and the scenes, and it is also the
// key to every other language, in translations/fi.po and so on. What is missing there stays
// English.
//
// Labels, buttons and tooltips translate a text by themselves when it is exactly like its key.
// Everything else goes through here: texts with something in them, and what is drawn.
public static class Words
{
	public const string English = "en";

	// Each with its own name, so that everybody can find theirs
	public static readonly (string Code, string Name)[] Languages =
	{
		(English, "English"),
		("fi", "Suomi"),
		("fr", "Français"),
		("es", "Español")
	};

	private static Dictionary<string, string> _texts = new();
	private static List<(Regex Pattern, string Key)> _patterns;
	private static Translation _translation;

	public static string Language { get; private set; } = English;

	// Window is what everything is drawn in. Without this Godot takes the language of the PC.
	public static void Apply(Window window)
	{
		string wanted = Settings.Language;

		if (_translation != null)
			TranslationServer.RemoveTranslation(_translation);

		Language = Languages.Any(language => language.Code == wanted) ? wanted : English;
		_translation = Language == English ? null : GD.Load<Translation>($"res://translations/{Language}.po");
		_texts = new Dictionary<string, string>();
		_patterns = null;

		if (_translation != null)
		{
			foreach (string key in _translation.GetMessageList())
			{
				string text = _translation.GetMessage(key);

				if (key != "" && text != "")
					_texts[key] = text;
			}

			TranslationServer.AddTranslation(_translation);
		}

		TranslationServer.SetLocale(Language);
		Redraw(window);
	}

	// Labels do it by themselves, but not what is drawn
	private static void Redraw(Node node)
	{
		if (node is CanvasItem item)
			item.QueueRedraw();

		foreach (Node child in node.GetChildren())
			Redraw(child);
	}

	// Something from the data or the code. A text without a translation comes back as it is,
	// so it is fine to translate one twice.
	public static string T(string text)
	{
		return text != null && _texts.TryGetValue(text, out string found) ? found : text;
	}

	// With something in it: T($"Wave {wave}") looks for "Wave {0}". Words in there are
	// translated too. For names of players that is turned off with {name:raw}.
	public static string T(ref Sentence sentence) => sentence.Finish();

	// A text that the host has sent, which is always in English, because everybody can have
	// another language. It finds out by itself which sentence it was.
	public static string Read(string text)
	{
		if (string.IsNullOrEmpty(text) || Language == English)
			return text;

		string found = ReadLowered(text);

		if (found != text)
			return found;

		_patterns ??= CreatePatterns();

		foreach (var (pattern, key) in _patterns)
		{
			Match match = pattern.Match(text);

			if (match.Success)
				return Fill(_texts[key], match.Groups.Values.Skip(1).Select(group => Read(group.Value)).ToArray());
		}

		// Where something comes from and what it is, see Radio.Describe
		int colon = text.IndexOf(": ", StringComparison.Ordinal);

		return colon > 0
			? $"{T(text[..colon])}: {ReadLowered(text[(colon + 2)..])}"
			: text;
	}

	// Some of them come into the middle of a sentence, where they begin with a small letter
	private static string ReadLowered(string text)
	{
		if (_texts.TryGetValue(text, out string found))
			return found;

		return text != "" && _texts.TryGetValue(char.ToUpper(text[0]) + text[1..], out found)
			? char.ToLower(found[0]) + found[1..]
			: text;
	}

	// The ones with the most words first, because they fit to the fewest texts
	private static List<(Regex, string)> CreatePatterns()
	{
		return _texts.Keys
			.Where(key => key.Contains("{0}") && Regex.Replace(key, @"\{\d+\}", "").Count(char.IsLetter) >= 4)
			.OrderByDescending(key => Regex.Replace(key, @"\{\d+\}", "").Length)
			.Select(key => (
				new Regex("^" + Regex.Replace(Regex.Escape(key), @"\\\{\d+}", "(.+?)") + "$", RegexOptions.Singleline),
				key
			))
			.ToList();
	}

	private static string Fill(string text, IReadOnlyList<string> values)
	{
		var filled = new StringBuilder(text.Length + 32);

		for (int i = 0; i < text.Length; i++)
		{
			int end = text[i] == '{' ? text.IndexOf('}', i) : -1;

			if (end > 0 && int.TryParse(text.AsSpan(i + 1, end - i - 1), out int place) && place >= 0 && place < values.Count)
			{
				filled.Append(values[place]);
				i = end;
			}
			else
			{
				filled.Append(text[i]);
			}
		}

		return filled.ToString();
	}

	// What C# makes out of $"..." for T: the key, and what belongs into it
	[InterpolatedStringHandler]
	public ref struct Sentence
	{
		private readonly StringBuilder _key;
		private readonly List<string> _values;

		public Sentence(int literalLength, int formattedCount)
		{
			_key = new StringBuilder(literalLength + formattedCount * 3);
			_values = new List<string>(formattedCount);
		}

		public void AppendLiteral(string text) => _key.Append(text);

		public void AppendFormatted(string text) => Add(T(text));

		public void AppendFormatted(string text, string format) => Add(format == "raw" ? text : T(text));

		public void AppendFormatted<TValue>(TValue value) => AppendFormatted(value, null);

		public void AppendFormatted<TValue>(TValue value, string format)
		{
			string text = value is IFormattable formattable
				? formattable.ToString(format, null)
				: value?.ToString();

			Add(value is Enum ? T(text) : text);
		}

		private void Add(string text)
		{
			_key.Append('{').Append(_values.Count).Append('}');
			_values.Add(text);
		}

		public readonly string Finish() => Fill(T(_key.ToString()), _values);
	}
}
