using UnityEngine;

namespace Encore;

internal sealed class TextWidth
{
	private readonly GUIContent content = new GUIContent();

	private string text;

	private GUIStyle style;

	private int version = -1;

	private float width;

	internal float Of(string newText, GUIStyle newStyle)
	{
		if (newText != text || newStyle != style || version != Theme.Version)
		{
			text = newText;
			style = newStyle;
			version = Theme.Version;
			content.text = newText;
			width = newStyle.CalcSize(content).x;
		}
		return width;
	}
}
