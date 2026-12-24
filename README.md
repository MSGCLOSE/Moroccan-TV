<div align="center">

# Moroccan TV

**A smart TV for GTA VI story mode, created by MSGCLOSE**

**[Download the Windows beta](https://github.com/MSGCLOSE/Moroccan-TV/releases/download/v1.0.0-beta.1/Moroccan-TV-v1.0.0-beta.1.zip)** · [Install](#install) · [Compatibility](#compatibility) · [Edit channels](#make-your-own-lineup) · [Remote](#remote) · [Build from source](BUILD.md)

<img src="docs/Home.png" width="960" alt="Moroccan TV home screen with animated Moroccan zellige motifs and six apps">

</div>

Watch live TV, listen to Moroccan radio or open YouTube, Twitch, Kick and Discord on a working in-game television. The picture sits on the TV itself, and the volume fades as you leave the room.

**Windows x64 · v1.0.0-beta.1 · Offline story mode**  
The default lineup includes 25 TV channels and 11 radio stations. Change either list in Notepad.

> [!IMPORTANT]
> A TV-enabled renderer is required. Run **check.cmd** before installing. Stock builds without the TV bridge need a [source patch](BUILD.md#adding-support-to-a-port).

## Preview

| Startup | Radio Maroc |
| :---: | :---: |
| <img src="docs/Welcome.png" alt="Zellige welcome animation with the MSGCLOSE credit" width="460"> | <img src="docs/Radio.png" alt="Radio Maroc player with Medi1 Radio, animated levels and remote controls" width="460"> |
| Press **F8** near a playing TV to open Home. | **4 / 6** switch stations. **PgUp / PgDn** adjust volume. |

These previews come from the player interface. The sample radio logo illustrates [optional station artwork](#make-your-own-lineup). Press **Ctrl + F8** to return to the game broadcast.

## Compatibility

You need a compatible **TV-enabled game renderer**, [VISE](https://github.com/letilav0/VISE/releases) with the native tracer available, and [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). The development setup uses VISE 0.9.8 and story build 1.0.2.1. Use offline story mode. No game, launcher, save files or VISE loader are included.

| Environment | What was checked |
| --- | --- |
| Custom VODKA 0.9.2 with TVMarocHD | HD renderer detection, install and local catalog checks. The output surface is 1920 × 1080. |
| Custom VODKA 0.9.1 with TVMarocRC4 | Legacy detection, install, conversion to 640 × 360 and catalog checks. Requires the renderer log. |
| LARP, LARP More Better and related forks | Source adapter available for matching Rust code. In-game compatibility unconfirmed. |
| Unmodified runner without a Moroccan TV pipe | Setup stops before copying files. A compatible build is required. |

A version number alone does not establish compatibility. A successful check finds the pipe marker and VISE file. It cannot verify that the renderer is active or that a particular TV is supported.

## Install

1. Close the game and unzip the [release ZIP](https://github.com/MSGCLOSE/Moroccan-TV/releases/download/v1.0.0-beta.1/Moroccan-TV-v1.0.0-beta.1.zip) into a separate folder. Keep that folder for rollback.
2. Run **check.cmd** and select the actual story executable beside `vise_core.dll`. For example, choose `vodka.exe` or `larp.exe` in the game's bin folder.
3. Run **setup.cmd** and select the same executable. It verifies files, backs up replaced files, and installs the TV player and `plugins\TVRoom.asi`. No administrator access needed in a writable game folder.
4. For radio, use a trusted [FFmpeg Windows build](https://ffmpeg.org/download.html). Copy its executable to `TV-Maroc\ffmpeg.exe`. The existing car mod's `plugins\gta6-custom-radio\radio-ffmpeg.exe` is also supported. Other apps work without FFmpeg.
5. Start the game using your TV-enabled launcher. If creating your own, follow [Launcher setup](#launcher-setup). Turn on an in-game TV, wait for a normal program and press **F8**.

**Rollback** · Close the game, run **restore.cmd** and choose the same executable. Each run reverses one install. The installer keeps copies under `MoroccanTV-backups`. It leaves your saves, browser profile and runtime preferences alone.

## Make your own lineup

Edit the files **in the installed TV-Maroc folder** using Notepad. Save them as UTF-8. Close the player with Ctrl + F8 and reopen with F8 to reload.

| File | What to put inside |
| --- | --- |
| Channels.txt | One TV feed per line. Direct HLS playlists, MP4 and WebM are supported. Existing SNRT event links are also recognized. |
| Radio.txt | One HTTPS radio feed per line. Use direct audio or HLS links. |
| StationArt | Create this folder and add optional PNGs named after the station, for example `Hit Radio.png`. Missing art shows the station number. |
| StartupVolume.txt | Number from 0 to 100. Default 35. Set 0 to mute the 2.4-second startup jingle. The saved TV volume also caps it. |

Example entries below use placeholder domains. Replace them with streams you are permitted to use.

```text
# Channels.txt
My TV=https://video.example.org/live/index.m3u8
# Radio.txt
My Radio=https://audio.example.org/live.mp3
```

Order sets the channel numbers. Use # at the beginning of a line to disable it. Keep at least one TV channel. An empty radio list is fine. Use unique names up to 40 characters without Windows filename punctuation. Queries containing = are preserved. Run **Validate lists.cmd** in the installed TV-Maroc folder to check syntax. It does not contact broadcasters. See Native.log for skipped line numbers.

The initial catalog has 25 TV entries and 11 radio entries. Availability changes by provider, region and time. Prefer HTTPS. Four legacy TV links use plain HTTP, which lacks transport security. Remove them if unwanted. HLS playback requires a compatible codec, a stream accessible from WebView2 and a server that permits cross-origin requests. DRM and subscription bypasses are unsupported.

## Remote

| Key | Action |
| --- | --- |
| F8 / Ctrl + F8 | Home / original game TV |
| Numpad 4, 6, 8, 2 | Navigate or move the web pointer |
| Numpad 5 | Select or click |
| Numpad 4 / 6 | Previous / next TV channel or radio station while playing |
| Page Up / Page Down | Volume |
| + / − | Brightness |
| Numpad 9 / 3 | Fill TV / leave fullscreen |
| F2 / F3 | Search / focus supported chat |
| Enter / Esc | Submit / release typing |

Turn Num Lock on. See [full controls](CONTROLS.txt). The chime plays once when the TV player opens. Returning to Home within the same session stays quiet.

## Launcher setup

The game process needs `TV_MAROC_NATIVE=1`. Keep the existing working directory, game path, save path and launch arguments. Set this variable **before** starting the game. Legacy users must also send the runner's standard error to the file named by `MOROCCAN_TV_LOG`. Use one log per running game.

```bat
set "TV_MAROC_NATIVE=1"
set "MOROCCAN_TV_LOG=%CD%\moroccan-tv.err"
rem Append 2>"%MOROCCAN_TV_LOG%" to your usual runner command.
```

Setup also writes `Play-Moroccan-TV.cmd` beside the executable. It accepts the runner's original command-line arguments and sets both variables. It cannot guess a custom launcher's arguments. Keep the existing launcher if it already sets these variables.

**Staged install** · Only for launchers that temporarily copy `TV-Maroc\TVSound.asi` to `plugins\TVRoom.asi` at startup and retire it on exit. Run `setup.cmd "D:\Game\vodka.exe" -Staged` and use the same arguments with check.cmd and restore.cmd. Do not load both copies.

## Troubleshooting

- **F8 does nothing** · Check the game's vise.log for TVRoom, then TV-Maroc\Native.log. Confirm that you selected the right game executable and that no other TV plugin is running.
- **Sound with normal ads** · Confirm the renderer and environment variable. On legacy builds verify the log path and try Ctrl + F6 to cycle active decoders while watching. The HD lock can also replace another matching in-game video during a session.
- **No radio** · Check the decoder path and the station URL. Press Enter to retry.
- **Login or chat blocked** · Some sites restrict embedded browsers. Sessions are stored locally under `%LOCALAPPDATA%\TVMaroc\SmartTV\Profile`. Do not share this folder or record private messages or passwords.
- **Performance** · Video decoding and browser capture use CPU, RAM and GPU resources. Close the player with Ctrl + F8 when finished.

## Developers

See [BUILD.md](BUILD.md) for source, tests and porting notes. See [THIRD_PARTY.md](THIRD_PARTY.md) for dependency details. The player and plugin are unsigned. Review the source before running third-party software.
