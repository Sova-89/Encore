using UnityEngine;

namespace Encore;

internal sealed class ModsOverlay : MonoBehaviour
{
	private void Awake()
	{
		base.useGUILayout = false;
		base.enabled = false;
	}

	private void OnGUI()
	{
		if (Event.current.type == EventType.Repaint)
		{
			HitCounterMod.Draw();
			DoubleDamageMod.Draw();
		}
	}
}
