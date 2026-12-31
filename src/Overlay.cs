using UnityEngine;

namespace Encore;

internal sealed class Overlay : MonoBehaviour
{
	internal Plugin Owner;

	private void Awake()
	{
		base.useGUILayout = false;
		base.enabled = false;
	}

	private void OnGUI()
	{
		long started = Load.Begin();
		Load.CountDraw();
		Owner.DrawGui();
		Load.End(started);
	}

	private void LateUpdate()
	{
		long started = Load.Begin();
		Owner.AfterFrame();
		Load.End(started);
	}
}
