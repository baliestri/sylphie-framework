# Hecate wiki

Reference documentation for the modules of Hecate. The [README](../README.md) explains what the project is and where
it is going; these pages describe how each part behaves today.

| Page                                  | Covers                                                                                                                                                         |
| ------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| [Getting started](Getting-Started.md) | Requirements, building, referencing the modules, and a first window                                                                                            |
| [Modules](Modules.md)                 | What each module may depend on, and the units and axes that all of them share                                                                                  |
| [Core](Core.md)                       | Fixed-step clock, easing, linear colors, signals, and rays                                                                                                     |
| [Input](Input.md)                     | Keyboard, mouse, and controller, and the actions that players can bind to them                                                                                 |
| [Assets](Assets.md)                   | Models and animations from glTF, fonts from TrueType, images from PNG, color tables from `.cube`, sounds from WAV, music from OGG, and what the loaders refuse |
| [Animation](Animation.md)             | Skeletons, clips, fading from one to the next, and the frames of an image                                                                                      |
| [Audio](Audio.md)                     | Playing sounds and music, their volumes and positions, and how many fit at once                                                                                |
| [Particles](Particles.md)             | Effects described by data, and the emitters that move their particles                                                                                          |
| [Platform](Platform.md)               | The window, its events, the output of the sound, and the thread that owns them                                                                                 |
| [Graphics](Graphics.md)               | The device, the renderer, frames, lights, billboards, and capture to PNG                                                                                       |
| [Hosting](Hosting.md)                 | The life of a game: its window, its loading, its time, and its end                                                                                             |
| [Testing](Testing.md)                 | Running a whole game in a test, without a window, and with a clock that the test controls                                                                      |
| [UI](UI.md)                           | Text, pictures, text fields, and buttons                                                                                                                       |
| [Screens](Screens.md)                 | Composing the interface, its layout, its look, and how it follows the state of the game                                                                        |
| [Network](Network.md)                 | Messages, servers, clients, and their limits                                                                                                                   |
| [Engine](Engine.md)                   | Components, the cameras, and extracting a frame from a World                                                                                                   |

## Prototypes

A showcase demonstrates one capability of the framework by itself: it is an example of how to use it, and its
`--capture`, or its tour when it has no window, shows whether a change broke it. The HD-2D one is the exception: it
shows how several capabilities look together.

| Wiki                                                | About                                                                                                      |
| --------------------------------------------------- | ---------------------------------------------------------------------------------------------------------- |
| [Animation](prototypes/animation/Home.md)           | Showcase of clips, a skeleton, and fading from one clip to the next                                        |
| [Assets](prototypes/assets/Home.md)                 | Showcase of two scenes from a pack that a tool prepares, and how they replace each other                   |
| [Audio](prototypes/audio/Home.md)                   | Showcase of sounds and music, their volumes and positions, and a recording of the mix                      |
| [Authentication](prototypes/authentication/Home.md) | Showcase of accounts in a server, passwords, and tickets                                                   |
| [Effects](prototypes/effects/Home.md)               | Showcase of ambient occlusion, bloom, fog, depth of field, color grading, and light in the air, on and off |
| [Images](prototypes/images/Home.md)                 | Showcase of characters and plants drawn as images, with light and shadows                                  |
| [Input](prototypes/input/Home.md)                   | Showcase of actions, controllers, and changing the bindings                                                |
| [Interface](prototypes/interface/Home.md)           | Showcase of controls, layout, text, dragging, and a HUD                                                    |
| [Lighting](prototypes/lighting/Home.md)             | Showcase of the sun, point lights, shadows, glow, and transparency                                         |
| [Liquids](prototypes/liquids/Home.md)               | Showcase of water, mud, and lava, with foam, a river, and surfaces that meet                               |
| [Network](prototypes/network/Home.md)               | Showcase of a server, its clients, and why connections end                                                 |
| [HD-2D](prototypes/hd2d/Home.md)                    | Showcase of a village in 3D with characters in pixel art, fire, and rain                                   |
| [Particles](prototypes/particles/Home.md)           | Showcase of fire, smoke, rain, and other effects made of particles                                         |
| [Scene](prototypes/scene/Home.md)                   | Showcase of models, entities, both cameras, and picking                                                    |
| [Watermill](prototypes/watermill/Home.md)           | Showcase of one cinematic shot of a mill in HD-2D, with rays of sun, blur, and water                       |
| [Coverage](prototypes/Coverage.md)                  | Each capability of the modules, and the showcase that has it                                               |

To build, test, or change the project itself, see [CONTRIBUTING](../CONTRIBUTING.md).
