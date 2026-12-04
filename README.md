# Variable Cast Speed for Final Fantasy Tactics: The Ivalice Chronicles

This is a Reloaded II mod for Final Fantasy Tactics: The Ivalice Chronicles that allows a player to configure the casting speed of spells and bard songs.

## Installation

Ensure that [Reloaded II](https://github.com/Reloaded-Project/Reloaded-II) has been installed on your system and is set up for Final Fantasy Tactics: The Ivalice Chronicles. 

Download the latest version of this mod via the [Releases](https://github.com/DefrostedTuna/fftivc-variable-cast-speed/releases/latest) page.

Locate the Reloaded II folder on your system and extract the contents of `fftivc.gameplay.variablecastspeed-{X}.{Y}.{Z}.zip` to the `Mods` folder. The structure should look like this;

```
.
└── Reloaded-II - FINAL FANTASY TACTICS - The Ivalice Chronicles/
    ├── App/
    ├── Assets/
    ├── ...
    ├── Mods/
    │   ├── fftivc.utility.modloader/
    │   └── fftivc.gameplay.variablecastspeed/
    │       ├── fftivc.gameplay.variablecastspeed.deps.json
    │       ├── fftivc.gameplay.variablecastspeed.dll
    │       ├── fftivc.gameplay.variablecastspeed.runtimeconfig.json
    │       ├── fftivc.utility.modloader.Interfaces.dll
    │       ├── fftivc.gameplay.variablecastspeed
    │       ├── ModConfig.cs
    │       ├── Reloaded.Hooks.Definitions.dll
    │       └── Reloaded.Hooks.ReloadedII.Interfaces.dll
    ├── ...
    └── Reloaded-II.exe
```

Launch Reloaded II and enable the Variable Cast Speed mod, ensuring that it is loaded _after_ `fftivc.utility.modloader`.

Casting Speed is configurable, and can be sped up or slowed by using the config menu within Reloaded II. Any changes to the casting speed multiplier require a game restart if it is already running. The default multiplier will allow spells to be cast 1.5x faster than normal.

Once configured, simply launch the game through Reloaded II. All casting times for magic and bard songs will be multiplied by the specified value, including enemy spells and songs.

## Building from source

A `build.sh` script has been included to streamline the build process. It is located within the `src/` directory and can be run by invoking the script after allowing execution permissions with `chmod +x src/build.sh`.

Distribution assets are also created as part of a release and are uploaded directly as artifacts.