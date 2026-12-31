using System.Runtime.CompilerServices;

namespace TidebreakWars.Rules;

// The same questions as in Map.cs about when the sea closes a cell, for a search that asks them some million times in a second: what
// is the same for all of them is worked out once. Every answer is the one of the map.
public sealed partial class Map
{
    /// <summary>When the sea closes a cell for somebody and when it opens it again, in ticks of the normal tide.</summary>
    internal readonly record struct Shut(int From, int To)
    {
        public bool Never => From == Map.Never;
    }

    internal Shut ShutAt(Mover mover, int cell) => new(_closedFrom[Sea(mover)][cell], _closedTo[Sea(mover)][cell]);

    /// <summary>What decides how fast one gets on at a cell. Kind is -1 where that has to be asked for: on a bridge and on ice.</summary>
    internal readonly record struct Footground(int Height, int Kind);
    internal Footground GroundAt(int cell) => new(Ground[cell], _deck[cell] > 0 || _ice[cell] ? -1 : Kind[cell]);

    /// <summary>The sea for one kind of mover. Make it anew in each tick: roads of ice and somebody who holds the sea change what it can use.</summary>
    internal readonly struct Shores
    {
        private readonly Map _map;
        private readonly Mover _mover;
        private readonly int[] _from, _to;
        private readonly bool _plain, _still;
        private readonly int _cycle, _slower, _now, _begins;

        public Shores(Map map, Mover mover)
        {
            (_map, _mover, _from, _to) = (map, mover, map._closedFrom[Sea(mover)], map._closedTo[Sea(mover)]);
            _plain = !map.Clock.WasHeld && !(map.HasRoads && mover == Mover.Land);
            (_still, _cycle, _slower, _now, _begins) = (map.Clock.Still, map.Clock.Cycle, map.Clock.Slower, map.Clock.At(0), map.Clock.From);
        }

        /// <summary>How far the sea is at a tick, for the questions below.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Moment(int tick) => _still ? _now : (tick += _begins) < _cycle ? tick : tick % _cycle;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool NeverCloses(int cell) => _from[cell] == Never;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsClosed(int cell, int tick, int moment) => IsClosed(new Shut(_from[cell], _to[cell]), cell, tick, moment);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int UntilClosed(int cell, int tick, int moment) => UntilClosed(new Shut(_from[cell], 0), cell, tick, moment);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int UntilOpen(int cell, int tick, int moment) => UntilOpen(new Shut(0, _to[cell]), cell, tick, moment);

        // The same for somebody who has the times of the cell at hand already.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsClosed(Shut shut, int cell, int tick, int moment)
        {
            if (!_plain) return _map.IsClosed(_mover, cell, tick);
            int from = shut.From;
            if (from < 0) return from == Always;
            int to = shut.To, t = _slower == 1 ? moment : moment / _slower;
            return from < to ? t >= from && t < to : t >= from || t < to;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int UntilClosed(Shut shut, int cell, int tick, int moment)
        {
            if (!_plain) return _map.UntilClosed(_mover, cell, tick);
            int from = shut.From;
            return from < 0 ? int.MaxValue : Until(from, moment);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int UntilOpen(Shut shut, int cell, int tick, int moment) => _plain ? Until(shut.To, moment) : _map.UntilOpen(_mover, cell, tick);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private int Until(int when, int moment)
        {
            if (_still) return SeaClock.Never;
            int wait = when * _slower - moment + _cycle;
            return (uint)wait >= (uint)(2 * _cycle) ? wait % _cycle : wait >= _cycle ? wait - _cycle : wait;
        }
    }

    /// <summary>What a step into a cell takes, in 1/16 ticks, from a table: a division for each step was a tenth of a search. See PathFinder.SpeedOn.</summary>
    internal readonly ref struct Paces
    {
        /// <summary>For each kind of ground: dry, shallow and deep, each straight and across. 0: this has to be asked for.</summary>
        public static readonly int Size = GroundKind.All.Length * 9;

        private readonly Map _map;
        private readonly Tread _tread;
        private readonly int _speed;
        private readonly bool _wades, _roads, _odd;
        private readonly ReadOnlySpan<int> _table, _speeds;
        private readonly byte[] _kind;
        private readonly byte[] _deck;
        private readonly bool[] _ice;
        private readonly int[] _ground;

        public Paces(Map map, Tread tread, int speed, bool wades, Span<int> table)
        {
            _map = map;
            _table = table;
            _speeds = table[(GroundKind.All.Length * 6)..];
            (_tread, _speed, _wades) = (tread, speed, wades);
            (_kind, _deck, _ice, _ground) = (map.Kind, map._deck, map._ice, map.Ground);
            (_roads, _odd) = (map.HasRoads, map.HasIce || map.Bridges.Length > 0);
            for (int kind = 0; kind < GroundKind.All.Length; kind++)
            {
                int best = map._speed[(int)tread][kind], part = speed * best / 100, shallow = speed * Math.Min(70, best) / 100;
                (int dry, int wet, int deep) = tread switch
                {
                    Tread.Keel => (speed, speed, speed),
                    Tread.Hover => (part, speed, speed),
                    Tread.Foot when wades => (part, speed * 95 / 100, speed * 95 / 100),
                    Tread.Foot => (part, shallow, speed * 4 / 10),
                    _ => (part, wades ? part : shallow, speed / 4),
                };
                if (GroundKind.All[kind].Dries > 0 && tread is not (Tread.Keel or Tread.Hover)) dry = 0; // it is slow for a while after the sea has left
                Span<int> row = table.Slice(kind * 6, 6), own = table.Slice(GroundKind.All.Length * 6 + kind * 3, 3);
                (own[0], own[1], own[2]) = (dry, wet, deep);
                (row[0], row[1], row[2], row[3], row[4], row[5]) = (Time(false, dry), Time(true, dry), Time(false, wet), Time(true, wet), Time(false, deep), Time(true, deep));
            }

            static int Time(bool across, int speed) => speed <= 0 ? 0 : (across ? 2828 : 2000) * 16 / speed;
        }

        /// <summary>How fast one gets on at a cell: PathFinder.SpeedOn for somebody who knows the ground there.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Speed(Footground ground, int cell, int tick, int level)
        {
            if (!_roads && ground.Kind >= 0)
            {
                int depth = level - ground.Height, speed = _speeds[ground.Kind * 3 + (depth <= 0 ? 0 : depth <= WadeDepth ? 1 : 2)];
                if (speed > 0) return speed;
            }
            return PathFinder.SpeedOn(_map, _tread, _speed, cell, tick, _wades);
        }

        /// <summary>Nobody gets on faster than this on such ground, whatever the sea does.</summary>
        public int Most(Footground ground)
        {
            if (_roads || ground.Kind < 0) return int.MaxValue;
            int dry = _speed * _map._speed[(int)_tread][ground.Kind] / 100;
            return Math.Max(Math.Max(dry, _speeds[ground.Kind * 3]), Math.Max(_speeds[ground.Kind * 3 + 1], _speeds[ground.Kind * 3 + 2]));
        }

        /// <param name="level">The height of the sea at that tick.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Step(int cell, bool across, int tick, int level)
        {
            if (!_roads && (!_odd || _deck[cell] == 0 && !_ice[cell]))
            {
                int depth = level - _ground[cell], time = _table[_kind[cell] * 6 + (depth <= 0 ? 0 : depth <= WadeDepth ? 2 : 4) + (across ? 1 : 0)];
                if (time > 0) return time;
            }
            return (across ? 2828 : 2000) * 16 / PathFinder.SpeedOn(_map, _tread, _speed, cell, tick, _wades);
        }
    }
}
