# Release notes

## v1.3.0

**Already have Moroccan TV?** Download [Moroccan-TV-Update-v1.3.0.zip](https://github.com/MSGCLOSE/Moroccan-TV/releases/download/v1.3.0/Moroccan-TV-Update-v1.3.0.zip). Extract it into a separate folder. Close the game, TV player and launcher. Drag the VODKA or LARP port folder onto **update.cmd** and confirm the destination. Repeat for each installation. Keep using your existing Moroccan TV shortcut. Run **restore.cmd** on the same port to undo one update.

**First install or changed runner?** Extract [Moroccan-TV-v1.3.0.zip](https://github.com/MSGCLOSE/Moroccan-TV/releases/download/v1.3.0/Moroccan-TV-v1.3.0.zip) and use **setup.cmd**. The full installer includes the same renderer packs as v1.2.0. [Renderer source](https://github.com/MSGCLOSE/Moroccan-TV/releases/download/v1.2.0/Renderer-source-v1.2.0.zip) remains available. Use offline story mode.

### What changed

- Press **F8** near a playing TV. Choose **Settings → City** to try six animated Moroccan landmarks. The channel banner, controls and radio follow your city colors.
- Browse 25 TV channels and 11 radio stations with logos. Save favorites, revisit recent stations and switch between English and French menus.
- Home keeps the startup chime and navigation sounds without looping background music.
- Fixed game broadcast audio leaking through on manually positioned TVs. **Ctrl + F8** returns to the game broadcast.

### New HUD

![Live TV channel logo, playback status, brightness and volume](docs/LiveHUD.png)

*Player preview with the Essaouira wallpaper in place of broadcast footage.*

| Channel guide | Radio |
| --- | --- |
| ![TV stations](docs/Guide.png) | ![Radio controls](docs/Radio.png) |

### Verification

The audio fix was confirmed in-game on LARP More Better 0.8.1 XeSS 3×. Upgrade, player checks and rollback passed on copies of VODKA 0.9.2 and LARP More Better 0.8.1 XeSS 3×. VODKA gameplay still needs confirmation. The updater preserves existing station lists, volume settings, launchers and browser profiles. No game saves or browser sessions are bundled.

## v1.2.0

**Moroccan TV now blocks ads by default** in its embedded browser using full uBlock Origin 1.78.2. In controlled tests for YouTube, Twitch and Kick, ad requests were blocked while ordinary images loaded. Ads embedded in a live stream can still appear.

**Compatibility**
- In-game playback confirmed on LARP More Better 0.8.1 with XeSS 3×.
- Stock VODKA 0.9.2 and stock LARP More Better 0.8.1 passed installer and rollback tests. In-game playback on those exact stock builds still needs confirmation.
- Added matching packs for VODKA 0.9.0, LARP Series S/X variants and LARP More Better 0.8.1 XeSS 3×. Setup checks the executable before replacing it.

**Installing or updating**
Download **Moroccan-TV-v1.2.0.zip** below and extract the whole ZIP. Close the game and launcher, drag the port folder onto **setup.cmd** and review the prompt. Start with the new Moroccan TV shortcut. Turn on an in-game TV and press **F8**. Press **Ctrl + F8** to return to game broadcasts.

The plugin now enables the picture connection at startup to fix sound with no picture. The filter runs in the TV profile and can read and filter sites opened there. Your regular browser stays separate. To undo, close the game and drop the port folder onto **restore.cmd**.

[Installation guide](https://github.com/MSGCLOSE/Moroccan-TV#install) · [uBlock Origin source](https://github.com/gorhill/uBlock/tree/1.78.2)

For developers, Renderer-source-v1.2.0.zip includes the corresponding modified renderer sources. GitHub's automatic source archives omit compiled renderer packs.

## v1.1.0

**Windows x64 · Offline story mode · MSGCLOSE**

Download **Moroccan-TV-v1.1.0.zip**, extract it, close the game and launcher, then drag the port folder or launcher shortcut onto **setup.cmd**. Review the changes before accepting. Launch from the new desktop shortcut and press **F8** near a playing TV. **Ctrl + F8** restores the game broadcast.

- Matches specific VODKA 0.9.1, 0.9.2, XeSS 3× and LARP More Better 0.8.1 executables by SHA-256. These optional renderer builds are unofficial. Unknown unmodified runners are left alone.
- Handles TV audio changes when the game rotates ad feeds. Includes artwork for 11 radio stations.
- Run **check.cmd** for a read-only check or **restore.cmd** to undo an installation. Keep the backup folder.
- VISE and FFmpeg are available as separate setup downloads. Internet access is required for missing dependencies and live services. No game files, saves or account data are included.

Use the installer ZIP for setup. Renderer-source-v1.1.0.zip contains the corresponding renderer sources for developers. See the [installation guide](https://github.com/MSGCLOSE/Moroccan-TV#install) for limitations.

## v1.0.0

**Windows x64 · Offline story mode · Created by MSGCLOSE**

[Install and undo](https://github.com/MSGCLOSE/Moroccan-TV#install) | [Compatibility](https://github.com/MSGCLOSE/Moroccan-TV#compatibility) | [Controls](https://github.com/MSGCLOSE/Moroccan-TV#remote)

Download Moroccan-TV-v1.0.0.zip below, extract it and run **setup.cmd** with the game closed. Select your story runner. Open **Play-Moroccan-TV.cmd** and press **F8** at a playing TV. Run **restore.cmd** to undo the game-folder installation.

- Requires a Moroccan TV-enabled HD or legacy renderer. Stock executables without the bridge need a source rebuild.
- Guided setup offers VISE 0.9.8 for clean 1.0.2.1 installs, Microsoft WebView2 if missing and FFmpeg 9.1 for radio. Shared WebView2 stays installed after rollback.
- Includes 25 editable TV entries and 11 radio stations. Feed availability varies. Player and plugin binaries are unsigned.
- Tested in isolated Windows folders with both renderer markers, real VISE and FFmpeg downloads, launcher forwarding, rollback and conflict checks. WebView2 was already present. First-time runtime installation and live gameplay on other ports remain unverified.

## v1.0.0-beta.2

- Run setup.cmd for guided installation on compatible Windows x64 story builds. It detects nearby runners, checks the TV bridge, VISE file and WebView2, and selects HD or legacy mode.
- Choose your existing batch launcher or direct launch. Start with Play-Moroccan-TV.cmd and press F8 at a playing TV.
- Reuse a local radio decoder or select a standalone ffmpeg.exe. No automatic downloads.
- Run restore.cmd with the same executable to undo the latest installation. Keep the extracted package and backup folder.
- Fixed first installation of the legacy renderer when the TV folder does not exist yet.

## v1.0.0-beta.1

First public beta of Moroccan TV by MSGCLOSE.

- Open the animated zellige Home screen with F8, or return to the original broadcast with Ctrl + F8.
- Edit 25 TV channels and 11 radio stations in two text files. Optional radio artwork follows station names.
- Use the virtual remote for YouTube, Twitch, Kick and Discord. Sign-in availability depends on the provider.
- Set the startup sound level from 0 to 100.
- Check compatibility, install with automatic backups and restore the previous files.

### Before you play

Use a TV-enabled Windows story runner with VISE and WebView2. Run check.cmd first. Radio also needs FFmpeg. Stock runners without a TV bridge require a source build.

### Test coverage and limits

Local tests cover both pipe formats, frame conversion, custom lists, installation, updates and rollback. Game support varies by port. Live feeds can change or be restricted by region. Simultaneous TV screens may share a picture. The original player and plugin binaries are unsigned.
