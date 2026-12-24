# Superior Drummer 3 setup

Use the standalone SD3 application. Open Settings > Audio/MIDI Setup > MIDI Device, rescan, and enable Stage Tour Native (or Stage Tour Drums if using loopMIDI). MIDI channel 1 or Any. Leave your audio device settings unchanged.

Open the included [Stage Tour Drum Kit.sd3p](Stage%20Tour%20Drum%20Kit.sd3p) project using File > Open Project in SD3 standalone. It uses the default MIDI mapping and configures the additional low tom. No separate MIDI preset is needed for this project. The following table is a reference for adapting other kits using MIDI In/E-Drums or MIDI Learn:

| Input | Note | Articulation |
|---|---:|---|
| Red pad | 38 | Snare center |
| Kick pedal | 36 | Kick |
| Yellow cymbal, pedal released | 42 | Closed hi-hat |
| Yellow cymbal, pedal held | 46 | Open hi-hat |
| Hi-hat closing transition | 44 | Pedal / foot close |
| Blue cymbal | 49 | Crash |
| Green cymbal | 51 | Ride |
| Yellow pad | 48 | Rack tom |
| Blue pad | 43 | Floor tom |
| Green pad | 41 | Second floor tom / low tom |

Select suitable tom instruments in your loaded kit; the second floor tom may need to be added. Verify that note 44 naturally closes the open hi-hat. The bridge sends channel 1 and fixed velocity 100. Default pedal polarity is press to open.

The included .sd3p is the working project supplied by the repository owner. It requires the licensed SD3 core library. For a different library or kit, adjust articulations as needed and optionally save a MIDI In/E-Drums user preset. No Toontrack samples are included.
