# Performance and latency findings

## Scope and test setup

Community hardware tests with a Stage Tour kit in PC 2 mode on Windows 11, using the CORSAIR HS80 RGB USB Gaming Headset and Studio Display Audio (XDR speakers). The bridge uses Windows Raw Input for Direct HID and native Windows MIDI Services for normal MIDI playback.

Two distinct measurements are reported below: host-side timings from the application's diagnostic logs, and approximate acoustic latency estimates from earlier smartphone recordings. The acoustic test uses a physical snare strike and a 40 ms, 2.4 kHz tone instead of MIDI. It does **not** measure Superior Drummer 3 latency. The earlier acoustic estimates are carried forward from the development discussion; they have not been independently reprocessed for this report. Raw audio and per-strike source data are not included in the repository. Treat acoustic values as exploratory, not independently reproducible measurements.

## Input engine

| Metric | Fast joystick polling | Direct HID |
|---|---:|---:|
| Process CPU (% of one logical core) | 100.6% | 1.0% |
| Mean polling interval | 1.000 ms | Not applicable |
| Mean HID handler execution | Not applicable | 0.005 ms |
| Maximum HID handler execution | Not applicable | 2.169 ms |
| Mean MIDI API call | 0.041 ms | 0.045 ms |

Separate sessions; Direct HID session recorded 312 hits and 6,640 reports. The tester reported slightly faster responsiveness. Event-driven input avoids continuous polling and reduced CPU by about 99% relative to fast mode. Handler execution is not USB-to-MIDI latency or message-queue delay. Direct HID became the default in 0.8.1; polling remains a fallback.

## Audio API benchmarks

Approximate average acoustic delay, milliseconds, from earlier development estimates:

| Test engine | HS80 | Studio Display XDR |
|---|---:|---:|
| WaveOut | 23.1 | 80.1 |
| WASAPI shared | 64.5 | 103.3 |
| WASAPI low-latency shared | 66.5 | 84.8 |
| Optimised, one period | 56.2 | Not tested |
| Optimised, stereo conversion | 56.6 | Not tested |
| Optimised, RAW | 50.9 | Not tested |
| Optimised, stereo + RAW | 54.6 | Not tested |
| WASAPI exclusive | 17.5 | 58.7 |

WaveOut estimates used five strikes per device, ordinary shared tests ten, and optimised/exclusive tests twenty per configuration as reported in the development discussion. Microphone geometry, recording processing, onset detection and separate sessions limit comparability. Do not interpret small differences as statistically established.

### Host timings (directly reported by diagnostic logs)

| Device / mode | Engine period | Buffer capacity | Mean trigger to submission | Mean padding before tone |
|---|---:|---:|---:|---:|
| HS80 shared | 10 ms | 22 ms | 4.957 ms | 12 ms |
| HS80 low latency | 10 ms | 22 ms | 5.600 ms | 12 ms |
| XDR shared | 10 ms | 22 ms | 4.659 ms | 12 ms |
| XDR low latency | 7 ms | 15.375 ms | 3.633 ms | 8.375 ms |
| HS80 optimised | 10 ms | 22 ms | 5.898 ms | 0 ms |
| HS80 optimised stereo | 10 ms | 22 ms | 5.336 ms | 0 ms |
| HS80 optimised RAW | 10 ms | 22 ms | 4.593 ms | 0 ms |
| HS80 optimised stereo + RAW | 10 ms | 22 ms | 5.895 ms | 0 ms |
| HS80 exclusive | 3 ms | 3 ms | 1.505 ms | N/A |
| XDR exclusive | 3 ms | 3 ms | 1.568 ms | N/A |

All listed WASAPI diagnostic sessions submitted 20 tones without skipped submissions or reported render errors. WaveOut submission averaged 0.065 ms (HS80) and 0.071 ms (XDR); this is an API call duration, not comparable to acoustic latency or render queue duration.

Optimised one-period rendering reached zero padding on every callback in the HS80 tests. This is a risk indicator for starvation, not proof of glitch-free rendering or confirmed underruns. RAW requests succeeded, but the exact effects bypassed are unknown. Stereo conversion did not establish a meaningful improvement. Shared mode reported zero stream latency; this is not evidence of zero audio delay.

### Exclusive format negotiation

Both endpoints rejected their shared native float mix format. The HS80 accepted stereo 16/24-bit PCM at 44.1, 48 and 96 kHz; the XDR accepted stereo 24-bit PCM at those rates, but rejected 16-bit. Both rejected tested 32-bit PCM/float and 24-in-32 formats.

| Exclusive metric | HS80 | XDR |
|---|---:|---:|
| Selected format | 48 kHz stereo 16-bit PCM | 48 kHz stereo 24-bit PCM |
| Buffer | 144 frames / 3 ms | 144 frames / 3 ms |
| Render interval p99 | 3.1 ms | 3.2 ms |
| Max render interval | 6.341 ms | 6.187 ms |
| Process CPU (% of one logical core) | 2.9% | 1.9% |
| Submitted / skipped | 20 / 0 | 20 / 0 |

Host submission timing differs by only 0.063 ms, while earlier acoustic estimates differ by approximately 41 ms. This suggests downstream audio-path differences, but does not isolate driver, transport, DSP, speaker hardware or acoustic geometry.

## Practical conclusions

- Direct HID is the preferred normal playback backend; preserve legacy polling for troubleshooting.
- Headphones are the preferred output on this tested setup based on subjective responsiveness and exploratory acoustic estimates.
- Exclusive mode is useful for diagnostics, but can block other applications from using the endpoint. It is not automatically used during MIDI playback.
- The bridge cannot control SD3 audio buffering or force SD3 to use WASAPI exclusive. Further meaningful normal-playback latency work must examine the instrument's own audio path.
- Retain diagnostic tools for hardware compatibility, regression testing, future HID/velocity investigations and audio comparisons, but hide them in Test mode by default.

## Repeating tests

Stop normal playback, enable Test mode and the latency test, select an API and endpoint, and start. For Direct HID, the first red snare strike identifies the kit and is intentionally not sounded. Record isolated strikes with a microphone close to and approximately equidistant from the pad and audio source; keep position, tone amplitude and sample settings consistent. Stop and copy the log. For exclusive tests close SD3 and other audio clients first. Use an uncompressed recording if possible and retain raw data and analysis method for reproducibility. Test mode does not change SD3 or system audio settings.
