using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Development only: every part of the menus in every state, in one picture. --preview=parts, docs/design-system.md</summary>
public sealed partial class PartsScreen : Control
{
    private HBoxContainer _all = null!;

    private void Fit()
    {
        var room = new Vector2(GetViewportRect().Size.X - 120, GetViewportRect().Size.Y - Menu.HeadHigh - SlabFoot.High - 24);
        Vector2 least = _all.GetCombinedMinimumSize();
        float scale = Math.Min(1, Math.Min(room.X / least.X, room.Y / least.Y));
        (_all.Scale, _all.Size, _all.Position) = (new Vector2(scale, scale), room / scale, new Vector2(60, Menu.HeadHigh + 12));
    }

    /// <summary>The second page: what was cut out of a match, a row for each kind of part.</summary>
    internal void ShowBattle(List<Image>[] rows)
    {
        foreach (Node old in _all.GetChildren()) { _all.RemoveChild(old); old.QueueFree(); }
        Button[] pages = [.. GetNode(".").FindChildren("*", "Button", true, false).OfType<Button>().Where(b => b.ButtonGroup != null).Take(2)]; // no text
        pages[1].ButtonPressed = true;
        VBoxContainer panel = Menu.Panel(_all, 16, 0, true);
        float scale = GetViewport().GetScreenTransform().Scale.X;
        foreach (List<Image> row in rows)
        {
            var line = new HFlowContainer { MouseFilter = MouseFilterEnum.Ignore };
            foreach (string way in (string[])["h_separation", "v_separation"]) line.AddThemeConstantOverride(way, 16); // no text
            panel.AddChild(line);
            foreach (Image part in row) Menu.Picture(line, ImageTexture.CreateFromImage(part), part.GetWidth() / scale, part.GetHeight() / scale);
        }
        Fit();
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Control root, VBoxContainer body) = Menu.Screen("flood", "Parts"); // no text
        AddChild(root);
        Menu.Tabs(body, [T("Menu"), T("The match")], 0, _ => { });
        // All of it is always seen: with long words or large letters the parts are smaller here, and only here.
        HBoxContainer all = _all = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        all.AddThemeConstantOverride("separation", 16); // no text
        root.AddChild(all);
        Callable.From(Fit).CallDeferred();
        VBoxContainer keys = Menu.Panel(all, 12, 560), rules = Menu.Panel(all, 12, 640), rest = Menu.Panel(all, 12, 420, true);

        // ---- Keys: rest, pointed at, pressed or chosen, locked, and with the ring of the controller ----
        foreach ((Menu.Kind kind, string name, float high) in new[] { (Menu.Kind.Main, T("Start"), Kit.High), (Menu.Kind.Plain, T("Back"), Kit.High), (Menu.Kind.Danger, T("Delete"), Kit.High), (Menu.Kind.Plain, T("Medium"), Kit.Low) })
        {
            HBoxContainer row = Menu.Row(keys, 12);
            foreach (string state in (string[])["normal", "hover", "pressed", "disabled", "ring"])
            {
                bool option = high == Kit.Low;
                Button key = Menu.Key(row, name, () => { }, 0, high, kind, Kit.Text, option: option);
                key.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                if (state == "ring") key.Draw += () => Menu.Outline(key, new Rect2(Vector2.Zero, key.Size)); // no text
                else key.AddThemeStyleboxOverride("normal", key.GetThemeStylebox(state)); // no text
                key.Disabled = state == "disabled"; // no text
            }
        }
        Menu.Line(keys);
        Menu.Choice(keys, [T("Easy"), T("Medium"), T("Hard"), T("Admiral")], 1, _ => { });
        HBoxContainer small = Menu.Row(keys, 12);
        Menu.Key(small, T("Rules"), () => { }, 0, Kit.High, size: Kit.Text, icon: "gear");
        Menu.Key(small, "", () => { }, Kit.High, Kit.High, icon: "lost");
        StepValue slow = Menu.Stepper(small, "Part", 140, _ => { }, out _); // no text
        (slow.Text, slow.Steps) = (T("Slow"), (0, 3));
        Menu.Line(keys);
        foreach ((string country, bool on) in new[] { ("france", true), ("", true), ("egypt", false) }) // no text
        {
            keys.AddChild(new SidesScreen.Band { Nation = Nation.Find(country), Called = Nation.Find(country) is { } nation ? Shown(nation.Name) : T("Surprise"), Says = [(T("Medium"), Kit.Rest)], HasDisc = true, Colour = country == "" ? null : country == "france" ? 1 : 0, Start = country == "france" ? 2 : null, CustomMinimumSize = new Vector2(0, 84), Disabled = !on }.Alone()); // no text
        }

        // ---- Rules: as usual, changed, locked, off ----
        Texture2D View(string name) => GD.Load<Texture2D>($"res://assets/menu/rule-{name}.webp");
        Menu.Rule(rules, "Part1", T("Weather"), [T("Sometimes", "weather"), T("Often", "weather")], 0, 0, _ => View("rain"), _ => { });
        Menu.Rule(rules, "Part2", T("Time of day"), [DaySign.NameOf(DayChoice.Day), DaySign.NameOf(DayChoice.Night)], 1, 0, _ => View("night"), _ => { });
        Menu.Rule(rules, "Part3", T("Giants"), ["", ""], 1, 1, _ => View("giants"), _ => { });
        Menu.Rule(rules, "Part4", T("Powers"), ["", ""], 0, 1, _ => BoonArt.Of(BoonKind.Drop), _ => { });
        Menu.Rule(rules, "Part5", T("Wild land"), ["", ""], 1, 1, _ => View("wild"), _ => { }, T("Not on this map"));
        HBoxContainer colours = Menu.Row(rules, 8);
        foreach (Color colour in (Color[])[Kit.Rest, Kit.Quiet, Kit.Chosen, Kit.Changed, Kit.Ally, Kit.Enemy, Kit.Warning, Kit.Corner]) colours.AddChild(new ColorRect { Color = colour, CustomMinimumSize = new Vector2(0, Kit.Low), SizeFlagsHorizontal = SizeFlags.ExpandFill });

        // ---- Letters, a field, signs ----
        foreach (int size in (int[])[Kit.Great, Kit.Page, Kit.Title]) Menu.Heading(rest, T("Tidebreak"), size);
        Menu.Words(rest, T("High Dam Sluice: giant wave"), Kit.Text);
        Menu.Words(rest, T("Great Delta"), Kit.Small, Kit.Quiet);
        Menu.Line(rest);
        foreach ((string icon, string name) in new[] { ("wave", T("Low water, no tide")), ("eye", T("Map open")) }) // no text
        {
            HBoxContainer row = Menu.Row(rest, 8);
            Menu.Sign(row, icon, 24, Kit.Changed);
            Menu.Words(row, name, Kit.Text, font: Look.Strong);
        }
        Menu.Words(rest, T("This save is damaged and cannot be loaded."), Kit.Small, Kit.Warning, wrap: 300);
        rest.AddChild(new HSlider { Value = 60, CustomMinimumSize = new Vector2(0, 36) });
        Menu.Cap(Menu.Row(rest), "F");
        Menu.Quietly(Menu.Row(rest), "192.168.1.20", () => { }, "copy"); // no text
        Menu.Line(rest);
        // The keys on the steel of the foot, in the same states.
        HBoxContainer bare = Menu.Row(rest, 4);
        foreach (string state in (string[])["normal", "hover", "pressed", "disabled", "ring"]) // no text
        {
            Button key = Menu.Key(bare, T("Back"), () => { }, 0, Kit.High, size: Kit.Small, icon: "back");
            Slab.Bare(key, 5);
            key.Disabled = state == "disabled"; // no text
            if (key.Disabled) key.AddThemeStyleboxOverride("disabled", key.GetThemeStylebox("normal")); // no text
            if (state is "hover" or "pressed") key.AddThemeStyleboxOverride("normal", key.GetThemeStylebox(state)); // no text
            if (state == "ring") key.Draw += () => Menu.Outline(key, new Rect2(Vector2.Zero, key.Size)); // no text
        }
        HBoxContainer turns = Menu.Row(rest, 8);
        foreach ((bool on, bool open) in new[] { (true, true), (false, true), (true, false), (false, false) })
        {
            CheckButton turn = Menu.Switch(turns, on, _ => { });
            (turn.Disabled, turn.Modulate) = (!open, new Color(1, 1, 1, open ? 1 : 0.45f));
        }
        Menu.Gap(rest);

        // ---- The foot of the first screen and the set-up ----
        SlabFoot foot = SlabFoot.On(this);
        foot.Small(T("Back"), "back", () => { });
        foot.Small(T("SETTINGS"), "gear", () => { });
        foot.Begin(T("Start"), () => { });
    }
}
