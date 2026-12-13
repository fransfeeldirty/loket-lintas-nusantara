# Loket Lintas Nusantara v3.0: Self-Voice Replay, Custom Anti-Slop Lobby UI, & 3D Intro Video Hook (Implementation Plan)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Transform the game's first impression and core fun factor by (1) skinning the Main Menu with the user's crafted 2x sprites (`D:\LoketNusantara_Assets\LoketNusantara_MenuSprites`), (2) adding Option 3 **"Dengar Suara Sendiri vs Asli"** with comedic Indonesian roast feedback and shift-end highlight replay, and (3) wiring a drop-in Unity `VideoPlayer` hook for the user's Blender 3D intro story video (`StreamingAssets/Video/LoketIntro.mp4`) with seamless fallback to the 3-card prolog.

**Architecture:** Three cleanly separated vertical slices: an Editor sprite importer (`MenuSpriteImporter.cs`) + `SpriteSwap` theming in `LoketHudView.cs`; a pure-C# PCM replay & comedy feedback module (`PlayerVoiceReplayBuffer.cs`) wired into `ShiftSessionController.cs` and `LoketHudView.cs`; and an optional `IntroVideoPlayer` layer inside `LoketHudView.cs` / `ShiftSessionController.cs` that checks `StreamingAssets/Video/LoketIntro.mp4` at runtime.

**Tech Stack:** Unity 6 (`6000.7.0f1`), C#, Unity UGUI (`SpriteSwap`, `RawImage`), `UnityEngine.Video.VideoPlayer`, NUnit EditMode tests (`D:\LoketNusantara_Unity\.superpowers\sdd\run-editmode-tests.ps1`), existing `VoiceActivityTrimmer`, `LoketHudView`, `ShiftSessionController`.

**Spec:** User PRD request (2026-12-13) + inspected custom sprite pack at `D:\LoketNusantara_Assets\LoketNusantara_MenuSprites`.

---

## Product Requirements Document (PRD v3.0)

### 1. Problem Statement
Playtesting v2.0 revealed two clear gaps:
1. **Gameplay feels too flat/static:** Players only listen -> hold `[V]` -> see a score -> repeat 6 times. The viral comedy of regional accent games comes from hearing your own awkward/funny attempt right next to the native speaker and getting playful, reactive commentary.
2. **Main Menu looks generic ("AI slop"):** Flat solid-color boxes with thin borders lack tactile craft. The user has already created a cohesive 2x vintage Indonesian Directorate sprite set (`Panel_LoketCenter_2x`, `Logo_LoketLintasNusantara`, and 3-state `Normal`/`Hover`/`Pressed` sprites for all 6 menu buttons).
3. **Onboarding wants 3D character storytelling:** The user wants to animate a short 3D story video in Blender using the actual game characters and drop it straight into the Unity build.

### 2. Functional Requirements

- **FR-1: Custom Anti-Slop Main Menu Lobby Sprites**
  - Import all 20 production PNGs from `D:\LoketNusantara_Assets\LoketNusantara_MenuSprites` (excluding `_Preview_MainMenu_1920x1080.png`) into `Assets/Resources/UI/MainMenu/` configured as uncompressed `Sprite` (`Single`, `alphaIsTransparency = true`, `mipmapEnabled = false`).
  - Apply `Panel_LoketCenter_2x` to `MainMenuOverlay` and `Logo_LoketLintasNusantara` to the menu title header (preserving aspect ratio, removing duplicate text title).
  - Configure all 6 menu buttons (`BtnStartShift`, `BtnMainMenuHandbook`, `BtnReplayStory`, `BtnMenuSettings`, `BtnQuit`, `BtnMainMenuRecheckMic`) with `Selectable.Transition.SpriteSwap` (`Normal`, `Hover`, `Pressed`, `Selected = Hover`).
  - Enforce WCAG AA text colors matched to each custom sprite surface:
    - `BtnStartShift` (brass gold), `BtnMainMenuHandbook` (cream folder), `BtnReplayStory` (warm parchment): dark ink `#1A1410`.
    - `BtnMainMenuRecheckMic` (cream alert plate): deep crimson `#7A181B`.
    - `BtnMenuSettings` (deep forest green), `BtnQuit` (dark espresso wood): warm ivory `#FAF4E8`.
  - Keep `KeyboardFocusRing` active on all buttons and fall back gracefully to `LoketTheme` colors if any sprite is missing.

- **FR-2: Self-Voice Replay & Side-by-Side Comparison ("Dengar Suara Sendiri vs Asli")**
  - Store the latest trimmed 16 kHz mono PCM recording from each player attempt in memory via `PlayerVoiceReplayBuffer` (no disk writes, automatic cleanup of old transient `AudioClip`s).
  - Track two shift-level highlights in memory: **Best Attempt** (highest score) and **Funniest/Most Awkward Attempt** (lowest evaluated score >= 1 attempt).
  - Add two desk controls on `ChallengeDeskCard` (disabled until the player makes at least 1 attempt on the current guest):
    - **`Dengar Suaramu [R]`** (`BtnReplaySelf`): plays back the player's latest attempt.
    - **`Asli vs Kamu [C]`** (`BtnCompareVoices`): plays the tribe's reference voice, waits `0.35s`, then plays the player's recording with live status text (`"Memutar: Suara Asli..."` -> `"Memutar: Suara Kamu..."`).
  - Add punchy Indonesian comedy commentary (`PlayerVoiceReplayBuffer.BuildRoastComment`) displayed directly on `EvaluationStampBanner` beneath `Kata: XX% | Cengkok: XX%` based on score tier and `Kata` vs `Cengkok` gap.
  - Add a **`Putar Momen Terkocak`** (`BtnReportPlayHighlight`) button on `ShiftReportOverlay` when a shift highlight recording exists.
  - Stop any active self-replay or comparison playback immediately when the player presses `[V]` (PTT), `[Spasi]` (Replay Reference), switches guest, opens Settings, or returns to Main Menu.

- **FR-3: Drop-In Blender 3D Intro Story Video Hook**
  - Check `Path.Combine(Application.streamingAssetsPath, "Video", "LoketIntro.mp4")` when starting first-run onboarding or clicking **`Putar Ulang Cerita`**.
  - When present: show full-screen `IntroVideoOverlay` (`RawImage` + `VideoPlayer` + **`Lewati Video [Spasi/Esc]`** button), play the video with audio, and transition cleanly to `OnboardingStage.MicCheck` on completion or skip.
  - When absent: fall back seamlessly to the existing 3-card `StoryOnboardingOverlay` without errors or blank screens.

---

## Global Constraints

- Target engine: Unity 6 (`6000.7.0f1`), Windows 64-bit standalone, offline-first.
- Zero em dashes (`\u2014`) or en dashes (`\u2013`) in any C# string, UI label, roast comment, or asset text (`antislop` R-02).
- All interactive controls must preserve keyboard `Tab`/`Shift+Tab`/`Enter` accessibility and `KeyboardFocusRing` focus visuals.
- All EditMode tests must remain hermetic (no writes to `Application.persistentDataPath` or `PlayerPrefs`) and pass via `D:\LoketNusantara_Unity\.superpowers\sdd\run-editmode-tests.ps1`.
- Dynamic `AudioClip` instances created from PCM buffers must be destroyed on replacement and `OnDestroy()` to prevent native audio memory leaks.

## Review Focus

1. **Audio Overlap & Coroutine Cancellation:** Pressing `[V]` (PTT), `[Spasi]` (Replay Example), or `[Esc]` (Settings) mid-way through `"Asli vs Kamu [C]"` must immediately stop both the compare coroutine and `_playerReplayAudioSource` so self-playback never bleeds into the microphone capture.
2. **Short/Silent Recording Replay Safety:** If the player records silence or < 0.1s (`TooQuietOrShort`), `PlayerVoiceReplayBuffer.CreateClipFromPcm16k` must never crash on 0-length arrays and must keep `BtnReplaySelf`/`BtnCompareVoices` safely disabled (or retain the previous valid attempt for that guest).
3. **Sprite Fallback & WCAG Contrast:** If a sprite in `Resources/UI/MainMenu/` is missing or deleted, `LoketHudView` must not throw `NullReferenceException` and must fall back to readable `LoketTheme` colors; when custom sprites ARE loaded, light-surface buttons (`BtnStartShift`, `BtnMainMenuHandbook`, `BtnReplayStory`, `BtnMainMenuRecheckMic`) must never render pale ivory text.
4. **Transient AudioClip Memory Cleanup:** Recording 30+ attempts across multiple shifts must destroy superseded runtime `AudioClip` objects (`Destroy` in PlayMode / `DestroyImmediate` in EditMode) and clear shift highlights on `StartNewShift()` / `OnDestroy()`.
5. **Missing or Corrupt Intro Video File:** When `StreamingAssets/Video/LoketIntro.mp4` does not exist (default before Blender render) or triggers `VideoPlayer.errorReceived`, `ShiftSessionController` must fall back cleanly to `StoryOnboardingOverlay` (`StoryCard1`) without stranding the player on a black screen.

---

## File Structure

- **Create:** `Assets/Scripts/Editor/MenuSpriteImporter.cs`: Copies & imports the 20 menu PNGs from `D:\LoketNusantara_Assets\LoketNusantara_MenuSprites` into `Assets/Resources/UI/MainMenu/` as crisp 2x `Sprite` assets.
- **Create:** `Assets/Scripts/Voice/PlayerVoiceReplayBuffer.cs`: Pure-C# PCM buffer, trimmed `AudioClip` factory, shift highlight tracker (best + funniest), and Indonesian roast comment generator.
- **Modify:** `Assets/Scripts/Gameplay/LoketHudView.cs`: Custom `SpriteSwap` Main Menu skinning + contrast rules, `BtnReplaySelf` / `BtnCompareVoices` desk buttons, roast line on `EvaluationStampBanner`, `BtnReportPlayHighlight` on `ShiftReportOverlay`, and `IntroVideoOverlay` (`RawImage` + Skip button).
- **Modify:** `Assets/Scripts/Gameplay/ShiftSessionController.cs`: Stores player PCM into `PlayerVoiceReplayBuffer`, wires `[R]` self-replay, `[C]` compare coroutine, shift highlight playback, and optional `VideoPlayer` intro playback with fallback.
- **Create:** `Assets/Tests/EditMode/VoiceReplayAndCustomMenuTests.cs`: Hermetic EditMode tests covering `MenuSpriteImporter`, `LoketHudView` custom sprites & contrast, `PlayerVoiceReplayBuffer` clipping/roast/highlights, `ShiftSessionController` replay/compare cancellation, and `IntroVideo` missing-file fallback.

---

### Task 1: Import Custom 2x Lobby Menu Sprites & Skin `LoketHudView` Main Menu

**Files:**
- Create: `Assets/Scripts/Editor/MenuSpriteImporter.cs`
- Modify: `Assets/Scripts/Gameplay/LoketHudView.cs`
- Create: `Assets/Tests/EditMode/VoiceReplayAndCustomMenuTests.cs`

**Interfaces:**
- Produces:
  - `MenuSpriteImporter.ImportFromFolder(string sourceFolder = @"D:\LoketNusantara_Assets\LoketNusantara_MenuSprites")` -> `int` (count of imported sprites, expected `20`)
  - `LoketHudView.HasCustomMainMenuSprites` (`bool` property)
  - `LoketHudView.GetMainMenuButtonLabelColor(string buttonName)` (`Color` helper for contrast verification)

- [ ] **Step 1: Write the failing test**

Add `MenuSpriteImporter_ImportsTwentyCrispSprites_AndLoketHudViewAppliesSpriteSwapWithAccessibleContrast` in `Assets/Tests/EditMode/VoiceReplayAndCustomMenuTests.cs`:
- Assert all 20 sprites load from `Resources.Load<Sprite>("UI/MainMenu/<name>")` (`Panel_LoketCenter_2x`, `Logo_LoketLintasNusantara`, and `Normal`/`Hover`/`Pressed` for all 6 buttons).
- Build `LoketHudView` runtime UI and assert `hud.HasCustomMainMenuSprites == true`.
- Assert `BtnStartShift` uses `Selectable.Transition.SpriteSwap` with non-null `spriteState.highlightedSprite` and `spriteState.pressedSprite`.
- Assert `BtnStartShift`, `BtnMainMenuHandbook`, `BtnReplayStory` label color luminance is dark (`<= 0.15f`), `BtnMainMenuRecheckMic` is deep crimson (`r > 0.4f && g < 0.2f`), and `BtnMenuSettings` / `BtnQuit` label color is warm ivory (`>= 0.85f`).

- [ ] **Step 2: Run test to verify it fails**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File D:\LoketNusantara_Unity\.superpowers\sdd\run-editmode-tests.ps1`
Expected: FAIL (missing `MenuSpriteImporter` / sprites not imported yet).

- [ ] **Step 3: Implement `MenuSpriteImporter.cs` and run batch import**

Create `Assets/Scripts/Editor/MenuSpriteImporter.cs` with menu item `Tools/Loket Nusantara/6. Import Custom Main Menu Sprites`:
- Copies all `.png` files from `sourceFolder` into `Assets/Resources/UI/MainMenu/` EXCEPT filenames starting with `_Preview`.
- Configures `TextureImporter`: `textureType = Sprite`, `spriteImportMode = Single`, `spritePixelsPerUnit = 100f`, `alphaIsTransparency = true`, `mipmapEnabled = false`, `textureCompression = TextureImporterCompression.Uncompressed`, `maxTextureSize = 4096`.
- Execute `MenuSpriteImporter.RunBatchImport` via Unity batchmode so all 20 sprites and `.meta` files exist in `Assets/Resources/UI/MainMenu/`.

- [ ] **Step 4: Skin `LoketHudView.BuildMainMenuLayer`**

Update `Assets/Scripts/Gameplay/LoketHudView.cs`:
- Load `Panel_LoketCenter_2x` onto `_mainMenuPanel` (`Image.color = Color.white`, skip `AddBrassBorder` when sprite is present).
- Load `Logo_LoketLintasNusantara` into a `LogoImage` (`preserveAspect = true`) replacing the plain `"LOKET LINTAS NUSANTARA"` text label when present (fall back to text label if missing).
- Add helper `ApplyCustomButtonSprites(Button btn, string spriteBaseName, Color labelColor)` that sets `Image.sprite = Normal`, `Image.color = Color.white`, `btn.transition = Selectable.Transition.SpriteSwap`, `btn.spriteState = new SpriteState { highlightedSprite = Hover, pressedSprite = Pressed, selectedSprite = Hover }`, and sets button label color to `labelColor` (preserving `KeyboardFocusRing`).
- Adjust Main Menu vertical anchor slots cleanly to match `_Preview_MainMenu_1920x1080.png` (Logo -> Mic Status + Meter -> `BtnStartShift` -> `BtnMainMenuHandbook` + `BtnReplayStory` -> `BtnMenuSettings` -> conditional `BtnMainMenuRecheckMic` -> `BtnQuit`) with zero overlap.

- [ ] **Step 5: Run EditMode tests to verify pass**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File D:\LoketNusantara_Unity\.superpowers\sdd\run-editmode-tests.ps1`
Expected: PASS (0 failures).

- [ ] **Step 6: Commit**

```bash
git add Assets/Resources/UI/MainMenu Assets/Scripts/Editor/MenuSpriteImporter.cs Assets/Scripts/Gameplay/LoketHudView.cs Assets/Tests/EditMode/VoiceReplayAndCustomMenuTests.cs
git commit -m "feat(ui): import custom 2x lobby menu sprites with SpriteSwap and accessible contrast"
```

---

### Task 2: `PlayerVoiceReplayBuffer` (PCM Storage, Trimmed `AudioClip` Factory, Highlights, & Comedy Roasts)

**Files:**
- Create: `Assets/Scripts/Voice/PlayerVoiceReplayBuffer.cs`
- Modify: `Assets/Tests/EditMode/VoiceReplayAndCustomMenuTests.cs`

**Interfaces:**
- Produces:
  - `PlayerVoiceReplayBuffer` (`sealed class`, `IDisposable`):
    - `bool HasCurrentGuestClip`
    - `bool HasHighlightClip`
    - `string HighlightCaption`
    - `void RecordAttempt(float[] rawPcm16k, string tribeDisplayName, int score, bool passed)`
    - `AudioClip GetOrCreateCurrentGuestClip()`
    - `AudioClip GetOrCreateHighlightClip()`
    - `void ClearCurrentGuest()`
    - `void ResetShift()`
    - `static string BuildRoastComment(int finalScore, float textSim, float prosodySim, string tribeDisplayName, bool passed)`

- [ ] **Step 1: Write the failing tests**

Add tests in `Assets/Tests/EditMode/VoiceReplayAndCustomMenuTests.cs`:
- `PlayerVoiceReplayBuffer_StoresTrimmedClipTracksFunniestAndBestHighlightsAndDisposesCleanly`:
  - Empty/silent PCM does NOT overwrite `HasCurrentGuestClip` and returns `null` from `GetOrCreateCurrentGuestClip()` without throwing.
  - Valid voice PCM (0.75s) sets `HasCurrentGuestClip == true` and creates a 16 kHz mono `AudioClip` with `length > 0.2f`.
  - Recording a low-score fail (`38%`) then a high-score pass (`91%`) updates `HighlightCaption` appropriately and `ResetShift()` / `Dispose()` clears references cleanly.
- `PlayerVoiceReplayBuffer_BuildRoastComment_CoversScoreAndKataVsCengkokGapsWithoutEmDashes`:
  - High pass (`92%`), tight pass (`72%`), kata-right-cengkok-stiff (`text=0.85, prosody=0.35, score=62`), low fail (`35%`) all return distinct non-empty Indonesian comments containing zero `\u2014` or `\u2013`.

- [ ] **Step 2: Run test to verify it fails**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File D:\LoketNusantara_Unity\.superpowers\sdd\run-editmode-tests.ps1`
Expected: FAIL (`PlayerVoiceReplayBuffer` does not exist).

- [ ] **Step 3: Implement `Assets/Scripts/Voice/PlayerVoiceReplayBuffer.cs`**

- Trim incoming 16 kHz PCM via `VoiceActivityTrimmer.TrimAndPad(rawPcm16k, 16000, 0.015f, 0.15f)` so replay starts cleanly without leading dead air; reject empty/silent clips.
- Destroy previous `_currentGuestClip` / `_highlightClip` via `DestroyClipSafe` (`Destroy` in PlayMode, `DestroyImmediate` in EditMode) before replacing or resetting.
- Highlight selection rule: prefer the lowest-scoring recorded attempt (`< 70%`) as `"Momen Terkocak"` (for comedy!), otherwise keep the highest-scoring attempt as `"Momen Paling Fasih"`.
- Implement `BuildRoastComment` with crisp Indonesian desk-clerk humor (zero em/en dashes).

- [ ] **Step 4: Run EditMode tests to verify pass**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File D:\LoketNusantara_Unity\.superpowers\sdd\run-editmode-tests.ps1`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/Voice/PlayerVoiceReplayBuffer.cs Assets/Tests/EditMode/VoiceReplayAndCustomMenuTests.cs
git commit -m "feat(voice): add PlayerVoiceReplayBuffer with trimmed AudioClip playback and roast comments"
```

---

### Task 3: Wire "Dengar Suaramu `[R]`", "Asli vs Kamu `[C]`", Roast Stamp, & Shift-End Highlight Replay

**Files:**
- Modify: `Assets/Scripts/Gameplay/LoketHudView.cs`
- Modify: `Assets/Scripts/Gameplay/ShiftSessionController.cs`
- Modify: `Assets/Tests/EditMode/VoiceReplayAndCustomMenuTests.cs`

**Interfaces:**
- Consumes: `PlayerVoiceReplayBuffer` from Task 2.
- Produces:
  - `LoketHudView` events: `OnReplaySelfRequested`, `OnCompareVoicesRequested`, `OnReportPlayHighlightRequested`
  - `LoketHudView.SetSelfReplayAvailable(bool available)`
  - `LoketHudView.SetReportHighlightAvailable(bool available, string caption)`
  - `LoketHudView.ShowEvaluationStamp(AccentEvaluationResult result, string roastComment = null)`
  - `ShiftSessionController.ReplaySelfRecording()`, `ShiftSessionController.CompareReferenceAndSelf()`, `ShiftSessionController.StopVoiceComparisonAndReplay()`, `ShiftSessionController.PlayShiftHighlight()`

- [ ] **Step 1: Write the failing tests**

Add tests in `Assets/Tests/EditMode/VoiceReplayAndCustomMenuTests.cs`:
- `ShiftSessionController_SelfReplayAndCompareControls_EnableAfterAttemptAndCancelOnPttOrGuestSwitch`:
  - On guest arrival, `hud.IsSelfReplayButtonInteractable == false`.
  - After a valid attempt (`HandlePushToTalkReleasedAsync`), `hud.IsSelfReplayButtonInteractable == true`, `hud.EvaluationStampText` includes the roast line, and calling `HandlePushToTalkPressed()` stops active replay cleanly.
  - On `ShowShiftReport`, `hud.IsReportHighlightButtonVisible == true` when a recording exists.

- [ ] **Step 2: Run test to verify it fails**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File D:\LoketNusantara_Unity\.superpowers\sdd\run-editmode-tests.ps1`
Expected: FAIL.

- [ ] **Step 3: Update `LoketHudView.cs` and `ShiftSessionController.cs`**

- In `LoketHudView.cs`:
  - Add compact row of two buttons on `ChallengeDeskCard` (`BtnReplaySelf` `"Dengar Suaramu [R]"`, `BtnCompareVoices` `"Asli vs Kamu [C]"`), initially `interactable = false`.
  - Extend `ShowEvaluationStamp(AccentEvaluationResult result, string roastComment = null)` to render `roastComment` on a third line when provided (keeping zero em/en dashes).
  - Add `BtnReportPlayHighlight` (`"Putar Momen Terkocak"`) on `ShiftReportOverlay`, shown only when `SetReportHighlightAvailable(true, caption)` is called.
- In `ShiftSessionController.cs`:
  - Own `private readonly PlayerVoiceReplayBuffer _voiceReplayBuffer = new PlayerVoiceReplayBuffer();` and dispose it in `OnDestroy()`.
  - Record player PCM into `_voiceReplayBuffer` in `ProcessAttemptPcmAsync` and pass `BuildRoastComment(...)` to `hudView.ShowEvaluationStamp`.
  - Wire `[R]` (`ReplaySelfRecording()`) and `[C]` (`CompareReferenceAndSelf()` coroutine: plays reference clip -> `WaitForSeconds(0.35f)` -> plays player clip with HUD status text).
  - Call `StopVoiceComparisonAndReplay()` inside `HandlePushToTalkPressed()`, `ReplayReferenceExample()`, `OpenOrToggleSettingsModal()`, `AdvanceToNextGuest()`, `StartNewShift()`, and `CancelShiftAndReturnToMainMenu()`.
  - Reset `_voiceReplayBuffer.ResetShift()` in `StartNewShift()` and `_voiceReplayBuffer.ClearCurrentGuest()` in `AdvanceToNextGuest()`.

- [ ] **Step 4: Run EditMode tests to verify pass**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File D:\LoketNusantara_Unity\.superpowers\sdd\run-editmode-tests.ps1`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/Gameplay/LoketHudView.cs Assets/Scripts/Gameplay/ShiftSessionController.cs Assets/Tests/EditMode/VoiceReplayAndCustomMenuTests.cs
git commit -m "feat(gameplay): add self-voice replay, side-by-side compare, roast stamp, and shift highlight"
```

---

### Task 4: Drop-In Blender 3D Intro Story Video Hook (`VideoPlayer` + Safe Fallback)

**Files:**
- Modify: `Assets/Scripts/Gameplay/LoketHudView.cs`
- Modify: `Assets/Scripts/Gameplay/ShiftSessionController.cs`
- Modify: `Assets/Tests/EditMode/VoiceReplayAndCustomMenuTests.cs`

**Interfaces:**
- Produces:
  - `ShiftSessionController.ResolveIntroVideoPath(string streamingAssetsRoot)` -> `string` (returns full path to `Video/LoketIntro.mp4` if it exists on disk, else `null`)
  - `LoketHudView.ShowIntroVideoOverlay(RenderTexture targetTexture)` / `HideIntroVideoOverlay()`
  - `LoketHudView.OnSkipIntroVideoRequested` event

- [ ] **Step 1: Write the failing test**

Add `IntroVideoHook_FallsBackToStoryCardsWhenVideoAbsent_AndResolvesPathWhenPresent` in `Assets/Tests/EditMode/VoiceReplayAndCustomMenuTests.cs`:
- Assert `ShiftSessionController.ResolveIntroVideoPath(emptyTempDir)` returns `null`.
- Create dummy `Video/LoketIntro.mp4` in temp dir -> assert `ResolveIntroVideoPath(tempDir)` returns the exact file path.
- Start onboarding when no video exists -> assert `hud.IsStoryOnboardingVisible == true` and `hud.IsIntroVideoVisible == false`.

- [ ] **Step 2: Run test to verify it fails**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File D:\LoketNusantara_Unity\.superpowers\sdd\run-editmode-tests.ps1`
Expected: FAIL.

- [ ] **Step 3: Implement `IntroVideoOverlay` & `VideoPlayer` wiring**

- In `LoketHudView.cs`:
  - Add `IntroVideoOverlay` (`RawImage` full-screen on dark backdrop + bottom-right **`Lewati Video [Spasi/Esc]`** button, hidden inside `HideAllPrimaryPanels()`).
  - Expose `IsIntroVideoVisible`, `ShowIntroVideoOverlay(Texture tex)`, and `OnSkipIntroVideoRequested`.
- In `ShiftSessionController.cs`:
  - In `StartStoryOnboarding()`: if `Application.isPlaying` and `ResolveIntroVideoPath(Application.streamingAssetsPath)` is non-null, configure a `VideoPlayer` (`RenderTexture` `1920x1080`, `AudioSource` output, `loopPointReached` & `errorReceived` callbacks) and play; on finish/skip, stop/release `RenderTexture` and jump directly to `OnboardingStage.MicCheck` (`_onboarding.BeginMicCheckOnly()`). On `errorReceived` or missing file, fall back cleanly to `StoryCard1`.
  - Handle `[Spasi]` / `[Esc]` in `Update()` to skip `IntroVideoOverlay` cleanly.

- [ ] **Step 4: Run EditMode tests to verify pass**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File D:\LoketNusantara_Unity\.superpowers\sdd\run-editmode-tests.ps1`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/Gameplay/LoketHudView.cs Assets/Scripts/Gameplay/ShiftSessionController.cs Assets/Tests/EditMode/VoiceReplayAndCustomMenuTests.cs
git commit -m "feat(story): add drop-in StreamingAssets LoketIntro.mp4 VideoPlayer hook with safe card fallback"
```

---

### Task 5: Rebuild `LoketMain.unity`, Full Verification Suite, & `Win64` Standalone `.exe` Release

**Files:**
- Modify: `Assets/Scenes/LoketMain.unity` (rebuilt via `LoketSceneAndBuildBuilder.BuildMainSceneAndWin64`)

- [ ] **Step 1: Rebuild scene and Win64 executable**

Run:
```powershell
Start-Process -FilePath "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -ArgumentList @("-batchmode","-nographics","-quit","-projectPath","D:\LoketNusantara_Unity","-executeMethod","LoketNusantara.Editor.LoketSceneAndBuildBuilder.BuildMainSceneAndWin64","-logFile","D:\LoketNusantara_Unity\Logs\sdd-v3-build.log") -Wait -PassThru
```
Expected: `ExitCode=0`, `Builds/Win64/LoketLintasNusantara.exe` exists.

- [ ] **Step 2: Run full EditMode test suite and antislop dash audit**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File D:\LoketNusantara_Unity\.superpowers\sdd\run-editmode-tests.ps1`
Expected: `Failed=0 Result=Passed` and `DASH_HITS=0` across `Assets/Scripts`, `Assets/Tests`, and `Assets/Resources/Tribes`.

- [ ] **Step 3: Commit rebuilt scene**

```bash
git add Assets/Scenes/LoketMain.unity
git commit -m "feat(release): rebuild LoketMain and Win64 release for v3.0 custom lobby, self-replay, and intro video hook"
```
