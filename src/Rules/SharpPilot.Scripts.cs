namespace TidebreakWars.Rules;

public sealed partial class SharpPilot
{
    private void Play(string id)
    {
        switch (id)
        {
            case "bait": Bait(); break;
            case "airships": Airships(); break;
            case "wall": Wall(); break;
            case "quiet": Quiet(); break;
            case "soldiers": Soldiers(); break;
            case "ice": Ice(); break;
            case "twenty": Twenty(); break;
        }
    }

    // The hovercraft go out on the sea. The raiders follow as far as the last sand and wait there for them.
    private void Bait()
    {
        int[] trucks = All("trucks"), skiffs = All("skiffs"), raiders = All("raiders");
        if (!Trick)
        {
            if (Once("go")) { Give(OrderKind.Move, Place("home"), trucks); Give(OrderKind.AttackMove, Place("home"), Own("halberd", "skiff-lancer")); }
            Go(OrderKind.AttackMove, Place("home"), 30, Own("halberd", "skiff-lancer"));
            return;
        }
        if (Once("go")) { Give(OrderKind.Move, Place("home"), [.. trucks, .. Own("halberd")]); Hold(Stance.HoldFire, skiffs); }
        // First where the raiders see them, then out on the water, where nobody follows. The raiders wait on the last sand.
        if (Once("wave")) Give(OrderKind.Move, Cell(225, 85), skiffs);
        if (raiders.Length > 0 && skiffs.Length > 0 && skiffs.Min(i => raiders.Min(r => Apart(i, r))) < 95 && Now > 15 && Once("out")) Give(OrderKind.Move, Cell(62, 92), skiffs);
    }
}
