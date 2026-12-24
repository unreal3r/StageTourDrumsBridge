# Stage Tour Drums Bridge

Unofficial experimental low-latency Windows MIDI bridge for Stage Tour drums in PC 2 mode.

## Run v0.2

Download the repository ZIP and extract it. Start loopMIDI with a port named `Stage Tour Drums`. Close MJoy and deactivate Gremlin. Run `Start.cmd`, select the physical joystick ID (not vJoy), then press Enter for MIDI mode or type D for raw diagnostics. Enable the port in Superior Drummer 3. Escape stops the bridge. No audio settings are changed.

## Known mappings

| Physical buttons (one-based) | MIDI note |
|---|---:|
| 2 | 38 |
| 5 | 36 |
| 4 + 6 | 42 |
| 3 + 6 | 49 |
| 1 + 6 | 51 |
| 4 + 10 | 48 |
| 3 + 10 | 43 |
| 1 + 10 | 41 |

Fixed velocity 100, MIDI channel 1. The experimental decoder uses rising edges of button combinations, not the previously tuned Gremlin guards. Overlapping inputs may produce ghost notes or misses. Second pedal and velocity are not decoded. Raw diagnostics display button masks and axes to help characterize hardware. This version has not been compiled or hardware-tested on Windows. The earlier snare-only prototype was tested by the owner.

## Roadmap

- Validate isolated and simultaneous strikes, capture raw transitions and implement robust combination decoding.
- Decode second pedal and velocity if exposed.
- Add persistent device selection, configurable mappings and UI.
- Investigate integrated virtual MIDI via Windows MIDI Services. loopMIDI is still required today.
- Automated Windows builds and packaged executable.

Keep your original working setup as a fallback. No personal configuration files are included.
