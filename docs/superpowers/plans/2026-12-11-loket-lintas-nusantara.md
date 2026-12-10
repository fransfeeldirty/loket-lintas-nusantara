# Loket Lintas Nusantara Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build and package **Loket Lintas Nusantara**, a free offline Windows PC (`Win64`) first-person 3D voice-accent comedy game in Unity 6 (`6000.7.0f1`) where players serve 6 randomized Indonesian regional NPCs per shift by imitating their regional accent and intonation.

**Architecture:** A standalone Unity 6 Built-in 3D project at `D:\LoketNusantara_Unity` structured into four assemblies (`LoketNusantara.Core`, `LoketNusantara.Voice`, `LoketNusantara.Gameplay`, and `LoketNusantara.Editor`) plus NUnit EditMode tests (`LoketNusantara.Tests.EditMode`). Offline voice grading combines local Indonesian speech-to-text via `com.whisper.unity` (`ggml-tiny.bin` in `StreamingAssets/Whisper/`, 40% weight) with a pure C# acoustic prosody engine (YIN F0 Z-score pitch contour, RMS stress envelope, and speaking-rate ratio via Sakoe-Chiba DTW, 60% weight), shipped with an automated Opsi 1 Starter Pack (6 regional panoramas, 6 regional 3s musical stings, 6 `TribeProfile` decks x 6 phrases with `[CONTOH AWAL]` reference audio) and an in-Editor `Reference Voice Recorder` window.

**Tech Stack:** Unity `6000.7.0f1` (Built-in 3D Render Pipeline, `StandaloneWindows64`), C# / `.NET Standard 2.1`, `com.whisper.unity` (`https://github.com/Macoron/whisper.unity.git?path=/Packages/com.whisper.unity`), `com.unity.textmeshpro`, `com.unity.test-framework` (NUnit), Windows `System.Speech` / WAV PCM synthesizer (Editor starter-pack audio generation).

**Spec:** `D:/LoketNusantara_Unity/docs/superpowers/specs/2026-12-11-loket-lintas-nusantara-design.md` (copied during Task 1 from `D:/LoketNusantara_Assets/docs/superpowers/specs/2026-12-11-loket-lintas-nusantara-design.md`).

## Global Constraints

- Engine binary: `C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe` targeting `StandaloneWindows64` (`Win64`) on Built-in 3D Render Pipeline.
- Project root: `D:\LoketNusantara_Unity` (kept completely separate from `D:\Coba Project`); source 3D assets come from `D:\LoketNusantara_Assets\FBX` (13 `.fbx` files and 12 `*_BaseColor.png` textures).
- Zero runtime network or cloud API calls: 100% of transcription and prosody evaluation runs locally offline on the player's PC at Rp0 ongoing cost.
- Cultural respect rule: NPC dialogue (greetings, prompts, pass praises, fail teases) must depict every Indonesian ethnic group warmly, proudly, and respectfully; humor comes from the player's stiff accent attempts.
- `antislop` copy & code hygiene (`R-02`, `antislop-code`): zero em dash or en dash characters anywhere in UI strings, subtitles, data assets, or C# comments; no decorative banner comments or obvious line-narration comments.
- `antislop` verified UI palette (`R-25`, `R-37`): Panel background `#1A1410` (94% alpha), primary text `#FAF4E8` (16.65:1), brass accent/focus ring `#E0C068` (10.34:1, `3px` outline), fail stamp `#8F1D21` with `#FAF4E8` text (8.10:1), pass stamp `#145932` with `#FAF4E8` text (7.65:1).
- Non-color-only feedback & complete UI states (`R-27`, `R-32`, `R-38`, `R-39`): every lamp state pairs with explicit status text + diagnostic reason; all 5 HUD states (`LoadingModel`, `Ready`, `Recording`, `Evaluating`, `MicError`) and keyboard navigation (`Tab`/Arrows, `Space` example playback, `Hold V` Push-to-Talk, `Esc` pause/settings, `ReducedMotion` camera toggle) must work; unreplaced synthetic audio shows `[CONTOH AWAL]` (`isHumanRecorded == false`) and null audio shows `[PLACEHOLDER]`.

## Review Focus

1. **Short utterance (< 1.25s) returning 0 segments in `whisper.cpp`:** Trimmed active speech shorter than `1.25s` (`20,000` samples at `16 kHz`) must be padded with trailing silence to `20,000` samples before calling `ITranscriber.TranscribeAsync`, while `ProsodyExtractor` receives the unpadded trimmed samples so speaking-rate ratio is unaffected (tested in Task 4).
2. **Flat monotone voice (`stdDev < 0.15` semitones) causing `NaN` in Z-score pitch normalization:** When pitch variance is near zero, `ProsodyExtractor` must output a finite `0f` contour rather than `NaN`, yielding `PitchContourScore < 0.35f` against an expressive contour and diagnostic `"Logat masih terlalu datar"` (tested in Task 3).
3. **Unvoiced consonant stops (`0 Hz` pitch frames) spiking DTW distance:** Frames with no periodicity between voiced vowels must linearly interpolate semitone values across internal gaps (or default to `0f` if no voiced frames exist) instead of dropping to negative spikes (tested in Task 3).
4. **Microphone missing or unplugged mid-shift when pressing Push-to-Talk:** Starting or stopping capture with 0 available devices or a disconnected device must emit `MicError` and preserve current guest patience (`3/3`) and `SP` count without penalty (tested in Task 7).
5. **Regional particle spelling variations in Whisper Indonesian output (`"bah"`/`"ba"`, `"ondeh"`/`"onde"`, `"atuh"`/`"atu"`):** `TextSimilarityScorer` must strip punctuation/casing and return the max similarity across `targetPhrase` and all `acceptedTranscriptAliases` (tested in Task 4).

---

## Planned File Map

- `Assets/Scripts/Core/LoketNusantara.Core.asmdef`
- `Assets/Scripts/Core/ProsodyContour.cs`: serializable pitch/energy/duration reference data.
- `Assets/Scripts/Core/PhraseEntry.cs`: phrase text, transcript aliases, `AudioClip`, `isHumanRecorded`, baked `ProsodyContour`.
- `Assets/Scripts/Core/TribeProfile.cs`: `ScriptableObject` definition for one ethnic group, prefabs, panorama, clips, and 5-8 phrases.
- `Assets/Scripts/Core/ShiftDeckManager.cs`: Fisher-Yates guest shuffler and non-repeating phrase picker.
- `Assets/Scripts/Core/ShiftScoreCalculator.cs`: patience (`3`), `SP` (`0..3`), arithmetic mean (`sum / 6f`), rank (`S`/`A`/`B`/`C`), best/stiffest tribe summary.
- `Assets/Scripts/Voice/LoketNusantara.Voice.asmdef`
- `Assets/Scripts/Voice/VoiceActivityTrimmer.cs`: `16 kHz` silence trimmer, min-duration/RMS guard, and `20,000`-sample STT pad helper.
- `Assets/Scripts/Voice/ProsodyExtractor.cs`: `25 ms`/`10 ms` YIN F0 (`75..450 Hz`), gap interpolation, Z-score semitone normalization, peak-normalized RMS envelope.
- `Assets/Scripts/Voice/ProsodyDtwScorer.cs`: Sakoe-Chiba banded DTW (`0.50` pitch + `0.30` energy + `0.20` tempo).
- `Assets/Scripts/Voice/TextSimilarityScorer.cs`: normalized token/character Levenshtein matcher with alias support.
- `Assets/Scripts/Voice/ITranscriber.cs` & `Assets/Scripts/Voice/WhisperUnityTranscriber.cs`: offline Indonesian `WhisperManager` adapter.
- `Assets/Scripts/Voice/AccentEvaluator.cs`: hybrid `40%` text + `60%` prosody evaluator, `< 0.45` text mumble cap (`49`), `[PLACEHOLDER]` fallback, and diagnostic reason classifier.
- `Assets/Scripts/Voice/MicrophoneCaptureService.cs`: device enumeration, `16 kHz` Push-to-Talk & Auto-VAD recording, 24-bar live RMS levels, disconnect detection.
- `Assets/Scripts/Gameplay/LoketNusantara.Gameplay.asmdef`
- `Assets/Scripts/Gameplay/RoomStageController.cs`: controls `Door_Loket`, `Panorama_Screen`, `Prop_SpawnPoint`, `Desk_Nameplate`, and `Lamp_Desk_Bulb`/`Lamp_Door_Bulb` emissions + point lights.
- `Assets/Scripts/Gameplay/NpcActorController.cs`: humanoid `Animator` driver, walk/sit coroutine, voice playback, and RMS-driven `MouthOpen` BlendShape lip-sync.
- `Assets/Scripts/Gameplay/DeskCameraRig.cs`: `CursorLockMode.None` seated camera with doorway glance and optional `+/- 5` degree mouse parallax.
- `Assets/Scripts/Gameplay/LoketTheme.cs` & `Assets/Scripts/Gameplay/KeyboardFocusRing.cs`: WCAG-verified color tokens and `3px` `#E0C068` focus border component.
- `Assets/Scripts/Gameplay/LoketHudView.cs`: runtime uGUI/TMP view for Main Menu, 5 HUD states, waveform bars, badges, stamps, Settings modal, Game Over, and Shift Report.
- `Assets/Scripts/Gameplay/ShiftSessionController.cs`: top-level shift state machine orchestrating room, NPC, mic, evaluator, score calculator, and HUD.
- `Assets/Scripts/Editor/LoketNusantara.Editor.asmdef`
- `Assets/Scripts/Editor/FbxAssetPipelineSetup.cs` & `Assets/Scripts/Editor/NpcAnimationGenerator.cs`: imports 13 FBX + 12 PNGs, configures Humanoid avatars & `MouthOpen`, builds shared `AnimatorController` and 6 humanoid muscle `AnimationClip` assets.
- `Assets/Scripts/Editor/StarterPackAssetGenerator.cs`: generates 6 `1280x720` regional panorama PNGs, 6 3-second regional instrument WAV stings, 6 `TribeProfile` assets (36 phrases + greetings/reactions), `[CONTOH AWAL]` WAVs, and baked `ProsodyContour` data.
- `Assets/Scripts/Editor/ReferenceVoiceRecorderWindow.cs`: `Tools > Loket Nusantara > Reference Voice Recorder` Editor window for one-click human voice recording & prosody baking.
- `Assets/Scripts/Editor/LoketSceneAndBuildBuilder.cs`: builds `Assets/Scenes/LoketMain.unity` and compiles `Builds/Win64/LoketLintasNusantara.exe`.
- `Assets/Tests/EditMode/LoketNusantara.Tests.EditMode.asmdef` and 5 NUnit test suites.

---

### Task 1: Bootstrap Unity 6 Project, Offline Whisper Package/Model, and Core Shift Domain

**Files:**
- Create: `D:/LoketNusantara_Unity/Packages/manifest.json` (modified after `-createProject`)
- Create: `D:/LoketNusantara_Unity/Assets/StreamingAssets/Whisper/ggml-tiny.bin`
- Create: `D:/LoketNusantara_Unity/docs/superpowers/specs/2026-12-11-loket-lintas-nusantara-design.md`
- Create: `D:/LoketNusantara_Unity/docs/superpowers/plans/2026-12-11-loket-lintas-nusantara.md`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Core/LoketNusantara.Core.asmdef`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Core/ProsodyContour.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Core/PhraseEntry.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Core/TribeProfile.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Core/ShiftDeckManager.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Core/ShiftScoreCalculator.cs`
- Test: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/LoketNusantara.Tests.EditMode.asmdef`
- Test: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/ShiftDeckAndScoreTests.cs`

**Interfaces:**
- Produces:
  - `ProsodyContour` (`float[] normalizedPitch`, `float[] energyEnvelope`, `float activeDurationSeconds`)
  - `PhraseEntry` (`string phraseId`, `string targetPhrase`, `string[] acceptedTranscriptAliases`, `AudioClip referenceVoiceClip`, `bool isHumanRecorded`, `ProsodyContour bakedProsody`)
  - `TribeProfile : ScriptableObject` (`string tribeId`, `string tribeDisplayName`, `string regionName`, `string npcDisplayName`, `GameObject npcPrefab`, `GameObject deskPropPrefab`, `Texture2D panoramaTexture`, `AudioClip entranceStingClip`, `AudioClip greetingClip`, `AudioClip passPraiseClip`, `AudioClip failTeaseClip`, `string greetingSubtitle`, `string passSubtitle`, `string failSubtitle`, `List<PhraseEntry> challengePhrases`)
  - `ShiftGuestAssignment` (`TribeProfile Tribe`, `PhraseEntry Phrase`)
  - `ShiftDeckManager.BuildShiftQueue(IReadOnlyList<TribeProfile> pool, int guestsPerShift = 6, int? seed = null) -> List<ShiftGuestAssignment>`
  - `ShiftRank` enum (`S`, `A`, `B`, `C`) and `ShiftReport` (`float AverageScore`, `int SpCount`, `bool IsFired`, `ShiftRank Rank`, `string BestTribeName`, `string StiffestTribeName`)
  - `ShiftScoreCalculator` (`int CurrentGuestPatience` init `3`, `int SpCount` init `0`, `bool IsShiftOver`, `bool IsFired`, `RecordAttempt(string tribeDisplayName, int score, int passThreshold = 65) -> AttemptOutcome`, `BuildReport() -> ShiftReport`)

- [ ] **Step 1: Create `D:\LoketNusantara_Unity` via Unity 6 CLI, initialize git, copy `docs/superpowers/`, add `com.whisper.unity` + `com.unity.textmeshpro` + `com.unity.test-framework` to `Packages/manifest.json`, and download `ggml-tiny.bin` into `Assets/StreamingAssets/Whisper/ggml-tiny.bin`**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -quit -createProject "D:\LoketNusantara_Unity" -logFile "D:\LoketNusantara_Unity\Logs\create.log"
```
Expected: `D:\LoketNusantara_Unity\Assets` and `ProjectSettings` exist; `ggml-tiny.bin` (> 30 MB, from HuggingFace `ggerganov/whisper.cpp`) exists in `Assets\StreamingAssets\Whisper\ggml-tiny.bin`; `.gitignore` excludes `Library/`, `Temp/`, `Logs/`, `Builds/`, `Obj/`.

- [ ] **Step 2: Write the failing EditMode tests in `Assets/Tests/EditMode/ShiftDeckAndScoreTests.cs`**

```csharp
[Test]
public void BuildShiftQueue_DrawsSixUniqueShuffledTribesAndAvoidsImmediatePhraseRepeat()
{
    var pool = CreateMockTribePool(count: 8, phrasesPerTribe: 6);
    var deck = new ShiftDeckManager();
    var q1 = deck.BuildShiftQueue(pool, guestsPerShift: 6, seed: 42);
    Assert.AreEqual(6, q1.Count);
    Assert.AreEqual(6, q1.Select(x => x.Tribe.tribeId).Distinct().Count());
}

[Test]
public void ShiftScoreCalculator_ThreeFailsIssuesOneSpRecordsZeroAndThreeSpFiresPlayer()
{
    var calc = new ShiftScoreCalculator(guestsPerShift: 6);
    calc.RecordAttempt("Batak", 50);
    calc.RecordAttempt("Batak", 60);
    var third = calc.RecordAttempt("Batak", 64);
    Assert.AreEqual(AttemptOutcome.GuestWalkedOutSpIssued, third);
    Assert.AreEqual(1, calc.SpCount);
    Assert.AreEqual(3, calc.CurrentGuestPatience);

    for (int g = 0; g < 2; g++)
    {
        calc.RecordAttempt("Jawa", 40);
        calc.RecordAttempt("Jawa", 40);
        calc.RecordAttempt("Jawa", 40);
    }
    Assert.IsTrue(calc.IsFired);
}

[Test]
public void BuildReport_UsesPassingAttemptScoreAndEnforcesRankThresholds()
{
    var calc = new ShiftScoreCalculator(guestsPerShift: 6);
    calc.RecordAttempt("Batak", 52); // failed first try
    calc.RecordAttempt("Batak", 90); // passed second try -> records 90
    calc.RecordAttempt("Jawa", 88);
    calc.RecordAttempt("Sunda", 86);
    calc.RecordAttempt("Minang", 84);
    calc.RecordAttempt("Papua", 82);
    calc.RecordAttempt("Bali", 86);

    ShiftReport report = calc.BuildReport();
    Assert.AreEqual(86f, report.AverageScore, 0.01f);
    Assert.AreEqual(ShiftRank.S, report.Rank);
    Assert.AreEqual("Batak", report.BestTribeName);
    Assert.AreEqual("Papua", report.StiffestTribeName);
}
```

- [ ] **Step 3: Run Unity EditMode test runner via CLI to verify compilation/test failure**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testResults "D:\LoketNusantara_Unity\Logs\test-task1-fail.xml" -logFile "D:\LoketNusantara_Unity\Logs\test-task1-fail.log"
```
Expected: Non-zero exit / compile error because `ShiftDeckManager` and `ShiftScoreCalculator` are not defined yet.

- [ ] **Step 4: Implement `ProsodyContour.cs`, `PhraseEntry.cs`, `TribeProfile.cs`, `ShiftDeckManager.cs`, and `ShiftScoreCalculator.cs` in `Assets/Scripts/Core/`**

Pin rank thresholds strictly to the spec: `Rank.S` requires `AverageScore >= 85f && SpCount == 0`; `Rank.A` for `>= 75f`; `Rank.B` for `>= 65f`; `Rank.C` for `< 65f`. Track `lastPhraseIdByTribe` inside `ShiftDeckManager` so consecutive shifts pick a different phrase when a tribe has `> 1` phrase.

- [ ] **Step 5: Run EditMode tests and verify PASS**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testResults "D:\LoketNusantara_Unity\Logs\test-task1-pass.xml" -logFile "D:\LoketNusantara_Unity\Logs\test-task1-pass.log"
```
Expected: `result="Passed"` for all tests in `ShiftDeckAndScoreTests` in `test-task1-pass.xml`.

- [ ] **Step 6: Commit Task 1**

```powershell
git -C "D:\LoketNusantara_Unity" add .
git -C "D:\LoketNusantara_Unity" commit -m "feat(core): bootstrap Unity 6 project, whisper package, and shift deck/scoring domain"
```

---

### Task 2: Import & Configure the 13 Custom FBX Assets and Shared Humanoid Animations

**Files:**
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Editor/LoketNusantara.Editor.asmdef`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Editor/FbxAssetPipelineSetup.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Editor/NpcAnimationGenerator.cs`
- Test: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/FbxAndStarterPackAuditTests.cs`

**Interfaces:**
- Produces:
  - `FbxAssetPipelineSetup.ImportAndConfigureAllFbx(string sourceDir = @"D:\LoketNusantara_Assets\FBX")` (also exposed as `[MenuItem("Tools/Loket Nusantara/1. Import & Configure 3D Assets")]`)
  - `NpcAnimationGenerator.GenerateSharedControllerAndClips()` producing `Assets/Art/Animations/NpcLoketController.controller` with parameters/states: `Walk`, `SitDown`, `SitIdle`, `TalkGesture`, `ReactFail`, `ReactPass`
  - Configured prefabs in `Assets/Prefabs/Room/Room_LoketUtama.prefab`, `Assets/Prefabs/NPCs/NPC_<Suku>.prefab`, and `Assets/Prefabs/Props/Prop_<Suku>.prefab`

- [ ] **Step 1: Write the failing EditMode asset contract tests in `Assets/Tests/EditMode/FbxAndStarterPackAuditTests.cs`**

```csharp
[Test]
public void ImportedRoomAndNpcPrefabs_MatchVerifiedBlenderHierarchyHumanoidAndMouthOpenContracts()
{
    var room = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Room/Room_LoketUtama.prefab");
    Assert.IsNotNull(room);
    foreach (string child in new[] { "Door_Loket", "Panorama_Screen", "Lamp_Desk_Bulb", "Lamp_Door_Bulb", "Desk_Nameplate", "Prop_SpawnPoint", "NPC_Chair" })
        Assert.IsNotNull(room.transform.Find(child), $"Missing child {child}");

    foreach (string tribe in new[] { "Batak", "Jawa", "Sunda", "Minang", "Papua", "Bali" })
    {
        var npc = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/NPCs/NPC_{tribe}.prefab");
        Assert.IsNotNull(npc, $"Missing NPC_{tribe}");
        var animator = npc.GetComponent<Animator>();
        Assert.IsNotNull(animator);
        Assert.IsTrue(animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman, $"NPC_{tribe} avatar not valid Humanoid");
        var smr = npc.GetComponentInChildren<SkinnedMeshRenderer>();
        Assert.GreaterOrEqual(smr.sharedMesh.GetBlendShapeIndex("MouthOpen"), 0, $"NPC_{tribe} missing MouthOpen blendshape");
    }
}
```

- [ ] **Step 2: Run EditMode tests to verify failure before import**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testFilter "ImportedRoomAndNpcPrefabs_MatchVerifiedBlenderHierarchyHumanoidAndMouthOpenContracts" -testResults "D:\LoketNusantara_Unity\Logs\test-task2-fail.xml"
```
Expected: FAIL (`Room_LoketUtama.prefab` is null).

- [ ] **Step 3: Implement `NpcAnimationGenerator.cs` and `FbxAssetPipelineSetup.cs` in `Assets/Scripts/Editor/`, then run batchmode `-executeMethod LoketNusantara.Editor.FbxAssetPipelineSetup.RunBatchSetup`**

In `FbxAssetPipelineSetup`: copy all 13 `.fbx` and 12 `*_BaseColor.png` files into `Assets/Art/FBX/`; set `ModelImporter.animationType = ModelImporterAnimationType.Human` and `importBlendShapes = true` on `NPC_*.fbx`; bind each `*_BaseColor.png` texture to its extracted `Standard` material (`_MainTex`); enable emission support on `M_IndicatorBulb_Desk` and `M_IndicatorBulb_Door`; generate the 6 humanoid muscle-curve `AnimationClip` assets + `NpcLoketController.controller`; save `Room_LoketUtama.prefab`, 6 `NPC_*.prefab` (with `Animator` + `AudioSource`), and 6 `Prop_*.prefab`.

- [ ] **Step 4: Re-run the EditMode FBX contract test and verify PASS**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testFilter "ImportedRoomAndNpcPrefabs_MatchVerifiedBlenderHierarchyHumanoidAndMouthOpenContracts" -testResults "D:\LoketNusantara_Unity\Logs\test-task2-pass.xml"
```
Expected: `result="Passed"` in `test-task2-pass.xml`.

- [ ] **Step 5: Commit Task 2**

```powershell
git -C "D:\LoketNusantara_Unity" add .
git -C "D:\LoketNusantara_Unity" commit -m "feat(art): import 13 Blender FBX assets, configure Humanoid avatars, and generate shared animations"
```

---

### Task 3: Offline Acoustic DSP Engine (`VoiceActivityTrimmer`, `ProsodyExtractor`, `ProsodyDtwScorer`)

**Files:**
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Voice/LoketNusantara.Voice.asmdef`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Voice/VoiceActivityTrimmer.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Voice/ProsodyExtractor.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Voice/ProsodyDtwScorer.cs`
- Test: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/ProsodyExtractorAndDtwTests.cs`

**Interfaces:**
- Consumes: `ProsodyContour` from `LoketNusantara.Core`
- Produces:
  - `TrimResult` (`bool IsValidSpeech`, `float[] TrimmedSamples`, `float[] SttPaddedSamples`, `float ActiveDurationSeconds`, `float PeakRms`)
  - `VoiceActivityTrimmer.TrimAndPad(float[] samples, int sampleRate = 16000, float rmsSilenceThreshold = 0.012f, float minSpeechSeconds = 0.35f, float minSttSeconds = 1.25f) -> TrimResult`
  - `ProsodyExtractionResult` (`ProsodyContour Contour`, `float PitchStdDevSemitones`, `bool IsMonotone`)
  - `ProsodyExtractor.Extract(float[] trimmedSamples, int sampleRate = 16000) -> ProsodyExtractionResult`
  - `ProsodyComparisonResult` (`float PitchContourScore`, `float EnergyContourScore`, `float TempoScore`, `float CompositeScore`, `bool FailedByMonotone`)
  - `ProsodyDtwScorer.Compare(ProsodyExtractionResult attempt, ProsodyContour reference) -> ProsodyComparisonResult`

- [ ] **Step 1: Write failing DSP & Review-Focus tests in `Assets/Tests/EditMode/ProsodyExtractorAndDtwTests.cs`**

```csharp
[Test]
public void Compare_OctaveShiftedIdenticalIntonationCurve_ScoresAbovePointEightFive()
{
    float[] maleCurve = SynthesizePitchGlide(sampleRate: 16000, duration: 1.4f, startHz: 120f, peakHz: 185f, endHz: 135f);
    float[] femaleCurve = SynthesizePitchGlide(sampleRate: 16000, duration: 1.45f, startHz: 240f, peakHz: 370f, endHz: 270f);

    var reference = ProsodyExtractor.Extract(maleCurve, 16000).Contour;
    var attempt = ProsodyExtractor.Extract(femaleCurve, 16000);
    var cmp = ProsodyDtwScorer.Compare(attempt, reference);

    Assert.GreaterOrEqual(cmp.PitchContourScore, 0.85f);
    Assert.GreaterOrEqual(cmp.CompositeScore, 0.85f);
}

[Test]
public void Extract_MonotoneSignal_ProducesFiniteZeroContourAndFailsExpressiveReference()
{
    float[] expressive = SynthesizePitchGlide(16000, 1.4f, 115f, 210f, 130f);
    float[] flat = SynthesizePitchGlide(16000, 1.4f, 150f, 150f, 150f);

    var reference = ProsodyExtractor.Extract(expressive, 16000).Contour;
    var attempt = ProsodyExtractor.Extract(flat, 16000);
    Assert.IsTrue(attempt.IsMonotone);
    Assert.IsTrue(attempt.Contour.normalizedPitch.All(x => !float.IsNaN(x) && !float.IsInfinity(x)));

    var cmp = ProsodyDtwScorer.Compare(attempt, reference);
    Assert.Less(cmp.PitchContourScore, 0.35f);
    Assert.IsTrue(cmp.FailedByMonotone);
}

[Test]
public void Extract_SignalWithUnvoicedGaps_InterpolatesWithoutOutlierSpikes()
{
    float[] gapped = SynthesizePitchGlideWithUnvoicedStop(16000, 1.4f, gapStartSec: 0.55f, gapDurationSec: 0.12f);
    var res = ProsodyExtractor.Extract(gapped, 16000);
    Assert.IsTrue(res.Contour.normalizedPitch.All(v => Mathf.Abs(v) < 4.0f));
}
```

- [ ] **Step 2: Run EditMode tests to verify failure**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testFilter "ProsodyExtractorAndDtwTests" -testResults "D:\LoketNusantara_Unity\Logs\test-task3-fail.xml"
```
Expected: FAIL (missing `ProsodyExtractor` and `ProsodyDtwScorer`).

- [ ] **Step 3: Implement `VoiceActivityTrimmer.cs`, `ProsodyExtractor.cs`, and `ProsodyDtwScorer.cs` in `Assets/Scripts/Voice/`**

Use `25 ms` frames (`400` samples at `16 kHz`) with `10 ms` hop (`160` samples); YIN difference function + cumulative mean normalized difference (`threshold = 0.15f`) over `75..450 Hz`; convert voiced Hz to semitones `12f * Mathf.Log(hz / 100f, 2f)`; linearly interpolate across internal unvoiced runs; if voiced semitone `stdDev < 0.15f`, mark `IsMonotone = true` and fill `normalizedPitch` with `0f`, otherwise Z-score normalize `(s - mean) / stdDev`. In `ProsodyDtwScorer`, use Sakoe-Chiba band `max(8, N / 4)` and combine `0.50f * PitchContourScore + 0.30f * EnergyContourScore + 0.20f * TempoScore` (plus penalize `PitchContourScore` when `attempt.IsMonotone && referenceHasVariance`).

- [ ] **Step 4: Run `ProsodyExtractorAndDtwTests` and verify PASS**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testFilter "ProsodyExtractorAndDtwTests" -testResults "D:\LoketNusantara_Unity\Logs\test-task3-pass.xml"
```
Expected: `result="Passed"` for all tests in `ProsodyExtractorAndDtwTests`.

- [ ] **Step 5: Commit Task 3**

```powershell
git -C "D:\LoketNusantara_Unity" add .
git -C "D:\LoketNusantara_Unity" commit -m "feat(voice): implement VAD silence trimmer, Z-score YIN pitch extractor, and Sakoe-Chiba DTW scorer"
```

---

### Task 4: Indonesian Text Similarity, Whisper Local Adapter, and Hybrid `AccentEvaluator`

**Files:**
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Voice/TextSimilarityScorer.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Voice/ITranscriber.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Voice/WhisperUnityTranscriber.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Voice/AccentEvaluator.cs`
- Test: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/AccentEvaluatorTests.cs`

**Interfaces:**
- Consumes: `PhraseEntry` (`Core`), `VoiceActivityTrimmer`, `ProsodyExtractor`, `ProsodyDtwScorer` (`Voice`), `Whisper.WhisperManager` (`com.whisper.unity`)
- Produces:
  - `TextSimilarityScorer.ComputeBestSimilarity(string transcript, string targetPhrase, IReadOnlyList<string> aliases) -> float` (`0..1`)
  - `ITranscriber.TranscribeAsync(float[] pcm16kMono) -> Task<string>` and `bool IsReady { get; }`
  - `EvaluationStatus` enum (`TooQuietOrShort`, `Evaluated`, `PlaceholderEvaluated`)
  - `AccentDiagnostic` enum (`None`, `TooQuiet`, `WordsInaccurate`, `IntonationTooFlat`, `TempoMismatch`)
  - `AccentEvaluationResult` (`EvaluationStatus Status`, `int FinalScore`, `bool Passed`, `float TextSimilarity`, `float ProsodySimilarity`, `string RecognizedText`, `AccentDiagnostic Diagnostic`, `string FeedbackMessageId`)
  - `AccentEvaluator.EvaluateAsync(float[] rawPcm16kMono, PhraseEntry phrase, int passThreshold = 65) -> Task<AccentEvaluationResult>`

- [ ] **Step 1: Write failing unit tests (including Review Focus #1 and #5) in `Assets/Tests/EditMode/AccentEvaluatorTests.cs`**

```csharp
[Test]
public void ComputeBestSimilarity_MatchesPhoneticAliasAtFullCredit()
{
    float score = TextSimilarityScorer.ComputeBestSimilarity(
        transcript: "Jangan kau lama lama kali di situ ba!",
        targetPhrase: "Jangan kau lama-lama kali di situ, bah!",
        aliases: new[] { "jangan kau lama lama kali di situ ba" });
    Assert.GreaterOrEqual(score, 0.98f);
}

[Test]
public async Task EvaluateAsync_PadsShortTrimmedAudioForTranscriberWithoutDistortingTempo()
{
    int capturedSttSampleLength = 0;
    var fakeTranscriber = new StubTranscriber(samples =>
    {
        capturedSttSampleLength = samples.Length;
        return "Horas bah";
    });
    float[] refAudio = SynthesizePitchGlide(16000, duration: 0.70f, 130f, 200f, 150f);
    var phrase = new PhraseEntry
    {
        targetPhrase = "Horas bah!",
        referenceVoiceClip = AudioClip.Create("ref", refAudio.Length, 1, 16000, false),
        bakedProsody = ProsodyExtractor.Extract(refAudio, 16000).Contour
    };

    var evaluator = new AccentEvaluator(fakeTranscriber);
    var result = await evaluator.EvaluateAsync(refAudio, phrase, passThreshold: 65);

    Assert.GreaterOrEqual(capturedSttSampleLength, 20000); // >= 1.25s padded for whisper.cpp
    Assert.IsTrue(result.Passed);
    Assert.GreaterOrEqual(result.FinalScore, 85);
}

[Test]
public async Task EvaluateAsync_CapsFinalScoreAtFortyNineWhenTextSimilarityBelowPointFourFive()
{
    var fakeTranscriber = new StubTranscriber(_ => "kalimat salah total");
    float[] refAudio = SynthesizePitchGlide(16000, 1.3f, 120f, 210f, 140f);
    var phrase = new PhraseEntry
    {
        targetPhrase = "Jangan kau lama-lama kali di situ, bah!",
        referenceVoiceClip = AudioClip.Create("ref", refAudio.Length, 1, 16000, false),
        bakedProsody = ProsodyExtractor.Extract(refAudio, 16000).Contour
    };

    var result = await new AccentEvaluator(fakeTranscriber).EvaluateAsync(refAudio, phrase);
    Assert.LessOrEqual(result.FinalScore, 49);
    Assert.IsFalse(result.Passed);
    Assert.AreEqual(AccentDiagnostic.WordsInaccurate, result.Diagnostic);
}
```

- [ ] **Step 2: Run EditMode tests to verify failure**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testFilter "AccentEvaluatorTests" -testResults "D:\LoketNusantara_Unity\Logs\test-task4-fail.xml"
```
Expected: FAIL (`AccentEvaluator` and `TextSimilarityScorer` missing).

- [ ] **Step 3: Implement `TextSimilarityScorer.cs`, `ITranscriber.cs`, `WhisperUnityTranscriber.cs`, and `AccentEvaluator.cs`**

In `WhisperUnityTranscriber`, configure `WhisperManager` (`Language = "id"`, `IsModelPathInStreamingAssets = true`, `ModelPath = "Whisper/ggml-tiny.bin"`) and call `GetTextAsync(pcm16kMono, 16000, 1)`. In `AccentEvaluator`: return `EvaluationStatus.TooQuietOrShort` (no patience penalty) when `!trim.IsValidSpeech`; pass `trim.SttPaddedSamples` to `ITranscriber` and `trim.TrimmedSamples` to `ProsodyExtractor`; apply `Round(0.40f * text * 100f + 0.60f * prosody * 100f)` capped at `49` if `text < 0.45f`; support `[PLACEHOLDER]` fallback (`text >= 0.70f`) when `referenceVoiceClip == null`; map Indonesian feedback copy without em dashes (`"Kata belum tepat"`, `"Logat masih terlalu datar"`, `"Tempo kurang pas"`, `"Suara tidak terdengar, coba bicara lebih dekat ke mikrofon"`).

- [ ] **Step 4: Run `AccentEvaluatorTests` and verify PASS**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testFilter "AccentEvaluatorTests" -testResults "D:\LoketNusantara_Unity\Logs\test-task4-pass.xml"
```
Expected: `result="Passed"` for all tests in `AccentEvaluatorTests`.

- [ ] **Step 5: Commit Task 4**

```powershell
git -C "D:\LoketNusantara_Unity" add .
git -C "D:\LoketNusantara_Unity" commit -m "feat(voice): add Whisper Indonesian adapter, alias text scorer, and hybrid AccentEvaluator"
```

---

### Task 5: Opsi 1 Starter Pack Generator (Panoramas, Stings, 6 `TribeProfile` Decks, `[CONTOH AWAL]` Voices) & Editor `Reference Voice Recorder`

**Files:**
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Editor/StarterPackAssetGenerator.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Editor/ReferenceVoiceRecorderWindow.cs`
- Modify: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/FbxAndStarterPackAuditTests.cs`

**Interfaces:**
- Consumes: `TribeProfile`, `PhraseEntry`, `ProsodyContour` (`Core`), `VoiceActivityTrimmer`, `ProsodyExtractor` (`Voice`), Prefabs from Task 2
- Produces:
  - `StarterPackAssetGenerator.GenerateAllStarterAssets()` (`[MenuItem("Tools/Loket Nusantara/2. Generate Opsi 1 Starter Pack")]`) creating:
    - `Assets/Art/Panoramas/Panorama_<Suku>.png` (`1280x720` regional poster artwork for Batak/Danau Toba, Jawa/Prambanan-Merapi, Sunda/Priangan, Minang/Rumah Gadang, Papua/Raja Ampat, Bali/Pura Ulun Danu)
    - `Assets/Audio/Stings/Sting_<Suku>.wav` (`44.1 kHz`, `3.0s` synthesized regional pentatonic/modal instrument motif)
    - `Assets/Audio/Voices/<Suku>/*.wav` (`16 kHz` mono `[CONTOH AWAL]` voice clips for greeting, 6 challenge phrases, pass praise, fail tease)
    - `Assets/Resources/Tribes/Tribe_<Suku>.asset` (`isHumanRecorded = false`, `bakedProsody` populated, zero em dashes in all text)
  - `ReferenceVoiceRecorderWindow` (`[MenuItem("Tools/Loket Nusantara/Reference Voice Recorder")]`) with `SaveRecordedClipAndBakeProsody(TribeProfile profile, int phraseIndex, float[] pcm16kMono)` setting `isHumanRecorded = true`

- [ ] **Step 1: Add failing Starter Pack & Recorder baking tests to `Assets/Tests/EditMode/FbxAndStarterPackAuditTests.cs`**

```csharp
[Test]
public void StarterPackTribeProfiles_ContainSixCompleteTribesWithValidAudioPanoramasProsodyAndNoEmDashes()
{
    TribeProfile[] tribes = Resources.LoadAll<TribeProfile>("Tribes");
    Assert.AreEqual(6, tribes.Length);

    foreach (var t in tribes)
    {
        Assert.IsNotNull(t.npcPrefab, t.tribeId);
        Assert.IsNotNull(t.deskPropPrefab, t.tribeId);
        Assert.IsNotNull(t.panoramaTexture, t.tribeId);
        Assert.IsNotNull(t.entranceStingClip, t.tribeId);
        Assert.IsNotNull(t.greetingClip, t.tribeId);
        Assert.GreaterOrEqual(t.challengePhrases.Count, 6, t.tribeId);
        Assert.IsFalse(t.greetingSubtitle.Contains('\u2014') || t.greetingSubtitle.Contains('\u2013'));

        foreach (var p in t.challengePhrases)
        {
            Assert.IsNotNull(p.referenceVoiceClip, p.phraseId);
            Assert.IsFalse(p.isHumanRecorded);
            Assert.Greater(p.bakedProsody.normalizedPitch.Length, 10, p.phraseId);
            Assert.IsFalse(p.targetPhrase.Contains('\u2014') || p.targetPhrase.Contains('\u2013'));
        }
    }

    float[] humanPcm = SynthesizePitchGlide(16000, 1.2f, 130f, 205f, 145f);
    ReferenceVoiceRecorderWindow.SaveRecordedClipAndBakeProsody(tribes[0], phraseIndex: 0, humanPcm);
    Assert.IsTrue(tribes[0].challengePhrases[0].isHumanRecorded);
}
```

- [ ] **Step 2: Run EditMode tests to verify failure**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testFilter "StarterPackTribeProfiles_ContainSixCompleteTribesWithValidAudioPanoramasProsodyAndNoEmDashes" -testResults "D:\LoketNusantara_Unity\Logs\test-task5-fail.xml"
```
Expected: FAIL (`Resources.LoadAll<TribeProfile>("Tribes")` returns 0 items).

- [ ] **Step 3: Implement `StarterPackAssetGenerator.cs` and `ReferenceVoiceRecorderWindow.cs`, then execute `StarterPackAssetGenerator.GenerateAllStarterAssets` in batchmode**

Author 6 culturally respectful, warm, authentic challenge phrases + `acceptedTranscriptAliases` + greeting/pass/fail lines per tribe (Batak, Jawa, Sunda, Minang, Papua, Bali). Synthesize initial `.wav` voice files locally via PowerShell/.NET `System.Speech.Synthesis` (or local formant/prosody pitch-contour shaper when `id-ID` SAPI voice is absent so each tribe's `.wav` carries distinct regional pitch inflection for DTW), write PCM `.wav` headers cleanly, import via `AssetDatabase.Refresh()`, and pre-bake `ProsodyContour` on all 36 `PhraseEntry` items.

- [ ] **Step 4: Run `FbxAndStarterPackAuditTests` and verify PASS**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testFilter "FbxAndStarterPackAuditTests" -testResults "D:\LoketNusantara_Unity\Logs\test-task5-pass.xml"
```
Expected: `result="Passed"` for all FBX and Starter Pack audit tests.

- [ ] **Step 5: Commit Task 5**

```powershell
git -C "D:\LoketNusantara_Unity" add .
git -C "D:\LoketNusantara_Unity" commit -m "feat(content): generate Opsi 1 starter pack for 6 Indonesian tribes and add Editor Reference Voice Recorder"
```

---

### Task 6: 3D Room Stage Controller, NPC Actor & `MouthOpen` Lip-Sync, Desk Camera, and Microphone Service

**Files:**
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Voice/MicrophoneCaptureService.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/LoketNusantara.Gameplay.asmdef`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/RoomStageController.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/NpcActorController.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/DeskCameraRig.cs`
- Test: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/ShiftSessionAndHudTests.cs` (part 1: room stage, lip-sync, camera, mic states)

**Interfaces:**
- Consumes: `TribeProfile` (`Core`)
- Produces:
  - `IMicrophoneService` (`IReadOnlyList<string> AvailableDevices`, `string SelectedDevice`, `bool HasMicrophone`, `void RefreshDevices()`, `bool TryBeginRecording(out string errorMessage)`, `float[] EndRecordingAndGetPcm16k()`, `void FillLiveWaveformBars(float[] bars24)`) and `MicrophoneCaptureService : MonoBehaviour, IMicrophoneService`
  - `LampIndicatorState` enum (`Neutral`, `PassGreen`, `FailRed`)
  - `RoomStageController : MonoBehaviour` (`BindRoomHierarchy(Transform roomRoot)`, `ApplyTribeTheme(TribeProfile tribe)`, `SetLampState(LampIndicatorState state)`, `SetDoorOpen(bool isOpen)`)
  - `NpcActorController : MonoBehaviour` (`BindNpcInstance(GameObject npcInstance)`, `float ComputeMouthOpenWeight(float[] audioWindow, float currentWeight, float dt)`, `PlayVoiceClip(AudioClip clip, string animStateName)`)
  - `DeskCameraRig : MonoBehaviour` (`bool ReducedMotion { get; set; }`, `FocusOnDoor()`, `FocusOnSeatedNpc()`)

- [ ] **Step 1: Write failing EditMode component tests in `Assets/Tests/EditMode/ShiftSessionAndHudTests.cs`**

```csharp
[Test]
public void RoomStageController_ApplyTribeThemeAndLampState_UpdatesPanoramaPropNameplateAndBulbEmissions()
{
    var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Room/Room_LoketUtama.prefab");
    var roomInstance = Object.Instantiate(roomPrefab);
    var stage = roomInstance.AddComponent<RoomStageController>();
    stage.BindRoomHierarchy(roomInstance.transform);

    var batak = Resources.Load<TribeProfile>("Tribes/Tribe_Batak");
    stage.ApplyTribeTheme(batak);
    Assert.AreEqual(batak.panoramaTexture, stage.CurrentPanoramaTexture);
    Assert.AreEqual(1, roomInstance.transform.Find("Prop_SpawnPoint").childCount);
    StringAssert.Contains(batak.regionName, stage.NameplateText);

    stage.SetLampState(LampIndicatorState.PassGreen);
    Assert.AreEqual(LampIndicatorState.PassGreen, stage.CurrentLampState);
    Object.DestroyImmediate(roomInstance);
}

[Test]
public void NpcActorController_ComputeMouthOpenWeight_RespondsToSpeechAmplitudeAndClosesOnSilence()
{
    float[] loud = Enumerable.Repeat(0.25f, 256).ToArray();
    float[] silent = new float[256];
    float open = NpcActorController.ComputeMouthOpenWeight(loud, currentWeight: 0f, dt: 0.05f);
    float closed = NpcActorController.ComputeMouthOpenWeight(silent, currentWeight: open, dt: 0.5f);
    Assert.Greater(open, 35f);
    Assert.Less(closed, 5f);
}
```

- [ ] **Step 2: Run EditMode tests to verify failure**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testFilter "ShiftSessionAndHudTests" -testResults "D:\LoketNusantara_Unity\Logs\test-task6-fail.xml"
```
Expected: FAIL (`RoomStageController` and `NpcActorController` missing).

- [ ] **Step 3: Implement `MicrophoneCaptureService.cs`, `RoomStageController.cs`, `NpcActorController.cs`, and `DeskCameraRig.cs`**

In `RoomStageController`: rotate `Door_Loket` around local Y (`-85f` open, `0f` closed); assign `M_PanoramaDynamic.mainTexture`; clear & instantiate `tribe.deskPropPrefab` under `Prop_SpawnPoint` at local `(0,0,0)`; create/update World-Space `TextMeshPro` on `Desk_Nameplate`; update `_Color`, `_EmissionColor` (`EnableKeyword("_EMISSION")`), and attached `Light` color on `Lamp_Desk_Bulb` and `Lamp_Door_Bulb`. In `DeskCameraRig`: keep `Cursor.lockState = CursorLockMode.None; Cursor.visible = true` and disable mouse parallax when `ReducedMotion == true`.

- [ ] **Step 4: Run `ShiftSessionAndHudTests` and verify PASS**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testFilter "ShiftSessionAndHudTests" -testResults "D:\LoketNusantara_Unity\Logs\test-task6-pass.xml"
```
Expected: `result="Passed"` in `test-task6-pass.xml`.

- [ ] **Step 5: Commit Task 6**

```powershell
git -C "D:\LoketNusantara_Unity" add .
git -C "D:\LoketNusantara_Unity" commit -m "feat(gameplay): implement RoomStageController, NPC MouthOpen lip-sync, DeskCameraRig, and MicrophoneCaptureService"
```

---

### Task 7: "Loket Pelayanan Nusantara" HUD, 5 UI States, Keyboard Accessibility, and `ShiftSessionController`

**Files:**
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/LoketTheme.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/KeyboardFocusRing.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/LoketHudView.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/ShiftSessionController.cs`
- Modify: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/ShiftSessionAndHudTests.cs` (part 2: 5 HUD states, mic-error safety, keyboard focus ring, shift loop)

**Interfaces:**
- Consumes: `ShiftDeckManager`, `ShiftScoreCalculator`, `TribeProfile`, `PhraseEntry` (`Core`), `IMicrophoneService`, `AccentEvaluator`, `ITranscriber` (`Voice`), `RoomStageController`, `NpcActorController`, `DeskCameraRig` (`Gameplay`)
- Produces:
  - `HudState` enum (`LoadingModel`, `Ready`, `Recording`, `Evaluating`, `MicError`)
  - `LoketTheme` static color constants (`PanelDarkTeak #1A1410`, `TextWarmIvory #FAF4E8`, `AccentAgedBrass #E0C068`, `StampFailRed #8F1D21`, `StampPassGreen #145932`)
  - `KeyboardFocusRing : MonoBehaviour, ISelectHandler, IDeselectHandler` (`3px` `#E0C068` `Outline` toggled on selection)
  - `LoketHudView : MonoBehaviour` (`BuildRuntimeUi(Canvas rootCanvas)`, `SetHudState(HudState state, string detailMessage = null)`, `BindChallenge(TribeProfile tribe, PhraseEntry phrase, int patience, int spCount, int guestIndex, int totalGuests)`, `ShowEvaluationStamp(AccentEvaluationResult result)`, `ShowGameOver(ShiftReport report)`, `ShowShiftReport(ShiftReport report)`)
  - `ShiftSessionController : MonoBehaviour` (`Initialize(ITranscriber transcriber, IMicrophoneService micService)`, `StartNewShift(int? seed = null)`, `HandlePushToTalkPressed()`, `HandlePushToTalkReleasedAsync() -> Task`, `ReplayReferenceExample()`)

- [ ] **Step 1: Add failing HUD state, mic-disconnect (Review Focus #4), badge honesty, and shift-flow tests in `Assets/Tests/EditMode/ShiftSessionAndHudTests.cs`**

```csharp
[Test]
public void OnAttemptAbortedByMicError_PreservesGuestPatienceAndSpCount()
{
    var rig = BuildTestSessionHarness(hasMicrophone: false);
    rig.Session.StartNewShift(seed: 7);
    rig.Session.HandlePushToTalkPressed();

    Assert.AreEqual(HudState.MicError, rig.Hud.CurrentState);
    Assert.AreEqual(3, rig.Session.CurrentGuestPatience);
    Assert.AreEqual(0, rig.Session.CurrentSpCount);
    rig.Dispose();
}

[Test]
public void BindChallenge_DisplaysContohAwalBadgeForSyntheticClipAndHidesItForHumanRecording()
{
    var hudGo = new GameObject("HudCanvas", typeof(Canvas));
    var hud = hudGo.AddComponent<LoketHudView>();
    hud.BuildRuntimeUi(hudGo.GetComponent<Canvas>());

    var batak = Resources.Load<TribeProfile>("Tribes/Tribe_Batak");
    var syntheticPhrase = batak.challengePhrases[0];
    syntheticPhrase.isHumanRecorded = false;
    hud.BindChallenge(batak, syntheticPhrase, patience: 3, spCount: 0, guestIndex: 1, totalGuests: 6);
    StringAssert.Contains("[CONTOH AWAL]", hud.ExampleBadgeText);

    syntheticPhrase.isHumanRecorded = true;
    hud.BindChallenge(batak, syntheticPhrase, patience: 3, spCount: 0, guestIndex: 1, totalGuests: 6);
    Assert.IsFalse(hud.IsExampleBadgeVisible);
    Object.DestroyImmediate(hudGo);
}
```

- [ ] **Step 2: Run EditMode tests to verify failure**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testFilter "OnAttemptAbortedByMicError_PreservesGuestPatienceAndSpCount" -testResults "D:\LoketNusantara_Unity\Logs\test-task7-fail.xml"
```
Expected: FAIL (`LoketHudView` and `ShiftSessionController` missing).

- [ ] **Step 3: Implement `LoketTheme.cs`, `KeyboardFocusRing.cs`, `LoketHudView.cs`, and `ShiftSessionController.cs`**

Apply `LoketTheme` colors strictly; attach `KeyboardFocusRing` + explicit `Navigation` (`Automatic`/`Explicit`) to every interactive `Button`, `Dropdown`, and `Toggle`; wire keyboard shortcuts (`Space` -> `ReplayReferenceExample()`, `Hold V` -> `HandlePushToTalkPressed()`/`HandlePushToTalkReleasedAsync()`, `Escape` -> toggle Settings/Pause modal with Auto-VAD & Reduced Motion toggles and microphone device dropdown + `Periksa Ulang Mikrofon` button). Ensure every Pass/Fail stamp displays text score + diagnostic reason alongside the 3D green/red lamp change.

- [ ] **Step 4: Run all `ShiftSessionAndHudTests` and verify PASS**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testFilter "ShiftSessionAndHudTests" -testResults "D:\LoketNusantara_Unity\Logs\test-task7-pass.xml"
```
Expected: `result="Passed"` for all tests in `ShiftSessionAndHudTests`.

- [ ] **Step 5: Commit Task 7**

```powershell
git -C "D:\LoketNusantara_Unity" add .
git -C "D:\LoketNusantara_Unity" commit -m "feat(ui): build Loket Pelayanan Nusantara accessible HUD and full ShiftSessionController loop"
```

---

### Task 8: Assemble `LoketMain.unity`, Run Full Verification & `antislop` Gate, and Build Windows `Win64` `.exe`

**Files:**
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Editor/LoketSceneAndBuildBuilder.cs`
- Create: `D:/LoketNusantara_Unity/Assets/Scenes/LoketMain.unity`
- Modify: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/FbxAndStarterPackAuditTests.cs` (add scene & `antislop` source hygiene audit test)

**Interfaces:**
- Consumes: All prefabs, `TribeProfile` resources, `WhisperManager`, `RoomStageController`, `DeskCameraRig`, `MicrophoneCaptureService`, `LoketHudView`, `ShiftSessionController`
- Produces:
  - `LoketSceneAndBuildBuilder.BuildMainScene()` (`[MenuItem("Tools/Loket Nusantara/3. Build LoketMain Scene")]`) saving `Assets/Scenes/LoketMain.unity` and registering it in `EditorBuildSettings.scenes`
  - `LoketSceneAndBuildBuilder.BuildWindows64Release()` (`[MenuItem("Tools/Loket Nusantara/4. Build Win64 Release")]`) compiling `D:/LoketNusantara_Unity/Builds/Win64/LoketLintasNusantara.exe`

- [ ] **Step 1: Add failing scene wiring & `antislop` source audit test in `Assets/Tests/EditMode/FbxAndStarterPackAuditTests.cs`**

```csharp
[Test]
public void MainSceneAndScripts_ExistAreWiredAndContainZeroEmDashes()
{
    Assert.IsTrue(File.Exists("Assets/Scenes/LoketMain.unity"), "LoketMain.unity missing");
    Assert.IsTrue(File.Exists("Assets/StreamingAssets/Whisper/ggml-tiny.bin"), "ggml-tiny.bin missing");

    foreach (string csFile in Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories))
    {
        string text = File.ReadAllText(csFile);
        Assert.IsFalse(text.Contains('\u2014') || text.Contains('\u2013'), $"Forbidden dash in {csFile}");
    }
}
```

- [ ] **Step 2: Run EditMode tests to verify failure before scene generation**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testFilter "MainSceneAndScripts_ExistAreWiredAndContainZeroEmDashes" -testResults "D:\LoketNusantara_Unity\Logs\test-task8-fail.xml"
```
Expected: FAIL (`LoketMain.unity` missing).

- [ ] **Step 3: Implement `LoketSceneAndBuildBuilder.cs` and run `BuildMainScene` + full EditMode test suite + `BuildWindows64Release` via CLI**

Wire `Room_LoketUtama` at `(0,0,0)`, warm interior lighting, seated `Main Camera` (`DeskCameraRig`) at player eye position `(0f, 1.25f, -0.75f)` facing the counter, `EventSystem` (Input System / Standalone compatible), `Canvas` (`1920x1080` `ScaleWithScreenSize`, `matchWidthOrHeight = 0.5f`), `WhisperManager` (`ModelPath = "Whisper/ggml-tiny.bin"`, `Language = "id"`), `MicrophoneCaptureService`, and `ShiftSessionController`.

- [ ] **Step 4: Execute full test suite and `Win64` Standalone build verification**

Run:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -quit -projectPath "D:\LoketNusantara_Unity" -executeMethod LoketNusantara.Editor.LoketSceneAndBuildBuilder.BuildMainSceneAndWin64 -logFile "D:\LoketNusantara_Unity\Logs\build-win64.log"
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath "D:\LoketNusantara_Unity" -runTests -testPlatform EditMode -testResults "D:\LoketNusantara_Unity\Logs\test-all-final.xml" -logFile "D:\LoketNusantara_Unity\Logs\test-all-final.log"
Test-Path "D:\LoketNusantara_Unity\Builds\Win64\LoketLintasNusantara.exe"
Test-Path "D:\LoketNusantara_Unity\Builds\Win64\LoketLintasNusantara_Data\StreamingAssets\Whisper\ggml-tiny.bin"
```
Expected: `result="Passed"` across all 5 EditMode test classes (`0` failed), `Build succeeded` in `build-win64.log`, and both `LoketLintasNusantara.exe` and bundled `StreamingAssets\Whisper\ggml-tiny.bin` return `True`.

- [ ] **Step 5: Commit Task 8**

```powershell
git -C "D:\LoketNusantara_Unity" add .
git -C "D:\LoketNusantara_Unity" commit -m "feat(release): assemble LoketMain scene, pass full audit tests, and configure Win64 standalone build"
```
