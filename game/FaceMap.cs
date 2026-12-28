using Godot;

namespace TidebreakWars.Game;

/// <summary>Written by tools/faces/make.py --pack: do not change it by hand.</summary>
public static class FaceMap
{
    public static FaceSpots? Of(string who) => who switch
    {
        "china" => new(new(0.5333f, 0.3609f), 0.2013f, 0.5510f, [new(0.1187f, 0.0000f, 0.8531f, 0.8100f), new(0.0922f, 0.0000f, 0.8531f, 0.8625f), new(0.3719f, 0.4138f, 0.3047f, 0.1975f), new(0.3719f, 0.3063f, 0.3250f, 0.1113f), default, default, default, default]),
        "egypt" => new(new(0.4995f, 0.3519f), 0.1935f, 0.5484f, [new(0.0813f, 0.0000f, 0.8531f, 0.8037f), new(0.0906f, 0.0000f, 0.8516f, 0.8562f), new(0.3156f, 0.4075f, 0.3141f, 0.2025f), new(0.3328f, 0.2950f, 0.3359f, 0.1150f), default, default, default, default]),
        "france" => new(new(0.4297f, 0.3556f), 0.2005f, 0.5583f, [new(0.0187f, 0.0000f, 0.8516f, 0.8075f), new(0.0047f, 0.0000f, 0.8531f, 0.8575f), new(0.2969f, 0.4100f, 0.2281f, 0.2137f), new(0.3078f, 0.3150f, 0.2453f, 0.0825f), default, default, default, default]),
        "germany" => new(new(0.4939f, 0.3520f), 0.1934f, 0.5668f, [new(0.0828f, 0.0000f, 0.8516f, 0.8063f), new(0.0953f, 0.0000f, 0.8531f, 0.8588f), new(0.3453f, 0.4125f, 0.2984f, 0.2225f), new(0.3344f, 0.2975f, 0.3203f, 0.1100f), default, default, default, default]),
        "iran" => new(new(0.5430f, 0.3531f), 0.1950f, 0.5482f, [new(0.1062f, 0.0000f, 0.8516f, 0.8037f), new(0.1187f, 0.0000f, 0.8531f, 0.8550f), new(0.4297f, 0.4075f, 0.2703f, 0.2025f), new(0.3984f, 0.3038f, 0.2906f, 0.1000f), default, default, default, default]),
        "nine" => new(new(0.5000f, 0.4110f), 0.1700f, 0.6970f, [], 0.1723f),
        "north-korea" => new(new(0.4007f, 0.3535f), 0.2029f, 0.5450f, [new(0.0000f, 0.0000f, 0.8234f, 0.8037f), new(0.0000f, 0.0000f, 0.8234f, 0.8512f), new(0.2734f, 0.4025f, 0.2328f, 0.2050f), new(0.2781f, 0.3113f, 0.2469f, 0.0850f), default, default, default, default]),
        "pakistan" => new(new(0.6159f, 0.3602f), 0.2019f, 0.5744f, [new(0.1922f, 0.0000f, 0.8078f, 0.8150f), new(0.1891f, 0.0000f, 0.8109f, 0.8675f), new(0.4750f, 0.4213f, 0.2453f, 0.2213f), new(0.4859f, 0.3162f, 0.2625f, 0.0900f), default, default, default, default]),
        "russia" => new(new(0.5143f, 0.3569f), 0.1945f, 0.5709f, [new(0.0750f, 0.0000f, 0.8531f, 0.8100f), new(0.0781f, 0.0000f, 0.8531f, 0.8650f), new(0.3609f, 0.4200f, 0.3141f, 0.2175f), new(0.3469f, 0.3000f, 0.3359f, 0.1150f), default, default, default, default]),
        "ten" => new(new(0.5000f, 0.4110f), 0.1700f, 0.6970f, [], 0.1723f),
        "ukraine" => new(new(0.4182f, 0.3579f), 0.2006f, 0.5639f, [new(0.0000f, 0.0000f, 0.8422f, 0.8113f), new(0.0234f, 0.0000f, 0.8531f, 0.8625f), new(0.3172f, 0.4163f, 0.2703f, 0.2125f), new(0.2750f, 0.3088f, 0.2891f, 0.0988f), default, default, default, default]),
        "usa" => new(new(0.5114f, 0.3434f), 0.1888f, 0.5467f, [new(0.0766f, 0.0000f, 0.8531f, 0.7963f), new(0.0844f, 0.0000f, 0.8516f, 0.8450f), new(0.3922f, 0.3975f, 0.2875f, 0.2150f), new(0.3578f, 0.2913f, 0.3094f, 0.1062f), default, default, default, default]),
        _ => null,
    };
}
