#!/bin/sh
# Whether the C# library of a Godot loses what it gives back while the clean-up of C# moves things about: docs/hunt.md. An empty project with nothing of the game in it.
#   tools/library_test.sh [RUNS] [SECONDS]      GODOT says which one. As it comes, 4.8 dies in 12 of 30 runs of 20 s; with tools/repaired_engine.sh in none of 30.
# Nothing else should run meanwhile. After an update of Godot: when 30 runs live as it comes, the repair is not needed any more.
runs=${1:-10} seconds=${2:-20} died=0
work=$(mktemp -d); trap 'rm -rf "$work"' EXIT
cat > "$work/Lists.csproj" <<'END'
<Project Sdk="Godot.NET.Sdk/4.8.0"><PropertyGroup><TargetFramework>net10.0</TargetFramework><Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings><EnableDynamicLoading>true</EnableDynamicLoading></PropertyGroup></Project>
END
cat > "$work/project.godot" <<'END'
config_version=5
[application]
config/name="lists"
run/main_scene="res://main.tscn"
[dotnet]
project/assembly_name="Lists"
END
cat > "$work/main.tscn" <<'END'
[gd_scene load_steps=2 format=3]
[ext_resource type="Script" path="res://Main.cs" id="1"]
[node name="M" type="Node"]
script = ExtResource("1")
END
cat > "$work/Main.cs" <<'END'
using Godot;
// Very many small lists, tables and names are made and dropped, and only the clean-up of C# lets go of them, while another one runs.
public partial class Main : Node
{
    public override void _Ready()
    {
        string Word(string name, string usual) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? usual;
        int seconds = int.Parse(Word("seconds", "30")), hands = int.Parse(Word("hands", "2")), rest = int.Parse(Word("rest", "300"));
        bool only = Word("what", "all") == "lists", ends = false;
        long all = 0;
        void Make(int hand)
        {
            var kept = new object[4096];
            long made = 0;
            for (; !Volatile.Read(ref ends); made++)
            {
                object one = (only ? 0 : made % 3) switch { 0 => new Godot.Collections.Array(), 1 => new Godot.Collections.Dictionary(), _ => new StringName($"n{made % 50_000}") };
                if (made % 7 == 0) kept[made / 7 % kept.Length] = one;
            }
            Interlocked.Add(ref all, made);
            GC.KeepAlive(kept);
        }
        var makers = Enumerable.Range(0, hands).Select(n => new System.Threading.Thread(() => Make(n)) { IsBackground = true }).ToArray();
        foreach (var m in makers) m.Start();
        for (long until = System.Environment.TickCount64 + seconds * 1000; System.Environment.TickCount64 < until;)
        {
            GC.Collect(1, GCCollectionMode.Forced, true, true);
            long t = System.Diagnostics.Stopwatch.GetTimestamp(); while (System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMicroseconds < rest) Thread.SpinWait(10);
        }
        Volatile.Write(ref ends, true);
        foreach (var m in makers) m.Join();
        GD.Print($"LIVED {all} things, {GC.CollectionCount(0)} clean-ups");
        GetTree().Quit();
    }
}
END
dotnet build -v q "$work" > "$work/build.txt" 2>&1 || { grep error "$work/build.txt" | head -3; exit 1; }
for n in $(seq "$runs"); do
    rest=300; [ $((n % 2)) = 1 ] && rest=50
    timeout -k 5 $((seconds + 100)) "${GODOT:?set GODOT to the path of the Godot program}" --headless --path "$work" -- --seconds="$seconds" --rest=$rest > "$work/$n.txt" 2>&1
    code=$?
    [ $code = 0 ] && grep -q "^LIVED" "$work/$n.txt" && continue
    died=$((died + 1)); echo "run $n: code $code $(grep -m1 -o 'Disposable not registered' "$work/$n.txt")"
done 2> /dev/null
echo "$died of $runs died"
[ $died = 0 ]
