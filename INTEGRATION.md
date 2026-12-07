# Person 1 — Integration Guide (Unity Museum ↔ Persons 2 / 3 / 4)

Status: Person 1's standalone museum UI is built and verified in Play Mode.
This file lists exactly what is needed from each teammate to reach the
end-to-end demo, where each piece plugs in, and what to change when it arrives.

---

## 1. What Person 1 already provides (do not rebuild)

| Piece | Location | Notes |
|---|---|---|
| Museum scene + navigation | `Assets/Person1_Museum/Scenes/GameMuseum.unity` | In Build Settings, 0 console errors |
| TUIO receiver | `Assets/Person1_Museum/Scripts/Input/TuioUdpReceiver.cs` | UDP, auto-binds first free port from `listenPort` (default 3333) upward |
| OSC parser | `Assets/Person1_Museum/Scripts/Input/OscMiniParser.cs` | Handles `/tuio/2Dobj` set/alive/fseq |
| Radial pie menu | `Assets/Person1_Museum/Scripts/UI/RadialPieMenuController.cs` | 6 slices, angle tracking, 1.25 s dwell confirm, keyboard/mouse fallback |
| Game details (scrollable) | `Assets/Person1_Museum/Scripts/UI/GameDetailsView.cs` | Uses `museum_catalogue.json` if present, else 3 placeholder exhibits |
| Trailer / ~50 s video player | `Assets/Person1_Museum/Scripts/UI/VideoTrailerView.cs` | `VideoPlayer` + `RenderTexture`; needs real `.mp4` files |
| EN/AR localization | `Assets/Person1_Museum/Scripts/Data/LocalizationService.cs` | Arabic shaping done; font at `Assets/StreamingAssets/Fonts/ArialUnicode.ttf` |
| Quiz / puzzle / activity | `Assets/Person1_Museum/Scripts/UI/QuizActivityView.cs` | Placeholder content, flows verified |
| Controller comparison | `Assets/Person1_Museum/Scripts/UI/ControllerCompareView.cs` | Xbox / PS / Switch groups |
| P4 event socket client | `Assets/Person1_Museum/Scripts/Integration/MuseumSocketClient.cs` | Newline-delimited JSON over TCP, `connectOnStart` currently OFF |
| P4 event handling | `Assets/Person1_Museum/Scripts/UI/MuseumAppController.cs` | `object_detected`, `gesture_detected`, `visitor_profile`, `context_changed` |
| P3 AR bridge | `Assets/Person1_Museum/Scripts/UI/ARHostView.cs` + `Integration/ARModuleBridge.cs` | `IPerson3ARModule` interface + prefab/additive-scene slot |
| Java TUIO tool | `Tools/TuioMonitor.java` | Receive / `--forward=<port>` bridge / `--send` simulator; checks reacTIVision install (macOS + Windows) |

---

## 2. Integration with Person 2 (CV / tracking — Python)

Person 2 does **not** talk to Unity directly. Events flow:

```
Person 2 (Python: YOLO/MediaPipe/OpenCV)
   → TCP socket → Person 4 (Java router)
   → TCP socket → Unity MuseumSocketClient → MuseumAppController → UI
```

What Person 1 needs from Person 2 (via Person 4's agreed schema):

- [ ] Confirmed TCP port Person 4's Java server listens on (Unity connects as client).
- [ ] Final JSON event names + fields. Person 1 already handles:
  - `object_detected` → `{ "object_type": "controller"|"game", "object_name": "...", "confidence": 0.94 }`
  - `gesture_detected` → `{ "gesture": "...", "action": "select" }`
  - `trajectory_update` → `{ "trajectory_type": "skeleton"|"object"|"laser", "tracking_id": "...", "x": 0.42, "y": 0.63 }`
  - `gaze_hit` → `{ "area": "...", "duration_ms": 1200 }`
  - `visitor_profile` / `context_changed`
- [ ] If Person 2 adds new event types, Person 1 adds a `case` in `MuseumAppController.HandleIncomingEvent` — one-line change per event.

**Person 1 action when port/schema arrive:**
1. Set `connectOnStart = true` and the port on `MuseumSocketClient` in the scene.
2. Test end-to-end with Person 2's detections.

TUIO note: TUIO is **only** for the physical pie-selector puck. Person 2's
YOLO detections are a separate channel — do not route TUIO through Python.

---

## 3. Integration with Person 3 (AR / Vuforia)

Person 1 hosts Person 3's AR content inside the museum UI. Two supported
integration shapes — agree on ONE with Person 3:

**Option A — Prefab (preferred, simplest):**
1. Person 3 delivers a prefab implementing `IPerson3ARModule`
   (`Assets/Person1_Museum/Scripts/Integration/ARModuleBridge.cs` has the interface).
2. Drag it into the `AR Module Slot` on `ARHostView` in `GameMuseum.unity`.
3. Person 1's "AR Character" pie slice instantiates/activates it; Person 3's
   Vuforia code handles target detection, tracking, loss/reacquisition, animation.

**Option B — Additive scene:**
1. Person 3 delivers an AR scene; set its path on `ARModuleBridge`.
2. Person 1 loads it additively when the visitor enters AR View.

Person 1 needs from Person 3:
- [ ] The prefab or scene + the interface implementation.
- [ ] Confirmation of which game-box targets map to which characters (shared IDs with Person 4's catalogue `vuforia_target_id` / `character_id` fields).
- [ ] Any events Person 3 needs from Person 2 (gestures) — those arrive via the socket path in section 2; Person 3 should subscribe through the same `MuseumSocketClient` events, not a second connection.

---

## 4. Integration with Person 4 (content / sockets / context)

**4a. Catalogue — `museum_catalogue.json`**
- Drop the finalized file at `Assets/StreamingAssets/museum_catalogue.json`.
- `MuseumCatalogueService` loads it automatically; placeholder exhibits are replaced with zero code changes.
- Required record shape (see `MuseumModels.cs`): stable `id`, `title`, `summary`, `historyDetails` (LocalizedText EN/AR), platform/generation, `trailerPath`, `eduVideoPath`, `vuforiaTargetId`, `characterId`, tags.
- Person 1 needs the **finalized JSON before ~9 Dec** so content can be tested in the UI.

**4b. Java socket server**
- Person 4 runs the TCP server; Person 1's `MuseumSocketClient` connects to it.
- Deliverables needed from Person 4: **port number**, **message framing** (newline-delimited JSON assumed), **schema/version**, and whether Unity or Java initiates the connection.
- Person 1 then sets `connectOnStart` + port in the scene and tests `object_detected` → info panel update.

**4c. Videos**
- Trailer `.mp4` + ~50 s educational `.mp4` files go in `Assets/StreamingAssets/Videos/`.
- Filenames must match `trailerPath` / `eduVideoPath` in the catalogue JSON.
- Person 1 needs at least one real trailer + one edu video to verify playback before the demo.

**4d. Visitor profile / context / CRUD**
- Person 4 owns the data + CRUD demo. Person 1 displays `visitor_profile` /
  `context_changed` events when they arrive over the socket — no extra work
  unless Person 4 wants a dedicated profile-editing screen (would be a new ask).

---

## 5. TUIO / reacTIVision setup (Person 1 owns this end)

Pick ONE mode per machine:

| Mode | Command | Unity `listenPort` |
|---|---|---|
| Real hardware, no bridge | launch reacTIVision only | 3333 (default) |
| reacTIVision → Java → Unity | `java -cp "Tools:TUIO11_JAVA/libTUIO.jar" TuioMonitor --forward=3334` | auto-binds 3334 |
| Simulator (no hardware) | `java -cp "Tools:TUIO11_JAVA/libTUIO.jar" TuioMonitor --send` | 3333 |
| Diagnostics only | `java -cp "Tools:TUIO11_JAVA/libTUIO.jar" TuioMonitor` | Unity must be closed |

- `TuioMonitor` checks for reacTIVision on macOS (`/Applications/reacTIVision*/`) and Windows (`%ProgramFiles%\reacTIVision\`) — a Windows teammate can run the same jar.
- `TuioUdpReceiver` now auto-scans ports upward from `listenPort`, so port collisions self-resolve; check the Console for the bound port.
- Marker `symbolId` filter: set `targetSymbolId` on the component, or `--symbol=<id>` in Java.

---

## 6. Pre-demo checklist (all four members)

- [ ] P4: `museum_catalogue.json` finalized + dropped into `StreamingAssets/`
- [ ] P4: Java socket port + schema sent to P1; `connectOnStart` enabled; end-to-end event test passes
- [ ] P3: AR prefab/scene linked in `ARHostView`; Vuforia target → character verified
- [ ] P1: real trailer + edu `.mp4` in `StreamingAssets/Videos/`; playback verified
- [ ] P1: TUIO puck tested on the demo machine (reacTIVision or `--send` fallback ready)
- [ ] P2: at least one `object_detected` (controller) and one `gesture_detected` event flowing through P4 → Unity
- [ ] All: full visitor journey run-through (language → pie menu → details → trailer → quiz → AR)
- [ ] Arabic `.ttf` already bundled — verify on the demo machine before leaving
