# PRD & Implementation Plan v2.0: Story, Onboarding, Payoff, & Real Voice Integration

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (Native) to implement this plan task-by-task after the user approves the PRD and confirms the voice-file mapping. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Mengubah **Loket Lintas Nusantara** dari purwarupa fungsional menjadi pengalaman game PC yang utuh dan jelas sejak detik pertama: mengintegrasikan rekaman suara manusia asli dari `D:\LoketNusantara_Assets\Sound`, menambahkan prolog cerita *Surat Tugas Hari Pertama* + tutorial tes mikrofon interaktif agar pemain tidak bingung, menghadirkan momen selebrasi stempel *Berkas Disahkan* + progres lencana daerah setiap kali pemain berhasil menirukan logat, serta menutup shift dengan *Surat Keputusan (SK) Pengangkatan Pegawai* dan *Buku Panduan Logat* lokal.

**Tech Stack:** Unity `6000.7.0f1` (Built-in 3D, `StandaloneWindows64`), C#, `com.whisper.unity` (`ggml-tiny.bin`), `ffmpeg` (Editor/CLI conversion of Ogg Opus voice notes to 16 kHz mono 16-bit WAV), JSON local save (`Application.persistentDataPath/loket_progress.json`).

---

## Bagian 1: Product Requirements Document (PRD)

### 1.1 Masalah Pengalaman Pemain Saat Ini (v1.0)
1. **Pemain belum paham konteks cerita di awal:** Saat menekan `Mulai Shift Pelayanan`, tamu langsung masuk tanpa penjelasan siapa pemain, di mana lokasi loket ini, kenapa harus menirukan logat daerah, dan apa akibat dari `Kesabaran Tamu` maupun `SP`.
2. **Kurang panduan tes mikrofon sebelum shift:** Pemain yang baru pertama kali membuka game bisa bingung apakah tombol `V` harus ditahan atau diklik sekali, dan apakah mikrofonnya benar-benar tertangkap sistem.
3. **Kurang kepuasan (*payoff*) saat berhasil menirukan logat:** Saat skor lulus (`>= 65`), perubahan lampu hijau dan teks `LULUS` terasa terlalu cepat tanpa simbol penyelesaian tugas pelayanan (misalnya cap berkas disahkan, bunyi lonceng/stempel, dan rincian skor kata vs cengkok).
4. **Progres jangka panjang belum terasa:** Setelah shift selesai dan aplikasi ditutup, belum ada catatan rekor suku mana saja yang sudah berhasil ditaklukkan pemain beserta skor tertingginya.
5. **Rekaman suara asli belum terpasang:** File suara manusia asli sudah mulai disiapkan di `D:\LoketNusantara_Assets\Sound`, namun berformat Ogg Opus (yang tidak bisa diimpor langsung oleh Unity) dan masih ada dua suku yang file suaranya belum terisi.

### 1.2 Audit Aset Suara di Disk (`D:\LoketNusantara_Assets\Sound`)
Hasil pemeriksaan langsung pada `2026-12-13`:

| Suku | Status Folder di `D:\LoketNusantara_Assets\Sound` | Jumlah File | Format Terdeteksi | Status Impor v2.0 |
| :--- | :--- | :--- | :--- | :--- |
| Bali | Ada (`Bali/`) | 9 file (`Teks 1.ogg` sampai `Teks 9.ogg`) | Ogg Opus (`OpusHead`) | Konversi otomatis via `ffmpeg` -> WAV 16 kHz mono, `isHumanRecorded = true` |
| Jawa | Ada (`Jawa/`) | 9 file (`Teks 1.ogg` sampai `Teks 9.ogg`) | Ogg Opus (`OpusHead`) | Konversi otomatis via `ffmpeg` -> WAV 16 kHz mono, `isHumanRecorded = true` |
| Minang | Ada (`Minang/`) | 9 file (`Teks 1.ogg` sampai `Teks 9.ogg`) | Ogg Opus (`OpusHead`) | Konversi otomatis via `ffmpeg` -> WAV 16 kHz mono, `isHumanRecorded = true` |
| Sunda | Ada (`Sunda/`) | 9 file (`Teks 1.ogg` sampai `Teks 9.ogg`) | Ogg Opus (`OpusHead`) | Konversi otomatis via `ffmpeg` -> WAV 16 kHz mono, `isHumanRecorded = true` |
| Papua | Ada (`Papua/`), **masih kosong** | 0 file | Belum ada | Tetap memakai `[CONTOH AWAL]` hingga file diisi lalu jalankan ulang importer |
| Batak | **Belum ada folder `Batak/`** | 0 file | Belum ada | Tetap memakai `[CONTOH AWAL]` hingga file diisi lalu jalankan ulang importer |

**Pemetaan Standar `Teks 1..9` (mengikuti naskah rekaman):**
- `Teks 1.ogg` -> `greetingClip` (Sapaan pembuka NPC)
- `Teks 2.ogg` sampai `Teks 7.ogg` -> `challengePhrases[0..5].referenceVoiceClip` (Tantangan 1 sampai 6 + *re-bake* `ProsodyContour`)
- `Teks 8.ogg` -> `passPraiseClip` (Pujian saat pemain lulus)
- `Teks 9.ogg` -> `failTeaseClip` (Teguran jenaka saat pemain gagal)

### 1.3 Alur Pengalaman Pemain Lengkap (End-to-End Flow v2.0)

```mermaid
flowchart TD
    A["Menu Utama (Judul, Cek Mic, Mulai Shift, Buku Panduan Logat, Pengaturan)"] --> B{"Pemain Baru atau Pilih Lihat Prolog?"}
    B -- "Ya" --> C["Prolog 3 Kartu: Surat Tugas Hari Pertama"]
    C --> D["Latihan Cek Mikrofon 10 Detik (Tahan V & Ucapkan Halo Loket)"]
    B -- "Sudah Pernah" --> E["Buka Loket 01: Shift 6 Tamu Acak"]
    D --> E
    E --> F["Tamu Masuk: Musik 3 Detik, Panorama & Properti Meja Berganti, NPC Menyapa"]
    F --> G["Pemain Dengar Contoh (Spasi) & Tirukan Logat (Tahan V)"]
    G --> H{"Evaluasi Offline (40% Kata + 60% Cengkok)"}
    H -- "Lulus (>= 65)" --> I["Payoff Sukses: Lampu Hijau, Bunyi Stempel & Lonceng, Cap BERKAS DISAHKAN + Rincian Kata/Cengkok, Pujian NPC, Lencana Suku Tercap"]
    H -- "Gagal (< 65)" --> J["Lampu Merah, Banner ULANGI LAGI + Alasan Spesifik, Kesabaran -1, Teguran NPC"]
    J -- "Kesabaran > 0" --> G
    J -- "Kesabaran = 0" --> K["Tamu Pergi, SP +1"]
    K -- "SP == 3" --> L["Surat Pemecatan Resmi (SP 3) + Statistik Shift"]
    K -- "SP < 3" --> M{"Sisa Tamu?"}
    I --> M
    M -- "Masih Ada" --> F
    M -- "6 Tamu Selesai" --> N["Epilog SK Pengangkatan Pegawai (Pangkat S/A/B/C), Rincian 6 Tamu, & Simpan Rekor Lokal"]
    N --> O["Main Shift Baru / Buka Buku Panduan Logat / Menu Utama"]
    L --> O
```

### 1.4 Spesifikasi Fitur Baru (Functional Requirements)

#### FR-1: Prolog Cerita *Surat Tugas Hari Pertama* (3 Kartu Ringkas)
Diputar otomatis sebelum shift pertama (tersedia tombol `Lanjut [Spasi/Enter]` dan `Lewati Prolog`, serta tombol `Putar Ulang Cerita` di Menu Utama):
1. **Kartu 1 (Balai Pelayanan Lintas Nusantara):** *"Hari pertama kamu bertugas di Loket 01, Balai Pelayanan Lintas Nusantara. Warga dari berbagai penjuru Indonesia datang ke mejamu untuk mengurus cap Surat Jalan Lintas Daerah."*
2. **Kartu 2 (Aturan Wajib Pak Kepala Balai):** *"Pak Kepala Balai hanya punya satu syarat mutlak: setiap tamu wajib disapa memakai logat kampung halamannya agar merasa dihargai. Kalau cengkokmu kaku atau kata meleset tiga kali pada satu tamu, kamu kena 1 Surat Peringatan (SP). Kena SP 3, kamu langsung dipecat!"*
3. **Kartu 3 (Cara Kerja Loket & Target Menang):** *"Dengarkan contoh suara tamu dengan tombol [Spasi], lalu tahan tombol [V] untuk menirukan logatnya. Sahkan berkas 6 tamu acak dalam satu shift untuk diangkat menjadi Pegawai Tetap Nusantara!"*

#### FR-2: Tes Mikrofon Interaktif 10 Detik (Guided Mic Check)
Tepat setelah Kartu 3 prolog (sebelum Tamu 1 masuk), muncul panel singkat `Uji Mikrofon Loket 01`:
- Instruksi jelas: *"Tahan tombol [V] (atau klik dan tahan tombol kuningan di bawah), lalu ucapkan apa saja seperti 'Halo Loket!' untuk memastikan suaramu masuk."*
- Saat suara terdeteksi (`PeakRms >= 0.018f` selama minimal `0.3` detik), indikator berubah hijau (`Mikrofon Siap! Suaramu Terdengar Jelas`) dan tombol `Buka Loket 01 Sekarang` aktif.
- Jika belum ada mikrofon, tampil tombol `Periksa Ulang Mikrofon` dan opsi `Buka Pengaturan`. Tidak ada penalti skor pada tahap ini.

#### FR-3: Payoff Momen Sukses & Umpan Balik Transparan
Saat pemain **Lulus (`Skor >= 65`)** pada satu tamu:
1. **Efek Suara Payoff Sintetis/Bundled (`Assets/Audio/SFX/`):** Suara stempel dokumen (*"THUMP"*) diikuti lonceng loket dua nada hangat (*"DING-DONG"*), sedangkan saat gagal terdengar bunyi bel koreksi pendek (*"BUZZ"* lembut).
2. **Kartu Stempel `BERKAS DISAHKAN`:** Banner hijau `#145932` menampilkan `BERKAS DISAHKAN - Kemiripan XX%` beserta baris rincian kecil `Ketepatan Kata: XX% | Kemiripan Cengkok: XX%` agar pemain merasakan kepuasan langsung sekaligus paham penilaian sistem.
3. **Pujian Suara Asli NPC + Animasi Senang (`ReactPass`):** NPC memutar `passPraiseClip` (suara asli `Teks 8` untuk Bali/Jawa/Minang/Sunda) dengan *lip-sync* `MouthOpen` penuh selama durasi klip sebelum berjalan keluar pintu.
4. **Deretan Lencana Stempel Progres Shift (Top Bar):** Menggantikan teks `Tamu: 2/6` polos dengan 6 kotak lencana urut di bilah atas (`[1: ✓] [2: ✓] [3: ✗ SP] [4: Aktif] [5] [6]`), di mana tamu yang lulus mendapat cap hijau bertuliskan kode suku + persen skornya (`BALI 84%`).

#### FR-4: Epilog Surat Keputusan (SK) Pengangkatan & Progres Koleksi Lokal
Saat shift tuntas (`6` tamu selesai dengan `SP < 3`):
- Layar rapor berformat **Surat Keputusan (SK) Pengangkatan Pegawai**:
  - **Pangkat S (`>= 85%`, 0 SP):** *"SK PENGANGKATAN KHUSUS: DUTA LIDAH NUSANTARA"* dengan pesan Pak Kepala Balai: *"Luar biasa! Warga dari Sabang sampai Merauke mengira kamu tetangga sekampung mereka. Meja Loket 01 resmi jadi milikmu!"*
  - **Pangkat A (`75-84%`):** *"SK PENGANGKATAN: PEGAWAI TELADAN LINTAS DAERAH"* dengan pesan apresiasi hangat.
  - **Pangkat B (`65-74%`):** *"SK KELULUSAN PERCOBAAN: PEGAWAI TETAP LOKET 01"*.
  - **Pangkat C (`< 65%`, 1-2 SP):** *"SK LULUS BERSYARAT: PERANTAU MAGANG"* dengan saran berlatih di *Buku Panduan Logat*.
  - **Kalah (`SP == 3`):** *"SURAT PEMECATAN RESMI (SP 3)"* dengan pesan komedi dari Pak Kepala Balai.
- **Rincian Tabel 6 Tamu:** Menampilkan setiap tamu yang baru dilayani (`Suku | Status Lulus/SP | Skor`), plus lencana `REKOR BARU!` bila pemain memecahkan skor tertinggi sebelumnya pada suatu suku.
- **Penyimpanan Lokal Offline (`LocalProgressStore`):** Menyimpan di `Application.persistentDataPath/loket_progress.json`: `hasCompletedOnboarding`, `totalShiftsCompleted`, `highestShiftAverage`, dan kamus `bestScoreByTribeId` (`0..100`) serta `passedCountByTribeId`.

#### FR-5: Galeri *Buku Panduan Logat* di Menu Utama
Tombol baru `Buku Panduan Logat` pada Menu Utama membuka daftar ke-6 suku:
- Menampilkan nama suku, daerah, nama NPC, status rekaman (`Suara Asli` vs `[CONTOH AWAL]`), **Rekor Terbaik Pemain** (misalnya `Rekor: 88% (Tersahkan)` atau `Belum Lulus`), dan tombol `Dengar Sapaan` untuk mendengar logat tiap daerah kapan saja sebelum memulai shift.

---

## Bagian 2: Constraints & Review Focus (v2.0)

### Global Constraints
- Seluruh ketentuan v1.0 tetap berlaku: Unity `6000.7.0f1` Built-in 3D, `D:\LoketNusantara_Unity`, 100% offline Rp0 biaya API, zero em/en dash (`\u2014`/`\u2013`), palet WCAG AA terverifikasi (`#1A1410`, `#FAF4E8`, `#E0C068`, `#8F1D21`, `#145932`), fokus keyboard `Tab`/`Esc` dengan cincin kontras ganda.
- Tidak menimpa atau menghapus file mentah pengguna di `D:\LoketNusantara_Assets\Sound`; konversi `ffmpeg` hanya membaca dari sana dan menulis hasil WAV ke `D:\LoketNusantara_Unity\Assets\Audio\Voices\<Suku>\`.

### Review Focus (v2.0)
1. **Ogg Opus decoding failure if copied directly into Unity:** Importer wajib mengonversi `.ogg` via `ffmpeg -y -i <in> -ac 1 -ar 16000 -sample_fmt s16 <out.wav>` dan memverifikasi header `RIFF`/`WAVE` valid sebelum `AssetDatabase.ImportAsset`.
2. **Partial tribe folder availability (Papua empty, Batak missing):** Importer tidak boleh gagal atau menghapus aset `[CONTOH AWAL]` milik Papua dan Batak; hanya suku dengan file `Teks 1..9` lengkap (atau parsial per indeks yang ada) yang diperbarui dan ditandai `isHumanRecorded = true`.
3. **Corrupted or unreadable local JSON save file (`loket_progress.json`):** `LocalProgressStore.Load()` wajib menangkap `IOException` / JSON rusak dan kembali ke `PlayerProgressData` kosong tanpa melempar eksepsi saat game diluncurkan.
4. **Long human voice praise/greeting clip cut off before finishing:** Durasi jeda sebelum NPC berjalan keluar setelah lulus/gagal wajib mengikuti `Mathf.Max(1.8f, clip.length + 0.35f)` agar rekaman suara manusia asli (`Teks 8` / `Teks 9`) tidak terpotong di tengah kalimat.
5. **Onboarding mic-check stuck when no microphone is connected:** Tahap Uji Mikrofon harus selalu menyediakan tombol `Lewati Uji Mikrofon` / `Periksa Ulang Mikrofon` dan `Esc` agar pemain tanpa mikrofon sementara tetap bisa masuk menu atau membetulkan perangkat tanpa *soft-lock*.

---

## Bagian 3: Implementation Plan v2.0 (6 TDD Tasks)

### Task 1: Real Human Voice Importer (`ffmpeg` Opus -> 16 kHz WAV) & Text Typo Fixes
**Files:**
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Editor/HumanVoicePackImporter.cs`
- Modify: `D:/LoketNusantara_Unity/Assets/Scripts/Editor/StarterPackAssetGenerator.cs` (fix Sunda #5 leading space & Bali #4 `"angine"`)
- Modify: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/FbxAndStarterPackAuditTests.cs`

**Interfaces:**
- Produces: `HumanVoicePackImporter.ImportFromSoundFolder(string sourceRoot = @"D:\LoketNusantara_Assets\Sound")` (`[MenuItem("Tools/Loket Nusantara/5. Import Real Human Voices (Sound Folder)")]`)

- [ ] **Step 1:** Add failing EditMode test `HumanVoicePackImporter_ConvertsAvailableOggOpusTribesToHumanRecordedWavsAndKeepsMissingTribesValid` asserting Bali, Jawa, Minang, and Sunda have `isHumanRecorded == true`, valid `AudioClip` (`frequency == 16000`, `channels == 1`, `length > 0.4f`), valid `bakedProsody`, zero leading spaces / `"angine"` typo fixed, while Batak and Papua remain safely playable (`referenceVoiceClip != null`).
- [ ] **Step 2:** Run EditMode test to verify RED failure.
- [ ] **Step 3:** Implement `HumanVoicePackImporter.cs` (invoking `ffmpeg` to convert `Teks 1..9.ogg` to `16 kHz` mono 16-bit PCM WAV, mapping `1 -> greetingClip`, `2..7 -> challengePhrases[0..5]` with `isHumanRecorded = true` and fresh `ProsodyExtractor.Extract` baking, `8 -> passPraiseClip`, `9 -> failTeaseClip`) and fix the two seed typos in `StarterPackAssetGenerator.cs`; run batchmode import.
- [ ] **Step 4:** Re-run EditMode tests and verify PASS; commit `feat(audio): import real human regional voices via ffmpeg conversion and rebake prosody`.

### Task 2: Local Offline Progress & Per-Guest Shift Breakdown (`LocalProgressStore` + `ShiftScoreCalculator`)
**Files:**
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Core/LocalProgressStore.cs`
- Modify: `D:/LoketNusantara_Unity/Assets/Scripts/Core/ShiftScoreCalculator.cs` (expose `IReadOnlyList<GuestShiftEntry> GuestEntries` in `ShiftReport`, plus SK narrative summary per rank)
- Create: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/LocalProgressAndOnboardingTests.cs`

**Interfaces:**
- Produces:
  - `GuestShiftEntry` (`string TribeId`, `string TribeDisplayName`, `int Score`, `bool Passed`)
  - `TribeBestRecord` (`string tribeId`, `int bestScore`, `int passCount`)
  - `PlayerProgressData` (`bool hasCompletedOnboarding`, `int totalShiftsCompleted`, `float highestShiftAverage`, `List<TribeBestRecord> tribeRecords`)
  - `LocalProgressStore` (`Load(string filePath) -> PlayerProgressData`, `Save(string filePath, PlayerProgressData data)`, `RecordShiftReport(PlayerProgressData data, ShiftReport report) -> List<string> newlyBrokenRecordTribeIds`)

- [ ] **Step 1:** Write failing tests in `LocalProgressAndOnboardingTests.cs` covering round-trip JSON save/load, corrupted JSON resilience (Review Focus #3), `bestScore` high-water-mark tracking, and `ShiftReport.GuestEntries` breakdown.
- [ ] **Step 2:** Run EditMode tests to verify RED failure.
- [ ] **Step 3:** Implement `LocalProgressStore.cs` and extend `ShiftScoreCalculator.cs` with `GuestEntries` and rank epilogue narrative strings (zero em dashes).
- [ ] **Step 4:** Run EditMode tests and verify PASS; commit `feat(core): add offline LocalProgressStore and per-guest ShiftReport breakdown`.

### Task 3: Story Prolog (3 Cards) & Interactive 10-Second Guided Mic Check
**Files:**
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/StoryOnboardingController.cs`
- Modify: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/LoketHudView.cs` (add `StoryOnboardingOverlay` with 3 narrative cards, guided mic-check prompt/meter, `Lewati Prolog` / `Buka Loket 01`, and `Putar Ulang Cerita` button on Main Menu)
- Modify: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/LocalProgressAndOnboardingTests.cs`

**Interfaces:**
- Produces:
  - `OnboardingStage` enum (`Inactive`, `StoryCard1`, `StoryCard2`, `StoryCard3`, `MicCheck`)
  - `StoryOnboardingController` (`BeginOnboarding()`, `NextCard()`, `SkipOnboarding()`, `EvaluateMicCheckSample(float[] pcm16k) -> bool`, `bool IsMicCheckPassed`)

- [ ] **Step 1:** Write failing tests verifying 3-card progression -> `MicCheck`, rejecting silence vs passing clear speech in `EvaluateMicCheckSample`, and `SkipOnboarding()` working cleanly without a microphone (Review Focus #5).
- [ ] **Step 2:** Run EditMode tests to verify RED failure.
- [ ] **Step 3:** Implement `StoryOnboardingController.cs` and add the WCAG-compliant Story & Mic-Check overlay panels to `LoketHudView.cs` (keyboard navigable with `KeyboardFocusRing`).
- [ ] **Step 4:** Run EditMode tests and verify PASS; commit `feat(story): add 3-card first-day story prolog and guided microphone check`.

### Task 4: Desk Payoff Experience (Stamp/Bell SFX, `BERKAS DISAHKAN` Detail Stamp, & Shift Badge Tracker)
**Files:**
- Create: `D:/LoketNusantara_Unity/Assets/Scripts/Editor/PayoffSfxGenerator.cs` (synthesizes `Assets/Audio/SFX/Sfx_StampPass.wav`, `Sfx_BellPass.wav`, `Sfx_FailBuzz.wav`)
- Modify: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/RoomStageController.cs` (play pass stamp+bell / fail buzz SFX)
- Modify: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/LoketHudView.cs` (upgrade Top Bar to 6-slot visual stamp badge tracker `1..6` and upgrade Evaluation Stamp to display `BERKAS DISAHKAN` + `Kata: XX% | Cengkok: XX%`)
- Modify: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/ShiftSessionController.cs` (wait `Mathf.Max(1.8f, clip.length + 0.35f)` before guest exit per Review Focus #4)
- Modify: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/ShiftSessionAndHudTests.cs`

- [ ] **Step 1:** Write failing tests asserting `EvaluationStamp` includes both `Kata:` and `Cengkok:` breakdown percentages, Top Bar updates guest stamp badges (`Lulus` vs `SP`), SFX clips exist in `Assets/Resources/SFX/`, and `ComputeExitDelaySeconds(AudioClip)` never cuts off a 3.5s human praise clip.
- [ ] **Step 2:** Run EditMode tests to verify RED failure.
- [ ] **Step 3:** Implement `PayoffSfxGenerator.cs` (run batchmode to generate the 3 WAV SFX files into `Assets/Resources/SFX/`), wire SFX + badge tracker + `Kata | Cengkok` stamp details + clip-aware exit delay.
- [ ] **Step 4:** Run EditMode tests and verify PASS; commit `feat(payoff): add stamp and bell SFX, detailed approval stamp, and shift stamp badge tracker`.

### Task 5: Official SK Epilogue Report & *Buku Panduan Logat* Gallery
**Files:**
- Modify: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/LoketHudView.cs` (upgrade Shift Report to SK Pengangkatan with per-guest 6-row breakdown + `REKOR BARU!` highlight; add `DialectHandbookOverlay` modal with per-tribe voice status, player best score, and `Dengar Sapaan` audio button)
- Modify: `D:/LoketNusantara_Unity/Assets/Scripts/Gameplay/ShiftSessionController.cs` (integrate `LocalProgressStore`, first-run onboarding trigger, and `DialectHandbook` audio preview)
- Modify: `D:/LoketNusantara_Unity/Assets/Tests/EditMode/LocalProgressAndOnboardingTests.cs`

- [ ] **Step 1:** Write failing tests verifying SK Pengangkatan report displays all 6 guest rows + new-record flag, and `DialectHandbookOverlay` renders all 6 tribes with accurate `Suara Asli` vs `[CONTOH AWAL]` labels and saved best scores.
- [ ] **Step 2:** Run EditMode tests to verify RED failure.
- [ ] **Step 3:** Implement the SK Pengangkatan report layout, `DialectHandbookOverlay`, and `ShiftSessionController` persistence wiring.
- [ ] **Step 4:** Run EditMode tests and verify PASS; commit `feat(progression): add SK Pengangkatan epilogue report and Buku Panduan Logat gallery`.

### Task 6: Rebuild `LoketMain.unity`, Full Verification Suite, & `Win64` Standalone `.exe` Release
**Files:**
- Modify: `D:/LoketNusantara_Unity/Assets/Scripts/Editor/LoketSceneAndBuildBuilder.cs` (ensure `StoryOnboardingController` and updated `TribeProfile` assets are wired cleanly in `LoketMain.unity`)
- Rebuild: `D:/LoketNusantara_Unity/Assets/Scenes/LoketMain.unity` and `D:/LoketNusantara_Unity/Builds/Win64/LoketLintasNusantara.exe`

- [ ] **Step 1:** Run `BuildMainSceneAndWin64` via Unity 6 batchmode CLI.
- [ ] **Step 2:** Run the complete EditMode NUnit test suite (`0` failures), verify `LoketLintasNusantara.exe` and bundled `StreamingAssets/Whisper/ggml-tiny.bin` exist, and verify zero em/en dashes across all scripts and `Tribe_*.asset` files.
- [ ] **Step 3:** Commit `feat(release): rebuild LoketMain scene and Win64 release with story, payoff, and real regional voices`.
