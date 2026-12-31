namespace Encore;

internal static class Rooms
{
	internal static bool Same(string actual, string room)
	{
		if (actual == null || room == null)
		{
			return false;
		}
		if (!(actual == room))
		{
			return actual.StartsWith(room + "_");
		}
		return true;
	}
}
