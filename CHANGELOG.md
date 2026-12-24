# Release notes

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
