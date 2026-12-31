namespace Encore;

internal struct Rgba
{
	public float R;

	public float G;

	public float B;

	public float A;

	internal static readonly Rgba Clear = new Rgba(0f, 0f, 0f, 0f);

	public Rgba(float r, float g, float b, float a)
	{
		R = r;
		G = g;
		B = b;
		A = a;
	}
}
