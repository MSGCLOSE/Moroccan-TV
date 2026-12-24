<div align="center">

# Moroccan TV

**A smart TV for GTA VI story mode, created by MSGCLOSE**

**[Download the Windows release](https://github.com/MSGCLOSE/Moroccan-TV/releases/download/v1.0.0/Moroccan-TV-v1.0.0.zip)** · [Install](#install) · [Compatibility](#compatibility) · [Edit channels](#make-your-own-lineup) · [Remote](#remote) · [Build from source](BUILD.md)

<img src="docs/Home.png" width="960" alt="Moroccan TV home screen with animated Moroccan zellige motifs and six apps">

</div>

Watch live TV, listen to Moroccan radio or open YouTube, Twitch, Kick and Discord on a working in-game television. The picture sits on the TV itself, and the volume fades as you leave the room.

**Windows x64 · v1.0.0 · Offline story mode**
The default lineup includes 25 TV channels and 11 radio stations. Change either list in Notepad.

> [!IMPORTANT]
> **Start here** · Run **check.cmd** to check your game without installing anything. **setup.cmd** can install missing dependencies with your permission. Your runner still needs the Moroccan TV bridge. Stock builds without it need a [source patch and rebuild](BUILD.md#adding-support-to-a-port).

## Preview

| Startup | Radio Maroc |
| :---: | :---: |
| <img src="docs/Welcome.png" alt="Zellige welcome animation with the MSGCLOSE credit" width="460"> | <img src="docs/Radio.png" alt="Radio Maroc player with Medi1 Radio, animated levels and remote controls" width="460"> |
| Press **F8** near a playing TV to open Home. | **4 / 6** switch stations. **PgUp / PgDn** adjust volume. |

These previews come from the player interface. The sample radio logo illustrates [optional station artwork](#make-your-own-lineup). Press **Ctrl + F8** to return to the game broadcast.

## Compatibility

You need a compatible **TV-enabled game renderer**, [VISE](https://github.com/letilav0/VISE/releases) with the native tracer available, and [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). The development setup uses VISE 0.9.8 and story build 1.0.2.1. Use offline story mode. No game or saves are distributed. Setup can fetch the VISE runtime separately.

| Environment | What was checked |
| --- | --- |
| Custom VODKA 0.9.2 with TVMarocHD | HD renderer detection, install and local catalog checks. The output surface is 1920 × 1080. |
| Custom VODKA 0.9.1 with TVMarocRC4 | Legacy detection, install, conversion to 640 × 360 and catalog checks. Requires the renderer log. |
| LARP, LARP More Better and related forks | Source adapter available for matching Rust code. In-game compatibility unconfirmed. |
| Unmodified runner without a Moroccan TV pipe | Setup stops before copying files. A compatible build is required. |

A version number alone does not establish compatibility. A successful check finds the pipe marker, VISE core file and WebView2 runtime. It cannot verify that the renderer is active or that a particular TV is supported.

## Install

1. Close the game and TV player. Extract the **Windows release ZIP** into its own folder. Keep it for recovery.
2. Double-click **setup.cmd**. Confirm the detected runner or pick **vodka.exe** or **larp.exe** beside **vise_core.dll**. Setup checks the HD or legacy bridge, VISE file, WebView2 runtime and package checksums. Use **check.cmd** for a dry run.
3. **Missing dependencies?** Accept the prompts below for any you need. On a clean install, confirm you use offline story build **1.0.2.1** before accepting VISE.
4. **How do you normally start the game?** If you use a trusted .bat or .cmd file beside the runner or one folder above, select it in the next dialog. If you normally open the executable directly, click **Cancel** in the launcher dialog to use it directly.
5. **Want radio?** Setup reuses a local TV or car radio decoder. Accept the FFmpeg download or choose No to select a trusted standalone [ffmpeg.exe](https://ffmpeg.org/download.html) to copy it, or click **Cancel** to skip radio.
6. Open **Play-Moroccan-TV.cmd** beside the game executable. It enables the bridge and calls your chosen launcher without editing it. If you normally supply extra arguments, pass them to this file. Turn on a TV, wait for a game program and press **F8**. Press **Ctrl + F8** to return to game TV.

**If setup stops** · See [Compatibility](#compatibility) for missing prerequisites. Setup cannot patch a stock executable, resolve conflicting loaders or infer custom shortcut arguments. Launchers that manage TV plugins themselves need [staged setup](#launcher-setup).

### What setup downloads

| Component | Setup behavior |
| --- | --- |
| Renderer | Detects TVMarocHD or TVMarocRC4 and configures the matching output and launcher. Missing bridge stops setup before any downloads. |
| [VISE 0.9.8](https://github.com/letilav0/VISE/releases/tag/v0.9.8) | Optional download for a clean compatible 1.0.2.1 installation. Installs the core, xinput1_4.dll, vise.ini and two profiles. No trainer or extra plugins. Existing VISE is left alone. Check other installed plugins before enabling a loader. |
| [WebView2 Evergreen](https://developer.microsoft.com/microsoft-edge/webview2/) | If missing, setup offers to download the Microsoft bootstrapper, check its publisher signature and run it silently. |
| [FFmpeg 9.1 Essentials](https://github.com/GyanD/codexffmpeg/releases/tag/9.1) | Optional for radio. Copies only ffmpeg.exe from the Windows x64 archive when you accept. |

Setup verifies the VISE and FFmpeg ZIPs against fixed SHA-256 values before extracting files. If a download fails, retry or supply dependencies manually. The noninteractive setup.cmd path accepts -InstallVISE, -InstallWebView2 and -InstallFFmpeg after the game executable path to approve each download individually.

### Undo the installation

Close the game and player. Run **restore.cmd** from the same extracted package and choose the same game executable. Each run undoes one installation. It restores previous files and removes files added by setup, including the generated launcher and any decoder copied by setup. Backups and replaced files stay in **MoroccanTV-backups**. Your saves, browser profile, logs and runtime preferences stay on disk. Use your original launcher again. Setup-installed VISE files are removed on rollback. If the core, loader or profiles changed later, restore stops to protect them. Microsoft WebView2 is a shared runtime and remains installed.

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
