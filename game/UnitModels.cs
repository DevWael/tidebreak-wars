using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Draws all units in a few calls: one MultiMesh for each model and level of detail. The unit shader turns turrets,
/// moves barrels, spins fans and walks the legs of soldiers, and paints the team colour. Units off the screen are left
/// out. A squad is one unit in the rules and is drawn as several figures here.
/// </summary>
public partial class UnitModels : Node3D
{

    /// <summary>A model and its joints, in m. They come from the scripts in tools/models and tools/blender/models or the files of the asset pack.
    /// Ring, Axle and Joints are places in the file. Where Scale makes a unit larger than its file, Smoke and Jets are places on what is drawn, and so is Muzzle, except for soldiers.</summary>
    /// <param name="Paint">How the shader paints it: 0 tank, 1 hovercraft, 2 ship, 3 anything else.</param>
    /// <param name="Long">Its length, for the level of detail.</param>
    private sealed record Model(string File, int Paint, float Long, float High)
    {
        public Vector3 Ring;                // a turret turns around it
        public Vector3 Axle;                // the third part spins around it
        public Vector3[] Joints = [];       // the hips and knees of a soldier, or the masts of the rotors
        public Vector3 Muzzle;              // from the ring
        public bool OneSide;                // all its guns are on the side of Muzzle, or the shots change sides
        public float Recoil;
        public int Bears = 99;              // upgrades sit on its parts up to this one: not on a sun that turns above it, nor on horns in front of it
        public bool SpinForward, Turns = true, Walks;
        public bool Strides;                // a machine on four legs: the joints are its hips
        public Vector3 Knee, Ankle;         // of the left one in front
        public float Steps = 1;             // how far a foot goes ahead and back, in m of the file
        public string Style = "";           // how a soldier holds what he has: one of assets/units/moves. Then UnitModels.Soldiers.cs draws him
        public float Warm;                  // how much a soldier's coat keeps the khaki of the Soviet Union under the paint of his country
        public float Lifts;                 // its second part rises so far when it opens
        public bool Rides;                  // a soldier on wheels: he takes no steps, and leans into his turns. The sixth and later joints are what rolls and turns
        public float Apart = 1;             // how much more room each one of a squad needs
        public int House;                   // the colour it comes with: 0 blue, 1 red, 2 teal
        public float Scale = 1;
        public float Spin = 1.6f;           // how fast the third part turns at rest
        // The finer models are used while a unit is longer than this on the screen, in real points of the screen. The
        // coarsest ship and hovercraft are little more than boxes, so they are only for very small ones. The models of
        // tools/shapes.py keep their outline to the end, so from the normal height they are drawn with 200 to 760 triangles.
        public float[] FinerAbove = [450, 220, 90];
        public float CoarseShadow = 200;
        public Vector3 Smoke = new(0, 2.2f, -2); // where smoke comes out when it is damaged
        public Vector3[] Jets = [];         // where the engines of an aircraft blow
        public float Deck = 1;              // where small ones stand on it, over its middle
        public string Follower = "";        // the model of those behind the first, of a chain
        public float Flaps;                 // how far its wings beat, in radians. Joints 5 and 6 are the hinges of the right wing
        public float Circle = 5;            // the ring around a selected one
    }

    private const float ManScale = 1.65f;   // soldiers are drawn larger than life, or nobody would see them from up here

    /// <param name="style">How he holds what he has: see tools/soldiers/moves.py, which also knows where his shots leave.</param>
    private static Model Soldier(string file, string style, int house = 0) =>
        new(file, 3, 1.9f * ManScale, 2 * ManScale) { Style = style, Walks = true, Scale = ManScale, House = house, FinerAbove = [170, 120, 40], CoarseShadow = 60, Smoke = Vector3.Zero, Circle = 3.4f };

    /// <param name="scale">Those who come alone are drawn a little larger than a squad.</param>
    /// <param name="high">Up to the top of what he carries, in m of the file.</param>
    private static Model Warrior(string file, string style, float scale, float high, int house = 0) =>
        Soldier(file, style, house) with { Scale = scale, Long = 1.9f * scale, High = high * scale, Circle = 2.05f * scale };

    /// <param name="wide">The ring around it, in m.</param>
    private static Model Flyer(string file, float length, float high, float wide, int house = 0) =>
        new(file, 3, length, high) { House = house, Turns = false, FinerAbove = [length > 15 ? 700 : 420, length > 15 ? 260 : 190, length > 15 ? 90 : 80], CoarseShadow = length > 15 ? 120 : 200, Circle = wide };

    private static readonly Model[] Models =
    [
        new("halberd", 3, 10.2f, 3.8f) { Ring = new(0, 1.7f, -0.3f), Muzzle = new(0, 0.4f, 6.1f), Recoil = 0.55f, FinerAbove = [500, 220, 90], CoarseShadow = 260, Smoke = new(0, 2.2f, -3), Circle = 6.4f },
        new("skiff-lancer", 3, 7.1f, 3.4f) { Axle = new(0, 2.1f, -2.4f), Muzzle = new(0.9f, 1.5f, 3), SpinForward = true, Turns = false, Spin = 9, FinerAbove = [450, 200, 24], CoarseShadow = 40, Smoke = new(0, 2.4f, -1.6f), Circle = 4.8f },
        new("lamplighter", 3, 25.1f, 10) { Ring = new(0, 3.3f, 7), Axle = new(0, 10.6f, -0.9f), Muzzle = new(0.3f, 0.65f, 3.9f), Recoil = 0.4f, FinerAbove = [700, 330, 60], CoarseShadow = 60, Smoke = new(0, 7, -3), Circle = 13.5f },
        Soldier("riflemen", "rifle") with { Apart = 1.2f }, Soldier("missile-team", "launcher") with { Apart = 1.15f }, Soldier("engineers", "tool") with { Apart = 1.15f }, Soldier("sappers", "tool", 1) with { Warm = 0.5f, Apart = 1.15f },
        Soldier("hacker", "pad") with { High = 4.4f }, Soldier("cracker", "pad", 1) with { Warm = 0.5f, High = 4.4f },
        // Drones are drawn larger than life too.
        new("gull", 3, 2.3f * 2.1f, 1.5f) { Joints = [new(0.8f, 0.1f, -0.7f), new(-0.8f, 0.1f, -0.7f), new(0.8f, 0.1f, 0.7f), new(-0.8f, 0.1f, 0.7f)], Scale = 2.1f, Spin = 31, Turns = false, FinerAbove = [260, 120, 40], CoarseShadow = 60, Smoke = Vector3.Zero, Circle = 3.2f },
        new("kestrel", 3, 10.8f, 3) { Muzzle = new(2.6f, -0.3f, 1.5f), Turns = false, FinerAbove = [330, 170, 60], CoarseShadow = 90, Smoke = new(0, 0.5f, -4), Circle = 6.5f, Jets = [new(0.62f, 0.05f, -4.6f), new(-0.62f, 0.05f, -4.6f)] },
        // It lies as deep as the Pike: the keel is the bottom of the model, and the back is just under water when it hides.
        new("moray", 3, 22.9f, 7.8f) { Axle = new(0, 2.17f, -10.8f), SpinForward = true, Muzzle = new(1.5f, 1.8f, 9.4f), Turns = false, FinerAbove = [700, 330, 60], CoarseShadow = 60, Smoke = new(0, 5, 1), Circle = 12.5f },
        new("shrike", 3, 3.0f * 1.55f, 2) { Joints = [new(-1.06f, 0.3f, -0.7f), new(1.06f, 0.3f, -0.7f), new(-1.06f, 0.3f, 0.66f), new(1.06f, 0.3f, 0.66f)], Scale = 1.55f, Muzzle = new(0.65f, 0.11f, 1.47f), Spin = 34, Turns = false, FinerAbove = [260, 120, 58], CoarseShadow = 260, Smoke = Vector3.Zero, Circle = 3.6f },
        new("hush", 3, 7.4f, 3) { Joints = [new(-2.35f, 0.9f, 0.1f), new(2.35f, 0.9f, 0.1f)], Axle = new(0, 1.7f, -0.55f), Spin = 14, Turns = false, FinerAbove = [330, 170, 92], CoarseShadow = 260, Smoke = new(0, 0.9f, -2.4f), Circle = 5.4f },
        new("lightkeeper", 3, 7.6f, 4.3f) { Ring = new(0, 3.18f, -1.78f), Axle = new(0, 3.1f, 1.32f), Muzzle = new(0, 0, 1.05f), FinerAbove = [450, 200, 95], CoarseShadow = 260, Smoke = new(0, 2.4f, 0.3f), Circle = 5.4f },
        // The Soviet Union. Its red paint takes the colour of the side.
        Soldier("conscripts", "old", 1) with { Warm = 0.5f, Apart = 1.2f }, Soldier("grenadiers", "rocket", 1) with { Warm = 0.5f, Apart = 1.25f },
        new("mule", 3, 8.3f, 4.3f) { House = 1, Ring = new(0.6f, 3, -0.2f), Muzzle = new(0, 0.2f, 2.15f), Recoil = 0.15f, FinerAbove = [450, 200, 80], CoarseShadow = 200, Smoke = new(0, 2.6f, -2.6f), Circle = 5 },
        new("bulwark", 3, 11.7f, 4.4f) { House = 1, Ring = new(0, 2.05f, -0.4f), Muzzle = new(0.5f, 0.63f, 7.1f), Recoil = 0.5f, FinerAbove = [500, 220, 90], CoarseShadow = 260, Smoke = new(0, 2.2f, -4), Circle = 7.2f },
        new("thunderhead", 3, 8.6f, 4.7f) { House = 1, Ring = new(0, 1.6f, -1.4f), Muzzle = new(0, 3.55f, 0.9f), Recoil = 0.3f, FinerAbove = [450, 200, 80], CoarseShadow = 200, Smoke = new(0, 2.4f, 1.4f), Circle = 5.4f },
        new("pike", 3, 22.8f, 8) { House = 1, Ring = new(0, 3.9f, 6), Axle = new(0, 2, -10.9f), SpinForward = true, Muzzle = new(0, 0.6f, 3.2f), Recoil = 0.3f, FinerAbove = [700, 330, 60], CoarseShadow = 60, Smoke = new(0, 5, -2), Circle = 12.5f },
        new("zeppelin", 3, 22, 7) { House = 1, SpinForward = true, Joints = [new(6.7f, -2.6f, 9.2f), new(-6.7f, -2.6f, 9.2f), new(6.7f, -2.6f, -7.4f), new(-6.7f, -2.6f, -7.4f)], Scale = 0.66f, Muzzle = new(0, -6.4f, -0.6f), Turns = false, FinerAbove = [700, 260, 90], CoarseShadow = 120, Smoke = new(0, -3, -9), Circle = 11 },
        new("comet", 3, 12.1f, 3.6f) { House = 1, Muzzle = new(2.02f, -0.8f, 2.2f), Turns = false, FinerAbove = [330, 170, 60], CoarseShadow = 90, Smoke = new(0, 0.9f, -3.6f), Circle = 7, Jets = [new(0, 0.15f, -5.9f)] },
        new("static", 3, 7.6f, 5) { House = 1, Axle = new(0, 3, -2.26f), Spin = 1.1f, Turns = false, FinerAbove = [450, 200, 95], CoarseShadow = 260, Smoke = new(0, 2.5f, -0.2f), Circle = 5.4f },
        new("hornets", 3, 2.4f * 1.5f, 1.5f) { House = 1, Scale = 1.5f, Axle = new(0, 0.24f, -1.05f), SpinForward = true, Spin = 38, Turns = false, Muzzle = new(0, 0.2f, 1), FinerAbove = [260, 120, 46], CoarseShadow = 260, Smoke = Vector3.Zero, Circle = 5 },
        new("nightjar", 3, 14, 3) { Scale = 0.84f, Muzzle = new(0.4f, -0.6f, 0), Turns = false, FinerAbove = [1000, 260, 90], CoarseShadow = 120, Smoke = new(1.44f, 0.5f, -1.7f), Circle = 7.4f, Jets = [new(1.44f, 0.29f, -1.85f), new(-1.44f, 0.29f, -1.85f)] },
        // Special units of the countries.
        new("panther", 3, 10.9f, 4) { Muzzle = new(0, 2.04f, 7.2f), Recoil = 0.6f, FinerAbove = [500, 220, 130], CoarseShadow = 260, Smoke = new(0, 2, -3), Circle = 6.7f },
        new("steppe-raider", 3, 5.6f * 1.35f, 4.2f) { Scale = 1.35f, Ring = new(0, 0, -1.65f), Muzzle = new(0.6f, 3.21f, 1.69f), Recoil = 0.1f, FinerAbove = [450, 220, 95], CoarseShadow = 260, Smoke = new(0, 1.4f, 1.8f), Circle = 4.9f },
        new("gun-truck", 3, 11, 4.6f) { Ring = new(0, 0, -2.7f), Muzzle = new(0, 4.03f, 7.3f), Recoil = 0.7f, FinerAbove = [450, 220, 135], CoarseShadow = 260, Smoke = new(0, 1.6f, 4.2f), Circle = 6.4f },
        new("markhor", 3, 9.6f, 4.6f) { Ring = new(0, 0, -2.15f), Axle = new(0, 0, 1.5f), Muzzle = new(0.86f, 2.97f, 1.12f), Recoil = 0.1f, FinerAbove = [450, 220, 125], CoarseShadow = 260, Smoke = new(0.6f, 2.6f, 0.9f), Circle = 6.4f },
        new("carrier-hunter", 3, 10.4f, 4.2f) { House = 1, Muzzle = new(0.75f, 3.4f, 5.2f), Turns = false, FinerAbove = [450, 220, 130], CoarseShadow = 260, Smoke = new(0, 2.1f, 2.6f), Circle = 6.8f },
        new("drone-truck", 3, 7.6f, 4.5f) { House = 1, Muzzle = new(1.1f, 3.0f, 0.7f), Turns = false, FinerAbove = [450, 220, 95], CoarseShadow = 260, Smoke = new(0, 1.6f, 3.0f), Circle = 5.4f },
        new("furnace", 3, 7.8f, 4.2f) { House = 1, Ring = new(0, 0, -0.9f), Muzzle = new(0.51f, 3.4f, 1.66f), Recoil = 0.1f, FinerAbove = [500, 220, 100], CoarseShadow = 260, Smoke = new(0, 1.7f, -2.9f), Circle = 6.2f },
        new("sea-tigers", 3, 10.8f, 3.4f) { House = 1, Ring = new(0, 0, 2.6f), Muzzle = new(0.1f, 1.8f, 2.1f), Recoil = 0.15f, FinerAbove = [450, 220, 135], CoarseShadow = 260, Smoke = new(0, 1.7f, -4.9f), Circle = 6 },
        new("crossing-rig", 3, 11.4f, 4.5f) { House = 1, Muzzle = new(0.62f, 3.7f, 3.6f), Turns = false, FinerAbove = [450, 220, 145], CoarseShadow = 260, Smoke = new(0, 2, -4.9f), Circle = 7 },
        new("ghost", 3, 20, 3) { Scale = 0.84f, Muzzle = new(0.5f, -0.6f, -0.4f), Turns = false, FinerAbove = [1000, 260, 90], CoarseShadow = 120, Smoke = new(1.97f, 0.5f, -1.2f), Circle = 8.6f, Jets = [new(1.97f, 0.34f, -1.39f), new(-1.97f, 0.34f, -1.39f)] },
        // The warriors. All soldiers come from tools/soldiers.
        Warrior("longshot", "long", 1.9f, 2), Warrior("sky-trooper", "rifle", ManScale, 2) with { Apart = 1.15f }, Warrior("illusionist", "staff", 1.95f, 2.5f),
        Warrior("volt-trooper", "gloves", 2.1f, 2.3f, 1), Warrior("stoker", "lance", ManScale, 2.2f, 1),
        Warrior("mesmer", "disc", 1.95f, 2.4f, 1),
        Warrior("understudy", "sneak", 1.9f, 2.05f), Warrior("rusalka", "sneak", 1.9f, 2.35f, 1), // the spies
        // Those of one country.
        Warrior("exo-ranger", "exo", ManScale, 2.8f) with { Apart = 1.15f, Circle = 4 },
        Warrior("blade-dancer", "sword", 1.95f, 2.1f), Warrior("shield-bearer", "shield", ManScale, 2) with { Apart = 1.3f }, Warrior("summit-guard", "rifle", ManScale, 2.2f),
        Warrior("wind-rider", "rider", ManScale, 2) with { Rides = true, Long = 4.2f, Apart = 1.75f, Circle = 4.2f },
        Warrior("frost-walker", "lance", 2, 2.1f, 1), Warrior("thunder-drummer", "drums", 1.95f, 2.9f, 1),
        Warrior("sand-conjurer", "fan", 1.95f, 3.1f),
        Warrior("mole", "drill", ManScale, 2) with { Apart = 1.25f },
        Warrior("falconer", "bird", 1.95f, 2.4f),
        // The vehicles of the big arsenal, from tools/blender/models/{nato,soviet}_vehicles.py and {nato,soviet}_countries.py.
        new("chameleon", 3, 10, 3.6f) { Ring = new(0, 0, 0), Muzzle = new(0, 1.9f, 5.9f), Recoil = 0.45f, FinerAbove = [500, 220, 90], CoarseShadow = 260, Smoke = new(0, 1.9f, -2.8f), Circle = 6.4f },
        new("refractor", 3, 8.2f, 4.6f) { Ring = new(0, 0, -1.1f), Muzzle = new(0, 2.85f, 2.35f), FinerAbove = [450, 200, 90], CoarseShadow = 260, Smoke = new(0, 2.2f, 1.2f), Circle = 5.6f },
        new("strider", 3, 9, 7.4f) { Strides = true, Knee = new(2.75f, 6.25f, 2.65f), Ankle = new(3.32f, 0.64f, 3.3f), Steps = 1.9f, Joints = [new(1, 5, 0.95f), new(-1, 5, 0.95f), new(1, 5, -0.95f), new(-1, 5, -0.95f)], Muzzle = new(0.82f, 4.42f, 3.7f), Recoil = 0.25f, FinerAbove = [450, 200, 90], CoarseShadow = 260, Smoke = new(0, 5.8f, -2), Circle = 5.8f },
        new("coil-crawler", 3, 9.4f, 5.4f) { House = 1, Ring = new(0, 0, -0.4f), Muzzle = new(0, 2.68f, 4.2f), FinerAbove = [500, 220, 90], CoarseShadow = 260, Smoke = new(0, 2.2f, -3.4f), Circle = 6.6f },
        new("colossus", 3, 23, 11.5f) { House = 1, Ring = new(0, 0, 5), Muzzle = new(0.82f, 4.25f, 8.1f), Recoil = 0.7f, FinerAbove = [700, 330, 90], CoarseShadow = 160, Smoke = new(0, 7.3f, -4), Circle = 13 },
        new("magnet-crane", 3, 11, 7.4f) { House = 1, Ring = new(0, 0, -1), Muzzle = new(0.55f, 2.8f, 6.1f), FinerAbove = [500, 220, 90], CoarseShadow = 260, Smoke = new(0, 3, -2.6f), Circle = 6.8f },
        new("longhorn", 3, 11.5f, 3.2f) { Bears = 1, Muzzle = new(0, 2.05f, 7.6f), Recoil = 0.4f, FinerAbove = [500, 220, 90], CoarseShadow = 260, Smoke = new(0, 2, -3), Circle = 6.8f },
        new("cuirassier", 3, 9.4f, 3.6f) { Muzzle = new(0, 2.3f, 6.7f), Recoil = 0.5f, FinerAbove = [450, 200, 90], CoarseShadow = 260, Smoke = new(0, 2, -3), Circle = 6 },
        new("workshop-walker", 3, 7.6f, 6.2f) { Strides = true, Knee = new(2.52f, 2.92f, 2.28f), Ankle = new(2.74f, 0.44f, 2.58f), Steps = 1.15f, Joints = [new(1.25f, 1.9f, 1.5f), new(-1.25f, 1.9f, 1.5f), new(1.25f, 1.9f, -1.5f), new(-1.25f, 1.9f, -1.5f)], Ring = new(0, 0, -0.3f), Muzzle = new(0, 4.6f, 3.9f), FinerAbove = [450, 200, 90], CoarseShadow = 260, Smoke = new(0.8f, 5.2f, -1.9f), Circle = 5.4f },
        new("indus", 3, 10.4f, 4.4f) { Ring = new(0, 0, -0.5f), Muzzle = new(0, 2.52f, 6.1f), Recoil = 0.5f, FinerAbove = [500, 220, 90], CoarseShadow = 260, Smoke = new(1.1f, 4.4f, -3), Circle = 6.8f },
        new("wagon-fort", 3, 8.4f, 4.8f) { Ring = new(0, 0, 0.4f), Muzzle = new(0.22f, 4.25f, 2.7f), Recoil = 0.2f, FinerAbove = [450, 200, 90], CoarseShadow = 260, Smoke = new(0, 3.6f, -2), Circle = 5.8f },
        new("icebreaker", 3, 11.6f, 5.4f) { House = 1, Ring = new(0, 0, 1.6f), Muzzle = new(0, 2.8f, 3.4f), Recoil = 0.35f, FinerAbove = [500, 220, 90], CoarseShadow = 260, Smoke = new(0, 5.2f, -2.1f), Circle = 7.4f },
        new("clay-guard", 3, 5.0f, 5.7f) { Walks = true, Style = "clay", Scale = 2.6f, Apart = 2.1f, FinerAbove = [160, 160, 90], CoarseShadow = 60, Smoke = Vector3.Zero, Circle = 5.2f },
        new("sun-chariot", 3, 6.4f, 5) { Bears = 0, House = 1, Ring = new(0, 0, -0.9f), Muzzle = new(0, 3.55f, 1.4f), FinerAbove = [450, 200, 90], CoarseShadow = 260, Smoke = new(0, 1.8f, -1.8f), Circle = 4.6f },
        new("turtle", 3, 9.4f, 4) { House = 1, Lifts = 0.95f, Muzzle = new(0, 1.7f, 3), Turns = false, FinerAbove = [500, 220, 90], CoarseShadow = 260, Smoke = new(0, 2.6f, -1.5f), Circle = 6.6f },
        new("mirror-tank", 3, 10, 4) { House = 1, Ring = new(0, 0, -0.4f), Muzzle = new(0, 2.2f, 6.5f), Recoil = 0.45f, FinerAbove = [500, 220, 90], CoarseShadow = 260, Smoke = new(0, 1.8f, -3), Circle = 6.4f },
        // The vehicles that carry an economy: tools/blender/models/{nato,soviet}_vehicles.py. On the base vehicles the radar and the great gear turn.
        new("base-carrier", 3, 14, 6) { Axle = new(-1.35f, 5.64f, 4.2f), Spin = 1.1f, Turns = false, FinerAbove = [500, 220, 110], CoarseShadow = 260, Smoke = new(0, 3.6f, -5), Circle = 8.4f },
        new("crawling-bastion", 3, 14.8f, 6.5f) { House = 1, Axle = new(0, 4.86f, -1.2f), Spin = 0.5f, Turns = false, FinerAbove = [500, 220, 110], CoarseShadow = 260, Smoke = new(-1.15f, 6.4f, -6.05f), Circle = 8.8f },
        new("gold-runner", 3, 8, 3) { Turns = false, FinerAbove = [450, 220, 95], CoarseShadow = 260, Smoke = new(0, 1.6f, 2.8f), Circle = 5.4f },
        new("gold-crawler", 3, 9.4f, 3.4f) { House = 1, Ring = new(0, 2.7f, 1.42f), Muzzle = new(0.09f, 0.25f, 1.55f), Recoil = 0.08f, FinerAbove = [450, 220, 95], CoarseShadow = 260, Smoke = new(-1.52f, 3.2f, 0.9f), Circle = 6 },
        // The ships of the arsenal, from tools/blender/models/fleet_soviet.py and fleet_nato.py.
        new("splinter", 3, 15, 5) { House = 1, Ring = new(0, 0, -3.3f), Muzzle = new(0.7f, 4.4f, 2.2f), Recoil = 0.1f, FinerAbove = [600, 280, 60], CoarseShadow = 90, Smoke = new(0, 3, -6), Circle = 8.6f },
        new("bristler", 3, 21, 8) { House = 1, Axle = new(0, 7.35f, -5.6f), Spin = 1.2f, Ring = new(0, 0, 1.2f), Muzzle = new(0, 5.4f, 3.2f), Recoil = 0.1f, FinerAbove = [700, 330, 60], CoarseShadow = 60, Smoke = new(0, 5, -5), Circle = 11.6f },
        new("groundswell", 3, 31, 12) { House = 1, Axle = new(0, 11.5f, -6.1f), Spin = 1.1f, Ring = new(0, 0, 3.6f), Muzzle = new(0, 5.4f, 10.6f), Recoil = 0.9f, FinerAbove = [900, 420, 60], CoarseShadow = 60, Smoke = new(0, 7, -10), Circle = 16.6f },
        new("coxswain", 3, 14.4f, 6.4f) { Ring = new(0, 0, 3.7f), Muzzle = new(0, 3.4f, 2.6f), Recoil = 0.25f, FinerAbove = [600, 280, 60], CoarseShadow = 90, Smoke = new(0, 4, -2), Circle = 8.4f },
        new("dovecote", 3, 26.4f, 9) { Axle = new(0, 8, 5.35f), Spin = 1.1f, Muzzle = new(0, 8.8f, -2), Turns = false, FinerAbove = [800, 380, 60], CoarseShadow = 60, Smoke = new(0, 6, 4), Circle = 14.4f },
        // The ships of the countries, from tools/blender/models/fleet_countries.py.
        new("beeline", 3, 29.2f, 8) { Axle = new(0, 3, 1), Spin = 0.5f, Ring = new(0, 0, 1), Muzzle = new(0, 6.15f, 12), Recoil = 0.1f, FinerAbove = [900, 420, 60], CoarseShadow = 60, Smoke = new(0, 5, -9), Circle = 16 },
        new("ricochet", 3, 18, 6) { Axle = new(0, 4.05f, -6.9f), SpinForward = true, Spin = 14, Ring = new(0, 0, 4.3f), Muzzle = new(0, 3.3f, 2.8f), Recoil = 0.12f, FinerAbove = [600, 280, 60], CoarseShadow = 90, Smoke = new(0, 4.6f, -7), Circle = 10 },
        new("seawall", 3, 27.6f, 9.4f) { Axle = new(0, 6.95f, -2.6f), Spin = 0.9f, Ring = new(0, 0, 7.6f), Muzzle = new(0, 4, 4.4f), Recoil = 0.2f, FinerAbove = [800, 380, 60], CoarseShadow = 60, Smoke = new(0, 5.5f, -9), Circle = 15 },
        new("saltkeep", 3, 23.2f, 9.4f) { Axle = new(0, 5.7f, -5.95f), Spin = 0.5f, Ring = new(0, 0, 0.2f), Muzzle = new(0, 8.2f, 7.5f), Recoil = 0.7f, FinerAbove = [800, 380, 60], CoarseShadow = 60, Smoke = new(0, 6, -5), Circle = 13.4f },
        new("hearthlight", 3, 24.8f, 9) { Axle = new(0, 4.9f, -0.6f), Spin = 0.8f, Turns = false, FinerAbove = [800, 380, 60], CoarseShadow = 60, Smoke = new(1.7f, 8.6f, -7.6f), Circle = 13.6f },
        new("black-ice", 3, 27.6f, 9) { Axle = new(0, 7.5f, -0.6f), Spin = 0.4f, House = 1, Ring = new(0, 0, 6.2f), Muzzle = new(0, 4.9f, 5.2f), Recoil = 0.2f, FinerAbove = [800, 380, 60], CoarseShadow = 60, Smoke = new(0, 8.8f, -10.2f), Circle = 15 },
        new("ninelink", 3, 26.2f, 6) { Axle = new(0, 5.3f, -11.4f), Spin = 1.1f, Ring = new(0, 0, 0), Muzzle = new(0, 3.7f, 3.8f), Recoil = 0.35f, FinerAbove = [900, 420, 60], CoarseShadow = 60, Smoke = new(0, 4, -8), Circle = 14.6f },
        new("ninelink-part", 3, 8.2f, 5) { Axle = new(0, 5.1f, 0), Spin = 1.1f, Ring = new(0, 0, 0), Muzzle = new(0, 3.7f, 3.8f), Recoil = 0.35f, FinerAbove = [450, 200, 60], CoarseShadow = 90, Smoke = new(0, 3.4f, -2), Circle = 5.4f },
        new("noonday", 3, 25.6f, 11) { Axle = new(0, 2.9f, -1.4f), Spin = 0.4f, Ring = new(0, 0, -1.4f), Muzzle = new(0, 8.4f, 3.1f), FinerAbove = [800, 380, 60], CoarseShadow = 60, Smoke = new(0, 5, -8), Circle = 14 },
        new("night-net", 3, 20, 5) { Axle = new(0, 4.6f, -2.3f), Spin = 1.1f, Muzzle = new(3.2f, 2.2f, 3), Turns = false, FinerAbove = [700, 330, 60], CoarseShadow = 60, Smoke = new(0, 4, -3), Circle = 11.4f },
        new("snare", 3, 7.6f, 2.6f) { Axle = new(0, 1.6f, 0), Spin = 0.7f, Turns = false, FinerAbove = [450, 200, 60], CoarseShadow = 90, Smoke = Vector3.Zero, Circle = 4.8f },
        new("lenj", 3, 24, 12) { Axle = new(1.75f, 6.6f, -6.6f), Spin = 1.1f, Ring = new(0, 0, 6.4f), Muzzle = new(0, 4.9f, 1.2f), Recoil = 0.15f, FinerAbove = [800, 380, 60], CoarseShadow = 60, Smoke = new(0, 6, -8), Circle = 13.4f },
        new("lenj-boat", 3, 5.4f, 3) { Muzzle = new(0, 2.5f, 1.2f), Turns = false, FinerAbove = [260, 120, 40], CoarseShadow = 90, Smoke = new(0, 1.6f, -2), Circle = 3.6f },
        // The landing ships, from fleet_nato.py and fleet_soviet.py there.
        new("drawbridge", 3, 20.4f, 7.8f) { Axle = new(1.55f, 6.62f, -6.75f), Spin = 1.3f, Turns = false, FinerAbove = [700, 330, 60], CoarseShadow = 60, Smoke = new(-1.7f, 4, -7.5f), Circle = 11.4f },
        new("oxcart", 3, 23.2f, 7.4f) { House = 1, Axle = new(0, 7.62f, -8.75f), Spin = 1.2f, Turns = false, FinerAbove = [800, 380, 60], CoarseShadow = 60, Smoke = new(2.9f, 7, -9.2f), Circle = 13 },
        // The aircraft of the big arsenal, from tools/blender/models/flight_unions.py and flight_countries.py.
        Flyer("hammerhead", 10.5f, 2.6f, 5.4f) with { Joints = [new(0, 1.78f, -0.2f)], Spin = 30, Muzzle = new(2.95f, 0, 5), Smoke = new(0.7f, 1, -1.5f) },
        Flyer("cloudbreaker", 19.2f, 3.6f, 10) with { SpinForward = true, Joints = [new(3, 1.3f, 3.62f), new(-3, 1.3f, 3.62f), new(6, 1.3f, 3.62f), new(-6, 1.3f, 3.62f)], Muzzle = new(-4.4f, -0.6f, -0.6f), OneSide = true, Smoke = new(3, 1.4f, -0.5f) },
        Flyer("boar", 10.8f, 3.6f, 6, 1) with { Joints = [new(0, 2.05f, -0.6f), new(0, 2.8f, -0.6f)], Spin = 21, Muzzle = new(2, -0.5f, 1.3f), Smoke = new(0.8f, 1.4f, -2) },
        Flyer("storm-glider", 10.4f, 2.6f, 5.8f, 1) with { Joints = [new(2, 0.36f, -0.6f), new(-2, 0.36f, -0.6f)], Spin = 26, Muzzle = new(0.75f, 0.12f, 4.8f), Smoke = new(0, 0.6f, -2) },
        Flyer("sky-carrier", 20.4f, 5.4f, 12.4f) with { Joints = [new(6, 0.5f, -6.6f), new(-6, 0.5f, -6.6f), new(6.35f, 0.5f, 0), new(-6.35f, 0.5f, 0), new(6, 0.5f, 6.4f), new(-6, 0.5f, 6.4f)], Spin = 16, Muzzle = new(4.8f, 0.66f, 5), Smoke = new(1.7f, 0.5f, -9), Deck = 1.55f },
        Flyer("wren", 4.2f, 1, 2.4f) with { Muzzle = new(0.8f, -0.1f, 0.6f), Smoke = Vector3.Zero, Jets = [new(0, 0, -2)] },
        Flyer("arrow", 17.4f, 2.4f, 8.8f) with { Muzzle = new(0, -0.4f, 1), Smoke = new(1.35f, 0.4f, -6), Jets = [new(1.35f, 0.05f, -8), new(-1.35f, 0.05f, -8)] },
        Flyer("swallow", 12.2f, 1.8f, 6.4f) with { Muzzle = new(1.5f, 0, 1.2f), Smoke = new(0.6f, 0.3f, -2.6f), Jets = [new(0.62f, 0, -3), new(-0.62f, 0, -3)] },
        Flyer("night-owl", 13.6f, 2, 7) with { Muzzle = new(0, -0.6f, 0.4f), Smoke = new(0.7f, 0.7f, -1.6f) },
        Flyer("lammergeier", 13.8f, 2.9f, 6.6f) with { Joints = [new(4.35f, 1.9f, 0.05f), new(-4.35f, 1.9f, 0.05f)], Spin = 24, Muzzle = new(0.5f, 0, 3.4f), Smoke = new(4.3f, 1.6f, 0) },
        Flyer("stork", 9.2f, 3, 5.2f) with { Joints = [new(0, 1.95f, 0)], Spin = 24, Muzzle = new(0, 0, 3), Smoke = new(0, 1.2f, -1) },
        Flyer("blizzard", 14.8f, 3.2f, 7.8f, 1) with { Muzzle = new(2.9f, -1, 0.2f), Smoke = new(1.7f, 1.2f, -1.6f), Jets = [new(1.7f, 0.95f, -1.9f), new(-1.7f, 0.95f, -1.9f), new(4.4f, 0.95f, -1.9f), new(-4.4f, 0.95f, -1.9f)] },
        Flyer("dragon-kite", 6.4f, 3, 6.4f, 2) with { Follower = "dragon-link", Muzzle = new(0, 0, 3), Smoke = new(0, 0.6f, -1.6f) }, Flyer("dragon-link", 5.2f, 1.6f, 3, 2),
        Flyer("solar-ibis", 22.8f, 1.8f, 11, 1) with { SpinForward = true, Joints = [new(3, 0.62f, 1.98f), new(-3, 0.62f, 1.98f), new(6.6f, 0.764f, 1.98f), new(-6.6f, 0.764f, 1.98f)], Muzzle = new(0, -1, 0.2f), Smoke = new(0, 0.4f, -2) },
        Flyer("night-crane", 10, 2.8f, 5, 2) with { SpinForward = true, Axle = new(0, 0, 2.95f), Muzzle = new(1.2f, -0.7f, 0.5f), Smoke = new(0, 0.6f, 1.6f) },
        Flyer("simurgh", 16.4f, 4, 9) with { Joints = [.. new Vector3[4], new(0.8f, 0.45f, 0), new(4.55f, 0.8f, 0)], Flaps = 0.36f, Spin = 3.4f, Muzzle = new(0, 1, 7), Smoke = new(0, 0.8f, -2.4f), Deck = 1.35f },
        Flyer("fledgling", 3.1f * 1.3f, 1, 2) with { Scale = 1.3f, Joints = [.. new Vector3[4], new(0.14f, 0.1f, 0), new(0.75f, 0.16f, 0)], Flaps = 0.6f, Spin = 13, Muzzle = new(0, 0, 0.8f), Smoke = Vector3.Zero },
        // The transport helicopters, from flight_unions.py there.
        Flyer("haversack", 14, 3.8f, 7.6f) with { Joints = [new(0, 2.12f, 4.55f), new(0, 3.32f, -5.4f)], Spin = 24, Smoke = new(0.9f, 1.6f, -6.4f) },
        Flyer("humpback", 17, 4, 9, 1) with { Joints = [new(0, 3.5f, -0.2f)], Spin = 17, Smoke = new(0.95f, 2.3f, -1.6f) },
    ];
    private static readonly Dictionary<string, int> _models = Models.Select((m, n) => (m.File, n)).ToDictionary(m => m.File, m => m.n);
    /// <summary>These come from tools/blender: their shade is in the picture, and the shader paints them accordingly.</summary>
    private static readonly HashSet<string> _fine = ["casting-pit", "deep-cradle", "panther", "gull", "kestrel", "skiff-lancer", "halberd", "bulwark", "lightkeeper", "nightjar", "lamplighter", "concord-barracks", "ironward-bastion", "ironward-foundry", "ironward-drydock", "ironward-pillbox", "ironward-flak", "ironward-hall", "ironward-furnace", "concord-hq", "concord-hangar", "concord-navalyard", "concord-sentinel", "concord-skyguard", "concord-power", "concord-extractor", "concord-airfield", "concord-radar", "concord-goldworks", "concord-oilworks", "concord-halo", "high-dam", "bomber-base", "dragon-battery", "ash-mast", "drone-hive", "lens-tower", "shield-dome", "harpoon-pier", "pulse-array", "vanishing-gun", "iron-watch", "field-turret", "crystal-spire", "windmill-coil", "ironward-mast", "mast-apron", "ironward-techworks", "ironward-goldworks", "ironward-oilworks", "ironward-extractor", "missile-silo", "zeppelin", "pike", "thunderhead", "mule", "longhorn", "gun-truck", "cuirassier", "workshop-walker", "markhor", "indus", "steppe-raider", "wagon-fort", "gold-runner", "base-carrier", "strider", "refractor", "chameleon", "gold-crawler", "static", "coil-crawler", "colossus", "magnet-crane", "crawling-bastion", "furnace", "icebreaker", "carrier-hunter", "sun-chariot", "crossing-rig", "sea-tigers", "turtle", "drone-truck", "mirror-tank", "storm-coil", "siege-mortar", "fire-gate", "winter-tower", "firework-battery", "pharos", "tunnel-gun", "falcon-loft", "oil-rig", "lighthouse", "field-hospital", "radio-mast", "fort-gun", "orbital-uplink", "submarine-pen", "thunder-gun", "monsoon-tower"];
    /// <summary>The same for ships and aircraft: tools/blender/models/fleet_*.py and flight_*.py.</summary>
    private static readonly HashSet<string> _fleet = ["groundswell", "dovecote", "bristler", "oxcart", "drawbridge", "moray", "coxswain", "splinter", "black-ice", "beeline", "sky-carrier", "cloudbreaker", "hammerhead", "haversack", "shrike", "hush", "seawall", "ninelink", "ninelink-part", "noonday", "lenj", "lenj-boat", "saltkeep", "hearthlight", "night-net", "snare", "ricochet", "humpback", "boar", "comet", "storm-glider", "hornets", "simurgh", "solar-ibis", "blizzard", "ghost", "night-owl", "lammergeier", "swallow", "stork", "arrow", "dragon-kite", "dragon-link", "night-crane", "wren", "fledgling"];
    public static bool Fine(string file) => _fine.Contains(file) || _fleet.Contains(file);
    // Which model a type has, by the number of the type: names were looked up some thousand times in each picture. Another list of types has other objects, and then it is looked up anew.
    private sealed record Whose(UnitType Type, int Model);
    private static readonly Whose?[] _whose = new Whose?[1024];

    private static bool Find(UnitType type, out int model)
    {
        int at = type.Index & 1023;
        if (_whose[at] is not { } known || !ReferenceEquals(known.Type, type)) _whose[at] = known = new Whose(type, _models.TryGetValue(type.Model, out int found) ? found : -1);
        return (model = known.Model) >= 0;
    }

    private static int ModelOf(UnitType type) => Find(type, out int m) ? m : throw new KeyNotFoundException(type.Model);

    /// <summary>All model files, for the budget.</summary>
    public static IEnumerable<string> Files => Models.Select(m => $"res://assets/units/{m.File}.glb");
    /// <summary>The pictures for the build menu are made of these.</summary>
    public static bool Has(string model) => _models.ContainsKey(model);
    public static float LengthOf(UnitType type) => Find(type, out int m) ? Models[m].Long * (type.Figures > 1 ? 1.6f : 1) : GiantModels.Has(type.Model) ? GiantModels.LongOf(type.Model) : 9;
    /// <summary>How high something is: health bars float above it.</summary>
    public static float HeightOf(UnitType type) => Find(type, out int m) ? Models[m].High : GiantModels.Has(type.Model) ? GiantModels.HeightOf(type.Model) : 9;
    public static float CircleOf(UnitType type) => Find(type, out int m) ? Models[m].Circle : 5;
    public static Vector3[] JetsOf(UnitType type) => Find(type, out int m) ? Models[m].Jets : [];
    public static Vector3 SmokeOf(UnitType type) => Find(type, out int m) ? Models[m].Smoke : Vector3.Up * 2;

    private static readonly float[] Detail = [0.45f, 0.7f, 1, 1.7f]; // the Unit detail setting: pretend a unit is smaller or larger
    private const int Levels = 4, MostFigures = 8;

    private readonly Throng?[] _groups = new Throng?[Models.Length * Levels], _shadows = new Throng?[Models.Length * 2];
    private readonly float[] _turret = new float[Snapshot.Capacity], _spin = new float[Snapshot.Capacity], _shotWay = new float[Snapshot.Capacity];
    private readonly float[] _opened = new float[Snapshot.Capacity]; // how far a shell is open, or how fast legs step, from 0 to 1
    private readonly Transform3D[] _pose = new Transform3D[Snapshot.Capacity];
    private readonly Mesh[][] _skins = new Mesh[Models.Length][];
    private readonly ShaderMaterial[] _paints = new ShaderMaterial[Models.Length];
    private readonly double[] _fired = [.. Enumerable.Repeat(-10.0, Snapshot.Capacity)];
    private readonly int[] _figures = new int[Snapshot.Capacity], _squad = [.. Enumerable.Repeat(-1, Snapshot.Capacity)];
    private readonly Edges _edges = new();
    /// <summary>What the camera of this picture sees.</summary>
    public Edges View => _edges;
    private Vector3 _eye;
    private float _points, _delta;
    private double _clock;

    private readonly Landscape? _land;
    private readonly bool _wide;

    /// <param name="only">The files of the models that are needed at once, see Cast. Every other one is loaded when it is drawn for the first time.</param>
    /// <param name="post">The gold trucks of NATO carry letters: it is the same truck in another paint.</param>
    /// <param name="wide">On the coast of the conquest, which is larger than the usual field.</param>
    public UnitModels(Landscape? land = null, bool post = false, ICollection<string>? only = null, bool wide = false)
    {
        (_land, _wide, _post) = (land, wide, post);
        AddChild(_dress = new Dressing(land, wide));
        if (only != null) for (int m = 0; m < Models.Length; m++) if (only.Contains(Models[m].File)) Load(m);
    }

    private readonly bool _post;
    private bool _close;

    /// <summary>The shapes and the paint of a model, and its place in the drawing.</summary>
    private void Load(int m)
    {
        if (_paints[m] != null) return;
        Model model = Models[m];
        Mesh[] meshes = Standins.Levels($"res://assets/units/{model.File}.glb");
        var paint = new ShaderMaterial { Shader = Ahead.Load<Shader>(model.Style != "" ? "res://soldier.gdshader" : "res://unit.gdshader") };
        string skin = _post && model.File == "gold-runner" ? "post-truck" : model.File; // no text
        paint.SetShaderParameter("colour_map", Standins.Paint($"res://assets/units/{skin}_colour.webp"));
        paint.SetShaderParameter("detail_map", Standins.Paint($"res://assets/units/{skin}_detail.webp"));
        if (model.Style != "") paint.SetShaderParameter("moves", SoldierMoves.Of(model.Style).Picture);
        if (Signs.TryGetValue(model.File, out Vector4 sign)) paint.SetShaderParameter("sign_", sign);
        if (model.House == 1) paint.SetShaderParameter("plain", new Color("9c8a66"));
        if (model.File == "grenadiers") paint.SetShaderParameter("leaves", 3.50f); // no text
        if (model.File is "conscripts" or "grenadiers" or "sappers" or "cracker") paint.SetShaderParameter("dark_below", 1f); // no text
        if (model.File is "riflemen" or "engineers" or "sappers" or "illusionist") paint.SetShaderParameter("own_head", 1f); // no text
        if (model.File == "riflemen") paint.SetShaderParameter("sides", -1f); // no text
        if (model.File is "missile-team" or "clay-guard") paint.SetShaderParameter("sides", model.File == "clay-guard" ? 2f : 1f); // no text
        if (model.Warm > 0) paint.SetShaderParameter("warm", model.Warm);
        paint.SetShaderParameter("kind", model.Paint);
        paint.SetShaderParameter("house", model.House);
        paint.SetShaderParameter("fine", Fine(model.File) ? 1f : 0f);
        paint.SetShaderParameter("ring", model.Ring);
        paint.SetShaderParameter("axle", model.Axle);
        paint.SetShaderParameter("recoil", model.Recoil);
        paint.SetShaderParameter("spin_forward", model.SpinForward ? 1f : 0f);
        paint.SetShaderParameter("strides", model.Strides ? 1f : 0f);
        if (model.Strides) { paint.SetShaderParameter("knee", model.Knee); paint.SetShaderParameter("ankle", model.Ankle); paint.SetShaderParameter("steps_wide", model.Steps); }
        paint.SetShaderParameter("lifts", model.Lifts);
        paint.SetShaderParameter("flaps", model.Flaps);
        if (model.Style == "") paint.SetShaderParameter("burns_at", new Vector4(model.Smoke.X, model.Smoke.Y, model.Smoke.Z, 1 / Math.Max(1.2f, model.Long * 0.24f)));
        if (model.Style == "") { TellRolls(model.File, model.Scale, paint); TellLimbs(model.File, paint); TellGrounds(paint); }
        TellSkin(paint);
        paint.SetShaderParameter("joints", (Vector3[])[.. model.Joints, .. new Vector3[8 - model.Joints.Length]]);
        (_skins[m], _paints[m]) = (meshes, paint);
        LoadSigns(m, paint);
        paint = Solid(m, paint);
        for (int level = 0; level < Levels; level++) _groups[m * Levels + level] = Add(meshes[level], paint, _close && level < 2 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off);
        for (int far = 0; far < 2; far++) _shadows[m * 2 + far] = Add(meshes[2 + far], paint, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
    }

    /// <summary>All files that <see cref="UnitModels"/> needs.</summary>
    public static IEnumerable<string> AllFiles => Models.SelectMany(m => (string[])[$"res://assets/units/{m.File}.glb", $"res://assets/units/{m.File}_colour.webp", $"res://assets/units/{m.File}_detail.webp"]);

    /// <summary>The kinds of moves that soldiers have.</summary>
    public static IEnumerable<string> Styles => Models.Select(m => m.Style).Where(s => s != "").Distinct();

    /// <summary>The files of all soldiers.</summary>
    internal static IReadOnlyCollection<string> Soldiers => _soldiers;

    private static readonly HashSet<string> _soldiers = [.. Models.Where(m => m.Style != "").Select(m => $"res://assets/units/{m.File}.glb")];
    private static readonly Dictionary<string, Mesh[]> _levels = [];

    /// <summary>The levels of detail in a model file, finest first. A missing fine level is filled with the next one. Everybody gets the same meshes, so nobody may change them.</summary>
    public static Mesh[] LoadLevels(string file)
    {
        if (_levels.TryGetValue(file, out Mesh[]? known)) return known;
        var levels = new Mesh?[5];
        Node scene = Ahead.Load<PackedScene>(file).Instantiate();
        foreach (Node part in scene.GetChildren())
            if (part is MeshInstance3D shape)
            {
                if (part.Name == "signs") _signsOf[file] = shape.Mesh; // no text
                else levels[part.Name.ToString()[^1] - '0'] = shape.Mesh;
            }
        scene.Free();
        levels[4] ??= levels[3];
        for (int level = 3; level >= 0; level--) levels[level] ??= levels[level + 1];
        // A man is 20 points high from the usual height, and there are hundreds of them.
        if (_soldiers.Contains(file))
        {
            Mesh?[] whole = [.. levels];
            levels[3] = levels[4] = Coarser.Man((ArrayMesh)levels[3]!, 260);
            // Those that nobody needs any more go at once, for the same reason as in KeepOnly.
            foreach (Mesh? mesh in whole.Distinct()) if (!levels.Contains(mesh)) mesh?.Dispose();
        }
        return _levels[file] = levels!;
    }

    /// <summary>The shapes of one file are given back, because nobody shows them now.</summary>
    internal static void Forget(string file) { if (_signsOf.Remove(file, out Mesh? signs)) signs.Dispose(); if (_levels.Remove(file, out Mesh[]? old)) foreach (Mesh mesh in old.Distinct()) mesh.Dispose(); }

    /// <summary>The shapes of other units and buildings are given back: see Ahead.</summary>
    public static void KeepOnly(HashSet<string> models)
    {
        foreach (string file in _levels.Keys.Where(f => Cast.ModelIn(f) is { } model && !models.Contains(model)).ToArray())
        {
            // At once, and not when the collector finds them: the engine stumbles when the same file comes back in that moment.
            _levels.Remove(file, out Mesh[]? old);
            foreach (Mesh mesh in old!.Distinct()) mesh.Dispose();
        }
    }

    private Throng Add(Mesh mesh, Material paint, GeometryInstance3D.ShadowCastingSetting shadow) =>
        Throng.Under(this, mesh, paint, Landscape.Field(_land, new Vector3(-50, -20, -50), _wide ? new Vector3(900, 200, 700) : new Vector3(600, 120, 600)), shadow);

    /// <summary>Starts a new picture.</summary>
    /// <param name="seen">Below 1 the models are as coarse as if they were so much smaller on the screen.</param>
    public void Begin(Camera3D camera, float delta, float seen = 1)
    {
        foreach (Throng? group in _groups) group?.Begin();
        foreach (Throng? signs in _signs) signs?.Begin();
        foreach (Throng? shadow in _shadows) shadow?.Begin();
        BeginBeneath();
        BeginAbove();
        if (_close != Close) { _close = Close; for (int n = 0; n < _groups.Length; n++) if (n % Levels < 2) _groups[n]?.Casts(Close); }
        _edges.Look(camera);
        _eye = camera.GlobalPosition;
        _points = (Weigh.Lines > 0 ? Weigh.Lines : camera.GetWindow().Size.Y * camera.GetViewport().Scaling3DScale) / (2 * Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2)) * seen;
        _delta = delta;
        _clock += delta;
        _dress.Begin(_eye, _points, _clock);
        (_rode, _riding, _picture) = (_riding, 0, _picture + 1);
        float dt = _rode > Many ? delta * 2 : delta;
        (_soon, _slowly, _steers) = (1 - Mathf.Exp(-dt / 0.07f), 1 - Mathf.Exp(-dt / 0.42f), 1 - Mathf.Exp(-9 * dt));
    }

    private readonly byte[] _spent = new byte[Snapshot.Capacity];

    /// <summary>How many shots of a jet are gone: so many missiles are missing under its wings, until it has loaded again. It stays so for one that falls.</summary>
    public void Fired(int unit, UnitType type, int left) => _spent[unit] = (byte)(type.Jet && type.Ammo > 0 ? Math.Clamp(type.Ammo - left, 0, type.Ammo) : 0);

    internal int Gone(int unit) => _spent[unit];

    /// <summary>How many missiles hang under it, 0 when they are inside or it has none.</summary>
    internal static int StoresOf(UnitType type) => type.Jet && Find(type, out int m) && _stores.TryGetValue(Models[m].File, out Vector3[]? all) ? all.Length : 0;

    /// <summary>Where the missile hung that leaves now, or null when nothing hangs under this one.</summary>
    /// <param name="left">How many shots it has after this one.</param>
    public Vector3? StoreOf(int unit, UnitType type, int left) =>
        Dressing.Shows && type.Figures == 1 && Find(type, out int m) && _stores.TryGetValue(Models[m].File, out Vector3[]? all) ? _pose[unit] * (all[Math.Clamp(type.Ammo - left - 1, 0, all.Length - 1)] * Models[m].Scale) : null;

    /// <param name="player">Whose paint it wears.</param>
    /// <param name="aim">Direction the turret should point, in the world. Without a target it points ahead.</param>
    /// <param name="speed">0 at rest, 1 at full speed.</param>
    /// <param name="burnt">0 for a healthy unit, 1 for a wreck.</param>
    /// <param name="hurt">Of one that lives: 0 whole, 1 nearly gone.</param>
    /// <param name="figures">How many of a squad are left.</param>
    /// <param name="ground">For a squad: the height under each of its figures.</param>
    public void Draw(int unit, UnitType type, int team, int player, Vector3 place, Basis turn, float heading, float? aim, float speed, float burnt, int figures = 1, Func<float, float, float>? ground = null, float hurt = 0)
    {
        if (!Find(type, out int m)) return;
        Model model = Models[m];
        _whom = burnt > 0 ? -1 : unit;
        float since = (float)(_clock - _fired[unit]);
        if (since < 1) aim = _shotWay[unit]; // stay on the target for a moment, even if it is gone
        float wanted = aim is { } world ? Mathf.Wrap(world - heading, -Mathf.Pi, Mathf.Pi) : type.Mover == Mover.Ship ? LooksFor(unit, type, model) : _looks[unit];
        TurnTurret(unit, model, wanted, aim != null);
        Color colour = Paint.Of(team, player);
        if (model.Style != "")
        {
            DrawSquad(unit, m, type, place, heading, aim, speed > 0, burnt, figures, colour, ground);
            return;
        }
        bool rides = Weighs && (type.Mover is Mover.Tank or Mover.Hover) && !type.Chain && type.Figures == 1; // on springs: UnitModels.Weight.cs
        float larger = 1;
        if (type.Mover == Mover.Air && Weighs)
        {
            if (!type.Jet) turn *= Glances(unit, model, aim == null && speed < 0.05f && burnt == 0); // UnitModels.Watch.cs
            // As soldiers: what is small is drawn larger from the usual height, or it would be a speck.
            if (model.Long * (type.Figures > 1 ? 1 : 1.4f) < 7.5f) larger = 1 + (model.File == "fledgling" ? 0.75f : 0.35f) * Mathf.SmoothStep(110, 200, (place - _eye).Length());
        }
        Transform3D stands = _pose[unit] = rides ? Ride(unit, type, model, place, turn, heading, burnt) : new Transform3D(turn, place);
        float runs = Weighs ? 0.42f + 0.03f * model.Long : 0.5f, kick = since < runs ? Mathf.Sin(Mathf.Pi * Mathf.Pow(since / runs, Weighs ? 0.27f : 0.35f)) : 0; // back at once, and slowly forward again
        if (model.Lifts > 0) kick = _opened[unit] = Mathf.MoveToward(_opened[unit], aim != null || since < 1.2f ? 1 : 0, _delta * 2.5f);
        if (model.Strides) Stride(unit, model, place, heading);
        else _spin[unit] = (_spin[unit] + _delta * (model.SpinForward ? 9 + 16 * speed : model.Spin) * (1 - burnt) * Awake(unit)) % Mathf.Tau;
        if (!_edges.See(place, model.Long + 6)) return;
        (_who, _blows) = (unit, (1 - burnt) * (1 - _heft[unit].Asleep));

        _lists[unit] = hurt > 0.8f && burnt == 0 && type.Mover == Mover.Tank ? (unit % 2 == 0 ? 0.045f : -0.045f) : 0;
        if (hurt > 0 && burnt == 0) burnt = MarksOf(unit, hurt); // see the head of unit.gdshader
        if (_spent[unit] > 0 && type.Jet && _stores.ContainsKey(model.File)) colour.B += 2 * _spent[unit]; // what hung under its wings: see the head of unit.gdshader
        if (type.Chain) { PutChain(unit, m, place, turn, heading, colour, figures, speed, burnt); return; }
        if (type.Figures == 1)
        {
            var pose = new Color(_turret[unit], kick, model.Strides ? GaitOf(unit) : _spin[unit], burnt);
            if (burnt < 1 && SignAt(m, stands.Origin) is > 0.01f and var there) Mark(m, there, stands.Origin, heading, colour, unit * 0.618f % 1, 1);
            if (rides) (colour, pose) = Told(unit, colour, pose);
            else if (type.Mover == Mover.Air) (colour, pose) = Steered(unit, type, colour, pose);
            if (_tells && Lacks(unit, type) is > 0 and int gone) colour.B += 2 * 8192 * gone;
            Put(m, new Transform3D(stands.Basis * Basis.FromScale(Vector3.One * model.Scale * larger), stands.Origin), colour, pose);
            return;
        }
        for (int n = 0; n < Math.Min(figures, MostFigures); n++)
        {
            Vector3 flies = PlaceInSquad(unit, n, type.Figures, model.Apart, place, heading, ground);
            // Two with long wings fly beside each other, one a little behind, and never through each other.
            if (type.Figures == 2 && model.Long > 6) flies = place + new Basis(Vector3.Up, heading) * new Vector3(n == 0 ? 0.25f : -0.25f, 0, n == 0 ? 0.14f : -0.14f) * model.Long;
            // Drones in a swarm keep more air between them, and each one bobs a little by itself.
            flies = place + (flies - place) * 2.3f + Vector3.Up * 0.5f * Mathf.Sin((float)_clock * 1.7f + n * 2.1f + unit);
            Basis own = turn;
            if (Soaring.Flies && burnt < 1)
            {
                // Each has its own small way of staying there, and its own hurry.
                float t = (float)_clock * (0.85f + 0.13f * (n * 0.618f % 1)) + n * 2.7f + unit, wide = model.Long > 6 ? 0.45f : 0.95f;
                flies += new Vector3(Mathf.Sin(t * 1.15f) + 0.4f * Mathf.Sin(t * 2.7f), 0.35f * Mathf.Sin(t * 1.9f), Mathf.Cos(t * 0.93f) + 0.4f * Mathf.Sin(t * 2.3f + 1)) * wide;
                own = turn * new Basis(Vector3.Back, -0.26f * Mathf.Cos(t * 1.15f) * (model.Long > 6 ? 0.5f : 1)) * new Basis(Vector3.Right, -0.14f * Mathf.Sin(t * 0.93f));
            }
            (Color tint, Color parts) = type.Mover == Mover.Air ? Steered(unit, type, colour, new Color(0, 0, _spin[unit] + n, burnt)) : (colour, new Color(0, 0, _spin[unit] + n, burnt));
            Put(m, new Transform3D(own * Basis.FromScale(Vector3.One * model.Scale * larger), flies), tint, parts);
        }
    }

    /// <summary>How the marks of its hits lie: seven steps, and one of four ways. It lies between 1 and 2 where a wreck has 0 to 1.</summary>
    private static float MarksOf(int unit, float hurt) => 1 + (4 * Math.Clamp((int)Math.Ceiling(hurt * 7), 1, 7) + (unit * 7 + unit / 5) % 4) / 32f + 1 / 64f;

    /// <summary>Where one of a squad stands: a loose group around the middle, everybody at the same place all the time.</summary>
    private static Vector3 PlaceInSquad(int unit, int n, int of, float apart, Vector3 place, float heading, Func<float, float, float>? ground)
    {
        float angle = heading + n * Mathf.Tau / of + (of > 4 ? 0.18f : 0.5f) * Mathf.Sin(unit * 1.3f + n * 2.9f), far = of < 2 ? 0 : 1.35f + 0.3f * Mathf.Sin(unit * 3.1f + n * 1.7f) + (of > 4 ? 0.5f : 0);
        far *= apart;
        var at = new Vector3(place.X + Mathf.Sin(angle) * far, place.Y, place.Z + Mathf.Cos(angle) * far);
        if (ground != null) at.Y = ground(at.X, at.Z);
        return at;
    }

    private static bool[]? _dressed; // whether a model wears anything: see Dressing

    private void Put(int m, Transform3D where, Color colour, Color pose)
    {
        if (_paints[m] == null) Load(m);
        Model model = Models[m];
        if ((_dressed ??= [.. Models.Select(one => Dressing.Has(one.File))])[m]) Dress(model, where, colour, pose);
        Beneath(m, where, colour, pose);
        float size = model.Long * _points / (where.Origin - _eye).Length() * (Close ? Closer : Detail[Video.Get(Setting.UnitDetail)]);
        int level = 0;
        while (level < Levels - 1 && size < model.FinerAbove[level]) level++;
        if (level == 0 && model.Style != "" && !Nearest(size, model.FinerAbove[0])) level = 1;
        if (level == 0 && !Close && Video.Get(Setting.UnitDetail) < 2) level = 1;
        _groups[m * Levels + level]!.Put(where, colour, pose);
        if (level < 2) _signs[m]?.Put(where, colour, pose);
        Leaves(m, where.Origin);
        if (Close && level < 2) return; // it throws its own shadow
        // A coarse shape is enough for a shadow, except that the coarsest ship has no mast and no turret.
        int shade = m * 2 + (size < model.CoarseShadow ? 1 : 0);
        _shadows[shade]!.Put(where, colour, pose);
    }

    public void End()
    {
        _whom = -1;
        CountNearest();
        DrawDead();
        Dress();
        _dress.End();
        SendTells();
        foreach (Throng? signs in _signs) signs?.End();
        foreach (Throng? group in _groups) group?.End(); // some may be left out: see the constructor
        foreach (Throng? shadow in _shadows) shadow?.End();
        _above?.End();
        EndBeneath();
    }

    /// <summary>A squad is gone at once: under a tank, or by a large blast.</summary>
    public void Fall(int unit, UnitType type, int team, int player, Vector3 place, float heading, Func<float, float, float>? ground)
    {
        Draw(unit, type, team, player, place, new Basis(Vector3.Up, heading), heading, null, 0, 0, 0, ground);
        _figures[unit] = 0;
    }

    /// <summary>The gun kicks back. Returns the muzzle, where the shot starts.</summary>
    /// <param name="other">Some have two barrels: this picks the other one. In a squad another man fires.</param>
    public Vector3 Fire(int unit, UnitType type, Vector3 place, float heading, Vector3 target, bool other)
    {
        if (!Find(type, out int m)) return place + Vector3.Up * 2;
        Model model = Models[m];
        if (_pose[unit].Origin.DistanceTo(place) > 5) _pose[unit] = new Transform3D(new Basis(Vector3.Up, heading), place); // never drawn yet
        Transform3D pose = _pose[unit];
        Vector3 ring = pose * (model.Ring * model.Scale), end = model.Muzzle;
        if (other && !model.OneSide) end.X = -end.X;
        _fired[unit] = _clock;
        _launched[unit] = (byte)(_racks.TryGetValue(model.File, out int lie) ? other && lie > 1 ? 2 : 1 : 0);
        _shotWay[unit] = Mathf.Atan2(target.X - ring.X, target.Z - ring.Z);
        if (model.Style != "") return FireOfSquad(unit, model, type, place, heading, _shotWay[unit]);
        Recoils(unit, type, target);
        if (!model.Turns) return pose * (model.Ring * model.Scale + end);
        // A new target can be far to the side. Hurry the turret, so that the shot does not leave past the barrel.
        float looks = Mathf.RotateToward(_turret[unit], _turret[unit] + Mathf.AngleDifference(_turret[unit], _shotWay[unit] - heading), Weighs ? Mathf.Pi : 0.9f);
        if (Weighs) _hurries[unit] = _clock + 0.16; else _turret[unit] = looks; // it is there in a tenth of a second
        return pose * (model.Ring * model.Scale + new Basis(Vector3.Up, looks) * end);
    }

    // ---- For Breakage ----

    /// <summary>The model of a type, for whoever cuts it into pieces.</summary>
    public (Mesh[] Levels, ShaderMaterial Paint) SkinOf(UnitType type)
    {
        int m = ModelOf(type);
        Load(m);
        return (_skins[m], _paints[m]);
    }

    /// <summary>Where a unit was when it was drawn last, with its size, and what its moving parts did.</summary>
    public (Transform3D Where, Color Moves) LastOf(int unit, UnitType type) =>
        (new Transform3D(_pose[unit].Basis * Basis.FromScale(Vector3.One * Models[ModelOf(type)].Scale), _pose[unit].Origin), new Color(_turret[unit], Models[ModelOf(type)].Lifts > 0 ? _opened[unit] : 0, _spin[unit], 0));

    /// <summary>Where a point of a moving part is, as unit.gdshader puts it. Rotors turn around their middle, so they stay.</summary>
    public static Vector3 Moved(UnitType type, Color moves, int part, Vector3 at)
    {
        if (part is not (1 or 2) || !Find(type, out int m)) return at;
        if (part == 2) at.Y += Models[m].Lifts * moves.G;
        return Models[m].Ring + new Basis(Vector3.Up, moves.R) * (at - Models[m].Ring);
    }

    /// <summary>The way back of a place on the turret.</summary>
    public static Transform3D Unturned(UnitType type, Color moves)
    {
        Vector3 ring = Find(type, out int m) ? Models[m].Ring : default;
        var turn = new Basis(Vector3.Up, -moves.R);
        return new Transform3D(turn, ring - turn * ring);
    }

    /// <summary>A place on a unit as it was last drawn.</summary>
    public Vector3 PlaceOn(int unit, Vector3 spot) => _pose[unit] * spot;
    /// <summary>How it was turned then, without its size.</summary>
    public Basis TurnOf(int unit) => _pose[unit].Basis.Orthonormalized();

    /// <summary>The middle of the tip of its gun or arm, wherever the turret looks now.</summary>
    public Vector3 TipOf(int unit, UnitType type) => Find(type, out int m) && Models[m] is var model
        ? _pose[unit] * (model.Ring * model.Scale + new Basis(Vector3.Up, _turret[unit]) * (model.Muzzle with { X = 0 })) : _pose[unit].Origin + Vector3.Up * 2;

    /// <summary>The backs of a squad: where those who fly for a moment have their packs.</summary>
    public IEnumerable<Vector3> BacksOf(int unit, UnitType type, int figures)
    {
        if (!Find(type, out int m)) yield break;
        if (Models[m].Style != "") { foreach (Transform3D chest in ChestsOf(unit, type, m, figures)) yield return chest * (new Vector3(0, 1.05f, -0.35f) * Models[m].Scale); yield break; }
    }
}
