You bring **HDR and real reflections** into Tidebreak Wars (Godot 4.8 .NET, C#). Your branch: `light`. The rules for all threads: [rules.md](rules.md). Aim: version 0.23.

**Why.** The owner, December 29: "I think we should think about hdr and ray tracing." He plays on a MacBook with M1 Pro, macOS 27, with a very large picture, and freezes were his first complaint.

**What is already known:**
- **HDR output** is in Godot since 4.7: Windows (d3d12), macOS (metal), Linux only under Wayland. Needed: `Window.HdrOutputRequested`, HDR 2D for the window and every SubViewport that is seen, and no tonemapper Filmic or ACES (they stay in the range of old screens), no glow of the kind Soft Light, no colour correction. We use ACES in `Terrain.cs`, `CoastView.cs`, `Portraits.cs`.
- **Ray tracing** in Godot 4.8 is only the lowest layer (`RenderingDevice`: blas, tlas, pipelines), no finished light, and we found it for Vulkan, nothing that says it works with Metal. M1 Pro has no part of its chip for it (the first Mac with one is M3). So: no ray tracing in the game now. Your page says so in five sentences, with what would have to change before we look again.

**1. HDR.**
- A setting in Graphics, *HDR*: Off, On. It is there only where `DisplayServer` says the screen can do it. Off is the first choice until the owner has seen it.
- With Off not one point of the picture changes, and nothing gets dearer: prove it with pictures of the twelve moments (docs/battle-look.md).
- With On: another tonemapper (AgX or Reinhard, tuned until the middle tones look as they do now), and what shines goes above white: sun on the water, muzzle flashes, explosions, lightning, lava, the beams, windows at night. Panels, words and faces stay as bright as they are; white text must not dazzle (reference luminance). A slider for the brightness only if it cannot be right without.
- Films, portraits, photo mode, screenshots, the recorded film of a match and streaming must look right with HDR on (they are made for old screens).
- Changing it, or moving the window to another screen, may not build shaders in a match: measure.
- This cloud machine has no such screen. So write what you can prove without one (the values in the buffer above 1.0, where, and that none is above it in panels), and a list of ten things for the owner to look at, five minutes, in simple words.

**2. Reflections, the thing one hopes for from ray tracing.** Calm water that shows the giants, ships and forts that stand at it, wet sand that shines, at the highest step of quality only. Try the cheapest that looks right from the usual height (a flat mirror picture drawn small and only of what is large; or what is seen on the screen already), with its cost for each point and in draws. If it does not look clearly better to two fresh judges, or costs more than 10 % of a picture at High, it goes out again, and you write down why.

**Must hold:** the five steps of quality, the budget part, no stop when it is switched, saves and matches together know nothing of it.

**Others beside you:** one-game (settings page: ask it where the row goes), smooth (rules), battle-look (crowds; it made the present look), hunt.

**First message to me:** the way you do HDR, what changes in the picture (one sheet), and the cost.
