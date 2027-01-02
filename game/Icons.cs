using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Small flat pictures for the screen, drawn as shapes so that they stay sharp at every size. They are white; the one who draws them picks the colour.</summary>
public static class Icons
{
    private const string Line = "fill='none' stroke='#fff' stroke-width='2.2' stroke-linecap='round' stroke-linejoin='round'";

    // Each one is the inside of an SVG picture of 24 x 24.
    private static readonly Dictionary<string, string> Shapes = new()
    {
        ["o-attack"] = "<path fill='#fff' d='M3 2l4.500 1L16.500 13l1.800-1.800 1.900 1.900-2.900 2.900 4.200 4.200-1.800 1.800-4.200-4.200-2.900 2.900-1.900-1.900L12.500 17 3.900 7zM21 2l-4.500 1-3.300 3.700 2.700 3L20 6.500zM8.300 12.200L7.500 13l-1.800-1.800-1.900 1.900L6.700 16l-4.200 4.200L4.300 22l4.200-4.200 2.900 2.900 1.900-1.900L11 16.500z'/>",
        ["o-patrol"] = "<path fill='#fff' d='M15 1.500L22.500 7.500 15 13.500V9.800H2.500V5.200H15zM9 10.500v3.700h12.500v4.600H9v3.700L1.500 16.500z'/>",
        ["o-escort"] = "<path fill='#fff' d='M7.500 2L1.500 4.300v7.200c0 5 2.300 8.300 6 10.500zM16.500 2l6 2.300v7.200c0 5-2.300 8.300-6 10.500zM12 4.500l2.800 5.500v8.500H9.200V10z'/>",
        ["o-back"] = "<path fill='#fff' d='M9.500 2.500L1.500 10.500l8 8v-5.200h5c2.200 0 3.500 1.300 3.500 3.500v5h4.500v-5.500c0-4.500-3-7.800-7.500-7.800H9.500z'/>",
        ["o-mine"] = "<path fill='#fff' d='M10.500 1.500h3v3.200a7.500 7.500 0 0 1 2.700 1.100l2.300-2.300 2.100 2.100-2.300 2.300a7.500 7.500 0 0 1 1.100 2.700h3.100v3h-3.100a7.500 7.500 0 0 1-1.100 2.700l2.300 2.300-2.100 2.100-2.300-2.300a7.500 7.500 0 0 1-2.700 1.100v3.100h-3v-3.100a7.500 7.500 0 0 1-2.700-1.100l-2.300 2.300-2.100-2.100 2.300-2.300a7.500 7.500 0 0 1-1.100-2.700H1.500v-3h3.100a7.500 7.500 0 0 1 1.100-2.700L3.400 5.600l2.100-2.100 2.300 2.300a7.500 7.500 0 0 1 2.700-1.100z'/>",
        ["o-stop"] = "<path fill='#fff' fill-rule='evenodd' d='M8 1.500h8L22.500 8v8L16 22.500H8L1.500 16V8zM7 7v10h10V7z'/>",
        ["o-spread"] = "<path fill='#fff' d='M2 2h7.500L7.200 4.300 10.500 7.600 7.600 10.500 4.300 7.200 2 9.500zM22 2v7.500l-2.300-2.300-3.300 3.300-2.900-2.900 3.300-3.300L14.500 2zM2 22v-7.500l2.300 2.300 3.300-3.300 2.900 2.900-3.300 3.300L9.500 22zM22 22h-7.500l2.300-2.300-3.300-3.300 2.900-2.900 3.300 3.300 2.300-2.300z'/><circle fill='#fff' cx='12' cy='12' r='1.900'/>",
        ["o-safe"] = "<path fill='#fff' d='M12 1.500l5.500 6h-3.300v6.200H9.800V7.500H6.500zM1.500 21l5.300-7.500h2v2.200h6.400v-2.200h2L22.500 21z'/>",
        ["o-wait"] = "<path fill='#fff' d='M5.500 1.500h13v2.600h-1.300c0 3-1.500 4.900-3.600 6.200 2.100 1.300 3.600 3.200 3.600 5.200H6.800c0-2 1.500-3.900 3.600-5.200C8.300 9 6.800 7.100 6.800 4.100H5.500z'/><path fill='none' stroke='#fff' stroke-width='2.600' stroke-linecap='round' d='M2 20.500c1.700-2 3.300-2 5 0s3.300 2 5 0 3.300-2 5 0 3.300 2 5 0'/>",
        ["s-chase"] = "<path fill='#fff' d='M22 2L20 13.500l-3.300-3.300-4 4-2.900-2.900 4-4L10.500 4zM2 11.500h2.800v7.700h7.700V22H2zM7.500 14.500h2.800v2h-2.800z'/>",
        ["s-guard"] = "<path fill='#fff' fill-rule='evenodd' d='M12 1.500l9 3v7c0 6-3.800 9.200-9 11-5.200-1.800-9-5-9-11v-7zM12 5v13.500c3.500-1.600 5.600-3.700 5.600-7.200V6.900z'/>",
        ["s-hold"] = "<path fill='#fff' d='M3 3h3.500v2.500h3V3h5v2.500h3V3H21v7l-2 2v6.500h2.500v3h-19v-3H5V12l-2-2zM10 21.500h4V16a2 2 0 0 0-4 0z' fill-rule='evenodd'/>",
        ["s-quiet"] = "<path fill='#fff' d='M9 8.500h6V21H9zM12 1.500c1.800 1.700 3 3.500 3 5.700H9c0-2.200 1.200-4 3-5.700z'/><path stroke='#fff' stroke-width='3' stroke-linecap='round' d='M3 20.500L21 4.500'/>",
        ["drowns"] = "<path fill='none' stroke='#fff' stroke-width='2.600' stroke-linecap='round' d='M2.500 9c2-2.600 4.400-2.600 6.300 0s4.400 2.600 6.400 0 4.400-2.600 6.300 0M2.500 16c2-2.600 4.400-2.600 6.300 0s4.400 2.600 6.400 0 4.400-2.600 6.300 0'/><path stroke='#fff' stroke-width='3' stroke-linecap='round' d='M4 21L20 3'/>",
        ["rise"] = "<path fill='#fff' d='M12 1l6 6.500h-3.700V13H9.700V7.500H6z'/><path fill='none' stroke='#fff' stroke-width='2.500' stroke-linecap='round' d='M2.500 17c1.600-2.200 3.500-2.200 5 0s3.300 2.200 4.800 0 3.300-2.200 4.800 0 2.900 1.800 4.400.3M2.500 22c1.600-2.200 3.500-2.200 5 0s3.300 2.200 4.800 0 3.300-2.200 4.800 0 2.900 1.800 4.400.3'/>",
        ["dive"] = "<path fill='none' stroke='#fff' stroke-width='2.500' stroke-linecap='round' d='M2.500 4.500c1.600-2.200 3.500-2.200 5 0s3.300 2.200 4.800 0 3.300-2.200 4.800 0 2.900 1.800 4.400.3'/><path fill='#fff' d='M12 9.500l3.200-2h-1.600V9zM6 14h9.500c3.400 0 5.500 1.600 6 3.500-.5 1.900-2.600 3.500-6 3.500H8c-2 0-3.500-1.200-3.900-2.700L2 20.500v-6l2.300 1.900C4.700 15 5.300 14.300 6 14zM9.500 10h4.500v3.500H9.500z'/>",
        ["fall"] = "<path fill='#fff' d='M12 13.500L6 7h3.700V1.500h4.600V7H18z'/><path fill='none' stroke='#fff' stroke-width='2.500' stroke-linecap='round' d='M2.500 20c1.600-2.200 3.500-2.200 5 0s3.300 2.200 4.800 0 3.300-2.200 4.800 0 2.900 1.800 4.400.3'/>",
        ["speaker"] = "<path fill='#fff' d='M3 9h4.200L12.500 4.500v15L7.200 15H3z'/><path fill='none' stroke='#fff' stroke-width='2' stroke-linecap='round' d='M15.500 9c1.500 1.800 1.500 4.200 0 6M18.300 6.500c3 3.300 3 7.700 0 11'/>",
        ["note"] = "<path fill='#fff' d='M8.500 4.200L20.500 2v14.200a3.300 2.700 0 1 1-2.400-2.600V7.200l-7.200 1.300v10.300a3.300 2.700 0 1 1-2.400-2.600z'/>",
        ["back"] = $"<path {Line} d='M20 12H5M11 5.500L4.500 12l6.500 6.500'/>",
        ["back-rtl"] = $"<path {Line} d='M4 12h15M13 5.500l6.500 6.500-6.500 6.500'/>",
        ["door-rtl"] = $"<path {Line} d='M11 3h8v18h-8M14 12H3M7 7.500L2.500 12l4.500 4.500'/>",
        ["left"] = $"<path {Line} d='M15.500 4.500L8 12l7.500 7.500'/>",
        ["right"] = $"<path {Line} d='M8.500 4.500L16 12l-7.500 7.500'/>",
        ["globe"] = $"<circle {Line} cx='12' cy='12' r='9.500'/><path {Line} d='M2.500 12h19M12 2.500c-5.300 5-5.300 14 0 19M12 2.500c5.300 5 5.300 14 0 19'/>",
        ["film"] = $"<rect {Line} x='3' y='4.500' width='18' height='15' rx='2'/><path {Line} d='M7.500 4.500v15M16.500 4.500v15M3 9.500h4.500M3 14.500h4.500M16.500 9.500H21M16.500 14.500H21'/>",
        ["clock"] = $"<circle {Line} cx='12' cy='12' r='9'/><path {Line} d='M12 6.500V12l4 2.500'/>",
        ["sides"] = $"<path {Line} d='M7.500 19.500v-14M3.500 9.500l4-4.500 4 4.500M16.500 4.500v14M12.500 14.500l4 4.500 4-4.500'/>",
        ["lock"] = $"<path {Line} d='M5 11h14v10H5zM8 11V7.500a4 4 0 0 1 8 0V11'/>",
        ["copy"] = $"<path {Line} d='M9 9h11v11.500H9zM15 5.500v-2H4V15h2'/>",
        ["paste"] = $"<path {Line} d='M8 4.500H5V21h14V4.500h-3M8.500 2.800h7v3.700h-7zM8.500 11.500h7M8.500 15.500h7'/>",
        ["pin"] = $"<path {Line} d='M8 3h8M9.500 3v6.500L6 14h12l-3.500-4.500V3M12 14v7.500'/>",
        ["disk"] = $"<path {Line} d='M4 4h12.500L20 7.500V20H4zM8 4v5.500h7V4M7.500 20v-6.500h9V20'/>",
        ["folder"] = $"<path {Line} d='M3 19V5h6.500l2 2.800H21V19zM12 10.500v5.500M9.500 13.500l2.500 2.500 2.500-2.500'/>",
        ["gear"] = "<path fill='#fff' fill-rule='evenodd' d='M10 1.500h4l.6 2.900 2 .9 2.500-1.700 2.800 2.800-1.700 2.500.9 2 2.900.6v4l-2.900.6-.9 2 1.700 2.500-2.800 2.800-2.500-1.700-2 .9-.6 2.900h-4l-.6-2.900-2-.9-2.500 1.700-2.800-2.800 1.700-2.500-.9-2L0 15.500v-4l2.900-.6.9-2L2.100 6.400l2.800-2.800 2.500 1.700 2-.9zM12 8.300a5 5 0 1 0 0 10.100 5 5 0 0 0 0-10.100z' transform='scale(.92) translate(1.200 -.4)'/>",
        ["book"] = $"<path {Line} d='M12 5.500C9.500 3.700 6 3.500 2.800 4.200v14.600c3.200-.7 6.700-.5 9.200 1.300 2.500-1.800 6-2 9.200-1.300V4.200C18 3.500 14.500 3.700 12 5.500zM12 5.500v14.600'/>",
        ["chalk"] = $"<path {Line} d='M14.800 3.200l6 6-9.300 9.300-6-6zM5.500 12.500L4 20l7.500-1.500'/><path {Line} d='M14 21.300c2-1.800 3.400.8 5.200-.6'/>",
        ["pen"] = $"<path {Line} d='M4 20l1.200-5L16.500 3.700l3.800 3.800L9 18.800zM13.800 6.400l3.800 3.800M12.500 20.500h8'/>",
        ["again"] = $"<path {Line} d='M20 12a8 8 0 1 1-2.500-5.800M20.500 2.800v4.700h-4.700'/>",
        ["door"] = $"<path {Line} d='M13 3H5v18h8M10 12h11M17 7.500l4.500 4.500-4.500 4.500'/>",
        ["check"] = $"<path {Line} d='M4 12.500l5.500 5.500L20 6.500'/>",
        ["tank"] = "<path fill='#fff' d='M2 14.5h18.5l1.5 2-2.6 3.5H4.6L2 16.5zM5.5 13.3l1.6-4.1h7l1.2 1.2H23v1.7h-7.2l.3 1.2z'/>",
        ["hover"] = "<path fill='#fff' d='M1.5 16.5c0-1.6 1-2.6 2.6-2.6h2.2V7.6h3v2h4.4l2.6 4.3h3.4c1.8 0 2.8 1 2.8 2.6l-2 3H3.5z'/>",
        ["ship"] = "<path fill='#fff' d='M1 14.6h22L20 20H4.2zM6.6 13.4V10h3V6.4h1.6V3h1.4v3.4H14V10h3.6v3.4z'/>",
        ["move"] = $"<path {Line} d='M12 3v18M12 21l-5-5M12 21l5-5'/>",
        ["attack"] = $"<circle {Line} cx='12' cy='12' r='7'/><path {Line} d='M12 1.6v6M12 16.4v6M1.6 12h6M16.4 12h6'/>",
        ["fight"] = $"<path {Line} d='M4 5l8 7-8 7M12 5l8 7-8 7'/>",
        ["reverse"] = $"<path {Line} d='M20 18v-5c0-3-2-5-5-5H4M4 8l5-5M4 8l5 5'/>",
        ["patrol"] = $"<path {Line} d='M3.500 8h16M15 3.500L19.500 8 15 12.500M20.500 16h-16M9 11.500L4.500 16 9 20.500'/>",
        ["escort"] = $"<path {Line} d='M8 3L3 5v7c0 4.300 2 7 5 9M16 3l5 2v7c0 4.300-2 7-5 9'/><circle fill='#fff' cx='12' cy='12' r='3'/>",
        ["shelter"] = "<path fill='#fff' fill-rule='evenodd' d='M12 2L1.500 11H4.500v10.500h15V11h3zM12 10a2.300 2.300 0 1 1 0 4.600 2.300 2.300 0 0 1 0-4.600zM7.600 21.500v-2c0-2.300 1.900-3.500 4.400-3.500s4.400 1.200 4.400 3.500v2z'/>",
        ["aboard"] = $"<path fill='#fff' d='M2 14.500h20l-3.500 6.500h-13z'/><path {Line} d='M12 2v8.500M8 7l4 4 4-4'/>",
        ["call"] = $"<circle fill='#fff' cx='8' cy='7.500' r='3.800'/><path fill='#fff' d='M1.500 21c0-5.500 2.500-8.300 6.500-8.300s6.500 2.800 6.500 8.300z'/><path {Line} d='M15.500 5.500a5 5 0 0 1 0 6M19 2.500a9.500 9.500 0 0 1 0 12'/>",
        ["home"] = $"<path {Line} d='M3 12l9-8 9 8M6 10v10h12V10'/>",
        ["scatter"] = $"<path {Line} d='M9 9L3 3M3 3v5M3 3h5M15 9l6-6M21 3v5M21 3h-5M9 15l-6 6M3 21v-5M3 21h5M15 15l6 6M21 21v-5M21 21h-5'/>",
        ["ability"] = "<path fill='#fff' d='M13.6 1.5L4.5 13.6h6L9 22.5l10-13h-6.4z'/>",
        ["eye-off"] = $"<path {Line} d='M2 12c3-4.700 6.300-7 10-7s7 2.300 10 7c-3 4.700-6.300 7-10 7S5 16.700 2 12z'/><path {Line} d='M4 21 20 3'/>",
        ["eye"] = $"<path {Line} d='M2 12c3-4.700 6.300-7 10-7s7 2.300 10 7c-3 4.700-6.300 7-10 7S5 16.700 2 12z'/><circle fill='#fff' cx='12' cy='12' r='3.200'/>",
        ["mask"] = "<path fill='#fff' fill-rule='evenodd' d='M2 7.500c3-1.800 6-1.800 10 .3 4-2.100 7-2.100 10-.3.500 5.500-1.700 9.500-5.200 9.500-2.200 0-3.300-1.800-4.800-1.800S9.400 17 7.200 17C3.700 17 1.500 13 2 7.500zM5 10.800c.8 1.900 3.700 2.300 5 .6-1.300-1.500-3.500-1.800-5-.6zM19 10.800c-.8 1.900-3.700 2.300-5 .6 1.300-1.500 3.500-1.800 5-.6z'/>",
        ["loot-money"] = "<path fill='#fff' d='M8.500 2.500h7l-1.800 4.200h-3.400zM9.800 8h4.400c4 2.600 6.300 6.500 6.300 9.700 0 2.600-1.500 3.800-4 3.800h-9c-2.500 0-4-1.200-4-3.800C3.500 14.500 5.800 10.600 9.800 8z'/>",
        ["loot-power"] = $"<path fill='#fff' d='M13.500 2L6.500 13h4.300l-1.300 9 7.500-11.500h-4.500z'/><path {Line} d='M3 3l18 18'/>",
        ["loot-map"] = $"<path {Line} d='M12 2.500v19M3.800 7.200l16.400 9.600M20.200 7.200L3.800 16.800M9.500 3.800L12 6.200l2.500-2.400M9.500 20.200l2.500-2.400 2.500 2.400'/>",
        ["loot-unit"] = $"<path {Line} d='M3 21V11.500L12 5l9 6.500V21M12 21v-8M8.500 16l3.500-3.500 3.500 3.500'/>",
        ["loot-clock"] = $"<path {Line} d='M4.500 8.500A8.700 8.700 0 1 1 3.300 13M4 3.500v5.200h5.200M12 7.500v5l3.500 2'/>",
        ["link"] = $"<circle {Line} cx='5.5' cy='17.5' r='3'/><path {Line} d='M8 15l3-3M13.5 13.5a4 4 0 0 0 0-5.6M16.6 16.6a8.4 8.4 0 0 0 0-11.8M19.8 19.8a13 13 0 0 0 0-18'/>",
        ["stop"] = "<path fill='#fff' d='M8 2.5h8L21.5 8v8L16 21.5H8L2.5 16V8z'/>",
        ["wave"] = $"<path {Line} d='M2 8.5c2-2.6 4.6-2.6 6.6 0s4.6 2.6 6.6 0 4.6-2.6 6.8 0M2 15.5c2-2.6 4.6-2.6 6.6 0s4.6 2.6 6.6 0 4.6-2.6 6.8 0'/>",
        ["anchor"] = $"<circle {Line} cx='12' cy='5' r='2.4'/><path {Line} d='M12 7.4V21M7.5 11h9M3.5 14c.6 4.4 4 7 8.5 7s7.9-2.6 8.5-7'/>",
        ["wait"] = $"<path {Line} d='M6 2.5h12M6 21.5h12M7.5 2.5v4L12 12l4.5-5.5v-4M7.5 21.5v-4L12 12l4.5 5.5v4'/>",
        ["vent"] = "<path fill='#fff' d='M12 1.5c1 4 6 6.5 6 12a6 6 0 0 1-12 0c0-2.6 1.4-4 2.6-5.6.3 1.7 1 2.6 2 3.1C10 7.5 10.5 4 12 1.5z'/>",
        ["warning"] = $"<path {Line} d='M12 3l9.5 17h-19zM12 9.5v5M12 17.3v.2'/>",
        ["lost"] = $"<path {Line} d='M5 5l14 14M19 5L5 19'/>",
        ["best"] = "<path fill='#fff' d='M12 1.800l3.100 6.700 7.300.9-5.400 5 1.400 7.200L12 18l-6.400 3.600 1.400-7.200-5.400-5 7.300-.9z'/>",
        ["arrive"] = $"<path {Line} d='M12 4v16M4 12h16'/>",
        ["pause"] = "<path fill='#fff' d='M5.5 3.5h4.5v17H5.5zM14 3.5h4.5v17H14z'/>",
        ["play"] = "<path fill='#fff' d='M6 3l14.5 9L6 21z'/>",
        ["rocket"] = "<path fill='#fff' d='M3 15l11-11c2-1.600 5-2 7-1-.0 2.500-.8 5-2.500 7L7.500 20z'/><path stroke='#fff' stroke-width='2.200' d='M9 11l-5 .5M12.500 15l-.5 5'/>",
        ["plus"] = "<path stroke='#fff' stroke-width='3.4' d='M12 4v16M4 12h16'/>",
        ["minus"] = "<path stroke='#fff' stroke-width='3.4' d='M4 12h16'/>",
        ["slower"] = "<path fill='#fff' d='M11.5 4v16L2 12zM21.5 4v16L12 12z'/>",
        ["faster"] = "<path fill='#fff' d='M12.5 4v16L22 12zM2.5 4v16L12 12z'/>",
        ["menu"] = $"<path {Line} d='M4 6.5h16M4 12h16M4 17.5h16'/>",
        ["blocked"] = $"<circle {Line} cx='12' cy='12' r='9'/><path {Line} d='M5.8 5.8l12.4 12.4'/>",
        ["rig"] = $"<path {Line} d='M12 2.500L6.500 19M12 2.500L17.500 19M9.800 9h4.400M8 14h8M3.500 21.500h17'/><path {Line} d='M9.800 9L16 14M14.200 9L8 14'/>",
        ["lighthouse"] = "<path fill='#fff' d='M9.500 9h5l1.700 12.500H7.800zM9 3.800L12 1.500l3 2.300v3.700H9z'/><path stroke='#fff' stroke-width='2.200' stroke-linecap='round' d='M6 5L2.500 3.500M6 7.500L2.500 9M18 5l3.500-1.500M18 7.500L21.500 9'/>",
        ["heart"] = "<path fill='#fff' d='M12 21.500C5 16.500 2 12.800 2 8.600 2 5.400 4.300 3.200 7.100 3.200c2 0 3.800 1.100 4.900 3 1.100-1.900 2.900-3 4.900-3C19.700 3.200 22 5.400 22 8.600c0 4.200-3 7.900-10 12.900z'/>",
        ["mast"] = $"<path {Line} d='M12 9.500V21.500M8 21.500h8M8.200 10.800a5.300 5.300 0 0 1 0-7M15.800 3.800a5.300 5.300 0 0 1 0 7M5.200 13.300a9.300 9.300 0 0 1 0-12M18.800 1.300a9.300 9.300 0 0 1 0 12'/><circle fill='#fff' cx='12' cy='7.300' r='2.300'/>",
        ["fortress"] = "<path fill='#fff' fill-rule='evenodd' d='M1.500 7h2.600v2h1.800V7h2.600v3h1.300V2.500h2.200V4h.9V2.500h2.200V10h.4V7h2.600v2h1.800V7h2.600v14.500H14.500V17a2.500 2.500 0 0 0-5 0v4.500h-8z'/>",
        ["shield"] = $"<path {Line} d='M12 2.5l8 3v6c0 5-3.3 8.3-8 10-4.7-1.7-8-5-8-10v-6z'/>",
        ["chase"] = $"<path {Line} d='M4 20L20 4M20 4h-7M20 4v7M4 13v7h7'/>",
        ["silent"] = $"<circle {Line} cx='12' cy='12' r='7'/><path {Line} d='M3.5 20.5l17-17'/>",
        ["base"] = $"<path {Line} d='M3 21V11l6 3.5V11l6 3.5V4h5v17zM7 18h2M12 18h2'/>",
        ["person"] = "<path fill='#fff' d='M12 2.5a3.6 3.6 0 1 1 0 7.2 3.6 3.6 0 0 1 0-7.2zM5 21.5v-5c0-3.5 3-5.3 7-5.3s7 1.8 7 5.3v5z'/>",
        ["plane"] = "<path fill='#fff' d='M12 1.5l1.7 7.5 8.8 5v2.2l-8.6-2.4-.6 5 2.7 2v1.5L12 21.3l-4 1v-1.5l2.7-2-.6-5-8.6 2.4V14l8.8-5z'/>",
        ["repair"] = $"<path {Line} d='M20.5 6.5a5 5 0 0 1-6.7 6L7 19.3a2 2 0 0 1-2.8-2.8L11 9.7a5 5 0 0 1 6-6.7l-3 3 .6 2.9 2.9.6z'/>",
        ["sell"] = $"<circle {Line} cx='12' cy='12' r='9.5'/><path {Line} d='M12 5.5v13M15.3 8.7c-.8-1-1.9-1.3-3.3-1.3-1.9 0-3.2.9-3.2 2.3 0 3.2 6.6 1.5 6.6 4.7 0 1.5-1.4 2.3-3.3 2.3-1.6 0-2.8-.5-3.6-1.6'/>",
        ["wall"] = "<path fill='#fff' d='M2 7.5h2.600V5h4v2.500h6.800V5h4v2.500H22v3.700H2zM2 12.700h6v3.600H2zM9.500 12.700h5v3.600h-5zM16 12.700h6v3.600h-6zM2 17.800h9.200v3.700H2zM12.800 17.800H22v3.700h-9.200z'/>",
        ["sun"] = "<circle fill='#fff' cx='12' cy='12' r='5'/><path stroke='#fff' stroke-width='2.200' stroke-linecap='round' d='M12 1.800v2.700M12 19.500v2.700M1.800 12h2.700M19.500 12h2.700M4.800 4.800l1.900 1.900M17.300 17.300l1.900 1.900M4.800 19.200l1.900-1.900M17.300 6.700l1.900-1.900'/>",
        ["dusk"] = "<path fill='#fff' d='M5.500 15.500a6.500 6.500 0 0 1 13 0z'/><path stroke='#fff' stroke-width='2.200' stroke-linecap='round' d='M1.500 18.500h21M6 22h12M12 3v2.800M3.600 7.200l2 2M20.400 7.200l-2 2'/>",
        ["moon"] = "<path fill='#fff' d='M20.500 14.800A9.300 9.300 0 1 1 10.300 2.600a7.600 7.600 0 0 0 10.200 12.200z'/><path fill='#fff' d='M17 3l.9 2.100 2.100.9-2.100.9L17 9l-.9-2.100-2.100-.9 2.100-.9z'/>",
        ["w-fog"] = "<path fill='#fff' d='M7 12.500a4 4 0 0 1-.3-8A5.600 5.600 0 0 1 17.500 5a3.800 3.800 0 0 1-.3 7.500z'/><path stroke='#fff' stroke-width='2' stroke-linecap='round' fill='none' d='M3 16h12M18 16h3M6 20.500h15M3 20.500h.200'/>",
        ["rockfall"] = "<path fill='#fff' d='M1.500 22V3.500l4.300 1.200 2.900 5.500 3 2.300 2.800 6L19 22z'/><path fill='#fff' d='M12.200 3.300l3-1.300 2 2-.8 2.800-3 .4zM17.300 9.300l2.700-.8 2 2.200-1.200 2.700-2.900-.1zM15.300 13.600l1.900.2.500 1.900-1.700.9-1.400-1.300z'/>",
        ["ghost-ship"] = "<path fill='#fff' d='M1.500 14.500h21l-3 5.500H5zM4 8.500h4.500V13H4zM9.500 10h4v3h-4zM14.500 8.500h4V13h-4zM4.800 3.500h2.400V7H4.800z'/><path stroke='#fff' stroke-width='1.500' stroke-linecap='round' fill='none' d='M2 22.500h4M9 22.500h5M17 22.500h4'/>",
        ["wood-fire"] = "<path fill='#fff' d='M12.300 1.500c.6 3.700 5.700 6 5.700 11.700 0 3.500-2.700 5.800-6 5.800s-6-2.300-6-5.800c0-2.700 1.500-4.300 2.500-6 .4 1.300 1 2.100 1.900 2.600.2-3 .5-5.700 1.900-8.300zM12 17c1.700 0 2.800-1.100 2.800-2.700 0-1.800-1.600-2.700-2.400-4.500-1 1.800-3.200 2.700-3.200 4.600 0 1.500 1.100 2.600 2.800 2.600z'/><path stroke='#fff' stroke-width='2' stroke-linecap='round' d='M4 21.500h16'/>",
        ["whirl"] = "<path stroke='#fff' stroke-width='2.300' stroke-linecap='round' fill='none' d='M3 4h18M5.500 8.300h13.500M8.500 12.600h8.500M9.800 16.700h5M11.300 20.800h1.900'/>",
        ["volcano"] = "<path fill='#fff' d='M1.500 22 8.300 11.200h1.900l1.300 2.300 1.500-1.600 1.300 1.500 1.200-2.200h.8L22.500 22z'/><path stroke='#fff' stroke-width='2' stroke-linecap='round' fill='none' d='M12 8.200V4.500M8.300 7.800C8 5.600 6.800 4.700 5.300 4.900M15.700 7.800c.3-2.200 1.500-3.100 3-2.900'/><circle fill='#fff' cx='12' cy='1.900' r='1.200'/><circle fill='#fff' cx='3.600' cy='8.200' r='1.100'/><circle fill='#fff' cx='20.400' cy='8.200' r='1.100'/>",
        ["w-rain"] = "<path fill='#fff' d='M7 13a4.200 4.200 0 0 1-.4-8.400A5.800 5.800 0 0 1 17.800 5.300 3.900 3.900 0 0 1 17.500 13z'/><path stroke='#fff' stroke-width='2.200' stroke-linecap='round' fill='none' d='M8 16l-1.800 5M13 16l-1.800 5M18 16l-1.800 5'/>",
        ["w-snow"] = "<path stroke='#fff' stroke-width='2' stroke-linecap='round' stroke-linejoin='round' fill='none' d='M12 2v20M3.300 7l17.400 10M3.300 17L20.700 7M9 3.500l3 3 3-3M9 20.500l3-3 3 3M3.200 10.800l4-1.200-1-4M20.800 13.200l-4 1.200 1 4M3.200 13.200l4 1.200-1 4M20.800 10.800l-4-1.200 1-4'/>",
        ["w-sand"] = "<path stroke='#fff' stroke-width='2.300' stroke-linecap='round' fill='none' d='M2 8h12.500a3 3 0 1 0-2.900-3.800M2 12.500h17a3 3 0 1 1-2.900 3.800M2 17h9.500a2.500 2.500 0 1 1-2.400 3.200'/><circle fill='#fff' cx='19.500' cy='7.500' r='1.300'/><circle fill='#fff' cx='4' cy='21' r='1.200'/>",
        ["fog"] = "<path fill='#fff' d='M7 17a4.500 4.500 0 0 1-.5-8.970A6 6 0 0 1 18 8.600 4.250 4.250 0 0 1 17.500 17z'/>",
        ["mouse"] = $"<path {Line} d='M6 9.500a6 6 0 0 1 12 0v5a6 6 0 0 1-12 0zM12 4v6M6.200 10h11.600'/>",
        ["lock"] = $"<path {Line} d='M5 11h14v10H5zM8 11V7.5a4 4 0 0 1 8 0V11'/>",
        ["flag"] = $"<path {Line} d='M6 22V3'/><path fill='#fff' d='M7 3.5h12l-3.5 4 3.5 4H7z'/>",
        ["legs"] = $"<path {Line} d='M3 9h18M6 9v7M12 9v7M18 9v7M2 19c2-2 4-2 6 0s4 2 6 0 4-2 8 0'/>",
        ["high-dam"] = "<path fill='none' stroke='#fff' stroke-width='2.4' stroke-linecap='round' d='M2 19c3 0 4-2 5-5C9 7 13 4 18 5c-3 1-4 3-3 5 1 3 4 3 7 1'/><path fill='#fff' d='M2 20.5h20v2H2zM9 16.5c2-1.6 4-1.6 6 0s4 1.6 6 0v2.2H8z'/>",
        ["orbital-hammer"] = "<path fill='#fff' d='M4 2h2.4v11H4zM10.8 2h2.4v15h-2.4zM17.6 2H20v11h-2.4zM5.2 17.5l-2.4-3h4.8zM12 21.5l-2.4-3h4.8zM18.8 17.5l-2.4-3h4.8z'/>",
        ["strike-submarine"] = "<path fill='#fff' d='M3 14.5h15c2 0 3.5 1.3 3.5 2.7S20 20 18 20H6c-1.8 0-3-1.6-3-3zM9.5 11h4v3h-4zM5 2l1.6 3v5H3.4V5zM12 1l1.6 3v5h-3.2V4zM19 2l1.6 3v5h-3.2V5z'/>",
        ["thunder-gun"] = "<path fill='#fff' d='M3 13.4L18.6 4l1.4 2.3L4.5 15.7zM3 19h13v2.6H3zM6 15.6h7V19H6z'/><path fill='#fff' d='M21 9l-3.6 5h2.2l-1.4 4.4L23 13h-2.4z'/>",
        ["sunflower"] = "<circle fill='#fff' cx='12' cy='8' r='2.4'/><ellipse fill='#fff' cx='12' cy='2.6' rx='1.5' ry='2.5' transform='rotate(0 12 8)'/><ellipse fill='#fff' cx='12' cy='2.6' rx='1.5' ry='2.5' transform='rotate(45 12 8)'/><ellipse fill='#fff' cx='12' cy='2.6' rx='1.5' ry='2.5' transform='rotate(90 12 8)'/><ellipse fill='#fff' cx='12' cy='2.6' rx='1.5' ry='2.5' transform='rotate(135 12 8)'/><ellipse fill='#fff' cx='12' cy='2.6' rx='1.5' ry='2.5' transform='rotate(180 12 8)'/><ellipse fill='#fff' cx='12' cy='2.6' rx='1.5' ry='2.5' transform='rotate(225 12 8)'/><ellipse fill='#fff' cx='12' cy='2.6' rx='1.5' ry='2.5' transform='rotate(270 12 8)'/><ellipse fill='#fff' cx='12' cy='2.6' rx='1.5' ry='2.5' transform='rotate(315 12 8)'/><path fill='#fff' d='M11 15.6h2l2.200 7.400H8.800z'/>",
        ["monsoon"] = "<path fill='#fff' d='M6.5 11.5a4 4 0 0 1-.3-8 5.4 5.4 0 0 1 10.2-.6A4.4 4.4 0 0 1 18 11.500zM11.500 13h4l-2.4 3.6h2.7L9.8 23l1.700-4.800H9z'/>",
        ["tsar-bomb"] = "<path fill='#fff' d='M12 21.500c-2.800 0-4.200-2.600-4.200-6S9.600 9 10.400 7.500h3.200c.8 1.500 2.600 4.600 2.600 8s-1.400 6-4.200 6zM8.200 2.500L12 5l3.800-2.500v4.300H8.200z'/>",
        ["dragon-rain"] = "<path fill='#fff' d='M8 10l-4.500 8L2 21.500 5.300 20l5-7.500zM14.500 7L10 15l-1.500 3.500 3.300-1.500 5-7.500zM21 10l-4.500 8-1.500 3.500 3.300-1.500 4.700-7.500zM9.500 8l2-3.500 1.700 1.200-2 3.300zM16 5l2-3.500 1.700 1.200-2 3.300z'/>",
        ["ash-storm"] = "<path fill='#fff' d='M2 22.500 8.500 12.500h1.600l1.900 1.600 1.900-1.600h1.600L22 22.500z'/><path fill='none' stroke='#fff' stroke-width='2' stroke-linecap='round' d='M12 10.500V8.500M7 7.200h11M3.500 4h13M9 1.200h10'/>",
        ["thousand-wings"] = "<path fill='#fff' d='M12 2l5 7-5-2-5 2zM5.500 11l4 6-4-1.800-4 1.800zM18.500 11l4 6-4-1.800-4 1.800zM12 14.500l4.500 7-4.500-2-4.500 2z'/>",
        ["nuclear"] = "<circle fill='#fff' cx='12' cy='12' r='2.1'/><path fill='#fff' d='M9.9 8.4L7 3.3a10 10 0 0 1 10 0l-2.9 5.1a4.2 4.2 0 0 0-4.2 0zM16.2 12H22a10 10 0 0 1-5 8.7l-2.9-5.1a4.2 4.2 0 0 0 2.1-3.6zM7.8 12H2a10 10 0 0 0 5 8.7l2.9-5.1A4.2 4.2 0 0 1 7.8 12z'/>",
        // For the sharp battles: what has to be done, and what the stars are for.
        ["star"] = "<path fill='#fff' stroke='#fff' stroke-width='1.6' stroke-linejoin='round' d='M12 2.600l2.900 6.100 6.700.8-4.900 4.600 1.300 6.600L12 17.400l-6 3.300 1.300-6.600L2.400 9.500l6.700-.8z'/>",
        ["truck"] = "<path fill='#fff' fill-rule='evenodd' d='M1.500 5h12v10.500h-12zM14.700 8h4.300l3.500 4v3.500h-7.800zM16.300 9.600v2.600h3.900l-2.200-2.600z'/><circle fill='#fff' cx='6' cy='18' r='2.500'/><circle fill='#fff' cx='17.800' cy='18' r='2.500'/>",
        ["bridge"] = $"<path {Line} d='M1.500 9.500h21M1.500 17.500c0-4.500 6.500-4.500 6.500 0 0-4.500 8-4.500 8 0 0-4.500 6.500-4.500 6.500 0M5 9.500V6M12 9.500V6M19 9.500V6'/>",
        ["tree"] = "<path fill='#fff' d='M12 1.500l5.500 7h-2.700l4.700 5.700h-3.300L20.500 19h-7v3.500h-3V19h-7l4.300-4.800H4.500l4.700-5.700H6.500z'/>",
        ["gun"] = "<path fill='#fff' d='M8.500 10L20.500 3l1.500 2.500L12.500 12l1 1.500h5v2.300H15a4.500 4.500 0 0 1-9 0H2v-2.300h3.800A4.500 4.500 0 0 1 8.500 10z'/>",
        ["airship"] = "<path fill='#fff' d='M1.500 9.500C4 5.500 8 4 12 4c5 0 9 2.300 10.500 5.500C21 12.700 17 15 12 15c-1 0-2.100-.1-3.100-.3L3 17V12.300c-.6-.8-1.100-1.700-1.500-2.800zM9 16.500h6.500V20H9z'/>",
        ["bomb"] = "<path fill='#fff' d='M8 1.500h8V6l-2 1.500c2.200 1.300 3.500 3.700 3.500 6.500 0 3.700-2.500 6.500-5.500 8.500-3-2-5.500-4.800-5.500-8.500 0-2.800 1.300-5.200 3.500-6.500L8 6z'/>",
        ["skull"] = "<path fill='#fff' fill-rule='evenodd' d='M12 2c5.300 0 9 3.600 9 8.500 0 3-1.300 5.300-3.500 6.800V21h-11v-3.700C4.300 15.800 3 13.500 3 10.500 3 5.600 6.700 2 12 2zM8.300 9a2.300 2.300 0 1 0 0 4.600 2.300 2.300 0 0 0 0-4.600zM15.700 9a2.300 2.300 0 1 0 0 4.600 2.300 2.300 0 0 0 0-4.600zM12 13.800l-1.300 2.600h2.600z'/>",
        ["hold"] = "<path fill='#fff' d='M12 2l10 10-10 10L2 12z'/>",
        ["camera"] = $"<path {Line} d='M2.500 7.500h4.700L9 4.500h6l1.800 3h4.700v12h-19z'/><circle {Line} cx='12' cy='13.200' r='3.900'/>",
        ["p-lens"] = $"<path {Line} d='M12 12L3 6.500v11zM12 12h9M17.500 8.500L21 12l-3.500 3.500'/>",
        ["p-soft"] = "<path fill='#fff' d='M12 2c4 4.700 6.500 8.300 6.500 12a6.500 6.500 0 0 1-13 0c0-3.700 2.500-7.300 6.500-12z' fill-opacity='.45'/><path fill='#fff' d='M12 2C8 6.700 5.500 10.300 5.500 14a6.500 6.500 0 0 0 6.500 6.500z'/>",
        ["p-tilt"] = $"<path {Line} d='M3 17.500L18.500 7.500 21 11.500 5.500 21.500zM9 5a8 8 0 0 1 8-2.500M9 5l.2-3.500M9 5l3.500.4'/>",
        ["p-look"] = "<path fill='#fff' fill-rule='evenodd' d='M12 2a10 10 0 0 0 0 20c1.600 0 2.300-1 2.300-2.100 0-1.500-1.400-1.800-1.400-3.200 0-1.200 1-2.100 2.300-2.100h2.600c2.500 0 4.200-1.700 4.200-4.200C22 5.500 17.500 2 12 2zM6.500 13.600a1.700 1.700 0 1 1 0-3.400 1.700 1.700 0 0 1 0 3.400zM9.300 8.600a1.700 1.700 0 1 1 0-3.400 1.700 1.700 0 0 1 0 3.400zM14.700 8.600a1.700 1.700 0 1 1 0-3.400 1.700 1.700 0 0 1 0 3.400z'/>",
        ["p-edge"] = "<path fill='#fff' fill-rule='evenodd' d='M2 4h20v16H2zM12 6.200c-4.700 0-7.800 2.500-7.800 5.800s3.100 5.800 7.800 5.800 7.800-2.500 7.800-5.800-3.100-5.800-7.800-5.800z'/>",
        ["p-bars"] = $"<path fill='#fff' d='M2 4h20v3.700H2zM2 16.300h20V20H2z'/><path {Line} d='M3 7v10M21 7v10'/>",
        ["p-slow"] = $"<path fill='#fff' d='M10.500 4.500v15L21.500 12z'/><path {Line} d='M2.500 6.500v11M6.500 6.500v11'/>",
        ["p-back"] = $"<path {Line} d='M4 12a8 8 0 1 0 2.500-5.800M3.500 2.800v4.700h4.700M12 8v4.200l2.800 1.800'/>",
        ["p-on"] = $"<path {Line} d='M20 12a8 8 0 1 1-2.500-5.800M20.500 2.800v4.700h-4.700M12 8v4.200l2.800 1.800'/>",
        ["p-hand"] = $"<circle {Line} cx='12' cy='6' r='3.200'/><path {Line} d='M5.500 21c0-6 2.500-9 6.500-9s6.500 3 6.500 9M17.500 13l3.500-6'/>",
        ["cross"] = $"<path {Line} d='M5.500 5.500l13 13M18.500 5.500l-13 13'/>",
    };

    private static readonly Dictionary<(string, int), Texture2D> _made = [];

    /// <param name="points">How many points of the screen the picture will cover.</param>
    /// <summary>An icon that shows a way points to the other side when the writing goes from right to left.</summary>
    public static string Way(string name) => !Language.Rtl ? name : name switch { "left" => "right", "right" => "left", "back" => "back-rtl", "door" => "door-rtl", _ => name };

    public static Texture2D Get(string name, int points)
    {
        points = Math.Clamp((points + 3) / 4 * 4, 8, 256);
        if (_made.TryGetValue((name, points), out Texture2D? ready)) return ready;
        return _made[(name, points)] = Handed.Texture(Drawn(Shapes[name], points));
    }

    public static IEnumerable<string> Names => Shapes.Keys;
    public static string Shape(string name) => Shapes[name];

    /// <summary>Turns the inside of an SVG picture of 24 x 24 into an image.</summary>
    public static Image Drawn(string shapes, int points)
    {
        var image = new Image();
        image.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='24' height='24' viewBox='0 0 24 24'>{shapes}</svg>", points / 24f);
        return image;
    }

    /// <summary>The picture of a type of unit.</summary>
    public static string Of(UnitType type) => type.Mover switch { Mover.Fixed => type.Damage > 0 ? "shield" : "base", Mover.Land => "tank", Mover.Hover => "hover", Mover.Foot => "person", Mover.Air => "plane", _ => "ship" };

    public static string Of(OrderKind kind) => kind switch
    {
        OrderKind.AttackMove => "fight", OrderKind.Attack or OrderKind.ForceFire => "attack", OrderKind.Reverse => "reverse",
        OrderKind.Retreat => "home", OrderKind.Scatter => "scatter", OrderKind.Ability => "ability", OrderKind.AwaitTide => "wave", OrderKind.Patrol => "patrol", OrderKind.Escort => "escort", _ => "move",
    };
}
