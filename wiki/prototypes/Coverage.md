# Coverage

Where to see each capability of the framework in use. Each row is something that a module does, with the showcase that
has it. The page of a showcase says in which file to look.

The showcases with a window share the screen that they load behind, in `src/prototype/Loading`. It does not appear in a
capture or in a measurement, and any key skips its end.

A row is added in the same change that makes a showcase use what it describes.

## Core

| Capability                                                                   | Showcase                       |
| ---------------------------------------------------------------------------- | ------------------------------ |
| [Fixed-step clock](../Core.md#fixed-step-clock), for the ticks of the server | [Network](network/Home.md)     |
| [Easing](../Core.md#easing): `SmoothStep` and `Damp`                         | [Scene](scene/Home.md)         |
| [Linear colors](../Core.md#colors) from `0xRRGGBB`                           | [Lighting](lighting/Home.md)   |
| [Signals](../Core.md#signals): values and lists that the interface follows   | [Interface](interface/Home.md) |
| [Rays](../Core.md#rays): where one meets the ground                          | [Scene](scene/Home.md)         |

## Input

| Capability                                                                                         | Showcase                       |
| -------------------------------------------------------------------------------------------------- | ------------------------------ |
| [Reading](../Input.md#reading) keys and the wheel from `InputState`                                | [Lighting](lighting/Home.md)   |
| Reading the pointer and its buttons                                                                | [Scene](scene/Home.md)         |
| Reading the sticks and the triggers                                                                | [Input](input/Home.md)         |
| [Actions](../Input.md#actions) with buttons, axes, and sticks, and their defaults                  | [Input](input/Home.md)         |
| [Combinations](../Input.md#combinations) with modifiers                                            | [Input](input/Home.md)         |
| [Maps](../Input.md#maps) that are turned on and off                                                | [Input](input/Home.md)         |
| [The current device](../Input.md#the-current-device)                                               | [Input](input/Home.md)         |
| [Families of controllers](../Input.md#families-of-controllers), and the choice of the player       | [Input](input/Home.md)         |
| [Changing bindings](../Input.md#changing-bindings): capture, conflicts, reset, saving, and loading | [Input](input/Home.md)         |
| [Writing](../Input.md#writing) text                                                                | [Interface](interface/Home.md) |

## Assets

| Capability                                                                                            | Showcase                       |
| ----------------------------------------------------------------------------------------------------- | ------------------------------ |
| [Models](../Assets.md#models) from `.glb`, with their nodes                                           | [Scene](scene/Home.md)         |
| [Colors](../Assets.md#colors) of the vertices of a model                                              | [Watermill](watermill/Home.md) |
| [Animations](../Assets.md#animations) from `.glb`                                                     | [Animation](animation/Home.md) |
| [Fonts](../Assets.md#fonts) from TrueType                                                             | [Interface](interface/Home.md) |
| [Images](../Assets.md#images) from PNG                                                                | [Interface](interface/Home.md) |
| [Textures](../Assets.md#textures) of a model, with their filters and masks                            | [Images](images/Home.md)       |
| [Color tables](../Assets.md#color-tables) from `.cube`, and made in code                              | [Effects](effects/Home.md)     |
| [Sounds](../Assets.md#sounds) from WAV                                                                | [Audio](audio/Home.md)         |
| [Music](../Assets.md#music) from OGG                                                                  | [Audio](audio/Home.md)         |
| Meshes as data, sent to the renderer                                                                  | [Lighting](lighting/Home.md)   |
| [A pipeline of a game](../Assets.md#a-pipeline-of-a-game): a tool, a pack, and a reader               | [Assets](assets/Home.md)       |
| [Loading](../Assets.md#assets-that-a-game-loads-by-itself) with functions of the game, and cancelling | [Assets](assets/Home.md)       |
| [Loading](../Assets.md#loading-while-the-game-runs) files in the background, with progress            | [Scene](scene/Home.md)         |
| Reading files [from somewhere else](../Assets.md#files-from-somewhere-else)                           | [Scene](scene/Home.md)         |

## Animation

| Capability                                                                                             | Showcase                       |
| ------------------------------------------------------------------------------------------------------ | ------------------------------ |
| [Skeleton](../Animation.md#skeleton) of a model                                                        | [Animation](animation/Home.md) |
| [Clips](../Animation.md#clips) found by name and sampled                                               | [Animation](animation/Home.md) |
| [Animator](../Animation.md#animator): playing, fading to the next clip, and the matrices of the joints | [Animation](animation/Home.md) |
| [Frames of an image](../Animation.md#frames-of-an-image): a grid, and clips that repeat and that stop  | [Images](images/Home.md)       |

## Audio

| Capability                                                                             | Showcase               |
| -------------------------------------------------------------------------------------- | ---------------------- |
| [Playing](../Audio.md#playing) sounds, stopping them, and fading them                  | [Audio](audio/Home.md) |
| [Music](../Audio.md#music) that repeats, and the change from one to another            | [Audio](audio/Home.md) |
| [Volumes](../Audio.md#volumes) of everything, of the music, of a group, and of a sound | [Audio](audio/Home.md) |
| Sounds that [repeat](../Audio.md#playing)                                              | [Audio](audio/Home.md) |
| [Positions](../Audio.md#position): distance, sides, and the listener                   | [Audio](audio/Home.md) |
| The [limit](../Audio.md#limit) of sounds at the same time                              | [Audio](audio/Home.md) |
| Mixing to a file, without a sound card                                                 | [Audio](audio/Home.md) |

## Particles

| Capability                                                                            | Showcase                       |
| ------------------------------------------------------------------------------------- | ------------------------------ |
| [Effects](../Particles.md#effects) with a burst, a rate, and a duration               | [Particles](particles/Home.md) |
| Shapes: a cone, and a disc with parallel directions                                   | [Particles](particles/Home.md) |
| [Curves](../Particles.md#curves) of speed, size, spin, color, opacity, and emission   | [Particles](particles/Home.md) |
| [Emitters](../Particles.md#emitters) that start, stop, and start again                | [Particles](particles/Home.md) |
| Particles [in the world and in the emitter](../Particles.md#world-and-local)          | [Particles](particles/Home.md) |
| Particles that take the ambient light                                                 | [Particles](particles/Home.md) |
| [Emitters](../Particles.md#world-and-local) that follow the camera and spread with it | [HD-2D](hd2d/Home.md)          |

## Platform

| Capability                                                                                     | Showcase                       |
| ---------------------------------------------------------------------------------------------- | ------------------------------ |
| [The window](../Platform.md#the-window), its events, and its size, through [Hosting](#hosting) | [Lighting](lighting/Home.md)   |
| [Pictures](../Platform.md#pictures-without-a-graphics-card) before there is a device           | Every one with a window        |
| [Text input](../Platform.md#text-input) turned on while a field is edited                      | [Interface](interface/Home.md) |
| [Controllers](../Platform.md#controllers) that connect and disconnect                          | [Input](input/Home.md)         |
| [Labels](../Platform.md#labels) of keys and buttons                                            | [Input](input/Home.md)         |
| [Sound](../Platform.md#sound) sent to the sound card                                           | [Audio](audio/Home.md)         |

## Graphics

| Capability                                                                                                  | Showcase                       |
| ----------------------------------------------------------------------------------------------------------- | ------------------------------ |
| [Device and renderer](../Graphics.md#device-and-renderer), and drawing to the window                        | [Lighting](lighting/Home.md)   |
| [Creating them](../Graphics.md#creating-them-behind-a-loading-screen) behind a loading screen               | Every one with a window        |
| [Meshes](../Graphics.md#meshes) and their instances with a tint                                             | [Lighting](lighting/Home.md)   |
| [Sending meshes in parts](../Graphics.md#sending-in-parts), and removing them                               | [Scene](scene/Home.md)         |
| [Sending images in parts](../Graphics.md#sending-images-in-parts)                                           | [HD-2D](hd2d/Home.md)          |
| Point lights, up to the limit of a [frame](../Graphics.md#frames)                                           | [Lighting](lighting/Home.md)   |
| The sun, its shadows, and the ambient colors                                                                | [Lighting](lighting/Home.md)   |
| [Shadows](../Graphics.md#the-area-with-shadows) in a scene larger than the screen                           | [Lighting](lighting/Home.md)   |
| [Shadows](../Graphics.md#shadows-of-what-is-not-drawn) of what is not drawn                                 | [Watermill](watermill/Home.md) |
| [Transparency](../Graphics.md#transparency) of an instance                                                  | [Lighting](lighting/Home.md)   |
| [Transparency](../Graphics.md#transparency) of a building with images, and the glass of its windows         | [HD-2D](hd2d/Home.md)          |
| [Liquids](../Graphics.md#liquids) that show what is under them, and that hide it                            | [Liquids](liquids/Home.md)     |
| [Foam, ripples, and shine](../Graphics.md#calm-windy-and-turbulent-water) of a liquid, smooth or in pixels  | [Liquids](liquids/Home.md)     |
| [A liquid with an image and light of its own](../Graphics.md#the-mesh-of-a-liquid)                          | [Liquids](liquids/Home.md)     |
| [Liquids that meet](../Graphics.md#where-liquids-meet): crossing, in the same plane, side by side, and over | [Liquids](liquids/Home.md)     |
| [Liquids that run](../Graphics.md#rivers-and-waterfalls), with a curve, a fall, and a speed that changes    | [Liquids](liquids/Home.md)     |
| Emission and tone mapping                                                                                   | [Lighting](lighting/Home.md)   |
| [Ambient occlusion and bloom](../Graphics.md#effects-of-the-image), with other values and turned off        | [Effects](effects/Home.md)     |
| [Fog](../Graphics.md#fog) on what is opaque, transparent, and added                                         | [Effects](effects/Home.md)     |
| [Light in the air](../Graphics.md#light-in-the-air), with the sun, lamps, and what is transparent           | [Effects](effects/Home.md)     |
| [Air in some places](../Graphics.md#air-in-some-places), for a beam in front of a door                      | [Watermill](watermill/Home.md) |
| [Depth of field](../Graphics.md#depth-of-field) on what is opaque, transparent, and added                   | [Effects](effects/Home.md)     |
| [Shape of the blur](../Graphics.md#shape-of-the-blur) on lights that are opaque and added                   | [Effects](effects/Home.md)     |
| [Color grading](../Graphics.md#color-grading), little by little and turned off                              | [Effects](effects/Home.md)     |
| [Color tables](../Graphics.md#color-tables), little by little and from one to another                       | [Effects](effects/Home.md)     |
| [Resolution](../Graphics.md#resolution-of-the-scene) of the scene, smooth and with large pixels             | [Effects](effects/Home.md)     |
| [Preparing](../Graphics.md#preparing-the-effects) the effects before a key turns them on                    | [Effects](effects/Home.md)     |
| [Preparing](../Graphics.md#preparing-the-effects) the liquids before the first one appears                  | [Liquids](liquids/Home.md)     |
| Every [effect](../Graphics.md#effects-of-the-image) at once, going from one weather to another              | [HD-2D](hd2d/Home.md)          |
| [Releasing](../Graphics.md#rendering) the textures of the effects that another scene does not use           | [Effects](effects/Home.md)     |
| [Billboards](../Graphics.md#billboards) that cover and that add, in order with what is transparent          | [Particles](particles/Home.md) |
| [Images](../Graphics.md#images) of the scene, with several pictures in one                                  | [Particles](particles/Home.md) |
| [Billboards that stand and that are fixed](../Graphics.md#facing)                                           | [Images](images/Home.md)       |
| [Masks](../Graphics.md#masks), solid and while they vanish                                                  | [Images](images/Home.md)       |
| [Light](../Graphics.md#light-on-billboards) and [shadows](../Graphics.md#shadows-of-billboards) on images   | [Images](images/Home.md)       |
| Pixel art, with the [filter](../Graphics.md#images) of each image                                           | [Images](images/Home.md)       |
| [Textures](../Graphics.md#textures) on meshes, with parts of an image, repetition, and masks                | [Images](images/Home.md)       |
| [Removing](../Graphics.md#meshes) a scene, complete or not, to send another one in parts                    | [Assets](assets/Home.md)       |
| [Choosing the format](../Graphics.md#textures-prepared-before) of a texture by what the card reads          | [Assets](assets/Home.md)       |
| [Textures prepared before](../Graphics.md#textures-prepared-before), in RGBA8 and in BC7                    | [Images](images/Home.md)       |
| The [statistics](../Graphics.md#rendering) of a frame                                                       | [Particles](particles/Home.md) |
| The overlay and its image                                                                                   | [Interface](interface/Home.md) |
| [Capture](../Graphics.md#rendering) to PNG                                                                  | [Lighting](lighting/Home.md)   |
| VSync turned off for measurements                                                                           | [Scene](scene/Home.md)         |

## UI

| Capability                                                                                                   | Showcase                       |
| ------------------------------------------------------------------------------------------------------------ | ------------------------------ |
| [Canvas](../UI.md#canvas), [atlas](../UI.md#atlas), and [font](../UI.md#font)                                | [Interface](interface/Home.md) |
| Fonts and images [from anywhere](../UI.md#fonts-and-images-from-anywhere), read in the background            | [Interface](interface/Home.md) |
| [Elements](../Screens.md#elements): text, buttons, images, and spacers                                       | [Interface](interface/Home.md) |
| [Groups](../Screens.md#groups): rows, columns, stacks, grids, scrolling, and lists                           | [Interface](interface/Home.md) |
| [Bindings](../Screens.md#bindings) to signals, and parts that appear on a condition                          | [Interface](interface/Home.md) |
| [Styles](../Screens.md#styles) and how they change when hovered, pressed, focused, and selected              | [Interface](interface/Home.md) |
| [Shadows](../Screens.md#shadows) and glows, gradients, and a radius for each corner                          | [Interface](interface/Home.md) |
| [Cuts](../Screens.md#cuts) with round corners, slants, parts of a turn, and gray                             | [Interface](interface/Home.md) |
| [Text over a scene](../Screens.md#text-over-a-scene), and colors and images in the middle of a text          | [Interface](interface/Home.md) |
| [Motion](../Screens.md#motion): transitions, moves, and reveals                                              | [Interface](interface/Home.md) |
| [Tooltips](../Screens.md#tooltips)                                                                           | [Interface](interface/Home.md) |
| [Drag and drop](../Screens.md#drag-and-drop), with the pointer and with the controller                       | [Interface](interface/Home.md) |
| [Controls](../Screens.md#controls) of the interface, and the stack of screens                                | [Interface](interface/Home.md) |
| [Focus](../Screens.md#focus) with the keyboard and the controller                                            | [Interface](interface/Home.md) |
| [Focus](../Screens.md#focus) of a screen over a scene, which gives it back when it is hidden                 | [Particles](particles/Home.md) |
| A panel and a character that share the keyboard and the left stick, by the [stack of maps](../Input.md#maps) | [HD-2D](hd2d/Home.md)          |
| [Commands](../Screens.md#commands) of the player, in the device in use and in a screen of controls           | [Input](input/Home.md)         |
| [Symbols](../Screens.md#symbols) of the commands                                                             | [Input](input/Home.md)         |
| [Colors and sizes](../Screens.md#colors-and-sizes) of the commands                                           | [Input](input/Home.md)         |
| [Commands](../Screens.md#commands) of the virtual keyboard                                                   | [Interface](interface/Home.md) |
| [Values](../Screens.md#values): sliders, steppers, toggles, and progress bars                                | [Interface](interface/Home.md) |
| Values without [signals](../Screens.md#bindings), and what happens at the end of a change                    | [Audio](audio/Home.md)         |
| [Text fields](../Screens.md#text-fields) and the [virtual keyboard](../Screens.md#virtual-keyboard)          | [Interface](interface/Home.md) |

## Network

| Capability                                                                               | Showcase                                   |
| ---------------------------------------------------------------------------------------- | ------------------------------------------ |
| [Messages](../Network.md#messages) that are written, read, and listed in a catalog       | [Network](network/Home.md)                 |
| [Events](../Network.md#events) read by one thread                                        | [Network](network/Home.md)                 |
| [Connections](../Network.md#connections): sending, closing, and the reason why one ended | [Network](network/Home.md)                 |
| [Client](../Network.md#client) that connects and comes back after a fall                 | [Network](network/Home.md)                 |
| [State and failures](../Network.md#client) of a client, explained to who plays           | [Network](network/Home.md)                 |
| [Pings](../Network.md#pings) that measure the latency and keep a quiet connection        | [Network](network/Home.md)                 |
| [Authentication](../Network.md#authentication) done with messages of the protocol        | [Authentication](authentication/Home.md)   |
| [Server](../Network.md#server) on a chosen address and port                              | [Network](network/Home.md)                 |
| [Encryption](../Network.md#on-the-internet) by a proxy in front of the server            | [Network](network/Home.md#with-encryption) |
| [Limits](../Network.md#limits) set by `NetworkOptions`                                   | [Network](network/Home.md)                 |

## Hosting

| Capability                                                                         | Showcase                     |
| ---------------------------------------------------------------------------------- | ---------------------------- |
| [The life of a game](../Hosting.md#the-life-of-a-game), from its window to its end | [Lighting](lighting/Home.md) |
| [Loading](../Hosting.md#loading) in another thread, with steps                     | [Lighting](lighting/Home.md) |
| Loading that is [cancelled](../Hosting.md#loading) with the window                 | [Assets](assets/Home.md)     |
| A [screen](../Hosting.md#the-screen) of its own, while the game loads              | [Lighting](lighting/Home.md) |
| [Sound](../Hosting.md#what-a-game-receives) that starts with the game              | [Audio](audio/Home.md)       |
| [Sending](../Graphics.md#what-a-game-sends) without knowing the renderer           | [Assets](assets/Home.md)     |

## Testing

| Capability                                                          | Showcase               |
| ------------------------------------------------------------------- | ---------------------- |
| A [whole program](../Testing.md) that a test plays without a window | [Input](input/Home.md) |

## Engine

| Capability                                                                                    | Showcase                       |
| --------------------------------------------------------------------------------------------- | ------------------------------ |
| [Components](../Engine.md#components) on entities of a Roxy World                             | [Scene](scene/Home.md)         |
| [Extraction](../Engine.md#extraction) of the World to a frame                                 | [Scene](scene/Home.md)         |
| [Extraction](../Engine.md#extraction) of the canvas to a frame                                | [Interface](interface/Home.md) |
| [Extraction](../Engine.md#extraction) of particles to a frame                                 | [Particles](particles/Home.md) |
| [Camera](../Engine.md#camera): the view, turns, and zoom                                      | [Lighting](lighting/Home.md)   |
| [Cameras](../Engine.md#camera) that start at another angle, elevation, and height             | [Watermill](watermill/Home.md) |
| [Perspective](../Engine.md#perspective), and going from one camera to another                 | [Scene](scene/Home.md)         |
| The distance of both cameras, for the fog and the depth of field                              | [Effects](effects/Home.md)     |
| The right of the camera, for sounds                                                           | [Audio](audio/Home.md)         |
| [Picking](../Engine.md#picking) with both cameras: from the screen to the ground, and back    | [Scene](scene/Home.md)         |
| [Picking](../Engine.md#picking) with both cameras: what is between the screen and a character | [HD-2D](hd2d/Home.md)          |
