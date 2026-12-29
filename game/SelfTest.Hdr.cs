using Godot;

namespace TidebreakWars.Game;

public partial class SelfTest
{
    // HDR where there is no screen for it: the settings do not offer it, a file that says On does nothing, and a picture of light becomes one of numbers.
    private void CheckHdr()
    {
        Video.Set(Setting.Hdr, 1, save: false);
        Check("HDR is only there where the screen can do it", !Hdr.Fits && !Hdr.On && !GetViewport().UseHdr2D && Hdr.Room == 1 && Find<Button>(main).All(b => b.Name != "HdrMore"));
        Video.Set(Setting.Hdr, 0, save: false);
        int before = Video.Preset;
        Video.Set(Setting.Hdr, 1, save: false);
        Check("HDR belongs to no preset", Video.Preset == before && Video.Get(Setting.Hdr) == 1);
        Video.Set(Setting.Hdr, 0, save: false);

        var light = Image.CreateEmpty(4, 1, false, Image.Format.Rgbh);
        float[] values = [0, 0.2140f, 1, 7];
        for (int n = 0; n < 4; n++) light.SetPixel(n, 0, new Color(values[n], values[n], values[n]));
        using Image plain = Hdr.Plain(light);
        int[] shown = [.. Enumerable.Range(0, 4).Select(n => plain.GetPixel(n, 0).R8)];
        Check("a picture with HDR is written for plain screens", plain.GetFormat() == Image.Format.Rgb8 && shown is [0, 127 or 128, 255, 255], string.Join(", ", shown));

        using var air = new Godot.Environment { AdjustmentEnabled = true, AdjustmentSaturation = 1.2f };
        float tint = 1;
        Hdr.Dress(air, 0.9f, ref tint);
        Check("without HDR the light of the battle is the same as ever", air is { TonemapMode: Godot.Environment.ToneMapper.Aces, TonemapWhite: 6, TonemapExposure: 0.9f, AdjustmentSaturation: 1.2f, GlowHdrLuminanceCap: 12 } && tint == 1);
    }
}
