using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Two matches end in a way of their own. King of the harbour: the ships that float sail in a ring around it and sound their horns one after the
// other; at low water the vehicles that stand there do it. Survival: the night goes, and what is left of the last wave turns round and leaves.
// Only drawn, as everything after the last tick. docs/first-last.md
public partial class Battle
{
    /// <summary>The way of the ships around the harbour. It is a whole ring, or as much of one as there is water.</summary>
    /// <param name="From">Where it begins, as an angle: 0 is along Z.</param>
    /// <param name="Turn">How much of a ring it is, in radians.</param>
    /// <param name="Room">So far the first one goes, in m. In a whole ring they never stop.</param>
    private sealed record Parading(Vector3 Middle, float Reach, float From, float Turn, float Between, float Room, int[] Ships)
    {
        public bool Whole => Turn > Mathf.Tau - 0.01f;
        /// <summary>Where its middle is, seen from the harbour. Of a whole ring it does not matter.</summary>
        public Vector3 Side => new(Mathf.Sin(From + Turn / 2), 0, Mathf.Cos(From + Turn / 2));
    }

    private const int MostInRing = 8, Around = 96;   // ships, and the places of a ring that are looked at
    private const float Cruises = 4.6f, Keel = 1.5f; // m a second, and m of water under a ship

    /// <summary>Whether a ship has water under it now, and does not lie on the flats.</summary>
    private bool HasWater(int slot) => Now.Kind[slot] == Mover.Ship && WaterLevel - HeightAt(Now.Place[slot].X, Now.Place[slot].Z) > 0.8f;

    /// <summary>Finds the ring: as near as there is deep water without anything in it.</summary>
    private Parading? RingOf(int side, Vector3 middle)
    {
        int[] ships = [.. NearOf(side, middle, 330).Where(i => HasWater(i) && Match.World.Types[Now.Type[i]] is { IsGiant: false, Role: not Role.Submarine }).OrderBy(i => Now.Place[i].DistanceTo(middle)).Take(MostInRing)];
        if (ships.Length == 0) return null;
        // From the middle of one to that of the next: the longest of them and some water.
        float apart = ships.Max(i => UnitModels.LengthOf(Match.World.Types[Now.Type[i]])) + 14;
        // Everything else that stands or floats near there stays where it is.
        (Vector3 Place, float Reach)[] others = [.. Enumerable.Range(0, Now.Count).Where(i => Now.Alive[i] && Now.Kind[i] != Mover.Air && Now.Within[i] < 0 && !ships.Contains(i) && Now.Place[i].DistanceTo(middle) < 120).Select(i => (Now.Place[i], Match.World.Types[Now.Type[i]].Reach / 1000f + 5))];
        Parading? best = null;
        for (float reach = 46; reach <= 82; reach += 6)
        {
            var free = new bool[Around];
            for (int n = 0; n < Around; n++) free[n] = Free(n * Mathf.Tau / Around, reach);
            // The longest piece without a gap.
            (int first, int most) = (0, 0);
            for (int n = 0; n < Around && most < Around; n++)
            {
                int length = 0;
                while (length < Around && free[(n + length) % Around]) length++;
                if (length > most) (first, most) = (n, length);
            }
            float turn = most * Mathf.Tau / Around, long_ = turn * reach;
            int count = Math.Min(ships.Length, most == Around ? (int)(long_ / apart) : (int)((long_ - 30) / apart) + 1);
            if (long_ < 75 || count < 1) continue;
            float between = most == Around ? long_ / count : apart;
            if (best == null || most == Around && !best.Whole || !best.Whole && turn > best.Turn + 0.3f) best = new Parading(middle, reach, first * Mathf.Tau / Around, turn, Math.Min(between, apart + 12), long_ - between * (count - 1), ships[..count]);
            if (best.Whole) break;
        }
        return best;

        bool Free(float angle, float reach)
        {
            foreach (float aside in (ReadOnlySpan<float>)[-4, 0, 4])
            {
                Vector3 at = middle + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * (reach + aside);
                if (at.X < 6 || at.Z < 6 || at.X > _terrain.Land.MapWide - 6 || at.Z > _terrain.Land.MapHigh - 6 || WaterLevel - HeightAt(at.X, at.Z) < Keel || Map.IsBlocked(CellOf(at)) || Map.BridgeAt(CellOf(at)) >= 0) return false;
                foreach ((Vector3 place, float wide) in others) if (new Vector2(place.X - at.X, place.Z - at.Z).Length() < wide) return false;
            }
            return true;
        }
    }

    /// <summary>One picture of the ring. They are there with the cut, and under way already.</summary>
    private void SailAround(Parading ring, float since)
    {
        // Along a piece of a ring they slow down before its end.
        float gone = ring.Whole ? since * Cruises : ring.Room * (1 - Mathf.Exp(-since * Cruises / Math.Max(1, ring.Room)));
        for (int n = 0; n < ring.Ships.Length; n++)
        {
            int ship = ring.Ships[n];
            if (!Now.Alive[ship]) continue;
            float angle = ring.From + (gone + ring.Between * (ring.Ships.Length - 1 - n)) / ring.Reach;
            Vector3 at = ring.Middle + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * ring.Reach;
            (Now.Place[ship], Now.Heading[ship], Now.Moving[ship]) = (at with { Y = Now.Place[ship].Y }, Mathf.PosMod(angle + Mathf.Pi / 2, Mathf.Tau), ring.Whole || ring.Room - gone > 2);
            (_before.Place[ship], _before.Heading[ship]) = (Now.Place[ship], Now.Heading[ship]);
        }
    }

    /// <summary>The vehicles near the flag, for when the sea is out.</summary>
    private int[] TrucksNear(int side, Vector3 place) => [.. NearOf(side, place, 110).Where(i => Now.Kind[i] is Mover.Tank or Mover.Hover && !Match.World.Types[Now.Type[i]].IsGiant).OrderBy(i => Now.Place[i].DistanceTo(place)).Take(MostInRing)];

    // ---- Survival ----

    /// <summary>In a base there is hardly room for a flag. This is the nearest place at its edge from which one sees the base, and where the camera has room on the other side.</summary>
    private Vector3? SquareOf(int side)
    {
        int main = Enumerable.Range(0, Now.Count).FirstOrDefault(i => Now.Alive[i] && Now.Team[i] == side && Now.Kind[i] == Mover.Fixed && Match.World.Types[Now.Type[i]].Role == Role.Command, -1);
        if (main < 0) return null;
        Vector3 home = Now.Place[main];
        (Vector3 Place, float Reach)[] stands = [.. Enumerable.Range(0, Now.Count).Where(i => Now.Alive[i] && Now.Kind[i] != Mover.Air && Now.Within[i] < 0 && Now.Place[i].DistanceTo(home) < 260).Select(i => (Now.Place[i], Now.Kind[i] == Mover.Fixed ? Math.Max(Match.World.Types[Now.Type[i]].Wide, Match.World.Types[Now.Type[i]].Deep) * 1.1f : Match.World.Types[Now.Type[i]].Reach / 1000f))];
        (float best, Vector3? found) = (float.MinValue, null);
        for (float far = 24; far <= 170; far += 6)
            for (int n = 0; n < 32; n++)
            {
                float angle = n * Mathf.Tau / 32;
                Vector3 out_ = new(Mathf.Sin(angle), 0, Mathf.Cos(angle)), at = home + out_ * far;
                at.Y = HeightAt(at.X, at.Z);
                if (at.Y < WaterLevel + 0.4f || Math.Abs(HeightAt(at.X + 4, at.Z) - HeightAt(at.X - 4, at.Z)) > 1.4f || Math.Abs(HeightAt(at.X, at.Z + 4) - HeightAt(at.X, at.Z - 4)) > 1.4f) continue;
                if (!Free(at, 10)) continue;
                // The camera stands further out and looks past the flag to the base.
                // The soldiers stand between, on level ground and not down a slope.
                var aside = new Vector3(out_.Z, 0, -out_.X);
                bool room = Level();
                for (int k = 1; k <= 4 && room; k++) { Vector3 eye = at + out_ * (6 + 6.5f * k); room = Free(eye, 3) && HeightAt(eye.X, eye.Z) < at.Y + 2.5f && !Map.IsBlocked(CellOf(eye)); }
                bool Level() { foreach (float step in (ReadOnlySpan<float>)[5, 8, 11]) foreach (float left in (ReadOnlySpan<float>)[-5, 0, 5]) if (at + out_ * step + aside * left is var post && Math.Abs(HeightAt(post.X, post.Z) - at.Y) > 0.9f) return false; return true; }
                float worth = (room ? 60 : 0) - far * 0.45f;
                if (worth > best) (best, found) = (worth, at);
            }
        return found;

        bool Free(Vector3 at, float within) { foreach ((Vector3 place, float reach) in stands) if (new Vector2(place.X - at.X, place.Z - at.Z).Length() < reach + within) return false; return true; }
    }

    /// <summary>What is left of the last wave: which slots, and the way each goes.</summary>
    private (int Slot, Vector3 Way)[] LeaversFrom(Vector3 home) => Match.NamedUnits().Select(u => u.Slot).ToHashSet() is var known ? [.. Enumerable.Range(0, Now.Count).Where(i => !known.Contains(i) /* who has a part in the story stays */ && Now.Alive[i] && Now.Team[i] != Side && Now.Kind[i] != Mover.Fixed && Now.Within[i] < 0 && !Match.World.Types[Now.Type[i]].IsOfPlace).Select(i => (i, ((Now.Place[i] - home) with { Y = 0 }).Normalized()))] : [];

    /// <summary>They turn round and go, each as fast as it can, until something is in the way.</summary>
    private void Leave((int Slot, Vector3 Way)[] leavers, float played)
    {
        foreach ((int i, Vector3 way) in leavers)
        {
            if (!Now.Alive[i] || way == default) continue;
            UnitType type = Match.World.Types[Now.Type[i]];
            float wanted = Mathf.Atan2(way.X, way.Z), heading = Mathf.RotateToward(Now.Heading[i], wanted, 1.5f * played), off = Math.Abs(Mathf.AngleDifference(heading, wanted));
            float speed = Math.Min(14, type.Speed * Tide.TicksPerSecond / 1000f) * Mathf.SmoothStep(1.4f, 0.3f, off);
            Vector3 next = Now.Place[i] + new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * speed * played;
            bool inside = next.X > 3 && next.Z > 3 && next.X < _terrain.Land.MapWide - 3 && next.Z < _terrain.Land.MapHigh - 3;
            float deep = inside ? WaterLevel - HeightAt(next.X, next.Z) : 0;
            bool free = inside && (Now.Kind[i] == Mover.Air || !Map.IsBlocked(CellOf(next)) && Math.Abs(HeightAt(next.X, next.Z) - HeightAt(Now.Place[i].X, Now.Place[i].Z)) < 0.6f && Now.Kind[i] switch { Mover.Ship => deep > Keel, Mover.Hover => true, _ => deep < 0.5f });
            Now.Heading[i] = heading;
            Now.Moving[i] = free && speed > 0.5f;
            if (free) Now.Place[i] = Now.Kind[i] is Mover.Tank or Mover.Foot ? next with { Y = Now.Place[i].Y + HeightAt(next.X, next.Z) - HeightAt(Now.Place[i].X, Now.Place[i].Z) } : next;
            (_before.Place[i], _before.Heading[i]) = (Now.Place[i], Now.Heading[i]);
        }
    }

    private const float Sunrise = 0.24f; // how dark it still is in the end: the sun stands low and red

    /// <summary>It was a long night, whatever the hour of the match was, and now it goes.</summary>
    private void EndNight(double since)
    {
        if (_night == null) SetUpNight(new NightView(_terrain, new DayClock(DayChoice.Night)));
        _night!.Ending = Mathf.Lerp(1, Sunrise, Mathf.SmoothStep(0.4f, (float)Glories - 0.6f, (float)since));
    }
}
