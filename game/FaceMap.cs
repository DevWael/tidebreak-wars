using Godot;

namespace TidebreakWars.Game;

/// <summary>Written by tools/faces/make.py --pack: do not change it by hand.</summary>
public static class FaceMap
{
    public static FaceSpots? Of(string who) => who switch
    {
        "china" => new(new(0.5593f, 0.3467f), 0.1887f, 0.5489f, new(0.1422f, 0.0000f, 0.8531f, 0.8000f), default, default, default),
        "egypt" => new(new(0.4640f, 0.3576f), 0.1964f, 0.5546f, new(0.0516f, 0.0000f, 0.8531f, 0.8100f), new(0.0531f, 0.0125f, 0.8531f, 0.8525f), default, default),
        "france" => new(new(0.4221f, 0.3536f), 0.1934f, 0.5612f, new(0.0125f, 0.0000f, 0.8531f, 0.8087f), default, default, default),
        "germany" => new(new(0.4577f, 0.3465f), 0.1882f, 0.5611f, new(0.0484f, 0.0000f, 0.8531f, 0.8025f), default, new(0.3109f, 0.4062f, 0.2938f, 0.2238f), default),
        "iran" => new(new(0.5584f, 0.3469f), 0.1886f, 0.5548f, new(0.1187f, 0.0000f, 0.8531f, 0.8025f), default, default, default),
        "nine" => new(new(0.5000f, 0.4110f), 0.1700f, 0.6970f, default, default, default, default, 0.1723f),
        "north-korea" => new(new(0.4317f, 0.3402f), 0.1843f, 0.5482f, new(0.0234f, 0.0000f, 0.8516f, 0.7950f), default, default, default),
        "pakistan" => new(new(0.5811f, 0.3504f), 0.1917f, 0.5662f, new(0.1625f, 0.0000f, 0.8375f, 0.8075f), default, default, default),
        "russia" => new(new(0.5490f, 0.3434f), 0.1862f, 0.5577f, new(0.1094f, 0.0000f, 0.8516f, 0.8000f), new(0.1234f, 0.0000f, 0.8516f, 0.8512f), default, default),
        "ten" => new(new(0.5000f, 0.4110f), 0.1700f, 0.6970f, default, default, default, default, 0.1723f),
        "ukraine" => new(new(0.4090f, 0.3547f), 0.1960f, 0.5614f, new(0.0000f, 0.0000f, 0.8328f, 0.8100f), default, default, default),
        "usa" => new(new(0.5421f, 0.3374f), 0.1826f, 0.5410f, new(0.1031f, 0.0000f, 0.8531f, 0.7925f), new(0.1187f, 0.0000f, 0.8531f, 0.8425f), default, default),
        _ => null,
    };
}
