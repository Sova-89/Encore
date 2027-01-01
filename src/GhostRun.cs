// ============================================================================
//  GhostRun.cs: одна записанная попытка для тени: где была Хорнет, какой кадр, сколько урона прошло боссу.
//  Здесь только данные, сравнение и файл, игра не нужна. Сама тень: Ghost.cs.
//  Кадры идут ровно 30 раз в секунду, поэтому время кадра = его номер / 30 и отдельно не хранится.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;

namespace Encore
{
    internal struct GhostFrame
    {
        internal float X, Y;
        internal float Turn;                  // поворот в градусах
        internal ushort Sprite, Damage;       // номер кадра в наборе; урон боссу с начала боя
        internal byte Set;                    // набор спрайтов (GhostRun.Sets)
        internal sbyte Side;                  // 1 или -1: куда смотрит; 0: Хорнет не видно
    }

    internal sealed class GhostRun
    {
        internal const int Rate = 30;
        const int Magic = 0x31474E45;         // «ENG1»
        const int MaxFrames = Rate * 3600;

        internal string Game = "";            // версия игры: в другой номера кадров могут не совпасть
        internal string Exit = "";            // куда вышли из комнаты; у боя пусто
        internal bool Won;
        internal float Left = 1f;             // доля здоровья босса в конце
        internal float Seconds;
        internal readonly List<string> Sets = new List<string>();
        internal readonly List<GhostFrame> Frames = new List<GhostFrame>(Rate * 60);

        internal void Clear()
        {
            Exit = "";
            Won = false;
            Left = 1f;
            Seconds = 0f;
            Sets.Clear();
            Frames.Clear();
        }

        /// Лучше ли эта попытка прежней: победа лучше смерти, быстрая победа лучше медленной, ближе к победе лучше.
        internal bool Beats(GhostRun old)
        {
            if (old == null) return true;
            if (Won != old.Won) return Won;
            return Won ? Seconds < old.Seconds : Left < old.Left;
        }

        internal void Write(Stream to)
        {
            var w = new BinaryWriter(to);
            w.Write(Magic);
            w.Write(Game); w.Write(Exit); w.Write(Won); w.Write(Left); w.Write(Seconds);
            w.Write((byte)Sets.Count);
            foreach (string s in Sets) w.Write(s);
            w.Write(Frames.Count);
            foreach (GhostFrame f in Frames)
            {
                w.Write(f.X); w.Write(f.Y); w.Write((short)Math.Round(f.Turn * 10f)); w.Write(f.Sprite); w.Write(f.Damage); w.Write(f.Set); w.Write(f.Side);
            }
            w.Flush();
        }

        /// null: файл чужой, испорчен или от другой версии игры.
        internal static GhostRun Read(Stream from, string game)
        {
            var r = new BinaryReader(from);
            if (r.ReadInt32() != Magic) return null;
            var run = new GhostRun { Game = r.ReadString() };
            if (run.Game != game) return null;
            run.Exit = r.ReadString(); run.Won = r.ReadBoolean(); run.Left = r.ReadSingle(); run.Seconds = r.ReadSingle();
            for (int i = r.ReadByte(); i > 0; i--) run.Sets.Add(r.ReadString());
            int count = r.ReadInt32();
            if (count < 1 || count > MaxFrames) return null;
            for (int i = 0; i < count; i++)
                run.Frames.Add(new GhostFrame
                {
                    X = r.ReadSingle(), Y = r.ReadSingle(), Turn = r.ReadInt16() / 10f, Sprite = r.ReadUInt16(), Damage = r.ReadUInt16(), Set = r.ReadByte(), Side = r.ReadSByte()
                });
            return run;
        }
    }
}
