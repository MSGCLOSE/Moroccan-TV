# Building Moroccan TV

Developer builds write TVRoom.exe and TVRoom.asi to the build folder. The verified installer payload stays unchanged. For installation use setup.cmd. Use Windows x64, .NET Framework 4.8, MSVC 2022 x64 with the Windows SDK and a compatible VISE source checkout. The original SDK headers came from the VISE 0.9.1 source tree. The plugin expects the VISE native tracer API. See [VISE](https://github.com/letilav0/VISE).

From an x64 Native Tools Command Prompt at the project root, run

```bat
set "VISE_SOURCE=D:\src\VISE"
build.cmd
```

Use `build.cmd player` to compile only the C# player. The three Microsoft DLLs beside TVRoom.exe are the x64 WebView2 loader and .NET Framework assemblies. After changing any payload file regenerate the checksums from the project root in PowerShell.

```powershell
$base = (Resolve-Path .\payload).Path
Get-ChildItem $base -File -Recurse | ForEach-Object {
  (Get-FileHash $_.FullName).Hash + '  ' + $_.FullName.Substring($base.Length+1)
} | Set-Content .\SHA256SUMS -Encoding ASCII
```

## Files

- src/TVRoom.cpp handles the VISE bridge, TV location, game audio, focus and F8. The plugin passes the host PID to the player, which checks the executable directory.
- src/Player.cs hosts the animated menu, WebView2, audio decoder interface, input and frame pipeline.
- src/Catalog.cs loads the editable lists and startup audio. The player takes a 16-bit PCM WAV with a standard 44-byte header.
- src/Legacy.cs converts HD frames and selects a legacy decoder using the runner log.
- payload/TV-Maroc/web contains the HLS player. Only add trusted URLs. Keep personal access tokens out of public catalogs.
- src/renderer contains a Rust module and a source adapter. No game binary or proprietary assets are included.

## Adding support to a port

Work on a clean **copy** of a matching Rust runner source tree. The script checks for a specific larp-gpu texture upload layout. It changes only the source copy, never a built executable. From the project root in PowerShell, check the layout first.

```powershell
.\src\renderer\Enable-TV.ps1 -SourceRoot D:\src\runner
.\src\renderer\Enable-TV.ps1 -SourceRoot D:\src\runner -Apply
```

Review the changes, follow that fork's build instructions and use the resulting executable in a separate test installation. Keep the original runner. The script backs up texevents.rs beside the source. Restore that file and remove only the newly added maroc_video.rs to undo the patch. If the layout check fails, use a maintainer-reviewed port. Do not copy a runner from a different game build.

The HD bridge reads Y, Cr and Cb 4:2:0 frames at 1920 × 1080 from the per-process TVMarocHD pipe. It uses the selected decoder or the room lock for matching 1920 × 1088 TV uploads. Legacy uses TVMarocRC4 with three 640 × 360 planes. Renderer, working VISE API, compatible TV events and the correct launcher environment are all required.

## Tests

```powershell
.\tests\Smoke.ps1
rustc --edition=2021 --test tests\frames.rs -O -o .\frames.exe
.\frames.exe
```

The smoke suite uses disposable fixtures in the Windows temporary directory. It does not start the game. It checks the two pipe markers, configuration, frame conversion, installation, repeated upgrades, rejection of incompatible runners and rollback. The Rust test checks Y/Cr/Cb, padding, stale frames, wrong dimensions and decoder selection.

Before declaring a new port supported, test a copied save. Start near a playing TV. Check F8, the startup sound, return to Home, the original broadcast, moving out of the room, radio switching, typing focus and game exit. Repeat with the renderer disabled to check normal game playback.

## Renderer packs

The installer ZIP includes the compiled packs. To run setup from a source checkout, copy the matching release's compiled .bin files into renderers alongside catalog.json. [Renderer sources and instructions](https://github.com/MSGCLOSE/Moroccan-TV/releases/download/v1.2.0/Renderer-source-v1.2.0.zip) are provided separately. Use the matching source folder in that archive for a rebuild. Do not apply the adapter twice.

The v1.3.0 renderer packs are unchanged from v1.2.0. The update ZIP omits these packs. The Home interface, city illustrations and menu sound player are in src/OS.cs, src/Cities.cs and src/MenuAudio.cs.
