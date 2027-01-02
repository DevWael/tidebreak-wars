using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The rules at the foot of the panel: all of them are read at once, and each is changed where it stands. What is not as usual is bright and has a dot.
public abstract partial class SidesScreen
{
    private GridContainer _ruleGrid = null!;

    /// <summary>A mission and a sharp battle bring their own rules.</summary>
    private protected virtual bool HasRules => !_short;
    /// <summary>A guest only reads them.</summary>
    private protected virtual bool CanRule => true;
    /// <summary>One of them was changed.</summary>
    private protected abstract void TakeRules();

    /// <summary>Something is not as usual, so there is a key that turns all of it back.</summary>
    private protected bool Unusual { get; private set; }

    /// <summary>A sea that is not as usual.</summary>
    internal static string WordOf(SeaSpeed sea) => sea switch { SeaSpeed.LowWater => T("Low water, no tide"), SeaSpeed.HighWater => T("High water, no tide"), SeaSpeed.Normal => T("Normal sea"), _ => T("Very slow sea") };
    private static string WordOf(WeatherChoice weather) => weather switch { WeatherChoice.None => T("None", "weather"), WeatherChoice.Sometimes => T("Sometimes", "weather"), _ => T("Often", "weather") };
    private static string WordOf(MassWeapons weapons, bool several) => weapons switch { MassWeapons.All => several ? T("All", "weapons") : T("Allowed"), MassWeapons.National => T("No nuclear missiles"), _ => T("None", "weapons") };
    /// <summary>In one word, for the row: the list says all of it.</summary>
    private static string ShortOf(SeaSpeed sea) => sea switch { SeaSpeed.LowWater => T("Low", "sea"), SeaSpeed.HighWater => T("High", "sea"), _ => T(MatchChoice.NameOf(sea)) };

    /// <summary>Another kind of match has other rules, and another coast too.</summary>
    private void FillRules()
    {
        foreach (Node old in _ruleGrid.GetChildren()) { _ruleGrid.RemoveChild(old); old.QueueFree(); }
        Unusual = false;
        if (!HasRules) return;
        MatchSetup frame = Frame;
        bool bases = frame.Mode == MatchMode.Bases, one = frame.Isle || frame.Survival, wild = bases && !one && WildPlan.IsThere(frame.Map), room = bases && !frame.Isle && MatchChoice.PlanOf(frame.Map) is { Practice: false, Starts.Length: > 2 };
        string away = T("Not in this match"), battle = bases ? "" : away;
        // Only what is fair can be chosen: "no nuclear missiles" makes sense when every country has a weapon of its own.
        MassWeapons[] arms = Nation.All.All(n => n.Armed) ? [MassWeapons.All, MassWeapons.National, MassWeapons.None] : [MassWeapons.All, MassWeapons.None];
        var seas = MatchChoice.Seas;
        // The coast at the left: what the sea, the sky and the land do. The war at the right: what everybody can build and use.
        List("RuleSea", T("Speed of the sea"), [.. seas.Select(s => s.About == "" ? T(s.Name) : Menu.Facts(T(s.Name), T(s.About)))], ShortOf(frame.Sea), Array.FindIndex(seas, s => s.Speed == frame.Sea), Array.FindIndex(seas, s => s.Speed == MatchChoice.UsualSea), n => MatchChoice.SetSea(seas[n].Speed), frame.Isle ? away : ""); // no text
        Flip("RuleMoney", T("Unlimited money"), frame.UnlimitedMoney, false, MatchChoice.SetUnlimitedMoney, battle); // no text
        List("RuleWeather", T("Weather"), [.. Enum.GetValues<WeatherChoice>().Select(WordOf)], WordOf(frame.Weather), (int)frame.Weather, (int)WeatherChoice.Sometimes, n => MatchChoice.SetWeather((WeatherChoice)n)); // no text
        List("RuleWeapons", T("Big weapons"), [.. arms.Select(a => WordOf(a, arms.Length > 2))], frame.Weapons == MassWeapons.National ? T("Not nuclear") : WordOf(frame.Weapons, arms.Length > 2), Math.Max(0, Array.IndexOf(arms, frame.Weapons)), 0, n => MatchChoice.SetWeapons(arms[n]), battle); // no text
        List("RuleDay", T("Time of day"), [.. Enum.GetValues<DayChoice>().Select(DaySign.NameOf)], DaySign.NameOf(frame.Hour), (int)frame.Hour, (int)DayChoice.Day, n => MatchChoice.SetDay((DayChoice)n)); // no text
        Flip("RulePowers", T("Powers"), frame.Boons, true, MatchChoice.SetBoons, battle); // no text
        Flip("RuleMap", T("Map open"), frame.MapKnown, false, MatchChoice.SetMapKnown); // no text
        Flip("RuleGiants", T("Giants"), frame.Giants, true, MatchChoice.SetGiants, battle); // no text
        Flip("RuleWild", T("Wild land"), frame.Wild, true, MatchChoice.SetWild, wild ? "" : one ? away : bases ? T("Not on this map") : T("Only with bases")); // no text
        Flip("RulePlaces", T("Places to capture"), frame.Landmarks, true, MatchChoice.SetPlaces, room ? "" : frame.Isle ? away : bases ? T("Only on the large maps") : T("Only with bases")); // no text

        void List(string id, string name, string[] values, string says, int now, int usual, Action<int> choose, string locked = "")
        {
            RuleKey key = Add($"{id}Field", name, says, now != usual, locked); // no text
            key.SetMeta(Lists, values);
            key.Pressed += () =>
            {
                Main.Click();
                OpenList(key, name, 1, [.. values.Select((v, n) => ($"{id}Field{n}", v, "", true, n == now, (Action<CanvasItem, Rect2>?)null, (Action)(() => { CloseList(); if (n != now) Changed(() => choose(n)); })))]); // no text
            };
        }

        void Flip(string id, string name, bool now, bool usual, Action<bool> choose, string locked = "")
        {
            RuleKey key = Add($"{id}Switch", name, now ? T("On", "powers") : T("Off", "powers"), now != usual, locked); // no text
            key.Pressed += () => { Main.Click(); Changed(() => choose(!now)); };
        }

        RuleKey Add(string id, string name, string says, bool changed, string locked)
        {
            changed &= locked == "";
            Unusual |= changed;
            var key = new RuleKey(name, locked == "" ? says : "–", changed, id.EndsWith("Field")) { Name = id, Disabled = locked != "" || !CanRule, Locked = locked != "", TooltipText = locked, CustomMinimumSize = new Vector2((Room - 2 * Edge - 24) / 2, _tight ? 32 : 40) }; // no text
            key.SetMeta(Stands, says);
            _ruleGrid.AddChild(key);
            return key;
        }

        void Changed(Action change)
        {
            change();
            // The key that was pressed goes away, so not before its signal is over.
            Callable.From(TakeRules).CallDeferred();
        }
    }

    /// <summary>One rule in one line: its name, and what is chosen.</summary>
    internal sealed partial class RuleKey(string name, string says, bool changed, bool opens) : SetupScreen.Tile
    {
        /// <summary>It is no part of this match.</summary>
        public bool Locked { get; init; }
        /// <summary>For the self-test.</summary>
        internal string Value => says;
        internal bool Changed => changed;
        protected override bool Bare => true;
        public override void _Ready() { base._Ready(); AddThemeStyleboxOverride("disabled", new StyleBoxEmpty()); } // no text

        protected override void Paint()
        {
            bool hot = IsHovered() && !Disabled;
            float middle = Size.Y / 2, end = Size.X - (opens && !Disabled ? 20 : 4);
            int value = Math.Max(Look.Least, Menu.Letters(says, 20, Size.X * 0.5f - 20, Look.Strong, true));
            Color ink = Locked ? new Color(Kit.Quiet, 0.5f) : changed || hot ? Colors.White : Kit.Rest;
            float wide = Look.Wide(Shown(says), value, Look.Strong), room = end - wide - 10 - (changed ? 14 : 0);
            if (changed) { DrawCircle(new Vector2(5, middle), 4, Kit.Changed, true, -1, true); }
            float left = changed ? 15 : 0;
            Look.Plain(this, new Vector2(left, middle + 7), name, Menu.Letters(name, 20, room, Look.Letters, true), Locked ? new Color(Kit.Quiet, 0.5f) : changed ? Kit.Rest : Kit.Quiet);
            Look.Plain(this, new Vector2(end, middle + value * 0.36f), says, value, ink, HorizontalAlignment.Right, Look.Strong);
            if (opens && !Disabled) { Vector2 at = new(Size.X - 8, middle + 2); DrawPolyline([at + new Vector2(-4.5f, -2.5f), at + new Vector2(0, 2.5f), at + new Vector2(4.5f, -2.5f)], Kit.Chosen, 2, true); }
            Slab.Line(this, new Vector2(0, Size.Y - 1), new Vector2(Size.X, Size.Y - 1));
        }
    }
}
