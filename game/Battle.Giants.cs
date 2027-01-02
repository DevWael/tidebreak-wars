using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The giants on the screen: what is seen and heard when one is begun, wakes, walks, fights, loses a part and falls. docs/giants.md.
public partial class Battle
{
    private GiantModels? _giants;
    private float _shock;                                   // how hard the ground shakes now
    private readonly Vector4[] _treads = new Vector4[4];    // the last steps: where, how strong and how wide. The trees bend away from them
    private bool _stilled;
    private int _tread, _foamed = -1;                       // and the tick in which the last foam was painted
    private readonly HashSet<int> _boomed = [];             // of a falling one: which of its bursts have been

    private static bool IsGiant(UnitType type) => GiantModels.Has(type.Model);
    private GiantModels Giants
    {
        get { if (_giants == null) AddChild(_giants = new GiantModels(_terrain.Land)); _giants.MakeAll(); return _giants; }
    }

    /// <summary>The place to look at so that one sees all of a unit. A giant is so high that with its feet in the middle of the view its head is behind the clock of the sea.</summary>
    internal Vector2 MiddleOf(int unit)
    {
        Vector3 at = Now.Place[unit];
        bool high = IsGiant(Match.World.Types[Now.Type[unit]]);
        return Raised(new Vector2(at.X, at.Z), high ? 0.5f * GiantModels.HeightOf(Match.World.Types[Now.Type[unit]].Model) : 0);
    }

    /// <summary>Where to look so that what is so high over a place is in the middle of the view, and not the ground below it.</summary>
    internal Vector2 Raised(Vector2 place, float high)
    {
        Vector3 back = new Vector3(0, 0, -high / Mathf.Tan(Mathf.DegToRad(ChosenTilt))).Rotated(Vector3.Up, _yaw);
        return place + new Vector2(back.X, back.Z);
    }

    private bool _asksForGiants;

    /// <summary>Their models are 50 MB, and most matches never see one. They come from the disk beside the drawing as soon as a dock for one stands, which is long before it grows.</summary>
    private bool NeedsGiants()
    {
        if (Now.Giants.Count > 0 || Now.Lying.Count > 0) return true;
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] || Now.Kind[i] != Mover.Fixed || Match.World.Types[Now.Type[i]].Role != Role.GiantDock) continue;
            if (Now.Grows[i] > 0) return true;
            if (!_asksForGiants) { _asksForGiants = true; Ahead.Ask(GiantModels.Needs); }
        }
        return false;
    }

    private static readonly Color RedBands = new(0.80f, 0.15f, 0.10f); // the lighthouse of the story has red bands like every other one, whoever leads it
    private bool Sleeps(GiantView giant) => giant.WakesAt - Now.Tick > World.Wakes;
    /// <summary>How bright the lamp of a lighthouse is: out, or on and off while it speaks.</summary>
    private float ShineOf(UnitType type) => type.Army != "nato" || Mission == null ? 1 : Now.IsDark ? 0 : Spoken is { } speech && Machines.IsLight(speech.Commander) && speech.Line.Text.Contains('•') ? Machines.Blinks(_time - speech.From) ? 1.25f : 0.05f : 1;

    private GiantView? GiantOf(int slot) => Now.Giants.Find(g => g.Slot == slot);

    // For itself, because a small function that remembers a unit is made anew for each unit of the loop around it.
    private UnitType GrowsIn(int dock) => Match.World.Types.All.First(t => t.IsGiant && t.MadeBy.Contains(dock));

    private void DrawGiants(float tick, float level, float delta)
    {
        _shock = Mathf.MoveToward(_shock * Mathf.Exp(-3.2f * delta), 0, 0.02f * delta);
        ShakeTrees(delta);
        if (!Match.HasGiants && Now.Giants.Count == 0 && Now.Lying.Count == 0) return;
        if (_giants == null)
        {
            if (!NeedsGiants()) return;
            AddChild(_giants = new GiantModels(_terrain.Land, whole: false));
        }
        // One part with each picture. Only who is there already, as in a loaded match, gets all at once.
        if (Now.Giants.Count == 0 && Now.Lying.Count == 0 && !_giants.More()) return;
        Giants.Begin(Camera, delta);
        foreach (GiantView giant in Now.Giants)
        {
            int i = giant.Slot;
            UnitType type = Match.World.Types[Now.Type[i]];
            Vector3 place = PlaceOf(i);
            float heading = i < _before.Count && _before.Alive[i] ? Mathf.LerpAngle(_before.Heading[i], Now.Heading[i], tick - Mathf.Floor(tick)) : Now.Heading[i];
            int target = Now.Aim[i];
            float? aim = target >= 0 && target < Now.Count && Now.Alive[target] ? Mathf.Atan2(Now.Place[target].X - place.X, Now.Place[target].Z - place.Z) : null;
            Giants.Draw(giant, type, Now.Team[i], Now.Player[i], place, heading, level, tick, aim, BedAt, Sleeps(giant), ShineOf(type), Mission != null && Now.Called.ContainsKey(i) && type.Army == "nato" ? RedBands : null);
            Breathe(giant, type, place, level, tick, delta);
            if (Selected.Contains(i)) Ring(new Vector3(place.X, Math.Max(place.Y, level) + 1, place.Z), Vector3.Up, 24, ChosenLine, new Color(0.55f, 1f, 0.45f, 1f));
        }
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] || Now.Kind[i] != Mover.Fixed || Now.Grows[i] <= 0 || Match.World.Types[Now.Type[i]] is not { Role: Role.GiantDock }) continue;
            UnitType grows = GrowsIn(Now.Type[i]);
            Vector3 weld = Giants.DrawGrowing(grows, Now.Team[i], Now.Player[i], PlaceOf(i), Now.Heading[i], Now.Grows[i], BedAt);
            for (int n = 0; n < 2; n++) _effects.Weld(weld, 13, delta * 1.4f);
            _effects.Vent(weld + Vector3.Down * 6, Vector3.Up * 3, 1.6f, 3, delta);
            Stirs(i, grows.Army != "nato");
        }
        _foamed = Now.Tick;
        foreach (WreckView wreck in Now.Lying)
        {
            Giants.DrawWreck(wreck, Match.World.Types[wreck.Type], wreck.Team, wreck.Player, BedAt);
            // It smokes for the rest of the match, a little.
            for (int n = 0; n < 3; n++) _effects.Burn(On(wreck.Place + wreck.Fall * (12 + 17 * n)) + Vector3.Up * 6, 0.38f, delta * 0.6f);
        }
        Giants.DrawHalves(BedAt, Collapses);
        foreach (GiantModels.Half half in Giants.Halves)
            for (int n = 0; n < 3 && half.Age < 30 - 6 * n; n++) _effects.Burn(half.Heart + new Vector3(5 * Mathf.Sin(n * 2.4f + half.Heart.X), 2 + 3 * n * half.Whole, 5 * Mathf.Cos(n * 2.4f + half.Heart.X)), 0.9f - 0.012f * half.Age, delta);
        Giants.DrawPieces(BedAt, Lands, (at, amount) => { if (amount > 0) _effects.Burn(at + Vector3.Up * 2, amount, delta); });
        Giants.End();

        // One that was never finished comes down in the ruin of its dock.
        void Collapses(GiantModels.Half half)
        {
            Vector3 foot = On(half.Place);
            var dust = new Color(0.42f, 0.36f, 0.30f, 0.40f);
            _plumes.Roll(foot, 17, dust, 0);
            _plumes.Billow(foot, 14, 12 * half.Whole, dust, 0);
            for (int n = 0; n < 4; n++) _plumes.Ball(half.Heart + new Vector3(7 * Mathf.Sin(n * 1.7f), 2, 7 * Mathf.Cos(n * 1.7f)), 3.4f, 0.16f * n);
            _plumes.Scatter(half.Heart, 6, 15, 22, new Color(0.10f, 0.09f, 0.08f), 0.55f, hot: 1);
            _sounds.PlayAt("giant_part", foot);
            Quake(foot, 0.6f + 0.8f * half.Whole);
            Shock.Send(foot, 0.12f + 0.1f * half.Whole);
        }

        void Lands(Vector3 at)
        {
            if (at.Y < level - 1) _effects.Wade(at with { Y = level }, 1.1f); else { _effects.Tread(at, 1.2f); _effects.Explode(at, 1.3f); }
            _sounds.PlayAt("giant_step", at);
            Quake(at, 0.5f);
        }
    }

    /// <summary>For tests: how many unfinished giants lie in the ruins of their docks.</summary>
    internal int HalfGiants => _giants?.Halves.Count ?? 0;

    /// <summary>A dock is broken with a giant in it: that falls too, and does not only disappear.</summary>
    private void Abandon(int dock, UnitType type)
    {
        if (type.Role != Role.GiantDock || dock >= _before.Count || _before.Grows[dock] is not (> 0.02f and var part)) return;
        Giants.Abandon(Match.World.Types.All.First(t => t.IsGiant && t.MadeBy.Contains(type.Index)), Now.Team[dock], Now.Player[dock], _before.Place[dock], _before.Heading[dock], part);
        for (int n = 0; n < 5; n++) _plumes.Ball(_before.Place[dock] + new Vector3(6 * Mathf.Sin(n * 2.4f), 4 + 6 * n * part, 6 * Mathf.Cos(n * 2.4f)), 2.6f, 0.22f * n);
    }

    /// <summary>The ground or the bed of the sea.</summary>
    private float BedAt(float x, float z) => _terrain.Land.HeightAt(x, z);
    private Vector3 On(Vector3 place) => place with { Y = Math.Max(BedAt(place.X, place.Z), WaterLevel) };

    /// <summary>Steam, smoke, water that runs off, and the bursts of one that falls.</summary>
    private void Breathe(GiantView giant, UnitType type, Vector3 place, float level, float tick, float delta)
    {
        int i = giant.Slot;
        bool slender = type.Army == "nato";
        float wakes = Math.Clamp(1 - (giant.WakesAt - tick) / World.Wakes, 0, 1), since = tick - (giant.WakesAt - World.Wakes);
        if (giant.FellAt > 0) { Dies(giant, tick, delta, slender); return; }
        if (wakes < 1)
        {
            // Steam bursts from its joints, and the water of the dock runs off. It is over when it takes the first step, so that everybody sees the feet.
            float force = Mathf.SmoothStep(0.1f, 0.35f, wakes) * Mathf.SmoothStep(0.8f, 0.4f, wakes);
            for (int n = 0; n < 6; n++)
            {
                float angle = n * Mathf.Tau / 6 + 0.5f;
                var way = new Vector3(Mathf.Sin(angle), slender ? 0.12f : 0.55f, Mathf.Cos(angle));
                _effects.Vent(Giants.PlaceOn(i, new Vector3(way.X * 8, slender ? 1 : 11, way.Z * 8)), way * 15, 2.2f, 16 * force, delta);
            }
            _shock = Math.Max(_shock, 0.10f * NearTo(place) * Mathf.SmoothStep(0.25f, 0.4f, wakes));
        }
        if (since < 26 * Tide.TicksPerSecond) _effects.Drip(Giants.PlaceOn(i, new Vector3(0, slender ? -3 : -2, 0)), 9, delta * (1.3f - since / (26f * Tide.TicksPerSecond)) * (wakes < 0.25f ? 0 : 1));
        if (!slender && giant.Parts[(int)GiantPart.Back] > 0 && wakes > 0.3f)
            if (giant.Cold) _effects.Vent(Giants.PlaceOn(i, new Vector3(0, 34, -7)), Vector3.Up * 6, 2.4f, 5, delta);
            else foreach (Vector3 top in (ReadOnlySpan<Vector3>)[new(0, 36, -8.2f), new(-2.75f, 32.2f, -6.2f), new(2.75f, 29.2f, -6.2f)]) _effects.Stack(Giants.PlaceOn(i, top), 1.1f, delta);
        if (giant.Cold) _effects.Vent(new Vector3(place.X, level + 3, place.Z), Vector3.Up * 5, 3.4f, 9, delta);
        if (giant.Shield > 0.03f && Now.Tick - giant.ShieldHit < 16 && Now.Tick > giant.ShieldHit) _domes.Dome(i, new Vector3(place.X, Math.Max(level, place.Y) - 2, place.Z), 27, 0.2f + 0.8f * giant.Shield, true, IsEnemy(i) ? Foreign : Shielded, 2.5f);
        if (_shieldWas[i] > 0.03f && giant.Shield <= 0.03f && i < _before.Count && _before.Alive[i] && _before.Id[i] == Now.Id[i]) ShieldBreaks(place);
        _shieldWas[i] = giant.Shield;
        // The worse it is, the more places burn.
        Giants.Hurts[i] = HurtLook(i);
        for (int n = 0; n < (int)((1 - Now.Health[i]) * 7); n++) _effects.Burn(Giants.PlaceOn(i, new Vector3(4.5f * Mathf.Sin(n * 2.4f + 1), 1 + 3.6f * n, 4.5f * Mathf.Cos(n * 2.4f + 1))), 0.42f + 0.09f * n, delta, 3.0f + 0.35f * n, who: 900 + 9 * i + n);
        Bleeds(i, slender, place, delta);
        RunsOff(giant, slender, level, delta);
        // Waves around its legs.
        for (int n = 0; n < giant.Feet.Length; n++)
            if (n != giant.LostLeg && Giants.FootOf(i, n) is var foot && foot.Y < level - 0.4f && delta > 0 && _foamed != Now.Tick && Now.Tick % 6 == n % 6) _terrain.Trails.Stain(foot, 4.4f, true, 150);
    }

    /// <summary>From the last hit until it lies there: bursts go up along it, and the ground trembles more and more.</summary>
    private void Dies(GiantView giant, float tick, float delta, bool slender)
    {
        float since = (tick - giant.FellAt) / Tide.TicksPerSecond;
        int burst = (int)(since * 3.4f);
        if (since < 8 && _boomed.Add(giant.Id * 64 + burst))
        {
            Vector3 at = Giants.PlaceOn(giant.Slot, new Vector3(6 * Mathf.Sin(burst * 2.4f), (slender ? 32 : 22) * (0.1f + 0.9f * (burst * 0.37f % 1)), 6 * Mathf.Cos(burst * 2.4f)));
            _effects.Explode(at, 0.9f + 0.6f * Random.Shared.NextSingle());
            _sounds.PlayAt("explode", at);
            if (burst == 21) Darken(at, 0, 1.8, 0.55f); // it leans over, and everybody holds their breath
        }
        for (int n = 0; n < 4; n++) _effects.Burn(Giants.PlaceOn(giant.Slot, new Vector3(4 * Mathf.Sin(n * 1.9f), 4 + 7 * n, 4 * Mathf.Cos(n * 1.9f))), 0.95f, delta);
        for (int n = 0; n < 3; n++) _effects.Vent(Giants.PlaceOn(giant.Slot, new Vector3(0, 2 + 8 * n, 0)), new Vector3(9 * Mathf.Sin(n * 2.1f), 3, 9 * Mathf.Cos(n * 2.1f)), 2, 8, delta);
        _shock = Math.Max(_shock, 0.05f * since * NearTo(Now.Place[giant.Slot]) * (since < 8 ? 1 : 0));
    }

    /// <summary>How near something is to the view: 1 in the middle of it, 0 far away.</summary>
    private float NearTo(Vector3 place) => Mathf.SmoothStep(260, 50, new Vector2(place.X - _focus.X, place.Z - _focus.Z).Length());
    private void Quake(Vector3 place, float force) => _shock = Math.Max(_shock, force * NearTo(place));

    private void ShakeTrees(float delta)
    {
        bool any = !_stilled; // the battle before this one, or before a jump in a replay, may have ended in the middle of a step
        _stilled = true;
        for (int n = 0; n < _treads.Length; n++) { any |= _treads[n].Z > 0; _treads[n].Z = Math.Max(0, _treads[n].Z - delta * 0.55f); }
        if (any) RenderingServer.GlobalShaderParameterSet(Telling.Name("treads"), new Projection(_treads[0], _treads[1], _treads[2], _treads[3]));
    }

    private void Tread(Vector3 place, float force, float wide)
    {
        _treads[_tread] = new Vector4(place.X, place.Z, force, wide);
        _tread = (_tread + 1) % _treads.Length;
    }

    /// <summary>What leaves its lantern, its ladle or its chimneys. False: it is the shot of something else.</summary>
    private bool LaunchOfGiants(Weapon gun, Vector3 from, Vector3 to, bool ours)
    {
        switch (gun.Id)
        {
            case "lantern-ray":
                Vector3 end = from + (to - from) * Math.Min(1.25f, gun.Range / 1000f / Math.Max(1, from.DistanceTo(to)));
                // It goes on behind its target until it meets the ground.
                if (end.Y < to.Y) end = to;
                _effects.LanternRay(from, end, ours ? new Color(0.55f, 1.0f, 1.7f) : new Color(1.7f, 0.75f, 0.35f));
                RayBurns(from, to, ours ? new Color(0.55f, 1.0f, 1.7f) : new Color(1.7f, 0.75f, 0.35f));
                return true;
            case "ladle-slag": _effects.Pour(from, to); return true;
            case "eruption-rock" or "wall-rocket": return true; // they are seen as they fly
            default: return false;
        }
    }

    private void ReactToGiant(Event happened, Vector3 place)
    {
        int unit = happened.Unit;
        place = On(place);
        switch (happened.Kind)
        {
            case EventKind.GiantBegun:
                // One deep sound for everybody, a ring on the small map, and no word.
                _sounds.Play("giant_begun");
                bool ours = Match.World.SideOf(unit) == Side;
                Alerts.Add(ours ? AlertKind.Power : AlertKind.EnemyPower, place, type: happened.Other, side: Match.World.SideOf(unit)).Text = ours ? T($"{NameOf(happened.Other)} is being built") : T($"{Sides.Enemy(Match.World.SideOf(unit))} builds {NameOf(happened.Other)}");
                break;
            case EventKind.GiantWakes:
                _sounds.Play(Match.World.Types[happened.Other].Army == "nato" ? "giant_wakes_longlight" : "giant_wakes_domna");
                _sounds.Excite(0.6f);
                Awakes(unit, Match.World.Types[happened.Other]);
                break;
            case EventKind.GiantStep:
                Vector3 foot = GiantOf(unit) is { } giant && happened.Other < giant.Feet.Length ? giant.Feet[happened.Other].To : place;
                bool heavy = Match.World.Types[Now.Type[unit]].Army != "nato", wet = foot.Y < WaterLevel - 0.4f;
                float size = heavy ? 1.15f : 0.85f;
                if (wet) { _effects.Wade(foot with { Y = WaterLevel }, size); _terrain.Trails.Stain(foot, 12 * size, true, 235); }
                else { _effects.Tread(foot, size); _terrain.Trails.Stain(foot, 5 * size, false, 80); }
                Presses(unit, foot, heavy, wet);
                Strides(unit, foot, heavy, wet);
                _sounds.PlayAt(wet ? "giant_wade" : "giant_step", foot, softer: heavy ? 0 : 3);
                Tread(foot, 1, heavy ? 34 : 26);
                Quake(foot, heavy ? 0.42f : 0.24f);
                _units.Feel(foot, 0.8f); // who stands under it is thrown aside
                if (!wet) _terrain.Scenery?.Fell(foot, heavy ? 4.5f : 3.5f, heavy, 0.3f); // what stands where it steps lies down
                break;
            case EventKind.GiantStrikes:
                _strikes.Add((_clock + 0.6, unit));
                _sounds.PlayAt("giant_hammer", place);
                break;
            case EventKind.GiantPart:
                Vector3 hurt = Giants.PlaceOn(unit, new Vector3(0, 14, 0));
                _effects.Explode(hurt, 2.2f);
                _sounds.PlayAt("giant_part", hurt);
                Quake(hurt, 0.5f);
                break;
            case EventKind.GiantFalls:
                _sounds.PlayAt("giant_falls", place);
                _sounds.Excite(1);
                break;
            case EventKind.GiantDown:
                if (GiantOf(unit) is not { } fell) break;
                float length = GiantPlan.Of(Match.World.Types[Now.Type[unit]]).Long / 1000f;
                _effects.Crash(Now.Place[unit], fell.Fall, length, at => (On(at), BedAt(at.X, at.Z) < WaterLevel - 0.5f));
                for (float far = 0; far < length; far += 9) _terrain.Trails.Stain(On(Now.Place[unit] + fell.Fall * far), 12, BedAt(Now.Place[unit].X + fell.Fall.X * far, Now.Place[unit].Z + fell.Fall.Z * far) < WaterLevel - 0.5f, 255);
                _sounds.PlayAt("giant_down", Now.Place[unit]);
                Tread(Now.Place[unit] + fell.Fall * length * 0.3f, 2, 60);
                Tread(Now.Place[unit] + fell.Fall * length * 0.8f, 2, 60);
                Quake(Now.Place[unit] + fell.Fall * length * 0.5f, 2.6f);
                // Its top falls from the highest and comes down last, so the water rises along it from its feet.
                for (float far = 0; far <= length; far += 7)
                    if (On(Now.Place[unit] + fell.Fall * far) is var sea && BedAt(sea.X, sea.Z) < WaterLevel - 0.5f) _plumes.Surge(sea with { Y = WaterLevel }, Vector3.Up.Cross(fell.Fall), 0.75f + 0.45f * far / length, 0.25f * far / length);
                for (float far = 4; far < length; far += 12)
                {
                    Vector3 hit = On(Now.Place[unit] + fell.Fall * far);
                    if (BedAt(hit.X, hit.Z) < WaterLevel - 0.5f) { WaterMarks.Foam(hit with { Y = WaterLevel }, 12, 9); continue; }
                    _terrain.Scenery?.Fell(hit, 11, true, 0.5f);
                    Scars.Crater(hit, 5);
                    Scars.Burn(hit, 9, 90);
                }
                Lies(Now.Place[unit], fell.Fall, length);
                Ends(Match.World.Types[Now.Type[unit]].Army == "nato", Now.Place[unit], fell.Fall, length);
                break;
        }
    }

    private readonly List<(double When, int Slot)> _strikes = [];

    private void StrikeHammers()
    {
        for (int n = _strikes.Count - 1; n >= 0; n--)
        {
            if (_strikes[n].When > _clock) continue;
            if (GiantOf(_strikes[n].Slot) is { } giant) { Vector3 at = On(giant.At); _effects.Pound(at); if (BedAt(at.X, at.Z) < WaterLevel - 0.5f) _effects.Wade(at, 1.4f); Tread(at, 1.4f, 34); Quake(at, 0.8f); _sounds.PlayAt("giant_step", at); }
            _strikes.RemoveAt(n);
        }
    }

    /// <summary>The ability of a giant.</summary>
    private bool ShowMight(int unit)
    {
        UnitType type = Match.World.Types[Now.Type[unit]];
        if (!IsGiant(type)) return false;
        if (type.Ability.Effect == Effect.GreatLight) { _effects.GreatLight(Giants.MuzzleOf(unit), On(Now.Place[unit]), type.Ability.Radius / 1000f); _sounds.PlayAt("giant_light", Now.Place[unit]); }
        else { _effects.Erupt(Giants.PlaceOn(unit, new Vector3(0, 34, -7))); _sounds.PlayAt("giant_erupts", Now.Place[unit]); }
        Quake(Now.Place[unit], 0.9f);
        return true;
    }

    /// <summary>At night the one sends its light over the land, and the other glows like a furnace.</summary>
    private void LightGiant(NightView night, int i, UnitType type, Vector3 place, float level)
    {
        if (GiantOf(i) is not { } giant) return;
        float wakes = Math.Clamp(1 - (giant.WakesAt - Now.Tick) / (float)World.Wakes, 0, 1), bright = giant.FellAt > 0 ? 0.3f : Sleeps(giant) ? ShineOf(type) : (wakes < 0.4f ? 0 : wakes) * ShineOf(type);
        if (type.Army == "nato")
        {
            night.Glow(place, 48, Cool * 0.3f * bright);
            if (giant.Parts[(int)GiantPart.Main] <= 0) return;
            float at = Giants.LanternOf(i);
            var way = new Vector3(Mathf.Sin(at), 0, Mathf.Cos(at));
            Vector3 lamp = Giants.MuzzleOf(i);
            night.Cone(place + way * 6, at, 150, 46, White * 1.35f * bright);
            night.Beam(lamp, lamp + way * 130 + Vector3.Down * (lamp.Y - level) * 0.9f, 1.6f, 15, White * 0.55f * bright);
            return;
        }
        float fire = giant.Cold ? 0.15f : 1;
        night.Glow(place, 58, Steam * (0.75f * bright * fire * (0.92f + 0.08f * Mathf.Sin((float)_clock * 7))));
        Vector3 front = place + new Vector3(Mathf.Sin(Now.Heading[i]), 0, Mathf.Cos(Now.Heading[i])) * 16;
        night.Glow(front, 34, Steam * (0.8f * bright * fire));
        // What is in the ladle shines on the ground below it, wherever the arm goes.
        if (giant.Parts[(int)GiantPart.Main] > 0) night.Glow(Giants.LadleOf(i) with { Y = level }, 40, Molten * (bright * fire));
    }
}
