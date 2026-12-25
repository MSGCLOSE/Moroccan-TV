<div align="center">

# Moroccan TV

**A smart TV for GTA VI story mode, created by MSGCLOSE**

**Release · Windows x64 · Offline story 1.0.2.1 · 1.3.0**

[**Update an existing TV**](https://github.com/MSGCLOSE/Moroccan-TV/releases/download/v1.3.0/Moroccan-TV-Update-v1.3.0.zip) · [**Full installer**](https://github.com/MSGCLOSE/Moroccan-TV/releases/download/v1.3.0/Moroccan-TV-v1.3.0.zip) · [Setup](#install) · [Controls](#remote) · [Undo](#undo-the-installation)

<img src="docs/Home.png" width="960" alt="Moroccan TV home screen">

</div>

Watch live TV, listen to Moroccan radio or open YouTube, Twitch, Kick and Discord on a working in-game television. Edit the channel and station lists in Notepad.

**New in v1.3.0** · Six animated city themes, station logos, favorites, recent stations and a fix for game ads playing over TV audio. [Release notes](CHANGELOG.md#v130)

## Update an existing installation

1. Extract the [update ZIP](https://github.com/MSGCLOSE/Moroccan-TV/releases/download/v1.3.0/Moroccan-TV-Update-v1.3.0.zip) into its own folder. Close the game, player and launcher.
2. Drag your port folder onto **update.cmd**. Check the destination and confirm. Repeat for each installed port.
3. Start with your existing Moroccan TV shortcut. To undo one update, run **restore.cmd** and select the same runner.

The update keeps your renderer, launcher, lists, saved levels and browser data. If you replaced the port or removed VISE, use the full installer below. For launcher-managed TVSound.asi installations pass `-Staged` on update and restore.

![City themes and channel artwork](docs/Cities.png)

### New HUD

![Live TV channel logo, playback status, brightness and volume](docs/LiveHUD.png)

*Player preview with the Essaouira wallpaper in place of broadcast footage.*

| Channel guide | Radio |
| --- | --- |
| ![TV stations](docs/Guide.png) | ![Radio controls](docs/Radio.png) |

## Install

**[Download Moroccan TV v1.3.0 for Windows x64](https://github.com/MSGCLOSE/Moroccan-TV/releases/download/v1.3.0/Moroccan-TV-v1.3.0.zip)** · [Release notes and checksums](https://github.com/MSGCLOSE/Moroccan-TV/releases/latest)

Extract the whole installer ZIP first. GitHub’s automatic source archives omit the compiled renderer packs. These are unofficial community builds. Back up your progress before changing a runner.

1. Close the game, TV player and port launcher.
2. Drag your port folder, **vodka.exe**, **larp.exe** or standard launcher shortcut onto **setup.cmd**. Alternatively, double-click setup and select the runner. The base game executable does not contain the renderer.
3. Read the summary and choose **Yes**. Setup backs up files it changes and offers the matched renderer, VISE 0.9.8, WebView2 and FFmpeg as needed. Only install trusted software. Setup downloads missing dependencies when approved. Internet access is required for downloads and streaming.
4. Use the **Moroccan TV desktop shortcut** that setup creates, or open **Play-Moroccan-TV.cmd** next to your runner. For LARP More Better look in **bin**. Close other launcher instances first. Turn on a TV in story mode, wait for the original programme and press **F8**. Ctrl + F8 returns to the original broadcast.

Drag the same folder onto **check.cmd** for a read-only check. It reports which packages are missing and whether setup can add the renderer. Check does not install anything.

## TV browser filtering

This release includes [full uBlock Origin 1.78.2](https://github.com/gorhill/uBlock/releases/tag/1.78.2) for Chromium, with its GPL license inside the original ZIP. On first launch the player verifies the package and extracts it under the TV profile directory in LocalAppData. The extension can read and filter websites in that profile. It leaves your regular browser alone. Restore removes the game copy and keeps the local profile and extension cache.

After F8, look in TV-Maroc/Native.log for "uBlock Origin 1.78.2 enabled in TV browser". If loading fails the player logs the error and continues without filtering. The test used simulated requests. Ads embedded in a stream may still play.

## Compatibility

| Windows runner | Setup action |
| --- | --- |
| Stock VODKA 0.9.0, 0.9.1 and 0.9.2 | Matches the exact executable fingerprint and stages a TV-enabled build of the same version. |
| MSGCLOSE local VODKA 0.9.2 XeSS 3× | Preserves the separate XeSS build and adds the TV bridge. |
| LARP More Better 0.8.1 | Select the parent folder. Both recognized CPU variants use the universal x86-64-v3 renderer while installed. Restore returns both originals. |
| MSGCLOSE LARP More Better 0.8.1 XeSS 3× | Drop the launcher shortcut, port folder or `bin\larp.exe` on setup.cmd. The matching TV build keeps XeSS 3×. |
| LARP Series S/X | Includes matching Standard (8fdce55), Combined Optimizations and Mod Loader builds, plus Series S original, Series S OptiScaler NR (26f9a8e) and Series X (2026-12-06). |
| Custom HD and legacy TV-enabled runners | Keeps the existing bridge. Legacy needs the renderer log. |
| Other builds and forks | Stops before replacing an unknown runner. See BUILD.md for adapting the source. |

Playback was confirmed on LARP More Better 0.8.1 XeSS 3×. Stock VODKA 0.9.2 and LARP More Better 0.8.1 passed setup and restore tests. A file check cannot guarantee playback. Use offline story mode only. No game or saves are included. A launcher update can replace a custom renderer. Never rename a different build to force a match.

### Launcher setup

Drag your port folder onto **check.cmd** first. This checks local compatibility without installing anything. For Series releases with one startup script, setup detects `series-s.cmd` or `series-x.cmd` above the bin folder. If you keep both scripts together, specify the one you use with `-Launcher`. A release name alone does not identify a compatible executable. The original SHA-256 must match an entry in `renderers/catalog.json` unless the runner already includes a supported TV bridge.

The generated command sets TV_MAROC_NATIVE=1 and starts the matching launcher when found. For custom batch launchers use setup.cmd "D:\Port\vodka.exe" -Launcher "D:\Port\MyStart.cmd" with the required flags. For a noninteractive install specify -InstallRenderer, -InstallVISE, -InstallWebView2 and -InstallFFmpeg as appropriate. Only use -Staged for a launcher that already stages TVSound.asi. Pass -Staged on restore as well.

### Undo the installation

Close the game and player. Run **restore.cmd** from the same extracted package and choose the same game executable. Each run undoes one installation. It restores previous files and removes files added by setup, including the generated launcher and any decoder copied by setup. Backups and replaced files stay in **MoroccanTV-backups**. Your saves, browser profile, logs and runtime preferences stay on disk. Use your original launcher again. Setup-installed VISE files are removed on rollback. If the core, loader or profiles changed later, restore stops to protect them. Use `restore.cmd "D:\Port\larp.exe" -KeepVISE` to retain those files and remove TV only. Microsoft WebView2 is a shared runtime and remains installed.

## Make your own lineup

Edit the files **in the installed TV-Maroc folder** using Notepad. Save them as UTF-8. Close the player with Ctrl + F8 and reopen with F8 to reload.

| File | What to put inside |
| --- | --- |
| Channels.txt | One TV feed per line. Direct HLS playlists, MP4 and WebM are supported. Existing SNRT event links are also recognized. |
| Radio.txt | One HTTPS radio feed per line. Use direct audio or HLS links. |
| StationArt | The kit includes 11 station icons. Add optional PNGs named after the station, for example `Hit Radio.png`. Missing art shows the station number. |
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
| Left / Right in a station list | Add or remove a favorite |
| Settings → City | Left / Right changes the wallpaper and accent colors |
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

## Custom launchers

The plugin now sets `TV_MAROC_NATIVE=1` inside the game when VISE loads it. The generated shortcut also sets it before startup for runners that initialize video early. Keep the existing working directory, game path, save path and launch arguments. Set this variable **before** starting the game. Legacy users must also send the runner's standard error to the file named by `MOROCCAN_TV_LOG`. Use one log per running game.

```bat
set "TV_MAROC_NATIVE=1"
set "MOROCCAN_TV_LOG=%CD%\moroccan-tv.err"
rem Append 2>"%MOROCCAN_TV_LOG%" to your usual runner command.
```

Setup also writes `Play-Moroccan-TV.cmd` beside the executable. It accepts the runner's original command-line arguments and sets both variables. It cannot guess a custom launcher's arguments. Keep the existing launcher if it already sets these variables.

**Staged install** · Only for launchers that temporarily copy `TV-Maroc\TVSound.asi` to `plugins\TVRoom.asi` at startup and retire it on exit. Run `setup.cmd "D:\Game\vodka.exe" -Staged` and use the same arguments with check.cmd and restore.cmd. Do not load both copies.

## Troubleshooting

- **F8 does nothing** · Check the game's vise.log for TVRoom, then TV-Maroc\Native.log. Confirm that you selected the right game executable and that no other TV plugin is running.
- **Sound with normal ads** · Close the game and launcher completely, then start from the Moroccan TV shortcut. Look for `TVRoom native picture enabled` in vise.log and `Native TV connected` in TV-Maroc/Native.log after F8. On legacy builds verify the log path and try Ctrl + F6 to cycle active decoders while watching. The HD lock can also replace another matching in-game video during a session.
- **No radio** · Check the decoder path and the station URL. Press Enter to retry.
- **Login or chat blocked** · Some sites restrict embedded browsers. Sessions are stored locally under `%LOCALAPPDATA%\TVMaroc\SmartTV\Profile`. Do not share this folder or record private messages or passwords.
- **Performance** · Video decoding and browser capture use CPU, RAM and GPU resources. Close the player with Ctrl + F8 when finished.

## Developers

See [BUILD.md](BUILD.md) for source, tests and porting notes. See [THIRD_PARTY.md](THIRD_PARTY.md) for dependency details. The player and plugin are unsigned. Review the source before running third-party software.
