namespace Encore;

/// Босс DLC: где у него лежат пороги фаз. Таблицы здоровья фаз у годхома для них нет,
/// поэтому Encore меняет здоровье босса и пороги прямо в его FSM (PhaseMarks.cs).
internal sealed class MarkPlan
{
	/// Объект босса в сцене, FSM у него всегда «Control».
	internal string Object;

	/// Переменные FSM: порог второй фазы, третьей и так далее. Фаза N начинается, когда здоровье меньше порога.
	internal string[] Marks;

	/// Здоровье фаз для окна, пока бой ещё ни разу не был виден.
	internal int[] Shown;

	/// Числа, которые к началу фазы уже должны накопиться: { фаза, переменная, число }.
	internal object[][] Presets;

	/// Plasmidia: первые атаки, первый нырок, лечение и «ненастоящая» смерть (см. PhaseMarks).
	internal bool Diver;
}
