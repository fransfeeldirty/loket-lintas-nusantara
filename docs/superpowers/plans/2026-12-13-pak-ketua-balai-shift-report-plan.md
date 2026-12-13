# Shift Report Redesign with Pak Ketua Balai (Implementation Plan)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Redesign `ShiftReportOverlay` (both **Lulus** and **Dipecat / SP 3**) into a 2-column official Directorate evaluation screen featuring **Pak Ketua Balai** character portraits, verdict stamps, denoised Pak Ketua Balai verdict voice playback, and custom 2x UI sprites from `D:\LoketNusantara_Assets\LoketNusantara_ReportSprites`.

**Architecture:** Extend `MenuSpriteImporter` to import report sprites into `Assets/Resources/UI/ShiftReport/`, refactor `LoketHudView.BuildReportLayer` into a 2-column layout (Left: Pak Ketua Balai portrait + decision stamp; Right: SK details + highlight/action buttons) with full `LoketTheme` fallback if sprites are absent, and wire `HumanVoicePackImporter` + `ShiftSessionController` to play Pak Ketua Balai's denoised verdict audio when the report opens.

**Tech Stack:** Unity 6 (`6000.7.0f1`), C#, Unity UGUI (`SpriteSwap`, `Image.preserveAspect`), `ffmpeg` denoise pipeline, NUnit EditMode tests.

**Spec:** User request (2026-12-13) + `D:\LoketNusantara_Assets\Sound\Pak Ketua Balai\Teks 1..8.ogg`.

---

## Global Constraints

- Reference Canvas: `1920 x 1080 px` (`ScaleWithScreenSize`, `matchWidthOrHeight = 0.5f`).
- Zero em dashes (`\u2014`) or en dashes (`\u2013`) in any C# code, UI copy, or test strings.
- Graceful fallback: if `D:\LoketNusantara_Assets\LoketNusantara_ReportSprites` assets are not yet imported, `LoketHudView.BuildReportLayer` must render cleanly with `LoketTheme` colors without throwing.
- Audio hygiene: Pak Ketua Balai's report voice must stop immediately when clicking `Main Shift Baru`, `Putar Momen Terkocak`, `Buku Panduan Logat`, or `Menu Utama`.

## Review Focus

1. **Missing Sprite Fallback:** Building `LoketHudView` when `Resources/UI/ShiftReport/` is empty must still lay out the 2-column report cleanly with readable WCAG AA colors.
2. **Pass vs Fired Switching:** Showing a `Fired` report right after a `Passed` report in the same session must swap `PakBalai_Portrait_Fired`, `ReportStamp_Dipecat`, and `ReportPanel_Fired` without stale pass visuals.
3. **Verdict Voice Overlap:** Clicking `Putar Momen Terkocak` (`BtnReportPlayHighlight`) or `Main Shift Baru` while Pak Ketua Balai's verdict audio is playing must stop the verdict `AudioSource` immediately.
4. **Right-Column Text Overflow:** 6-guest breakdown + `[REKOR BARU!]` badges + Pak Ketua Balai epilogue narrative must fit inside `x = 0.37..0.97` without clipping over `BtnReportPlayHighlight`.
5. **Keyboard Navigation:** `Tab` / `Shift+Tab` inside `ShiftReportOverlay` must cycle cleanly through `BtnReportPlayHighlight` (when visible), `BtnPlayAgain`, `BtnReportHandbook`, and `BtnBackMenu`.

---

## Custom Asset Checklist (`D:\LoketNusantara_Assets\LoketNusantara_ReportSprites`)

| File PNG (2x) | Ukuran PNG (px) | Ukuran Tampil 1080p | Fungsi |
| :--- | :--- | :--- | :--- |
| `ReportPanel_Pass.png` | `3072 x 1814` | `1536 x 907` | Panel utama saat **Lulus** (aksen hijau/kuningan) |
| `ReportPanel_Fired.png` | `3072 x 1814` | `1536 x 907` | Panel utama saat **Dipecat / SP 3** (aksen merah/gelap) |
| `PakBalai_Portrait_Pass.png` | `984 x 1270` | `492 x 635` | Karakter **Pak Ketua Balai** pose bangga/jempol/tersenyum |
| `PakBalai_Portrait_Fired.png` | `984 x 1270` | `492 x 635` | Karakter **Pak Ketua Balai** pose tegas/kecewa/SP 3 |
| `ReportStamp_Lulus.png` | `860 x 218` | `430 x 109` | Stempel hijau `LULUS / PEGAWAI TETAP` |
| `ReportStamp_Dipecat.png` | `860 x 218` | `430 x 109` | Stempel merah `SP 3 / DIPECAT` |
| `BtnReportPlayHighlight_Normal/Hover/Pressed.png` | `1844 x 136` | `922 x 68` | Tombol `Putar Momen Terkocak` |
| `BtnPlayAgain_Normal/Hover/Pressed.png` | `614 x 182` | `307 x 91` | Tombol utama `Main Shift Baru` |
| `BtnReportHandbook_Normal/Hover/Pressed.png` | `584 x 182` | `292 x 91` | Tombol `Buku Panduan Logat` |
| `BtnBackMenu_Normal/Hover/Pressed.png` | `552 x 182` | `276 x 91` | Tombol `Menu Utama` |

---

### Task 1: Extend Sprite Importer for `LoketNusantara_ReportSprites`

**Files:**
- Modify: `Assets/Scripts/Editor/MenuSpriteImporter.cs`
- Test: `Assets/Tests/EditMode/ShiftReportPakBalaiTests.cs`

- [ ] **Step 1:** Add `DefaultReportSourceFolder = @"D:\LoketNusantara_Assets\LoketNusantara_ReportSprites"` and `TargetReportResourcesFolder = "Assets/Resources/UI/ShiftReport"` with menu item `Tools/Loket Nusantara/8. Import Custom Shift Report Sprites` and call it inside `RunBatchImport()` when the folder exists.
- [ ] **Step 2:** Write EditMode test verifying `MenuSpriteImporter.ImportFromFolder` imports PNGs from a temp/source folder into `UI/ShiftReport` with `Sprite` (`Single`, `alphaIsTransparency = true`, `mipmapEnabled = false`) and skips `_Preview*`.
- [ ] **Step 3:** Run `run-editmode-tests.ps1` and commit.

---

### Task 2: Redesign `LoketHudView.BuildReportLayer` with 2-Column Pak Ketua Balai Layout

**Files:**
- Modify: `Assets/Scripts/Gameplay/LoketHudView.cs`
- Test: `Assets/Tests/EditMode/ShiftReportPakBalaiTests.cs`

- [ ] **Step 1:** Write failing tests verifying `ShiftReportOverlay/PakBalaiPortrait` and `ShiftReportOverlay/ReportDecisionStamp` exist, swap sprites/colors cleanly between `report.IsFired == false` and `report.IsFired == true`, and render cleanly when `Resources/UI/ShiftReport/` sprites are absent.
- [ ] **Step 2:** Refactor `BuildReportLayer`:
  - Expand `ShiftReportOverlay` to `anchorMin=(0.10, 0.08)`, `anchorMax=(0.90, 0.92)`.
  - Left column: `PakBalaiPortrait` (`Image`, `preserveAspect = true`, `anchorMin=(0.03, 0.18)`, `anchorMax=(0.35, 0.88)`) and `ReportDecisionStamp` (`anchorMin=(0.05, 0.04)`, `anchorMax=(0.33, 0.16)`).
  - Right column (`x = 0.37..0.97`): `_reportTitleText`, `_reportRankText`, `_reportDetailsText` (`TextAnchor.UpperLeft`), `_reportPlayHighlightButton`, and the 3 bottom action buttons with optional `SpriteSwap` skinning.
- [ ] **Step 3:** Run `run-editmode-tests.ps1` and commit.

---

### Task 3: Denoise & Wire `Pak Ketua Balai` Verdict Audio (`Teks 1..8.ogg`)

**Files:**
- Modify: `Assets/Scripts/Editor/HumanVoicePackImporter.cs`
- Modify: `Assets/Scripts/Gameplay/ShiftSessionController.cs`
- Test: `Assets/Tests/EditMode/ShiftReportPakBalaiTests.cs`

- [ ] **Step 1:** Extend `HumanVoicePackImporter` to denoise `D:\LoketNusantara_Assets\Sound\Pak Ketua Balai\Teks 1..8.ogg` into `Assets/Resources/SFX/PakBalai_Verdict_1..8.wav` (16 kHz mono PCM).
- [ ] **Step 2:** In `ShiftSessionController.CompleteGuestTransitionImmediate`, trigger `PlayPakBalaiVerdictAudio(report.IsFired, report.AverageScore)` on `ShowShiftReport` / `ShowGameOver`, and stop it in `PlayShiftHighlight()`, `StartNewShift()`, `OpenDialectHandbook()`, and `CancelShiftAndReturnToMainMenu()`.
- [ ] **Step 3:** Run `run-editmode-tests.ps1`, rebuild `LoketMain.unity` + `Builds/Win64/LoketLintasNusantara.exe`, and commit.
