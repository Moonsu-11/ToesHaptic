<div align="center">

# ToesHaptic

### Toe-Level Procedural Haptic Feedback for Foot-Object Interaction in Virtual Reality

**Moonsu Jang · Hyungseok Kim · Youngwoon Cha**  
Konkuk University

**[Unity Project](Assets/ToesHapticDEMO) · [Getting Started](#getting-started) · [Demo Video](https://youtu.be/YUny5jnfVYg)**

</div>

---

![ToesHaptic study context: a virtual foot interacting with Stone, Grass, and Wave objects, followed by the toe-worn actuator apparatus.](Documentation/Images/toeshaptic-overview.png)

*ToesHaptic study context. From left to right: Stone, Grass, and Wave interactions in VR, followed by the toe-worn actuator apparatus.*

## Abstract

ToesHaptic is a wearable system that maps virtual toe contacts to ten vibration motors at the toe tips. Its rendering model combines movement- and contact-dependent gain, material-specific texture variations, and brief impact cues for wave contacts. A prototype evaluation measured the acceleration RMS at stimulated and selected comparison toes and the round-trip communication times for wired USB and Bluetooth configurations. A within-subject study with 35 participants used wired USB to compare the baseline, speed/impact, material, and integrated ToesHaptic feedback during interactions with virtual stone, grass, and wave objects. ToesHaptic yielded higher haptic satisfaction and composite embodiment scores than all three comparison conditions. Material-containing configurations received higher ratings for object-specific sensation distinguishability and decay appropriateness in the relevant comparisons. The action–feedback consistency improved in some comparisons, while the overall presence effect depended on the analysis method. Exploratory correlations linked differences in haptic evaluations with differences in embodiment and experienced realism. These findings support the integrated configuration under the tested settings and show that signal configuration can influence haptic experience and virtual-foot embodiment at the same stimulation locations.

## System Overview

![Complete ToesHaptic system pipeline: foot-mounted controllers update virtual foot poses in Unity; contact events drive five-stage procedural haptic rendering; an Arduino sends PWM output to ten toe actuators while the headset displays the virtual scene.](Documentation/Images/full-system-pipeline.webp)

*Foot movement is tracked by shoe-mounted controllers and reflected in the virtual scene. Toe–object contacts provide inputs to the procedural rendering model. The resulting motor commands are transmitted to the Arduino control unit, which drives ten toe-level actuators. The headset provides visual feedback.*

The rendering pipeline consists of five stages:

1. **Velocity-based filtering:** select the speed input for dynamic gain.
2. **Contact-count normalization:** normalize the contact count and speed difference.
3. **Contact-scale interpolation:** combine contact characteristics, material weight, and toe-specific scaling into the dynamic gain.
4. **Material-specific texture generation:** generate smoothed texture variations for stone, grass, and wave contacts.
5. **Event-based impact:** add a brief onset cue for eligible wave contacts.

Each sequence contains **eight motor commands at 25 ms intervals**, for a scheduled playback duration of **200 ms**. The combined signal is clipped, mapped to the 0–255 command range, and shaped by a common exponential decay.

## Hardware Prototype

![ToesHaptic prototype showing the belt-mounted Arduino, foot-mounted controllers, and wired actuators on the footwear.](Documentation/Images/hardware-prototype.png)

*The research prototype combines foot-mounted tracking controllers, toe-local vibration actuators, and an Arduino-based controller.*

## Demo Video

[![Watch the ToesHaptic demonstration video](https://img.youtube.com/vi/YUny5jnfVYg/hqdefault.jpg)](https://youtu.be/YUny5jnfVYg)

*Click the thumbnail to watch the ToesHaptic demonstration on YouTube.*

## Code

The Unity project is available in this repository. The main demo scenes and haptic scripts are in [Assets/ToesHapticDEMO](Assets/ToesHapticDEMO).

### Feedback conditions

Select `Mode` on the `ProceduralHapticDispatcher` component in the Unity Inspector.

| Condition | Feedback configuration |
| --- | --- |
| Base | Fixed gain and constant texture value, with no impact component. |
| Speed/Impact | Movement- and contact-dependent gain with material weight fixed to 1, a constant texture value, and eligible wave-impact cues. |
| Material | Material-weighted texture variations with fixed gain and no impact component. |
| ToesHaptic | Full dynamic gain, material-specific texture variations, and eligible wave-impact cues. |

All four conditions share the same command conversion and common decay. The dispatcher applies the paper parameter values automatically.

## Getting Started

### Requirements

- **Unity 2022.3.62f3**, as recorded in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt).
- **Git and Git LFS** to download the large scene and asset files.
- A compatible VR setup. The prototype uses a Meta Quest 3 headset and foot-mounted controllers.
- The Arduino controller, toe actuators, and matching communication/firmware setup for physical haptic output.

### Download the project

Install Git LFS, then run:

```bash
git lfs install
git clone -c core.longpaths=true https://github.com/Moonsu-11/ToesHaptic.git
cd ToesHaptic
git lfs pull
```

Large assets use Git LFS; use the commands above to retrieve their actual contents. The project contains approximately 8 GB of assets, and Unity generates additional files during import. The clone command enables long-path handling for Git on Windows.

### Open a scene

1. In Unity Hub, add the cloned `ToesHaptic` folder containing `Assets`, `Packages`, and `ProjectSettings`.
2. Open it with **Unity 2022.3.62f3** and allow package resolution and asset import to finish.
3. Open a scene from [Assets/ToesHapticDEMO/Scenes](Assets/ToesHapticDEMO/Scenes).
4. Locate the `ProceduralHapticDispatcher` component and select one of the four feedback conditions.
5. Configure the VR and hardware connections for your setup, enter Play mode, and check the Console for contact and haptic-command messages.

| Scene file | Scene |
| --- | --- |
| `All_in_One_Scene.unity` | Combined scene |
| `Feild.unity` | Field scene; filename spelling is retained from the project |
| `Stone.unity` | Stone scene |
| `Wave.unity` | Wave scene |

The included `BluetoothSenderManager` uses `ArduinoBluetoothAPI` for HC-05 communication. The user study described in the paper used wired USB; the included Bluetooth sender does not itself provide USB communication. Physical haptic output requires the corresponding hardware and firmware.

### Project layout

| Location | Contents |
| --- | --- |
| [Assets/ToesHapticDEMO/Scenes](Assets/ToesHapticDEMO/Scenes) | Demo scenes |
| [Assets/ToesHapticDEMO/Scripts](Assets/ToesHapticDEMO/Scripts) | Contact reporting, procedural rendering, and batched communication |
| [Assets/ToesHapticDEMO/Toes3DModel](Assets/ToesHapticDEMO/Toes3DModel) | Toe model assets |
| [Assets/_Archive](Assets/_Archive) | Retained development files and third-party assets; some may still be referenced |
| [Packages](Packages) | Unity package dependencies |
| [ProjectSettings](ProjectSettings) | Unity project settings |
| [Documentation/Images](Documentation/Images) | Project overview and hardware figures |

Keep the original `.meta` files when moving or copying Unity assets. Do not remove `_Archive` solely based on its folder name; scene and script dependencies should be checked first.

