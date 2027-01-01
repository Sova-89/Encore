// ============================================================================
//  Ghost.cs: тень прошлой попытки. Рядом с Хорнет идёт полупрозрачная Хорнет и повторяет
//  лучшую или последнюю попытку: в бою годхома и, отдельным выключателем, на пути через комнаты.
//  Тень это одна картинка: ни коллайдеров, ни урона, ни звука. Выключена: ничего не пишется и не рисуется.
//  Время считаем игровое (Time.deltaTime): пауза и стоп-кадр стоят, скорость игры не мешает.
//  Файлы: BepInEx/config/Encore/ghosts, по два на бой или проход: last и best.
//  Конец боя и урон сообщает BossHp.cs, выход из комнаты Patches.cs.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace Encore
{
    /// Какую попытку показывать.
    public enum GhostKind { Off, Best, Last }

    internal static class Ghost
    {
        const float LongestFight = 900f;      // дольше не пишем: бой остаётся без тени
        const float LongestRoom = 300f;
        const float ShortestRoom = 1f;
        const float Jump = 3f;                // дальше между кадрами: телепорт, плавно не ведём
        const float Behind = 0.01f;           // тень чуть дальше от камеры, чем Хорнет
        static readonly Color Tint = new Color(0.55f, 0.8f, 1f, 0.4f);

        internal static ConfigEntry<GhostKind> Kind;
        internal static ConfigEntry<bool> Rooms;

        enum Stage
        {
            Skip,                             // ждём следующей комнаты
            Wait,                             // комната новая, Хорнет ещё не управляется
            Run
        }

        static Stage stage = Stage.Skip;
        static bool fight;                    // идёт бой, иначе проход комнаты
        static string key;                    // имя файлов; у прохода без выхода
        static string exit;                   // куда уходит Хорнет
        static float time;
        static int damage;
        static float damageAt;                // время последнего урона боссу: победу считаем по нему
        static bool tooLong;

        static GhostRun mine = new GhostRun();
        static GhostRun rival;                // с кем соревнуемся

        static HeroController hero;
        static tk2dSprite heroSprite;
        static MeshRenderer heroRenderer;
        static tk2dSpriteCollectionData lastSet;
        static byte lastSetAt;
        static readonly Dictionary<string, tk2dSpriteCollectionData> sets = new Dictionary<string, tk2dSpriteCollectionData>();

        static GhostSprite body;
        static MeshRenderer bodyRenderer;

        static string Folder { get { return Path.Combine(Path.Combine(Paths.ConfigPath, "Encore"), "ghosts"); } }

        internal static void Init(ConfigFile cfg)
        {
            Kind = cfg.Bind("Ghost", "Ghost", GhostKind.Off, "Тень прошлой попытки в боях годхома: Off нет, Best лучшая, Last последняя. Только картинка, ударить и задеть не может. A ghost of your best or last attempt in boss hall fights, picture only.");
            Rooms = cfg.Bind("Ghost", "GhostRooms", false, "Тень ещё и на пути через обычные комнаты, от входа до выхода. Нужна включённая тень (Ghost). The ghost also runs through ordinary rooms, needs Ghost on.");
        }

        // ---- что сообщает остальной Encore ------------------------------------------------

        /// Боссу прошёл урон.
        internal static void OnDamage(int dealt)
        {
            if (stage != Stage.Run || !fight || dealt <= 0) return;
            damage += dealt;
            damageAt = time;
        }

        /// Бой кончился победой или смертью.
        internal static void OnFightEnd(bool won, int full, int left)
        {
            if (stage != Stage.Run || !fight) return;
            Stop();
            if (tooLong) return;
            mine.Won = won;
            mine.Left = won || full <= 0 ? 0f : Mathf.Clamp01((float)left / full);
            mine.Seconds = won ? damageAt : time;
            Save(key);
            Plugin.Log.LogInfo("Тень записана: " + key + ", " + Sec(mine.Seconds) + ", кадров " + mine.Frames.Count);
        }

        /// Хорнет уходит в другую комнату.
        internal static void OnExit(string scene, string gate) { exit = scene + "~" + gate; }

        // ---- каждый кадр --------------------------------------------------------------------

        internal static void Tick()
        {
            if (Kind.Value == GhostKind.Off)
            {
                if (stage != Stage.Skip) Stop();
                return;
            }
            GameManager gm = GameManager.SilentInstance;
            if (gm == null || !FindHero()) { if (stage != Stage.Skip) Stop(); return; }
            if (gm.IsInSceneTransition)
            {
                if (stage == Stage.Run) LeaveRoom();
                stage = Stage.Wait;
                return;
            }
            if (stage == Stage.Skip) return;
            if (stage == Stage.Wait)
            {
                if (!hero.acceptingInput || hero.controlReqlinquished) return;
                Begin(gm.sceneName, gm.entryGateName);
                if (stage != Stage.Run) return;
            }
            // о смерти в бою BossHp сказал раньше нас в этом же кадре; если нет, боссу не досталось ни удара и сравнивать нечего
            if (hero.cState.dead) { Stop(); return; }
            Advance(Time.deltaTime);
        }

        static void Advance(float dt)
        {
            if (fight && BossHp.Over) { Hide(); return; }
            time += dt;
            Record();
            if (rival == null) return;
            Show(time);
        }

        static bool FindHero()
        {
            HeroController now = HeroController.SilentInstance;
            if (now == null) { hero = null; return false; }
            if (now == hero) return heroSprite != null && heroRenderer != null;
            hero = now;
            heroSprite = now.GetComponent<tk2dSprite>();
            heroRenderer = now.GetComponent<MeshRenderer>();
            lastSet = null;
            return heroSprite != null && heroRenderer != null;
        }

        static void Begin(string scene, string gate)
        {
            stage = Stage.Skip;
            fight = Fight.Now && BossRoom(scene);
            if (fight)
            {
                string boss, difficulty, title;
                Fight.Who(out boss, out difficulty, out title);
                key = Safe("fight~" + boss + "~" + scene + "~" + difficulty + (Fight.Practice ? "~practice" : ""));
            }
            else
            {
                if (!Rooms.Value || (!Fight.Now && Hall.Any && Hall.Now.HeroIsHere())) return;   // по Залу и Атриуму тень не ходит
                key = Safe("room~" + scene + "~" + gate) + "~";
            }
            time = damageAt = 0f;
            damage = 0;
            tooLong = false;
            exit = null;
            lastSet = null;
            mine.Clear();
            rival = Load(fight ? key : LastWay(key));
            stage = Stage.Run;
            if (rival == null && fight) Plugin.Toast(L.T("Тень: записываю этот бой, появится в следующем", "Ghost: recording this fight, it will appear in the next one"), 4f);
        }

        internal static bool BossRoom(string scene)
        {
            foreach (BossScene b in Hall.Now.Bosses.Values)
                if (b.sceneType == BossScene.SceneType.Boss && (b.sceneName == scene || (b.ascendedVersion != null && b.ascendedVersion.sceneName == scene))) return true;
            return false;
        }

        static void LeaveRoom()
        {
            bool done = !fight && exit != null && !tooLong && !hero.cState.dead && time >= ShortestRoom;
            GhostRun was = rival;
            Stop();
            if (!done) return;
            mine.Won = true;
            mine.Left = 0f;
            mine.Seconds = time;
            mine.Exit = exit;
            if (was != null && was.Exit == exit)
                Plugin.Toast(L.T("Комната: ", "Room: ") + Sec(time) + L.T(", тень ", ", ghost ") + Sec(was.Seconds) + " (" + (time <= was.Seconds ? "−" : "+") + Sec(Math.Abs(time - was.Seconds)) + ")", 3f);
            Save(key + Safe(exit));
        }

        static void Stop()
        {
            stage = Stage.Skip;
            rival = null;
            Hide();
        }

        static void Hide() { if (body != null) bodyRenderer.enabled = false; }

        // ---- запись ---------------------------------------------------------------------------

        static void Record()
        {
            if (tooLong) return;
            if (time > (fight ? LongestFight : LongestRoom)) { tooLong = true; mine.Clear(); return; }
            int need = (int)(time * GhostRun.Rate) + 1;
            if (mine.Frames.Count >= need) return;
            Transform t = hero.transform;
            Vector3 p = t.position;
            var f = new GhostFrame { X = p.x, Y = p.y, Turn = Mathf.DeltaAngle(0f, t.eulerAngles.z), Damage = (ushort)Math.Min(damage, ushort.MaxValue) };
            tk2dSpriteCollectionData set = heroSprite.Collection;
            if (heroRenderer.enabled && set != null)
            {
                if (set != lastSet) Use(set);
                f.Set = lastSetAt;
                f.Sprite = (ushort)heroSprite.spriteId;
                f.Side = (sbyte)(t.lossyScale.x * heroSprite.scale.x < 0f ? -1 : 1);
            }
            while (mine.Frames.Count < need) mine.Frames.Add(f);      // низкий fps: один кадр на несколько тактов
        }

        static void Use(tk2dSpriteCollectionData set)
        {
            string name = NameOf(set);
            sets[name] = set;
            int at = mine.Sets.IndexOf(name);
            if (at < 0 && mine.Sets.Count < 255) { at = mine.Sets.Count; mine.Sets.Add(name); }
            lastSet = set;
            lastSetAt = (byte)Math.Max(0, at);
        }

        static string NameOf(tk2dSpriteCollectionData set) { return (set.spriteCollectionName ?? "") + "|" + set.name; }

        // ---- показ ----------------------------------------------------------------------------

        static void Show(float at)
        {
            float exact = at * GhostRun.Rate;
            int i = (int)exact;
            List<GhostFrame> frames = rival.Frames;
            if (i >= frames.Count || frames[i].Side == 0 || !Dress(frames[i]))
            {
                Hide();
                return;
            }
            GhostFrame a = frames[i], b = frames[Math.Min(i + 1, frames.Count - 1)];
            float k = Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y) > Jump ? 0f : exact - i;
            Transform t = body.transform, h = hero.transform;
            Vector3 size = h.lossyScale;
            t.position = new Vector3(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k, h.position.z + Behind);
            t.eulerAngles = new Vector3(0f, 0f, a.Turn);
            t.localScale = new Vector3(Math.Abs(size.x) * a.Side, Math.Abs(size.y), 1f);
            bodyRenderer.sortingLayerID = heroRenderer.sortingLayerID;
            bodyRenderer.sortingOrder = heroRenderer.sortingOrder;
            bodyRenderer.enabled = true;
        }

        /// Ставит тени кадр Хорнет. Наборы спрайтов общие с ней, поэтому и скин у тени тот же.
        static bool Dress(GhostFrame f)
        {
            tk2dSpriteCollectionData set;
            if (f.Set >= rival.Sets.Count || !sets.TryGetValue(rival.Sets[f.Set], out set) || set == null || !set.IsValidSpriteId(f.Sprite)) return false;
            if (body == null)
            {
                var go = new GameObject("Encore Ghost") { layer = hero.gameObject.layer };
                UnityEngine.Object.DontDestroyOnLoad(go);
                body = tk2dBaseSprite.AddComponent<GhostSprite>(go, set, f.Sprite);
                bodyRenderer = go.GetComponent<MeshRenderer>();
                body.color = Tint;
            }
            else if (body.Collection != set || body.spriteId != f.Sprite) body.SetSprite(set, f.Sprite);
            return true;
        }

        /// Наборы из файла ищем в памяти игры один раз: какие не найдутся, те кадры тень пропустит.
        static void FindSets(GhostRun run)
        {
            bool all = true;
            foreach (string name in run.Sets)
            {
                tk2dSpriteCollectionData set;
                if (!sets.TryGetValue(name, out set) || set == null) all = false;
            }
            if (all) return;
            foreach (tk2dSpriteCollectionData set in Resources.FindObjectsOfTypeAll<tk2dSpriteCollectionData>())
            {
                string name = NameOf(set);
                if (run.Sets.Contains(name)) sets[name] = set;
            }
        }

        internal static string Sec(float s) { return s.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + L.T(" с", " s"); }

        // ---- файлы ------------------------------------------------------------------------------

        internal static string Safe(string name)
        {
            char[] c = name.ToCharArray();
            for (int i = 0; i < c.Length; i++)
                if (!char.IsLetterOrDigit(c[i]) && c[i] != '~' && c[i] != '_' && c[i] != '-' && c[i] != ' ') c[i] = '_';
            return new string(c);
        }

        /// Из комнаты можно выйти в разные стороны: берём ту, куда ходили последней. null: здесь ещё не ходили.
        static string LastWay(string from)
        {
            string found = null;
            DateTime newest = DateTime.MinValue;
            if (!Directory.Exists(Folder)) return null;
            foreach (string f in Directory.GetFiles(Folder, from + "*.last"))
            {
                DateTime when = File.GetLastWriteTimeUtc(f);
                if (when < newest) continue;
                newest = when;
                found = Path.GetFileNameWithoutExtension(f);
            }
            return found;
        }

        static GhostRun Load(string name)
        {
            if (name == null) return null;
            GhostRun run = Read(name, Kind.Value == GhostKind.Best ? ".best" : ".last");
            if (run != null) FindSets(run);
            return run;
        }

        static GhostRun Read(string name, string kind)
        {
            string path = Path.Combine(Folder, name + kind);
            try
            {
                if (!File.Exists(path)) return null;
                using (var s = new MemoryStream(File.ReadAllBytes(path))) return GhostRun.Read(s, Application.version);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("Тень не прочитана: " + name + kind + ", " + ex.Message); return null; }
        }

        static void Save(string name)
        {
            if (mine.Frames.Count == 0) return;
            mine.Game = Application.version;
            try
            {
                Directory.CreateDirectory(Folder);
                var s = new MemoryStream();
                mine.Write(s);
                byte[] bytes = s.ToArray();
                bool best = mine.Beats(Read(name, ".best"));
                File.WriteAllBytes(Path.Combine(Folder, name + ".last"), bytes);
                if (best) File.WriteAllBytes(Path.Combine(Folder, name + ".best"), bytes);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("Тень не сохранена: " + ex.Message); }
        }
    }

    /// Спрайт без коллайдеров: обычный tk2dSprite создаёт их сам, если они есть у кадра.
    public sealed class GhostSprite : tk2dSprite
    {
        protected override void UpdateCollider() { }
        protected override void CreateCollider() { }
    }
}
