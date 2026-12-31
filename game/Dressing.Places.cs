using Godot;

namespace TidebreakWars.Game;

// Who stands where. The places are in m of the model: x > 0 is port, z goes ahead. tools/deck_places.py NAME prints how high each deck is.
public sealed partial class Dressing
{
    private static readonly Dictionary<string, Outfit> Outfits = new()
    {
        ["pike"] = new([new(Duty.Looks, 0, 6.40f, 1.35f), new(Duty.Stands, 0.45f, 6.24f, -1.0f, 2.6f), new(Duty.Serves, 0.52f, 3.92f, 4.6f, 0.2f)], Kind: CrewKind.Matros, Lamps: [new(0, 9.05f, -0.86f, Glow.White, 2, 0.45f)]),
        ["moray"] = new([new(Duty.Looks, 0, 6.42f, 3.6f), new(Duty.Stands, 0.05f, 6.42f, -0.1f, 3.0f)], Lamps: [new(0, 7.85f, 1.05f, Glow.White, 2, 0.45f)]),
        // Ships, aircraft and guns.
        ["lamplighter"] = new([new(Duty.Walks, 3, 2.55f, -4.6f, 0, 0, 3, 1.6f), new(Duty.Walks, -3, 2.62f, -1, 0, 0, -3, 3.2f), new(Duty.Stands, 1.6f, 2.48f, -8, 2.8f), new(Duty.Scrubs, -2.9f, 2.50f, -7, 1.2f), new(Duty.Looks, 2.85f, 4.68f, 1.2f, 0.7f), new(Duty.Looks, -0.6f, 3.52f, 10, -0.2f)], Lamps: [new(0, 12.8f, -0.83f, Glow.White, 2, 0.55f)]),
        ["coxswain"] = new([new(Duty.Looks, 0.5f, 4.62f, 1, 0.2f), new(Duty.Stands, -0.6f, 2, -2.6f, 2.9f), new(Duty.Scrubs, 0.4f, 2, -4.3f, 1.8f), new(Duty.Serves, 0, 2.85f, 2.25f, 0, 1)], Lamps: [new(0, 7.85f, -1.3f, Glow.White, 2, 0.55f)]),
        ["dovecote"] = new([new(Duty.Walks, 2, 3.12f, -8.4f, 0, 0, -2, -8.4f), new(Duty.Stands, 1.4f, 3.12f, -11.4f, 0.4f), new(Duty.Scrubs, -1.3f, 3.12f, -12.2f, 2.2f), new(Duty.Looks, 0.7f, 4, 10.9f, 0.2f), new(Duty.Looks, 1.4f, 6.42f, 6, 0.3f), new(Duty.Walks, -3.5f, 3.2f, 5, 0, 0, -3.5f, 1.2f)], Lamps: [new(0, 10.5f, 4.1f, Glow.White, 2, 0.55f)]),
        ["splinter"] = new([new(Duty.Looks, 0, 3.82f, 0.4f), new(Duty.Stands, 0.4f, 2.62f, -5.8f, 2.7f), new(Duty.Stands, -2, 2.2f, -0.6f, -1.4f)], Lamps: [new(0.62f, 5.4f, -0.99f, Glow.White, 2, 0.55f)], Kind: CrewKind.Matros),
        ["bristler"] = new([new(Duty.Walks, 2.6f, 2.6f, -3.4f, 0, 0, 2.6f, -8.6f), new(Duty.Stands, -1, 2.6f, -9.6f, -2.8f), new(Duty.Looks, 0.7f, 3.6f, 8.1f, 0.2f), new(Duty.Looks, 1.3f, 5.32f, -4.6f, 0.6f), new(Duty.Scrubs, -2.5f, 2.62f, -7, -1)], Lamps: [new(0, 9, -5.6f, Glow.White, 2, 0.55f)], Kind: CrewKind.Matros),
        ["groundswell"] = new([new(Duty.Walks, 3.6f, 2.95f, -1, 0, 0, 3.6f, -10.6f), new(Duty.Walks, -3.6f, 2.95f, -9.4f, 0, 0, -3.6f, -0.6f), new(Duty.Looks, 0.8f, 3.52f, 11.6f, 0.2f), new(Duty.Scrubs, 1.8f, 3, -13.2f, 1.6f), new(Duty.Looks, 1.5f, 9.22f, -2.9f, 0.5f), new(Duty.Looks, -1.5f, 9.22f, -2.9f, -0.5f), new(Duty.Stands, -0.6f, 3, -0.8f, 3), new(Duty.Stands, -1.6f, 3.05f, -14.4f, -2.6f)], Lamps: [new(0, 13.3f, -6.2f, Glow.White, 2, 0.55f)], Kind: CrewKind.Matros),
        ["drawbridge"] = new([new(Duty.Walks, 1.2f, 2.32f, 4.6f, 0, 0, 1.2f, -4.6f), new(Duty.Stands, -2, 2.32f, -3.8f, 0.8f), new(Duty.Scrubs, -0.8f, 2.32f, 1.6f, 2), new(Duty.Looks, 1.4f, 6.02f, -6.5f, 0.3f)], Lamps: [new(1.55f, 9.4f, -8.2f, Glow.White, 2, 0.55f)]),
        ["oxcart"] = new([new(Duty.Walks, -1.4f, 2.22f, 6.6f, 0, 0, -1.4f, -5.2f), new(Duty.Stands, 2, 2.22f, -5, -0.6f), new(Duty.Looks, 0.6f, 7.02f, -7.2f, 0.3f), new(Duty.Looks, 3.95f, 4.82f, 3, 1.4f), new(Duty.Scrubs, 1.4f, 2.22f, 2.4f, 2.4f)], Lamps: [new(0, 10.5f, -9.7f, Glow.White, 2, 0.55f)], Kind: CrewKind.Matros),
        ["beeline"] = new([new(Duty.Walks, 3, 2.82f, -6.2f, 0, 0, 3, -10.6f), new(Duty.Stands, -3, 2.82f, -9.4f, -1.4f), new(Duty.Looks, -2.95f, 2.92f, 4.4f, -0.5f), new(Duty.Looks, 2.95f, 2.92f, 4.6f, 0.5f)], Lamps: [new(0, 8, -13.1f, Glow.White, 2, 0.55f)]),
        ["ricochet"] = new([new(Duty.Stands, -1, 2.92f, 1.4f, -0.4f), new(Duty.Looks, 0.7f, 2.92f, 1.5f, 0.2f)], Lamps: [new(0.31f, 5.9f, -6.25f, Glow.White, 2, 0.55f)]),
        ["seawall"] = new([new(Duty.Walks, 1.8f, 2.82f, -11.2f, 0, 0, -1.8f, -11.2f), new(Duty.Looks, 1.3f, 3.42f, 12.1f, 0.3f), new(Duty.Stands, 1.8f, 2.92f, 5, 0.6f), new(Duty.Walks, -1.9f, 2.85f, 4.8f, 0, 0, -1.9f, 1.8f), new(Duty.Looks, 0.9f, 6.72f, -7, 0.2f)], Lamps: [new(0, 10.2f, -9, Glow.White, 2, 0.55f)]),
        ["saltkeep"] = new([new(Duty.Walks, 3, 4.82f, 4.6f, 0, 0, 3, -4.6f), new(Duty.Walks, -3, 4.82f, -4.6f, 0, 0, -3, 4.6f), new(Duty.Looks, 0, 4.82f, 7.4f), new(Duty.Scrubs, 1.6f, 2.72f, -9.2f, 1), new(Duty.Stands, -2.4f, 2.72f, -9, -2)], Lamps: [new(1.75f, 9.35f, -7.6f, Glow.White, 2, 0.55f)]),
        ["hearthlight"] = new([new(Duty.Walks, -1.5f, 2.62f, -8.9f, 0, 0, -1.5f, -11.6f), new(Duty.Stands, 1.5f, 2.62f, -9.6f, 2), new(Duty.Looks, 1.2f, 3.55f, 9.2f, 0.3f), new(Duty.Looks, 0, 5.82f, 5.2f), new(Duty.Scrubs, -1.2f, 3.42f, 8.2f, -1.4f)], Lamps: [new(0, 9.6f, 3.2f, Glow.White, 2, 0.55f)]),
        ["black-ice"] = new([new(Duty.Walks, 3.8f, 3.05f, 5, 0, 0, 3.8f, -2), new(Duty.Looks, 0.9f, 3.84f, 12.2f, 0.2f), new(Duty.Stands, -3.8f, 2.95f, -5, -1.5f), new(Duty.Looks, 1, 6.32f, -7, 0.3f)], Lamps: [new(0, 10.1f, -8.1f, Glow.White, 2, 0.55f)], Kind: CrewKind.Matros),
        ["ninelink"] = new([new(Duty.Looks, 0.6f, 3.42f, 6, 0.2f), new(Duty.Stands, 1.9f, 2.72f, 6.6f, 1.2f)], Lamps: [new(1.75f, 6.1f, 6.2f, Glow.White, 2, 0.55f)], Kind: CrewKind.Matros),
        ["ninelink-part"] = new([new(Duty.Stands, 1.8f, 2.72f, -2, 1.4f)], Kind: CrewKind.Matros),
        ["noonday"] = new([new(Duty.Looks, 1, 3.32f, 8.6f, 0.3f), new(Duty.Looks, -1, 3.32f, 8.6f, -0.3f), new(Duty.Stands, 2.6f, 2.72f, -4.6f, 1.4f), new(Duty.Walks, -2.7f, 2.75f, 1.8f, 0, 0, -2.7f, -0.4f), new(Duty.Stands, 0.6f, 5.82f, -7, 0.2f)], Kind: CrewKind.Matros),
        ["night-net"] = new([new(Duty.Stands, 0, 2.52f, -4.6f, 2.8f), new(Duty.Looks, 0.5f, 2.82f, 6, 0.2f)], Lamps: [new(2.94f, 5.36f, -4.26f, Glow.White, 2, 0.55f)], Kind: CrewKind.Matros),
        ["lenj"] = new([new(Duty.Walks, 1.9f, 2.92f, 2, 0, 0, 1.9f, -3), new(Duty.Looks, 0.8f, 3.72f, 8.4f, 0.3f), new(Duty.Looks, 1.4f, 6.12f, -9.6f, 2.6f), new(Duty.Stands, 1.6f, 6.12f, -6.6f, 0.6f), new(Duty.Scrubs, -1.4f, 3.22f, 5, -0.6f)], Kind: CrewKind.Matros),
        ["lenj-boat"] = new([new(Duty.Stands, 0.35f, 1.62f, -1.75f, 0.2f), new(Duty.Serves, -0.3f, 1.7f, -0.95f)], Kind: CrewKind.Matros),
        ["hammerhead"] = new(Blurs: [new(0, 1.84f, -0.2f, 4.71f, 5)], Lamps: [new(3.32f, 0.1f, 3, Glow.Red, 1, 0.5f), new(-3.32f, 0.1f, 3, Glow.Green, 1, 0.5f), new(0, 2.62f, -6.4f, Glow.White, 2, 0.6f)]),
        ["boar"] = new(Blurs: [new(0, 2.09f, -0.6f, 4.3f, 3), new(0, 2.84f, -0.6f, 4.3f, 3)], Lamps: [new(3.8f, -0.05f, -0.2f, Glow.Red, 1, 0.5f), new(-3.8f, -0.05f, -0.2f, Glow.Green, 1, 0.5f), new(1.8f, 2.1f, -5.8f, Glow.White, 2, 0.6f)]),
        ["gull"] = new(Blurs: [new(0.8f, 0.13f, -0.7f, 0.28f, 2), new(0.8f, 0.13f, 0.7f, 0.28f, 2), new(-0.8f, 0.13f, -0.7f, 0.28f, 2), new(-0.8f, 0.13f, 0.7f, 0.28f, 2)], Lamps: [new(0, 0.1f, 1, Glow.Side, 0, 0.22f), new(0, 0.66f, -0.85f, Glow.White, 2, 0.25f)]),
        ["shrike"] = new(Blurs: [new(-1.06f, 0.33f, -0.7f, 0.43f, 3), new(-1.06f, 0.33f, 0.66f, 0.43f, 3), new(1.06f, 0.33f, -0.7f, 0.43f, 3), new(1.06f, 0.33f, 0.66f, 0.43f, 3)], Lamps: [new(0, 0.3f, -1.45f, Glow.White, 2, 0.25f), new(1.55f, 0.24f, 0.7f, Glow.Red, 1, 0.2f), new(-1.55f, 0.24f, 0.7f, Glow.Green, 1, 0.2f)]),
        ["hush"] = new(Blurs: [new(2.35f, 0.95f, 0.1f, 1.12f, 4), new(-2.35f, 0.95f, 0.1f, 1.12f, 4)], Lamps: [new(3.7f, 0.94f, 0.25f, Glow.Red, 1, 0.35f), new(-3.7f, 0.94f, 0.25f, Glow.Green, 1, 0.35f), new(1.26f, 1.95f, -3.84f, Glow.White, 2, 0.42f)]),
        ["hornets"] = new(Blurs: [new(0, 0.24f, -1.12f, 0.5f, 3, true)], Lamps: [new(0, 0.3f, -1, Glow.Side, 0, 0.3f)]),
        ["zeppelin"] = new(Blurs: [new(6.7f, -2.6f, 6.85f, 2.06f, 3, true), new(6.7f, -2.6f, -9.75f, 2.06f, 3, true), new(-6.7f, -2.6f, 6.85f, 2.06f, 3, true), new(-6.7f, -2.6f, -9.75f, 2.06f, 3, true)], Lamps: [new(8.7f, 3.1f, -19, Glow.Red, 1, 0.9f), new(-8.7f, 3.1f, -19, Glow.Green, 1, 0.9f), new(0.2f, 11.8f, -20, Glow.White, 2, 1.08f), new(0, -9.6f, 2, Glow.Amber, 0, 0.8f)]),
        ["storm-glider"] = new(Blurs: [new(2, 0.42f, -0.6f, 1.02f, 5), new(-2, 0.42f, -0.6f, 1.02f, 5)], Lamps: [new(5.3f, 0.8f, -2.7f, Glow.Red, 1, 0.5f), new(-5.3f, 0.8f, -2.7f, Glow.Green, 1, 0.5f), new(0, 2.3f, -0.7f, Glow.White, 2, 0.6f)]),
        ["sky-carrier"] = new([new(Duty.Stands, -3.2f, 1.06f, 0.8f, 1.2f), new(Duty.Walks, 3.6f, 1.06f, 6.6f, 0, 0, 3.6f, -6.6f), new(Duty.Looks, -4.4f, 3.36f, -0.6f, 0.4f), new(Duty.Stands, 2.7f, 1.06f, -8.2f, 0.4f)], Blurs: [new(6, 0.6f, -6.6f, 1.56f, 5), new(-6, 0.6f, -6.6f, 1.56f, 5), new(6.35f, 0.6f, 0, 1.56f, 5), new(-6.35f, 0.6f, 0, 1.56f, 5), new(6, 0.6f, 6.4f, 1.56f, 5), new(-6, 0.6f, 6.4f, 1.56f, 5)], Lamps: [new(8.4f, 0.5f, 0.3f, Glow.Red, 1, 0.7f), new(-8.4f, 0.5f, 0.3f, Glow.Green, 1, 0.7f), new(-4.43f, 6.4f, -2.15f, Glow.White, 2, 0.84f), new(-2.6f, 1.12f, 9, Glow.Amber, 0, 0.28f), new(3.6f, 1.12f, 9, Glow.Amber, 0, 0.28f), new(-2.6f, 1.12f, 5.5f, Glow.Amber, 0, 0.28f), new(3.6f, 1.12f, 5.5f, Glow.Amber, 0, 0.28f), new(-2.6f, 1.12f, 2, Glow.Amber, 0, 0.28f), new(3.6f, 1.12f, 2, Glow.Amber, 0, 0.28f), new(-2.6f, 1.12f, -1.5f, Glow.Amber, 0, 0.28f), new(3.6f, 1.12f, -1.5f, Glow.Amber, 0, 0.28f), new(-2.6f, 1.12f, -5, Glow.Amber, 0, 0.28f), new(3.6f, 1.12f, -5, Glow.Amber, 0, 0.28f), new(-2.6f, 1.12f, -8.4f, Glow.Amber, 0, 0.28f), new(3.6f, 1.12f, -8.4f, Glow.Amber, 0, 0.28f)]),
        ["cloudbreaker"] = new(Blurs: [new(3, 1.3f, 3.75f, 1.48f, 4, true), new(-3, 1.3f, 3.75f, 1.48f, 4, true), new(6, 1.3f, 3.75f, 1.48f, 4, true), new(-6, 1.3f, 3.75f, 1.48f, 4, true)], Lamps: [new(9.7f, 1.57f, 1, Glow.Red, 1, 0.7f), new(-9.7f, 1.57f, 1, Glow.Green, 1, 0.7f), new(3.08f, 3.2f, -8.2f, Glow.White, 2, 0.84f)]),
        ["lammergeier"] = new(Blurs: [new(4.35f, 1.96f, 0.05f, 2.77f, 4), new(-4.35f, 1.96f, 0.05f, 2.77f, 4)], Lamps: [new(5.2f, 1.1f, -1.4f, Glow.Red, 1, 0.5f), new(-5.2f, 1.1f, -1.4f, Glow.Green, 1, 0.5f), new(0.28f, 0.75f, -5.2f, Glow.White, 2, 0.6f)]),
        ["stork"] = new(Blurs: [new(0, 2, 0, 3.9f, 3)], Lamps: [new(4.6f, 1.07f, 0.9f, Glow.Red, 1, 0.5f), new(-4.6f, 1.07f, 0.9f, Glow.Green, 1, 0.5f), new(0.18f, 0.9f, -3.8f, Glow.White, 2, 0.6f)]),
        ["haversack"] = new(Blurs: [new(0, 2.2f, 4.55f, 5.1f, 3), new(0, 3.4f, -5.4f, 5.1f, 3)], Lamps: [new(2.6f, 0, 2.7f, Glow.Red, 1, 0.5f), new(-2.6f, 0, 2.7f, Glow.Green, 1, 0.5f), new(0, 0.9f, -7.1f, Glow.White, 2, 0.6f)]),
        ["humpback"] = new(Blurs: [new(0, 3.6f, -0.2f, 7.6f, 6)], Lamps: [new(5.2f, -1.15f, 0, Glow.Red, 1, 0.6f), new(-5.2f, -1.15f, 0, Glow.Green, 1, 0.6f), new(-0.38f, 3.95f, -8.4f, Glow.White, 2, 0.72f)]),
        ["solar-ibis"] = new(Blurs: [new(3, 0.62f, 2.1f, 0.96f, 2, true), new(-3, 0.62f, 2.1f, 0.96f, 2, true), new(6.6f, 0.76f, 2.1f, 0.96f, 2, true), new(-6.6f, 0.76f, 2.1f, 0.96f, 2, true)], Lamps: [new(11.5f, 1.45f, -0.9f, Glow.Red, 1, 0.5f), new(-11.5f, 1.45f, -0.9f, Glow.Green, 1, 0.5f), new(0.89f, 0.5f, -5.8f, Glow.White, 2, 0.6f)]),
        ["night-crane"] = new(Blurs: [new(0, 0, 3.02f, 1.36f, 2, true)], Lamps: [new(5, 1.64f, 0.9f, Glow.Red, 1, 0.35f), new(-5, 1.64f, 0.9f, Glow.Green, 1, 0.35f), new(0, 1.15f, -4.6f, Glow.White, 2, 0.42f)]),
        ["kestrel"] = new(Lamps: [new(5.4f, 0.26f, -2.47f, Glow.Red, 1, 0.5f), new(-5.4f, 0.26f, -2.47f, Glow.Green, 1, 0.5f), new(0.93f, 0.25f, -4.85f, Glow.White, 2, 0.6f)]),
        ["nightjar"] = new(Lamps: [new(8.5f, 0.05f, -3.3f, Glow.Red, 1, 0.5f), new(-8.5f, 0.05f, -3.3f, Glow.Green, 1, 0.5f), new(1.96f, 1.8f, -2.6f, Glow.White, 2, 0.6f)]),
        ["ghost"] = new(Lamps: [new(12, 0.08f, -5.2f, Glow.Red, 1, 0.5f), new(-12, 0.08f, -5.2f, Glow.Green, 1, 0.5f), new(0.22f, 1.45f, 2.7f, Glow.White, 2, 0.6f)]),
        ["comet"] = new(Lamps: [new(4, -0.35f, -1.48f, Glow.Red, 1, 0.5f), new(-4, -0.35f, -1.48f, Glow.Green, 1, 0.5f), new(0.06f, 3.8f, -4.9f, Glow.White, 2, 0.6f)]),
        ["arrow"] = new(Lamps: [new(4.1f, 0.03f, -6.65f, Glow.Red, 1, 0.5f), new(-4.1f, 0.03f, -6.65f, Glow.Green, 1, 0.5f), new(1, 2, -7, Glow.White, 2, 0.6f)]),
        ["swallow"] = new(Lamps: [new(6.1f, 0.1f, -2.23f, Glow.Red, 1, 0.5f), new(-6.1f, 0.1f, -2.23f, Glow.Green, 1, 0.5f), new(1.8f, 0.42f, -6.7f, Glow.White, 2, 0.6f)]),
        ["blizzard"] = new(Lamps: [new(7.5f, 0.7f, -0.95f, Glow.Red, 1, 0.5f), new(-7.5f, 0.7f, -0.95f, Glow.Green, 1, 0.5f), new(0, 3.1f, -6.9f, Glow.White, 2, 0.6f)]),
        ["wren"] = new(Lamps: [new(1.57f, 0.08f, 0.3f, Glow.Red, 1, 0.35f), new(-1.57f, 0.08f, 0.3f, Glow.Green, 1, 0.35f), new(0.45f, 0.98f, -1.68f, Glow.White, 2, 0.42f)]),
        ["night-owl"] = new(Lamps: [new(7, 0.5f, 1.4f, Glow.Red, 1, 0.5f), new(-7, 0.5f, 1.4f, Glow.Green, 1, 0.5f), new(0.23f, 0.2f, -3.6f, Glow.White, 2, 0.6f)]),
        ["snare"] = new(Lamps: [new(0, 3.32f, 0, Glow.Green, 1, 0.8f)], Gems: [new("float", 0.00f, 1.42f, 3.35f, 0.35f, 0, 1, 0, 0.0f), new("float", 2.51f, 1.42f, 2.51f, 0.35f, 0, 1, 0, 0.7f), new("float", 3.25f, 1.42f, 0.00f, 0.35f, 0, 1, 0, 1.4f), new("float", 2.44f, 1.42f, -2.44f, 0.35f, 0, 1, 0, 2.1f), new("float", 0.00f, 1.42f, -3.30f, 0.35f, 0, 1, 0, 2.8f), new("float", -2.55f, 1.42f, -2.55f, 0.35f, 0, 1, 0, 3.5f), new("float", -3.20f, 1.42f, 0f, 0.35f, 0, 1, 0, 4.2f), new("float", -2.47f, 1.42f, 2.47f, 0.35f, 0, 1, 0, 4.9f)]),
        ["shield-dome"] = new([new(Duty.Stands, 1.8f, 0.42f, 1.6f, 2.4f), new(Duty.Serves, -0.9f, 0.42f, -2.2f, 0.4f)], Lamps: [new(3.1f, 0.6f, 0, Glow.Side, 0, 0.4f), new(-3.1f, 0.6f, 0, Glow.Side, 0, 0.4f), new(0, 0.6f, 3.1f, Glow.Side, 0, 0.4f), new(0, 0.6f, -3.1f, Glow.Side, 0, 0.4f)]),
        ["fire-gate"] = new([new(Duty.Looks, 3, 2.14f, 0, 0.5f), new(Duty.Stands, -3, 2.14f, 0, -0.6f)], Lamps: [new(3.2f, 3.7f, 1.2f, Glow.Amber, 0, 0.45f), new(-3.2f, 3.7f, 1.2f, Glow.Amber, 0, 0.45f)], Kind: CrewKind.Kanonier),
        ["windmill-coil"] = new([new(Duty.Stands, 1.6f, 0.32f, 2.9f, 0.4f), new(Duty.Walks, -3, 0.32f, 1.6f, 0, 0, -3, -1.6f)], Lamps: [new(0, 14, 0, Glow.Red, 1, 0.5f)], Kind: CrewKind.Old),
        ["dragon-kite"] = new(Lamps: [new(2.7f, 0.7f, -2, Glow.Amber, 0, 0.5f), new(-2.7f, 0.7f, -2, Glow.Amber, 0, 0.5f)]),
        ["concord-sentinel"] = new([new(Duty.Stands, 1.95f, 2.38f, -1.15f, 0.8f, 1), new(Duty.Looks, -1.95f, 2.38f, -1.15f, -0.5f, 1)], Lamps: [new(0f, 5.3f, 0f, Glow.White, 2, 0.5f, 1), new(2f, 2.5f, 1.6f, Glow.Side, 0, 0.4f), new(-2f, 2.5f, 1.6f, Glow.Side, 0, 0.4f)]),
        ["concord-skyguard"] = new([new(Duty.Serves, -0.75f, 2.02f, -2.05f, 0.1f), new(Duty.Looks, 0.95f, 2.02f, -2.05f, 0.8f)], Lamps: [new(1.6f, 2.2f, 1.6f, Glow.Side, 0, 0.4f), new(-1.6f, 2.2f, 1.6f, Glow.Side, 0, 0.4f)], Kind: CrewKind.Gunner),
        ["ironward-pillbox"] = new([new(Duty.Stands, 2.35f, 2.60f, -1.9f, 0.5f, 1), new(Duty.Looks, -2.45f, 2.60f, -1.75f, -0.4f, 1)], Lamps: [new(1f, 4.5f, 0f, Glow.Red, 1, 0.45f, 1), new(3.4f, 2.75f, 0f, Glow.Amber, 0, 0.4f), new(-3.4f, 2.75f, 0f, Glow.Amber, 0, 0.4f)], Kind: CrewKind.Kanonier),
        ["ironward-flak"] = new([new(Duty.Serves, 1.75f, 7.32f, -0.7f, -0.5f, 1), new(Duty.Stands, -1.85f, 7.32f, 0.3f, 0.3f, 1), new(Duty.Serves, 0.2f, 7.32f, -2, 0.1f, 1)], Lamps: [new(2.6f, 8.2f, 2f, Glow.Amber, 0, 0.4f), new(-2.6f, 8.2f, 2f, Glow.Amber, 0, 0.4f), new(0f, 8.3f, -2.9f, Glow.Red, 1, 0.45f)], Kind: CrewKind.Kanonier),
        ["crystal-spire"] = new([new(Duty.Stands, 2.2f, 1.55f, 1.9f, 0.6f)], Gems: [new("salt", -0.62f, 1.75f, -0.18f, 1.2f, 0, 1.02f, 0.2f, 1.3f)], Kind: CrewKind.Gunner),
        ["lens-tower"] = new([new(Duty.Looks, 1.75f, 6.82f, -1.05f, 1.2f), new(Duty.Stands, -1.2f, 6.82f, -1.65f, 3)], Gems: [new("lens", 0, 9.3f, 0.15f, 1.2f, 1, 1.06f, -0.55f)], Lamps: [new(1.9f, 6.3f, 1.9f, Glow.Side, 0, 0.5f), new(-1.9f, 6.3f, 1.9f, Glow.Side, 0, 0.5f), new(1.9f, 6.3f, -1.9f, Glow.Side, 0, 0.5f), new(-1.9f, 6.3f, -1.9f, Glow.Side, 0, 0.5f)]),
        ["harpoon-pier"] = new([new(Duty.Serves, 1.75f, 1.72f, -1.9f, -0.3f, 1), new(Duty.Walks, 2.4f, 1.62f, -3.3f, 0, 0, -2.4f, -3.3f), new(Duty.Looks, 1.8f, 1.62f, 4.1f, 0.4f), new(Duty.Scrubs, -3.6f, 1.62f, 1.2f, -1.2f)], Lamps: [new(4.1f, 2.5f, 3.6f, Glow.Green, 0, 0.45f), new(-4.1f, 2.5f, 3.6f, Glow.Red, 0, 0.45f), new(0f, 3.8f, -3f, Glow.White, 2, 0.45f, 1)]),
        ["siege-mortar"] = new([new(Duty.Walks, 4.1f, 1.52f, -1.7f, 0, 0, 4.1f, 1.7f), new(Duty.Stands, -4.1f, 1.52f, -1.6f, 1.2f), new(Duty.Serves, 0, 0.92f, -3, 0, 1)], Kind: CrewKind.Kanonier),
        ["vanishing-gun"] = new([new(Duty.Walks, -4, 0.92f, 1.6f, 0, 0, -4, -1.6f), new(Duty.Stands, 0.3f, 0.92f, -3.9f, 0.2f), new(Duty.Looks, 3.9f, 0.92f, -1, 0.6f)], Lamps: [new(4.3f, 1.5f, 1.8f, Glow.Amber, 0, 0.5f), new(-4.3f, 1.5f, 1.8f, Glow.Amber, 0, 0.5f), new(4.3f, 1.5f, -1.8f, Glow.Amber, 0, 0.5f), new(-4.3f, 1.5f, -1.8f, Glow.Amber, 0, 0.5f)], Kind: CrewKind.Gunner),
        ["iron-watch"] = new([new(Duty.Looks, 0.2f, 2.12f, 3, 0.1f), new(Duty.Stands, -0.4f, 2.12f, -3, 3)], Lamps: [new(0f, 8.1f, 0f, Glow.White, 2, 0.5f, 1), new(2.9f, 4.5f, 1f, Glow.Red, 0, 0.35f, 1), new(-2.9f, 4.5f, 1f, Glow.Green, 0, 0.35f, 1)], Kind: CrewKind.Gunner),
        ["storm-coil"] = new([new(Duty.Stands, 0.2f, 3.72f, 3, 0.2f)], Kind: CrewKind.Matros),
        ["pulse-array"] = new([new(Duty.Stands, 0.9f, 0.52f, -3, 2.8f), new(Duty.Looks, -0.8f, 0.52f, 3, -0.2f)], Lamps: [new(2.4f, 7.7f, 1f, Glow.Side, 0, 0.7f, 1), new(-2.4f, 7.7f, 1f, Glow.Side, 0, 0.7f, 1), new(0f, 8.0f, 1f, Glow.White, 2, 0.5f, 1), new(2f, 0.95f, -3f, Glow.Amber, 0, 0.4f), new(-2f, 0.95f, -3f, Glow.Amber, 0, 0.4f)], Kind: CrewKind.Gunner),
        ["winter-tower"] = new([new(Duty.Looks, 0.3f, 6.92f, 3, 0.2f), new(Duty.Stands, -0.4f, 6.92f, -3, 2.9f)], Lamps: [new(0f, 11.3f, 0f, Glow.Red, 1, 0.55f, 1), new(2.7f, 7.3f, 0f, Glow.Side, 0, 0.5f), new(-2.7f, 7.3f, 0f, Glow.Side, 0, 0.5f)], Kind: CrewKind.Matros),
        ["firework-battery"] = new([new(Duty.Stands, -3, 0.92f, 0.8f, 1.2f), new(Duty.Stands, 1.6f, 1.02f, 2.8f, 2.8f)], Kind: CrewKind.Kanonier),
        ["pharos"] = new([new(Duty.Looks, 2.5f, 7.72f, 2.6f, 0.8f), new(Duty.Walks, -3, 7.72f, 1.6f, 0, 0, -3, -1.6f), new(Duty.Stands, 2.4f, 1.22f, 4, 0.3f)], Kind: CrewKind.Old),
        ["tunnel-gun"] = new([new(Duty.Looks, 3, 1.62f, -3.9f, 2.6f)], Kind: CrewKind.Kanonier),
        ["falcon-loft"] = new([new(Duty.Stands, 0.9f, 7.42f, 3, 0.3f)], Kind: CrewKind.Old),
        ["lightkeeper"] = new([new(Duty.Serves, 0, 2.12f, -3, 0, 1)], Kind: CrewKind.Gunner),
        // Glass and guns.
        ["refractor"] = new([new(Duty.Stands, 1.15f, 1.5f, -3.2f, 2.4f)], Gems: [new("prism", 0, 2.84f, -1.1f, 1, 1)]),
        ["fort-gun"] = new([new(Duty.Serves, 0.62f, 1.30f, -2.02f, -0.1f, 1), new(Duty.Looks, -1.85f, 1.30f, 1.05f, -0.3f, 1), new(Duty.Stands, 1.78f, 1.30f, 0.35f, 0.8f, 1)], Kind: CrewKind.Old),
    };

    /// <summary>How each piece of glass is cut.</summary>
    internal static readonly Dictionary<string, Cut> Cuts = new()
    {
        ["prism"] = Prism(1.02f, 1.02f, 1.22f, 0.61f),
        ["lens"] = Lens(1.92f, 0.80f, 0.34f),
        ["salt"] = Salt(),
        ["float"] = Ball(0.48f),
    };

    /// <summary>A round lens, cut like a diamond: two flat faces and six slanted ones on each side.</summary>
    private static Cut Lens(float reach, float flat, float slant)
    {
        List<Vector4> sides = [new(0, 0, 1, flat), new(0, 0, -1, flat)];
        for (int n = 0; n < 12; n++)
        {
            float turn = (n % 6 + (n < 6 ? 0 : 0.5f)) * Mathf.Tau / 6;
            Vector3 way = new Vector3(Mathf.Sin(turn) * slant, Mathf.Cos(turn) * slant, n < 6 ? 1 - slant : slant - 1).Normalized();
            sides.Add(new(way.X, way.Y, way.Z, way.Dot(new Vector3(Mathf.Sin(turn), Mathf.Cos(turn), 0)) * reach));
        }
        return new([.. sides], new(reach, reach, flat), Vector3.Back, Splits: 0.3f);
    }

    /// <summary>A ball of green glass, blown by hand: fourteen flat faces are round enough for something so small.</summary>
    private static Cut Ball(float reach)
    {
        List<Vector4> sides = [new(0, 1, 0, reach), new(0, -1, 0, reach)];
        for (int n = 0; n < 12; n++)
        {
            float turn = (n % 6 + (n < 6 ? 0 : 0.5f)) * Mathf.Tau / 6, up = n < 6 ? 0.42f : -0.42f, wide = Mathf.Sqrt(1 - up * up);
            sides.Add(new(Mathf.Sin(turn) * wide, up, Mathf.Cos(turn) * wide, reach));
        }
        return new([.. sides], Vector3.One * reach, Vector3.Up, new(5.5f, 1.3f, 2.6f), new Color(0.05f, 0.42f, 0.22f), Edge: 0.25f);
    }

    /// <summary>The great crystal of rock salt: six sides, wider at the top, and a point. Rosy, with a warm heart.</summary>
    private static Cut Salt()
    {
        List<Vector4> sides = [new(0, -1, 0, -1.3f)];
        for (int n = 0; n < 6; n++)
        {
            float turn = n * Mathf.Tau / 6 + 0.5f;
            Vector3 out_ = new(Mathf.Sin(turn), 0, Mathf.Cos(turn)), wall = (out_ - Vector3.Up * 0.12f).Normalized(), top = (out_ * 2.9f + Vector3.Up * (1.75f + 0.35f * (n % 2))).Normalized();
            sides.Add(new(wall.X, wall.Y, wall.Z, wall.Dot(out_ * 1.92f + Vector3.Up * 4.9f)));
            sides.Add(new(top.X, top.Y, top.Z, top.Dot(out_ * 1.92f + Vector3.Up * 4.95f)));
        }
        return new([.. sides], new(2, 3.2f, 2), Vector3.Up, new(0.05f, 0.30f, 0.26f), new Color(1.5f, 0.42f, 0.30f));
    }

    /// <summary>Three long sides, one edge up. half: half its length, wide: half its foot, up and down: how far the edge and the foot are from its middle.</summary>
    private static Cut Prism(float half, float wide, float up, float down)
    {
        Vector3 slope = new Vector3(0, wide, up + down).Normalized();
        float far = slope.Y * up;
        return new([new(0, -1, 0, down), new(0, slope.Y, slope.Z, far), new(0, slope.Y, -slope.Z, far), new(1, 0, 0, half), new(-1, 0, 0, half)], new(half, up, wide), Vector3.Right, Splits: 1);
    }
}
