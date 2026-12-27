using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

public sealed partial class SelectionPanel
{
    /// <summary>The small signs on the picture, for the self-test: which upgrade stands where.</summary>
    public IReadOnlyDictionary<int, Rect2> Signs => _signs;
    private readonly Dictionary<int, Rect2> _signs = [];

    /// <summary>A small picture for each upgrade that this unit has, in the corner of its own picture. The mouse says what it does.</summary>
    private void PaintUpgrades(Rect2 frame, UnitType type)
    {
        _signs.Clear();
        int unit = Battle.Selected.FirstOrDefault(i => Battle.Now.Type[i] == type.Index && Battle.Now.Upgrades[i] != 0, -1);
        if (unit < 0) return;
        const float side = 34;
        foreach (Upgrade upgrade in Battle.Match.World.Types.Upgrades)
        {
            if ((Battle.Now.Upgrades[unit] >> upgrade.Number & 1) == 0) continue;
            var box = new Rect2(frame.Position + new Vector2(5 + _signs.Count * (side + 4), 5), side, side);
            Photo(this, upgrade.Type, box, Colors.White, 0.5f, 1.25f);
            DrawRect(box, Hovers(box) ? Ink : Gold, false, 1.6f);
            _signs[upgrade.Number] = box;
        }
    }

    /// <summary>After the button of the whole picture, so that these are asked first. A click does the same.</summary>
    private void NameUpgrades(Act click)
    {
        foreach ((int number, Rect2 box) in _signs)
            if (Battle.Match.World.Types.Upgrades[number] is var upgrade) Button(box, _ => Battle.Do(click), new Tip(upgrade.Name, upgrade.Text));
    }
}
