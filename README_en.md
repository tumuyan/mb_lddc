# MusicBee LDDC

[中文](./README.md) | English

A desktop lyrics plugin for MusicBee that acts as a client for the [LDDC](https://github.com/chenmozhijin/LDDC) main program (requires [LDDC](https://github.com/chenmozhijin/LDDC) to work)

## Installation

1. Download the latest `mb_lddc.dll` from [Releases](https://github.com/chenmozhijin/foo_lddc/releases)
2. Copy `mb_lddc.dll` to MusicBee's plugins directory (usually `MusicBee Installation Directory\Plugins`)
3. Restart MusicBee
4. Enable the mb_lddc plugin in MusicBee's Edit > Preferences > Plugins (usually enabled by default)

## Usage

1. Ensure that the LDDC main program (v0.7.0 or later) has been downloaded and run at least once
2. Start MusicBee, the mb_lddc plugin will automatically connect to the LDDC service
3. When playing music, lyrics will automatically display on the desktop (no need to use other plugins to download lyrics)

## Communication Protocol

The plugin communicates with the LDDC main program via local TCP connection:

- **Plugin → LDDC**: Sends playback status, song information
- **LDDC → Plugin**: Sends playback control commands

### Message Types

#### Plugin to LDDC

- `new_desktop_lyrics_instance` - Register new instance
- `start` - Playback started
- `chang_music` - Song switched
- `stop` - Playback stopped
- `pause`/`proceed` - Pause/Resume
- `sync` - Progress synchronization

#### LDDC to Plugin

- `play` - Play
- `pause` - Pause
- `stop` - Stop
- `prev` - Previous track
- `next` - Next track

## Notes

1. This plugin requires the [LDDC](https://github.com/chenmozhijin/LDDC) main program. Please download and run the LDDC main program at least once before using this plugin.
2. If you move the LDDC main program, please run the LDDC main program at least once after moving it.
3. The plugin will automatically read LDDC configuration from `%LOCALAPPDATA%\LDDC\info.json`

## Technical Architecture

mb_lddc references the design of [foo_lddc](https://github.com/chenmozhijin/foo_lddc) and uses the same communication protocol:

- **JsonHelper.cs** - JSON serialization and deserialization
- **LddcClient.cs** - LDDC communication core (TCP connection, message handling)
- **LDDC.cs** - MusicBee plugin main logic (event listening, callback handling)
- **MusicBeeInterface.cs** - MusicBee API interface definition

## Acknowledgments

- Thanks to [chenmozhijin](https://github.com/chenmozhijin) for developing the LDDC project and foo_lddc plugin
- This plugin is based on foo_lddc, implemented by AI

## License

MIT
