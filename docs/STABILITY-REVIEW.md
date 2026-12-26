# Stability review — v0.18.11
Reviewed recent build logs and input, replay, audio mixer, WAV reader, sound catalog, preset persistence, updater, UI integration and release workflow. The immediate fixes are scoped to safer HID configuration, build order, version consistency and regression coverage. No intentional audio timing or decoder algorithm change.
- Compile the full Windows app before running isolated tests; validate branch/PR builds without publishing releases.
- Named HID options replace the fragile trailing positional flags that caused CS1729 and disabled adaptive physical playback.
- Tests compile the catalog, preset, MIDI profile and replay code and exercise configuration, metadata, copying and ghost suppression.
- Installer accepts any supported recorded strength for required instruments instead of demanding medium only. Actual remote archive contents and licenses still require independent verification; metadata checks do not prove these.
- Remaining risks: ambiguous HID signals, missing releases during fast rolls, UI thread blocking on worker joins, positional settings migration, update authentication and final-release asset collision. Do not rewrite these in the same patch without targeted tests.
- A successful CI run is required before merging the stability branch. Physical Windows audio, USB, editor layout and download tests remain manual.
