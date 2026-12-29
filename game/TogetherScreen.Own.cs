using Godot;
using TidebreakWars.NewCoast;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// A coast that the host has drawn, at the table of a match together. Its title is the whole drawing, so every computer makes the land for itself, as it does for a new coast.
public sealed partial class TogetherScreen
{
    private OwnTile? _own;

    private void AddOwn(Container shores)
    {
        _own = new OwnTile(SetupScreen.PaintOwn) { Name = "OwnCoast", CustomMinimumSize = new Vector2(0, _tight ? 84 : 92), SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
        _own.Pressed += () => { Main.Click(); TakeMap(() => MatchChoice.SetMap(MatchChoice.OwnMap!)); };
        shores.AddChild(_own);
    }

    private void MarkOwn()
    {
        if (_own == null) return;
        _own.Visible = MatchChoice.OwnMap != null;
        if (MatchChoice.OwnMap is not { } title) return;
        _own.Mark(MatchChoice.OnOwn);
        // Nobody is sent away because the host has drawn a small one.
        int places = Coast.PlacesOf(title), persons = _shown!.Chairs.Count(c => c.Kind == ChairKind.Person);
        _own.Disabled = (places == 2 ? 4 : places) < persons;
    }
}
