# SkyClaim - Claim the Sky

A 2D territory-capture arcade game in C# with OpenTK 4.8.2 and OpenGL 3.3.

**Build status:** this code was written without access to a .NET SDK, so it has **not been
compiled or played**. Follow the steps below, then run the self-test and the checklist.

## Run it in VS Code

1. Install the .NET 8 SDK (or newer; running on a newer runtime is enabled) and the
   VS Code "C# Dev Kit" extension.
2. Unzip, then **File > Open Folder** and pick the `SkyClaim` folder.
3. In the terminal:

       dotnet restore
       dotnet build
       dotnet run -- --selftest    # rule checks, no window
       dotnet run                  # play

   F5 also works. The first restore needs internet access to download OpenTK.
   Your graphics driver must support OpenGL 3.3.

## Controls

| Key | Action |
|---|---|
| Arrows | Move |
| Space | Drawing on/off. Mid-trail it cancels the trail (-50 points) |
| P / Esc | Pause or resume |
| R | Restart level (in play, pause, level complete) or new game (victory, game over) |
| Enter | Start / select |
| 3 | Jump to level 3 (new game, 3 lives) |
| Mouse | Click buttons |

## Rules chosen where the brief left room

- On safe ground the aircraft moves while an arrow is held. Over open wood it keeps flying
  until it turns or reaches safe ground.
- Flying into your own trail is blocked; turn away or press Space.
- Drawing switches off after each capture.
- A ball touching the trail, or the aircraft while it is outside safe ground, costs a life.
- Restart/replay restores the score and lives you had when the level began.
- Score: 10 x level per tile, +500 for a capture of 10% or more, +500 per life on completion.

## Levels

Grey stone blocks (1 / 2 / 3 / 4 on levels 1-4) are solid obstacles: balls bounce off them, the
aircraft cannot enter them, and they do not count towards the capture percentage.

| Level | Ball speeds | Target |
|---|---|---|
| 1 | 110 | 55% |
| 2 | 130, 160 | 65% |
| 3 | 140, 180, 230 | 75% |
| 4 | 160, 200, 250, 300 | 80% |

## Structure

| File | Purpose |
|---|---|
| Program.cs | Entry point |
| SkyClaimWindow.cs | Window, update/render loop, letterboxing |
| GameManager.cs | States, levels, score, lives, rules |
| LevelData.cs, Config.cs, Color.cs | Levels, constants, colours |
| Grid.cs | Cells, circle collision, flood fill |
| Player.cs, Ball.cs | Aircraft and enemies |
| Particle.cs, Menu.cs, Input.cs | Effects, buttons, keyboard and mouse |
| Renderer.cs, Shader.cs, Shapes.cs | VAO/VBO, GLSL program, drawing functions |
| Transform2D.cs | 3x3 transformation matrices |
| Scene.cs, BitmapFont.cs | Screens and pixel-font text |
| Shaders/ | vertex.glsl, fragment.glsl |
| SelfTest.cs | Headless rule checks |

## Computer Graphics requirements

**Primitives (all seven)**

| Primitive | Used for |
|---|---|
| Points | Starfield, dot particles, embers |
| Lines | Wood grain, territory edges, sparks, stone highlights |
| LineStrip | Centre line of the trail |
| LineLoop | Ball rims, drawing halo, shock rings, panel and bar outlines |
| Triangles | Wood planks, territory tiles, text |
| TriangleStrip | Rectangles, gradients, thick lines |
| TriangleFan | Circles, ellipses, aircraft parts |

**Drawing functions:** `Shapes.Line` (stones, sparks), `Shapes.Circle` (balls, halo, aircraft
lights) and `Shapes.Ellipse` (aircraft body and cockpit, ball shadows).

**Vertex colours and shaders:** `Vertex` holds position and RGBA. `Renderer` uploads vertex
arrays to a VBO described by a VAO. `vertex.glsl` passes `vColor` to `fragment.glsl`.

**Transformations:** matrices are built in `Transform2D.cs` and applied in the vertex shader
(`uProjection * uModel * position`).

| Transformation | Where (Scene.cs) |
|---|---|
| Translation | Aircraft, balls, buttons, particles, screen shake |
| Rotation | Aircraft heading, propeller, confetti |
| Scaling | Aircraft size, ball squash, selected button, HUD life icons |
| Shearing | Aircraft's cast shadow |
| Reflection | Mirrored title on the main menu |

**Animation:** everything advances by `deltaTime` (capped at 0.05 s). Balls, aircraft,
propeller, stars and particles all move at different speeds.

**Additions:** circle-accurate collisions (walls, territory, trail, aircraft, ball to ball);
animated victory (confetti, fireworks) and game-over (embers, rings, shake) screens; capture
wave, hit flash, screen fades and level banners.

## Manual test checklist

- [ ] Menu: all four buttons work with keyboard and mouse
- [ ] Space + arrows draws a trail; reaching safe ground captures it
- [ ] A ball hitting the trail removes a life and clears the trail
- [ ] P pauses and freezes everything; Resume, Restart and Main Menu work
- [ ] Level Complete: Next, Replay, Main Menu
- [ ] Levels 2, 3 and 4 have 2, 3 and 4 balls; score and lives carry over
- [ ] Stone blocks stop the aircraft and bounce the balls
- [ ] Level 4 has 4 balls; completing it shows Victory; losing all lives shows Game Over
- [ ] R and 3 behave as listed; the window fits your screen
