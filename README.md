# ibar

A compact, dark music player for foobar2000 on Windows. Browse a shelf of albums while the current track keeps playing, inspect a sleeve in 3D, or follow synced lyrics beside the track list.

[![ibar in 4K with ROSALÍA’s LUX in Cover Flow, the track list and synced lyrics](ibar-player.png)](https://raw.githubusercontent.com/ericyn/ibar/main/ibar-player.png)

[Install ibar](#set-up-another-pc) · [Player controls](#using-the-player) · [Open the 4K screenshot](https://raw.githubusercontent.com/ericyn/ibar/main/ibar-player.png)

## Cover Flow

Browse with the wheel, slider or arrow keys while the current song keeps playing. Click a sleeve to see its tracks or double-click to play the album.

[![Cover Flow with Tame Impala’s Currents centered above the navigation rail](ibar-shelf.png)](https://raw.githubusercontent.com/ericyn/ibar/main/ibar-shelf.png)

| 3D album viewer | Synced lyrics |
| --- | --- |
| [![Miles Davis’s Kind of Blue tilted above the cover, disc and booklet thumbnails](ibar-viewer.png)](https://raw.githubusercontent.com/ericyn/ibar/main/ibar-viewer.png) | [![Expanded lyrics for Reliquia with the active line in white on a background drawn from the album colors](ibar-lyrics.png)](https://raw.githubusercontent.com/ericyn/ibar/main/ibar-lyrics.png) |
| Right-click a cover to inspect the sleeve. Drag to turn it or browse the scans below. | Open Lyrics and press **L** to expand. Click a line to jump to that part of the song. |

## Set up another PC

1. Install [foobar2000 for Windows](https://www.foobar2000.org/download) x64 with the Default User Interface. Install [WebView](https://www.foobar2000.org/components/view/foo_uie_webview) from Preferences → Components, then restart foobar2000. The source setup used foobar2000 2.26.4 and WebView 0.2.1.0.
2. Add the folder containing your FLACs to Preferences → Media Library. Let foobar2000 index the tracks, then exit it completely.
3. [Download ibar](https://github.com/ericyn/ibar/archive/refs/heads/main.zip) and extract the archive. Review the scripts before running them. If Windows marks the ZIP as downloaded, use Properties → Unblock on the trusted ZIP before extracting.
4. Open PowerShell in the folder containing `Install.ps1`. For your Windows Music folder, run

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Install.ps1
   ```

   For a different folder, use the same path you added to the Media Library.

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Install.ps1 -MusicDir "D:\Music"
   ```

5. Start foobar2000. If the old layout still appears, import `%APPDATA%\foobar2000-v2\ibar\ibar.fth` in Default User Interface preferences. The first play from the library creates the internal **Cover Flow Library** autoplaylist.

The installer assumes the standard x64 profile at `%APPDATA%\foobar2000-v2`. Use `-ProfileDir` for a different profile containing the WebView component. The installer builds the native layout with this PC’s paths, saves an existing layout as `ibar\previous.fth`, and refuses to overwrite an existing ibar folder. It compiles the scanner locally with the .NET Framework 4.x compiler. The theme runs inside foobar2000 and uses its playback engine.

## Using the player

| Action | Control |
| --- | --- |
| Browse without interrupting playback | Scroll, drag the rail or use ← and → |
| See an album’s songs / play from the beginning | Click / double-click the cover |
| Change the shelf height | Drag the divider, double-click to reset |
| Switch library views | Albums, Artists, Songs, shelf and grid controls |
| Search | Ctrl+F |
| Inspect the sleeve | Right-click a cover or click the small now-playing artwork |
| Tilt, turn and browse artwork | Move or drag the pointer, F for the back when available, ← and → for more images |
| View track details and available playback stats | Right-click a song |
| Follow lyrics | Open Lyrics, press L for the expanded view or V for the music-reactive background |
| Preview a seek or adjust volume | Hover the rails, then click or drag |

## Bringing your library across

- **Tracks and images** — Copy your music separately. Keep album folders together, including Disc 1 and Disc 2. The scanner reads FLAC tags, embedded covers, folder artwork, alternate covers, back covers, disc images and booklet pages. Use one FLAC per song. A combined disc image isn't split by the theme.
- **Offline lyrics** — Place UTF-8 `.lrc` files beside the tracks with matching basenames, or use `Artist - Title.lrc` in the profile’s `lyrics` folder. Plain `.txt` and embedded lyric tags are also supported. To reuse a local cache, copy your own profile’s entire `lyrics` folder privately, including the LRCLIB index and revision file. Keep paths relative to the music root unchanged. The theme does no online lookup.
- **Settings** — Edit `settings.json` before installing for the starting view (`shelf` or `tiles`), shelf height in pixels (0 for automatic), breathing effect and lyrics visibility. The exported native album art search patterns are included for reference in front, back, disc and artist groups (IDs beginning F1E6, CB55, 3DBA and 9A65). Apply those manually under Preferences → Display if needed. The scanner has its own artwork lookup. The installer leaves foobar2000’s settings database alone.
- **Extras** — Playback Statistics provides play counts. OpenLyrics and MusicBrainz Tagger can be installed separately for managing lyrics and tags. Personal playlists, listening history, cached credits, plugin settings, music, lyrics and artwork stay on your PC. The bundled Microsoft Fluent Web Components build is covered by [its MIT license](Fluent-LICENSE.txt).

## Scanning, testing and removal

The installer starts a local folder watcher and creates **ibar Library** in your user Startup folder. Use `-NoStartup` to index once without starting a background process or creating the shortcut. In that mode, refresh manually with

```powershell
& "$env:APPDATA\foobar2000-v2\ibar\LibraryWatch\LibraryWatch.exe" --once
```

Run `powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Test.ps1` to test an isolated build, paths, FLAC metadata indexing and layout checksums. The test prints the disposable directory it created. To preview a build without activating it, run the installer with `-StageOnly -ProfileDir` and a new directory path.

To remove ibar, exit foobar2000, stop the ibar copy of LibraryWatch.exe in Task Manager and remove **ibar Library** from `shell:startup`. Restore `ibar\previous.fth` as the profile’s `theme.fth` if saved, or select another layout. Move the ibar folder aside after restoring. Keep your music and lyrics folders.
