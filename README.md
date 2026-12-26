# StageTourDrumsBridge

A low-latency Windows MIDI bridge for the Stage Tour drum kit, designed for Superior Drummer 3 and other MIDI-compatible drum instruments.

**Current desktop version: 0.18.0 (experimental)**

Play your kit without Joystick Gremlin, vJoy, MJoy or loopMIDI running in the background. The bridge reads the physical controller in PC 2 mode and sends MIDI through Windows MIDI Services. A loopMIDI fallback is still available.

## Features

- Native Windows desktop application with dark mode.
- Four drum pads, three cymbals, kick pedal and hi-hat opener.
- Default event-driven direct HID playback, with 1 kHz fast and balanced joystick polling as fallbacks.
- Snare-based controller detection and optional automatic start.
- Saved controller, MIDI output, pedal and polling preferences.
- Open/closed hi-hat articulation and natural closing behaviour (verified in SD3).
- Live hit count, session timing statistics and raw joystick diagnostics.
- In-app executable updates with SHA-256 integrity verification, previous-version backup and automatic restart (introduced in 0.5.2).
- Lightweight Windows x64 development builds; compressed standalone reserved for the final v1.0.0 release.

## Download

- [Desktop releases](https://github.com/unreal3r/StageTourDrumsBridge/releases) — choose **StageTourDrumsBridge.exe** (compressed standalone) or **StageTourDrumsBridge-Lightweight.zip** (extract the executable, requires .NET 8 Desktop Runtime x64). The raw Lightweight.exe asset is for the updater; if downloading it manually, rename it to StageTourDrumsBridge.exe.
- [Windows build artifacts](https://github.com/unreal3r/StageTourDrumsBridge/actions) — alternative for testing development builds.
- [Ready-to-play Superior Drummer 3 project](presets/SD3/Stage%20Tour%20Drum%20Kit.sd3p)

The executables are unsigned and experimental. Only download them from this repository. The standalone build needs no separate runtime. The lightweight build requires the [Microsoft .NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/8.0), not just the base runtime. Both editions share the same local settings and profiles.

## Requirements

- Windows 11 x64 with a compatible Windows MIDI Services installation, or a working loopMIDI port as a fallback.
- Stage Tour drum controller connected to the PC, powered on and in **PC 2 mode**.
- A MIDI-compatible drum instrument such as Superior Drummer 3.
- Cymbal expansion and second pedal are optional for the corresponding articulations.

## Application icon (0.15.1)

The executable, main window and system tray now use a custom midnight-blue icon with red, yellow, blue and green pads, the middle two raised. Seven icon sizes (16, 24, 32, 48, 64, 128 and 256 pixels) are embedded in both editions.

## First-run setup wizard (0.15.0)

New installations without a settings file open a three-step setup wizard: controller connection and advisory joystick detection, MIDI endpoint availability, then pedal/automatic playback/tray/startup preferences. Existing installations retain settings and skip the wizard automatically. Stop the bridge and click Setup to revisit it. The optional Create native port action asks for confirmation, locates the installed Microsoft midi.exe on PATH, lists existing loopbacks, and creates Stage Tour Native only when not already detected. It never installs drivers, removes endpoints, or changes the drum instrument. If no endpoint or kit is available, setup can still finish; connect or configure later. Cancel leaves the chosen preferences unapplied, although a previously confirmed endpoint creation is not undone. Joystick enumeration is advisory and does not identify a specific kit; live HID identification still uses the red snare. Windows startup and the MIDI CLI depend on the local Windows configuration. Both distribution editions use the same wizard.

## Quick start

### 1. Configure MIDI (one-time setup)

For the native connection, install the compatible official [Windows MIDI Services tools and transports](https://github.com/microsoft/MIDI/releases) if needed. The exact components available depend on your Windows build.

In Command Prompt:

```cmd
midi basic-loopback list
```

If a port named Stage Tour Native does not already exist, create it:

```cmd
midi basic-loopback create --name "Stage Tour Native" --save-to-config
```

Check the list again. Do not create duplicate endpoints. The native connection has been hardware-tested on Windows 11 26H2 with the Microsoft tools installed. Other builds are not yet validated.

Alternatively, create a port named Stage Tour Drums in loopMIDI and keep loopMIDI running. This is only needed if the native option is unavailable.

### 2. Start the bridge

1. Close any old bridge instance, MJoy or Joystick Gremlin.
2. Connect and power on the kit in PC 2 mode.
3. Launch StageTourDrumsBridge.exe from a writable folder.
4. Hit the red snare when prompted to identify the controller. With automatic start enabled, playback begins after detection.
5. Select Stage Tour Native as MIDI output, or Stage Tour Drums for the fallback.
6. Direct HID is enabled by default. Uncheck it to use legacy fast or balanced polling.

Use Stop to finish a session and view polling statistics. If the kit is not detected, check power and PC 2 mode, then use Refresh or Detect by snare.

### 3. Configure Superior Drummer 3

1. Download the [Stage Tour Drum Kit.sd3p](presets/SD3/Stage%20Tour%20Drum%20Kit.sd3p) project.
2. In SD3 standalone, open the project via File > Open Project.
3. Go to Settings > Audio/MIDI Setup > MIDI Device. Rescan if necessary and enable Stage Tour Native (or Stage Tour Drums for the fallback).
4. Leave MIDI channel set to Any or 1. Leave existing audio settings unchanged.
5. Play the drums!

The included project uses SD3's default MIDI mapping with the additional low tom configured. A custom MIDI mapping preset is not required for this setup. Users need their own licensed Superior Drummer 3 and core sound library; no sample libraries are distributed here.

See the [SD3 setup guide](presets/SD3/README.md) for additional mapping details.

## Acoustic sound pack (0.18.0)

Enable Standalone drums, stop playback and click Download acoustic kit. The app downloads Audizer's 54 MB Big Rusty WAV archive with explicit consent, verifies the published SHA-256, extracts ten hard-hit recordings and the license to local application data, and selects Big Rusty. Source: https://audizer.com/free-drum-kits/big-rusty/ (CC0 1.0; original recordings Karoryfer Samples, stereo mix Audizer). Sound files remain separate from application updates. Generated test sounds remain selectable. The stereo mixer preloads mono/stereo PCM16/24/32 or float32 WAV and linearly resamples to the audio endpoint rate. No disk reads during playback. Fixed hard-hit samples are intentional because velocity is not available from the hardware. Custom mapping and additional presets follow later. The download and real archive contents require end-to-end testing.

## Standalone drum audio (0.17.0)

Stop playback, enable Standalone drums, choose an audio output and master volume (0–100), then Start or Virtual kit. No MIDI endpoint or SD3 is needed. The physical standalone path uses Direct HID; legacy polling remains available in MIDI mode. Generated placeholder sounds cover all pads, cymbals and pedal closure. The shared WASAPI renderer requests the minimum engine period and falls back to ordinary shared mode if unavailable. Its bounded mixer supports 64 overlapping voices, a 256-event queue and a short fade for open hi-hat choking. Audio is rendered on a dedicated thread, with diagnostics in Test mode. No third-party samples or licenses are required yet. Actual audio latency, timbre and device compatibility need hardware validation. Master volume applies at session start. Exclusive audio, custom samples, presets, macOS and YARG remain future work.

## Manual MIDI initialization (0.16.2)

Click Initialize MIDI next to the MIDI output selector when Stage Tour Native is missing. This explicit action checks the existing port, uses the installed Microsoft MIDI CLI to list and create the native endpoint only if absent, and waits up to ten seconds for Windows to expose it. It selects and saves the native output when available; click Start afterward. No automatic endpoint creation or idle MIDI polling is performed. Existing recovery checkbox settings are ignored. Refresh still enumerates existing ports, and normal hardware reconnect behavior remains. Initialization does not install drivers or restart services. If it fails, the status and Test mode log report the error.

## Recovery and updater fix (0.16.1)

Opted-in native MIDI recovery now runs while idle as well as while waiting for Direct HID playback, without requiring Start. Update is available while waiting for a missing port (except during an active recovery command). The updater accepts renamed published executables and preserves their path; Windows startup does too. Recovery errors remain visible, and the CLI list is searched without truncation. Existing versions with the filename restriction need a one-time manual update if renamed. Windows endpoint persistence and actual recovery remain hardware/system validation items.

## Virtual kit and shared input mapping (0.16.0)

Stop physical playback and open Virtual kit. Click the pads or use A/S/D/F for snare and toms, Q/W/E for cymbals, Space for kick, and Shift for an open hi-hat (release closes it). The pedal shape or Toggle hi-hat button toggles the virtual pedal. Simulate 16 hits generates 16 snare strikes plus four kicks. The virtual session can run without MIDI or hardware (visual only), or send the selected profile to an available MIDI endpoint. It never runs concurrently with physical playback. The platform-neutral DrumInput contract and note mapping are shared by both physical paths and virtual input, with regression tests. Built-in audio is not yet implemented; macOS and YARG remain future work.

## Development distribution (0.15.2)

Development builds publish only the lightweight executable and ZIP. The standalone build is reserved for the v1.0.0 tag. The new lightweight updater uses a separate update channel; existing 0.15.1 or earlier lightweight users must manually install 0.15.2 once, after which lightweight updates resume automatically. Existing standalone users remain on their last published release until the final release. No runtime or MIDI settings change.

## Distribution editions (0.14.1)

Both editions are built from the same source, with one decoder regression test run per workflow. The standalone executable bundles the compressed runtime; the lightweight executable uses an installed .NET 8 Desktop Runtime. The window title identifies the edition. The update manifest retains the original sha256 field for backward compatibility and adds lightweightSha256. Updates stay on the installed edition. Existing installations update to compressed standalone automatically. To switch editions, exit the bridge completely using tray Exit, download and extract the desired edition, replace the executable at its existing path (keep a backup), and launch. The filename must remain StageTourDrumsBridge.exe so startup registration and the updater continue to work. Build output logs actual executable sizes. Both editions still require the same MIDI setup. No latency or decoder changes.

## System tray and Windows startup (0.14.0)

The tray icon is available whenever the desktop bridge runs. Double-click or choose Open application to restore it; Start bridge and Stop bridge control normal playback, and Exit shuts it down. Minimise to system tray and Close to system tray are separate opt-in preferences, off by default. Start with Windows is also opt-in: it registers the current published executable in the current user's Run registry key, without administrator privileges. Keep the executable in a permanent folder. Windows startup launches hidden to the tray and respects the existing auto-start playback preference. Disable and re-enable startup if the executable is moved. Actual Windows sign-in startup is subject to OS startup policy. Capture and update operations are guarded; the updater performs a real exit even when close-to-tray is enabled. Hidden windows skip live-kit rendering updates. Windows shell tray behavior and startup registration require hardware validation.

## Input accuracy (0.13.0)

The original tester reported successful v0.13.0 hardware checks. Two reported sessions averaged 0.005 ms HID dispatch and 0.050–0.051 ms MIDI API calls, with three ambiguity-suppressed edges in one session and no retrigger filtering. Sessions differed in workload; these observations do not establish improved snare-roll accuracy or confirm suppressed hits were ghosts.

The Direct HID decoder now has deterministic edge decoding and standalone regression tests, including all 1,048,576 two-report transitions of the 10-bit state space against the legacy decoder. GitHub Actions runs the tests before publishing. Default behavior is preserved. In Test mode, conservative mixed tom/cymbal decoding is an opt-in heuristic for cross-product ghost hits caused by shared color and qualifier bits. It can also suppress genuine simultaneous strikes, so compare against the default. Fully ambiguous simultaneous reports cannot be uniquely decoded. Optional per-pad retrigger filtering (0–50 ms, default 0) suppresses rising edges within the selected time after the last accepted strike; this can suppress real fast rolls. Both settings persist and apply to normal Direct HID playback even with Test mode collapsed; neither applies to acoustic tests or legacy polling. Stop to see ambiguity and filtered-edge counts. Replay HID CSV compares baseline and conservative decoding with the chosen filter offline, separates devices, and sends no MIDI. Replay assumes capture arrival times and does not establish physical strike ground truth. Velocity remains fixed; no artificial velocity estimation is introduced.

## MIDI profiles (0.12.0)

The original tester reported all tests passed through 0.12.4. Version 0.12.4 normalizes main-window button sizes after DPI scaling: 30 logical pixels for ordinary rows and 34 for Start/Stop/Update (or taller if required by adjacent input controls), text-measured widths and centered row alignment. Native HiDPI rendering and dark selector styling remain enabled.

Version 0.12.3 adds dark borders and arrow areas to closed dropdown selectors, retaining native selection, keyboard navigation and owner-drawn list items. Windows popup framing and scrollbars may still use system styling; visual validation is pending.

Version 0.12.2 enables PerMonitorV2 DPI awareness before creating the desktop UI, DPI autoscaling on the main window and profile editor, DPI-aware content fitting, and grid-fitted antialiased live-kit text in logical pixel units. This avoids relying on Windows bitmap stretching when DPI awareness is active. High-DPI and mixed-monitor layout still require Windows validation.

Version 0.12.1 improves disabled-control contrast in the main dark-mode window. Disabled buttons, checkboxes and combo-box text use a readable muted grey; unavailable controls remain noninteractive.

Stop playback and select a profile from the main window. Stage Tour / SD3 is the protected original mapping. New copies the selected profile into an editable custom profile; Edit and Delete apply to custom profiles only. Configure all ten articulations (including open hi-hat and pedal close), MIDI channel 1–16, fixed velocity 1–127 and requested note duration 1–500 ms. Actual note-off timing depends on the engine timer; pedal close remains an immediate note-on/off. Both input engines use a session snapshot; edits are disabled during playback and reconnect attempts. Audio diagnostics and console playback use the original mapping. Custom profiles are stored locally in profiles.json and selected profile in settings.txt. Existing settings migrate to the original mapping. Third-party instrument-specific presets are not yet validated; create a custom profile using the instrument's MIDI chart. Duplicate note assignments are allowed, but overlapping hits on the same note may choke each other.

## MIDI mapping

| Input | Note | Articulation |
|---|---:|---|
| Red pad | 38 | Snare |
| Yellow pad | 48 | Rack tom |
| Blue pad | 43 | Floor tom |
| Green pad | 41 | Second floor tom / low tom |
| Yellow cymbal | 42 | Closed hi-hat |
| Yellow cymbal + opener held | 46 | Open hi-hat |
| Blue cymbal | 49 | Crash |
| Green cymbal | 51 | Ride |
| Kick pedal | 36 | Kick |
| Hi-hat closing transition | 44 | Pedal close |

Default profile: MIDI channel 1, fixed velocity 100, requested note duration 20 ms. By default, pressing the second pedal opens the hi-hat and releasing it closes it. Enable Traditional pedal to reverse this behaviour. Velocity-sensitive triggering is not yet implemented.

## Performance

See the [hardware performance and latency report](docs/PERFORMANCE.md) for the Direct HID, WaveOut and WASAPI comparisons, test methodology and limitations.

Direct HID hardware test (v0.7.0): 312 hits, 6,640 reports, average dispatch 0.005 ms, maximum dispatch 2.169 ms, average MIDI call 0.045 ms, CPU 1.0% of one logical core versus 100.6% for fast polling in a separate session. The tester reported slightly faster responsiveness. These are not end-to-end latency measurements.

Measured on the original test PC with the full kit:

| Metric | Balanced polling | Native MIDI fast polling |
|---|---:|---:|
| Mean poll gap | 1.921 ms | 1.000 ms |
| Maximum observed gap | 2.799 ms | 1.304 ms |
| Polling rate | ~521 Hz | 1,000 Hz |
| Gaps over 2 ms | Not recorded | 0.00% |

Fast-mode native MIDI session: 132 registered hits. These are software polling measurements, not end-to-end audio latency, hardware report rate or proof of zero missed strikes. Fast polling may occupy most of one logical CPU core. Actual responsiveness also depends on the audio driver, buffer, headphones or speakers.

## Test mode / advanced diagnostics

Since 0.9.5, advanced diagnostics are collapsed by default. Stop playback, enable Test mode / advanced diagnostics, and select the desired tool. The panel includes the acoustic test, all five audio engines, raw HID capture, joystick diagnostics and copyable logs. Test mode is not saved and cannot be toggled while a session is active. Closing it clears the latency-test checkbox; normal Start resumes MIDI. Legacy polling controls appear when Direct HID is unchecked. Normal playback does not initialise test audio devices.

### Latency analysis (0.6.0)

The legacy WinMM joystick engine remains available as a fallback; direct HID is now the default. Stop playback to see polling p50/p99, joystick read duration, MIDI API call duration and approximate process CPU usage (100% equals one logical core). These are host-side measurements, not pad-to-speaker latency. Optional above-normal input thread priority can be compared against the normal setting; it is off by default.

For raw HID investigation, stop playback, disconnect unrelated game controllers, then select Capture HID. This event-driven Windows Raw Input diagnostic records joystick/gamepad/multi-axis HID reports and host arrival times to a local CSV. Use Mark test to label soft, medium and hard snare hits, individual pads, cymbals and pedals, then Stop HID. The log shows the saved CSV location. Reports from other matching controllers may be included; review before sharing. Capture is diagnostic only and does not send MIDI. Arrival gaps include Windows message dispatch and logging overhead and are not USB bus timestamps. Report formats and velocity fields must be validated before enabling a new playback backend.

## Live kit view (0.11.0)

The original hardware tester reported passing all eight visual-kit validation checks, including rapid rolls, simultaneous hits, pedal state, counters, reconnect and Test mode. The tester also confirmed the 0.11.1 refinements worked. Version 0.11.1 keeps exact per-instrument counts through six digits, scales the counter text to the instrument width, and uses compact notation from one million onward. Full internal 64-bit counts and the overall session total remain intact. Test mode now sits below the live kit, with the window fitted to its visible content and constrained to the current monitor working area. The log shrinks first on smaller displays; scrolling remains a fallback when content cannot physically fit or the window is manually reduced.

The main window shows all four pads, three cymbals and two pedals. Each decoded strike flashes its matching instrument for about 200 ms and increments its session counter. The hi-hat pedal counter counts logical open/closed state transitions, not drum strikes, and is separate from the overall hit count. Both Direct HID and legacy polling publish activity via atomic counters and timestamps; the UI samples them independently. Counts reset at each engine session, including automatic MIDI restart; USB reconnect within a session retains counts. The connected indicator means the input engine has recognised a controller, not that SD3 has received audio. Test mode remains collapsed by default.

## Reliability update (0.10.0)

Normal Direct HID playback now runs on a dedicated STA message-pump thread, independent of the main UI. The first identification snare strike is consumed as before; the exact Windows Raw Input device path is then saved locally. Subsequent sessions recognise that path on the first matching report and decode the first strike. If the kit is unplugged, active notes are released and the session waits for the same device to return. A USB port change or Windows device re-enumeration can change the path: stop, open Test mode and click Forget kit, then start and identify again. Audio diagnostic sessions deliberately require fresh snare identification.

If the selected MIDI port is missing or a HID session reports a MIDI error, normal Direct HID playback retries at two-second intervals. Stop cancels retries. This is reactive recovery, not proof of recovery from silent driver failures or every sleep/resume scenario. A desktop mutex prevents two GUI instances in the same Windows session; legacy console/script tools are not covered. Settings remain local. Test audio and MIDI mappings are unchanged.

The original tester reported passing all eight v0.10.0 reliability checks: normal playback, kit power cycle, USB reconnect, application restart, window interaction, duplicate instance, sleep/resume and Stop/Start. Broader compatibility remains untested.

## Direct HID playback (default since 0.8.1)

Stop playback, enable Direct HID playback, select the MIDI output and press Start. Hit the red snare once to identify the controller, then release it and play normally. The identification hit is intentionally not sent as MIDI. Disconnect unrelated game controllers first. The decoder uses the observed five-byte PC 2 reports and suppresses duplicate held states. Stop to see MIDI call duration, host dispatch timing and CPU usage. Fast polling and input-thread priority controls apply only to the legacy engine. Disable Direct HID playback to return to the proven polling engine. HID is enabled by default for new and existing settings without a saved backend choice. Explicit backend changes are saved. With automatic start enabled, HID arms on launch if MIDI output is available. No velocity sensitivity is claimed. Note-off scheduling uses a Windows Forms timer on the dedicated HID message thread; actual timing and hardware compatibility need testing.

## Acoustic latency test (0.8.0)

This optional diagnostic generates a 40 ms, 2.4 kHz tone from red snare hits instead of sending MIDI. It uses a separate test audio path and does not modify Superior Drummer or Windows default audio settings. Version 0.9.0 adds WASAPI audio engines.

1. Stop normal playback. Enable Test mode / advanced diagnostics, then Latency test (snare beep, no MIDI).
2. Select your test audio output (or Windows default output). Device names may be truncated by the legacy audio API. Begin at a low tone volume; the numeric control is digital tone amplitude in percent, not system volume.
3. Choose Direct HID, Fast or Balanced as usual. Press Start. For HID, strike the snare once to identify the controller and release it before recording.
4. Record the physical stick impact and tone on the same smartphone recording. Position the microphone near the pad and headphone driver or speaker, with similar acoustic distances. Use isolated strikes about two seconds apart.
5. Press Stop. The log reports submitted and skipped tones. Disable Latency test to resume MIDI playback.

This test includes the hardware, input engine and selected test audio output path, but excludes SD3 processing and its actual audio backend. It cannot establish SD3's end-to-end latency. The audio stream is opened only for the test session; avoid changing devices while running. If you experience audio problems, stop the test and close the application. Test mode is not persisted and is off on launch.

### Comparing Windows audio APIs (0.9.0+)

Version 0.9.1 corrects the IMMDeviceCollection interface identifier and retains the default output option if enumeration fails. Enumeration errors are written to the diagnostic log.

Choose Audio API before selecting the test endpoint:

- WaveOut (baseline): the original tone test.
- WASAPI shared: continuous event-driven rendering at the normal shared engine period.
- WASAPI low-latency shared: requests the minimum supported shared engine period using IAudioClient3; unsupported or locked periods report an error.
- WASAPI exclusive (optional): requests an exclusive event-driven stream at the device minimum period, with buffer alignment handling. The endpoint must support a negotiated exclusive format; unsupported formats or occupied devices report an error. Close SD3 and other audio applications first; exclusive mode can temporarily block other audio on that endpoint. Confirmation is required.

WASAPI reports endpoint format, buffer size, requested period and driver-reported stream latency in the log. Those numbers are not physical acoustic latency. The continuous stream renders silence between tones. Keep Direct HID and tone amplitude fixed across comparisons, reselect the same output after changing APIs, and record isolated strikes using the same microphone position. The diagnostic remains opt-in and does not send MIDI. All WASAPI paths require hardware validation.

### Expanded audio diagnostics (0.9.2)

Stop each test and use Copy log. Session labels identify the selected endpoint, API, input engine and amplitude. WASAPI reports actual shared engine period, buffer capacity, callback intervals, trigger-to-render and trigger-to-first-submission timings, shared padding before the tone, audio clock sample position and QPC age, and process CPU. Percentiles use 0.1 ms histogram bins. Padding is measured at first render selection, not at physical impact; exclusive padding is not reported. Clock positions are diagnostic, not estimates of speaker onset. WaveOut reports submission call duration only; its internal queue timing is unavailable. Rendering policy is unchanged. Perform 20 isolated snare hits per configuration and stop to generate the report.

### Experimental optimised WASAPI (0.9.3)

Select WASAPI optimised (experimental). Queue periods controls the target submitted audio depth (1–4 engine periods, capped by buffer capacity). The default is one period. Unlike the baseline engines, the renderer primes and refills only to this target. Stereo conversion requests two-channel float at the endpoint sample rate using shared-mode format conversion and the default engine period; it does not promise a minimum engine period or disable driver surround processing. RAW audio requests bypass of optional audio effects via client properties; unsupported endpoints may reject it. Neither option changes system settings. Other engines ignore these controls.

Compare one change at a time: native mix at one period, stereo conversion at one period, RAW at one period, and two periods if audible glitches occur. Record the acoustic tone and copy the report. Empty padding and padding below one period are risk indicators, not verified underruns; listen for clipping, dropouts or gaps. Actual shared engine period, queue depth and submission timing remain logged. No normal MIDI playback changes.

### Exclusive format negotiation (0.9.4)

Exclusive mode probes stereo PCM and float at 48, 44.1 and 96 kHz, in basic and extensible representations, including 24 valid bits in a 32-bit container. It prefers the first supported stereo candidate (48 kHz 16-bit PCM first) and falls back to the native mix format if supported. The report lists each probe and the selected stream format. Buffer alignment retry remains available; format support alone does not guarantee successful initialization. If no tested format works, or stream initialization fails, copy the diagnostic log. No shared-mode or normal MIDI playback changes.

## Updating

Desktop version 0.5.2 introduces executable self-updates:

1. Stop playback.
2. Click Update.
3. Confirm an available newer version.
4. The updater downloads the versioned binary, checks its SHA-256 hash against the GitHub manifest, retains a previous executable and attempts to restart automatically.

Settings are stored separately under the current user's local application data directory. Updates use an unsigned development release channel; checksums verify download integrity, not independent publisher identity. The desktop self-update flow still requires end-to-end Windows validation.

The older console version remains available through Start.cmd, with U for script updates. It is a fallback, not the primary desktop installation method.

## Build from source

Install the .NET 8 SDK on Windows and run:

```cmd
dotnet publish StageTourDrumsBridge.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

The executable is generated in publish. GitHub Actions builds Windows artifacts and publishes versioned desktop releases with an update manifest. Bump both the project version and Bridge.Version when preparing a new desktop release.

## Known limitations and roadmap

- Fixed MIDI velocity: investigate raw HID reports for strike intensity.
- Shared-button reports may still cause ambiguous overlapping hits or missed strikes; further hardware testing is needed.
- Native MIDI setup currently requires compatible Microsoft tools and a one-time endpoint configuration.
- Desktop updater and dark-theme rendering need broader Windows validation.
- Additional verified drum software presets and improved diagnostics are planned.

## About

Unofficial community project, not affiliated with Stage Tour, Toontrack or Microsoft. Feedback and hardware test results are welcome via [GitHub Issues](https://github.com/unreal3r/StageTourDrumsBridge/issues).

### Custom sound kits (0.18.1)
Upgrade the Big Rusty library to retain all 63 recordings. The old hard kit remains usable until upgrade; Medium becomes the default after upgrade. Edit / duplicate kit allows per-articulation sample selection, WAV import, preview, gain, stereo balance and pitch. Custom kits are saved locally; stop playback before editing. The full library remains separate from executable updates. Additional downloadable packs are planned for 0.18.2; compatible WAVs from other packs can be imported now.

### Session-aware controls (0.18.2)
Playback settings now pause and restart the active session automatically. Kit and MIDI editors and virtual kit resume playback on closure if it was active before. Master volume updates the live mixer. Update and Initialize MIDI stop playback and leave it stopped. Sound library downloads keep the current renderer playing; choose the new preset when ready. Controls for incompatible modes and advanced diagnostics remain disabled where appropriate. No automatic MIDI creation.

### 0.18.3
Settings are collapsed by default; playback mode hides incompatible rows. Double Kick is a live Direct HID option for MIDI and standalone, with second-pedal rising-edge triggering. Update checks keep playback running until installation is ready. Custom editor has independent instrument controls and a visual audition surface. Legacy joystick and virtual pedal retain their original semantics. Additional pack ZIP import requires a local archive with explicit license information.

### 0.18.4
The custom kit editor follows the physical layout: three cymbals, four pads, two pedals, with both hi-hat articulations in one panel. It uses explicit DPI-aware card sizing instead of expanding table rows, restores a normal window rectangle within the monitor work area, and scrolls only when needed. The main header is excluded from the fixed-width form-label layout pass.

### 0.18.5
Editor layout uses shared pixel metrics, batched bounds updates and buffered containers; removes the editor's extra native combo painting pass. Master volume is a live 0–100% slider; individual preset volumes use 0–150% sliders. Layout arithmetic is covered by regression tests at 100–300% DPI. Windows visual verification is still required.

### 0.18.6
The custom kit editor starts a dedicated Direct HID and WASAPI preview session even when normal playback was stopped. Physical hits and Preview buttons share the same polyphonic mixer. Changes are prepared off the UI/render threads, then atomically replace the selected sample; active voices finish their original data. Volume, pitch and pan apply to subsequent hits. The editor stops input before audio on close; Save/Cancel retain normal preset semantics and restore prior playback intent. No MIDI is sent during audition. Preview errors retain the last working sound; hardware and Windows verification are required.

### 0.18.7
All instrument volume, pitch and stereo pan controls use matching sliders with visible current values and minimum/maximum endpoints. Pitch is -12 to +12 semitones, pan -100 to +100 (left/right), instrument volume 0–150%, master 0–100%. Signed sliders fill from the centre. Existing preset values and live preview are unchanged. Slider range and DPI layout arithmetic are tested in CI.

### 0.18.8 — Sound library
Optional downloads: Unruly (63 WAVs), Frankensnare (55), Gogodze Seventies (39), Virtuosity Jazz (57), Swirly Brushes (74), Virtuosity Percussion (53). All are CC0 1.0 recorded libraries from Audizer; each retains the license, original artist attribution, source URL and pinned published ZIP checksum. Unruly, Jazz and Brushes provide mapped factory presets where all required articulations exist; Jazz uses a pitched rack tom for the third physical tom. Other packs are sample libraries for mixing in the editor, not falsely advertised as complete acoustic kits. Downloads are optional and separate from the EXE. No archive is redistributed by this repo. Existing Big Rusty and custom presets are preserved. See https://audizer.com/free-drum-kits/acoustic/.

### 0.18.9
Experimental adaptive HID decoding is enabled by default, overrides conservative decoding, and can be disabled in Test mode. Shared snare/tom qualifiers no longer automatically trigger a tom when a cymbal and snare overlap. Established instruments are preserved and same-color cymbal/tom transitions without snare are recognized. Truly ambiguous multi-pad states remain heuristic: a simultaneous snare, cymbal and same-color tom may be indistinguishable from snare+cymbal. No synthetic repeats or added waiting period. Standard and conservative modes remain available. Offline replay compares all three modes; recorded transition regression cases cover the reported combinations. Hardware-limited rolls without release transitions cannot be recovered reliably.

### 0.18.10 — Metal kit and decoder regression fix
Muldjord Kit: optional 34 MB, 49 stereo WAVs, CC BY 4.0. MuldjordKit by Lars Muldjord / DrumGizmo team, SFZ port by kinwie, stereo one-shots converted, trimmed, level-matched and mixed by Intuzu for Audizer. https://audizer.com/free-drum-kits/muldjord-kit/ ; https://creativecommons.org/licenses/by/4.0/ . Credit: Drum samples provided by DrumGizmo.org. Four factory presets (Modern, Death, Doom, Thrash) adjust pitch and gain and select different recorded articulations. A quiet closed hat substitutes for the missing pedal-close sample. Both kick recordings are available for custom mapping; double kick still uses the selected kick sample. Fixed adaptive mixed-color regression by assigning a newly arriving qualifier to a newly arriving color before assuming a second strike on an existing color.
