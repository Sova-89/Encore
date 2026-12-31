namespace Encore;

internal sealed class AttackSpec
{
	internal string Boss;

	internal string Object;

	internal string Fsm;

	internal AttackKind[] Kinds;

	internal string[] Objects;

	internal string[][] Groups = new string[0][];

	// Атаки, которыми можно заполнить выбор, где всё выключено (например, удар вблизи, когда Хорнет далеко).
	// Без этого такой выбор остаётся как в игре и возвращает выключенные атаки
	internal string[] Fill = new string[0];

	// { атака, состояние, событие, куда }: переходы, которые меняются, если атакой заполнили чужой выбор
	internal string[][] FillDetours = new string[0][];

	// { атака, состояние, событие отмены }: босс не делает эту атаку два раза подряд и просит выбрать другую.
	// Когда другой нет, выбор ходил бы по кругу, поэтому отмена убирается
	internal string[][] Unlocks = new string[0][];

	internal bool Matches(string objectName)
	{
		if (objectName == null)
		{
			return false;
		}
		for (int i = 0; i < Objects.Length; i++)
		{
			if (Objects[i] == objectName)
			{
				return true;
			}
		}
		return false;
	}
}
