namespace Encore;

internal sealed class AttackKind
{
	internal string Ru;

	internal string En;

	internal string[] Events;

	internal string Only;

	internal string[] States;

	internal string[][] Detours;

	internal string[][] Remaps;

	// { состояние, событие }: атаку запускает не случайный выбор, а отдельная проверка. Убираем событие из проверок
	internal string[][] Mutes;

	internal string Name
	{
		get
		{
			if (!L.IsRu)
			{
				return En;
			}
			return Ru;
		}
	}
}
