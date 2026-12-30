# Hearth & Dominion

A low poly real-time strategy game about a fire that must not go out. You land on a cold island, found a town, feed it, wall it in, and hold it through three winters, each harder than the one before.

![The title picture: a ship with a burning hearth on board sails towards a dark, snowy island](Assets/Resources/Title.jpg)

- **Two peoples,** Germans and Greeks, each with their own buildings, troops, ships, blessings and beasts
- **Five ages,** from the first landing to castles and landmarks
- **Winters:** fields rest, meals need firewood, and in the end the sea freezes and armies walk over the ice
- **Walls and sieges:** palisades, stone walls, gates, towers, rams, catapults and siege towers
- **Fire and water:** burning arrows set houses alight, and people put them out with buckets from the well
- **Goods and mood:** bread, ale or wine, and cloth keep people happy, and happy people work faster
- **Up to four peoples in one match,** as enemies or allies, led by the computer or by a friend

## Download

The [releases page](https://github.com/HabelJonas/HearthAndDominion/releases) has the game for 64-bit Windows and Linux. Every archive contains a short text on how to start it. The game is not signed, so Windows may warn you at the first start.

## Controls

| | |
|---|---|
| Move the camera | WASD, arrow keys or the edge of the screen |
| Turn and tilt | Drag with the middle mouse button, or Q and E, Page Up and Page Down |
| Zoom, usual view | Mouse wheel, Home |
| Select, give an order | Left click or drag a box, right click |
| Turn a building while placing it | R |
| Quick save, quick load | F5, F9 |

The pause menu lists all keys.

## Playing with a friend

One of you hosts and sends the other an invite code. Both need the same version of the game, but one may be on Windows and the other on Linux.

To find each other over the internet, the two games use public services: message boards that run [ntfy](https://ntfy.sh), and STUN servers of Google, Cloudflare and Nextcloud. These services see your IP addresses. The messages left on the boards are encrypted, and so is the connection between the two games. Nobody independent has checked this encryption yet.

## Building it yourself

You need **Unity 6000.7.1f1**, with the build support for each system you want to build for.

1. Clone the repository and open the folder in Unity. The first import takes a while.
2. Open `Assets/Scenes/Game.unity` and press Play.
3. To build, choose **Hearth and Dominion > Build for Linux** or **Build for Windows** in the menu. The game appears in `Builds`.

`Tools/release.sh` builds both systems on a Linux computer and packs them for a release.

The automatic tests are in `Assets/Scripts/Tests`. Run them in Unity under **Window > General > Test Runner**, in play mode.

## Where things are

| Folder | Content |
|---|---|
| `Assets/Scripts/Runtime` | The game: rules, computer players, network, interface |
| `Assets/Scripts/Tests` | Automatic tests |
| `Assets/Art` | Models, materials, shaders and ground textures |
| `Assets/Resources` | Sounds, voices, music, icons and fonts |
| `concept-art/source` | Python scripts that make the models, icons and pictures in Blender |
| `concept-art/source/sounds` | Scripts that make the sounds and voices |
| `Tools` | The release script and its texts |

## Licenses

- **Code** (C#, shaders, Python and shell scripts, project files): [MIT](LICENSE)
- **Models, textures, icons, pictures, music, sounds and voices:** [CC BY 4.0](LICENSE-ASSETS.txt). Please name "Hearth & Dominion by Jonas Habel" and link to this repository.
- **Fonts** keep their own license, the SIL Open Font License: [Liberation Sans](Assets/UI/Fonts/LiberationSans-LICENSE.txt) and [Linux Libertine](Assets/UI/Fonts/LinuxLibertine-LICENSE.txt). This includes the font files in `Assets/Resources/Fonts` that were made from them.

The voices were spoken by Piper. [CREDITS.txt](concept-art/source/sounds/CREDITS.txt) names the models and the recordings behind them. Unity and its packages are not part of this repository and have their own terms. Every download has all license texts in its folder `Licenses`.
