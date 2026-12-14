# PRD & Dokumen Desain v4.0: Loket Lintas Nusantara (Paket Kombo Streamer-Ready)

**Tanggal:** 2026-12-14
**Basis Kode:** `D:\LoketNusantara_Unity` (v3.0 sudah terpasang: HUD 27 sprite kustom, `[R]`/`[C]` replay suara sendiri, rapor 2 kolom Pak Ketua Balai, video intro, dan suara manusia 6 suku yang sudah di-denoise)
**Aset Sumber 3D:** `D:\LoketNusantara_Assets`
**Mode Antislop:** `DURING` (diterapkan sejak spesifikasi hingga implementasi)

---

## 1. Tujuan Utama & Alasan (Intent & Why)

Game **Loket Lintas Nusantara** akan dipublikasikan untuk umum dan ditargetkan agar **dimainkan oleh streamer (YouTube, Twitch, TikTok Live) sehingga momennya mudah viral**.

Setelah update v3.0, antarmuka 2D (Main Menu, HUD meja loket, rapor Pak Ketua Balai) dan mekanik komedi suara (`Dengar Suaramu`, `Asli vs Kamu`, komentar roast) sudah kuat. Namun, untuk konteks live streaming dan potongan klip pendek (Shorts/Reels/TikTok), masih ada dua celah besar:
1. **Kesenjangan Visual 3D vs 2D:** Penonton stream menatap ruang loket 3D dan wajah NPC sepanjang sesi, sementara `Room_LoketUtama.fbx` (78 KB) masih berwarna polos tanpa tekstur PBR/prop kantor, panorama masih gambar prosedural (~28 KB), pencahayaan hanya 2 lampu point datar, dan 6 NPC baru memiliki 1 BlendShape (`MouthOpen`) tanpa kedip mata maupun ekspresi wajah.
2. **Durasi Sesi Stream yang Singkat:** Satu shift reguler berisi 6 tamu (sekitar 5 sampai 8 menit). Streamer membutuhkan mode tambahan yang bisa memperpanjang sesi secara natural sampai 20 sampai 40 menit dengan eskalasi ketegangan dan target rekor yang jelas.

---

## 2. Sasaran, Bukan Sasaran, & Hal yang Dihindari

### Sasaran (Goals)
1. Menaikkan kualitas visual ruang loket 3D (`Room_LoketUtama.fbx`) dengan tekstur PBR, prop kantor pelayanan Indonesia yang terasa hidup di frame kamera, 6 panorama daerah resolusi tinggi, dan pencahayaan 3-point cinema lighting di Unity Built-in RP.
2. Menghidupkan reaksi komedi wajah ke-6 NPC lewat 4 BlendShape baru (`Blink`, `Smile`, `Frown`, `Surprised`), kedip mata otomatis, ekspresi wajah reaktif sesuai skor/roast, serta tekstur normal/roughness untuk kain adat.
3. Menambahkan reaksi kamera sinematik ringan (*dramatic punch-in* dan *micro-shake*) pada momen skor ekstrem (`< 45%` atau `>= 90%`) untuk memperkuat efek klip komedi sambil tetap menghormati pengaturan `Kurangi Gerak Kamera`.
4. Menambahkan **Mode Lembur (*Endless Shift*)** lengkap dengan *Streak Combo* dan **Papan Rekor Lokal** (100% offline) agar streamer memiliki alasan bermain berulang kali dan mengejar rekor di depan penonton.

### Bukan Sasaran (Non-Goals)
1. Migrasi render pipeline dari Built-in 3D RP ke URP atau HDRP.
2. Remodel ulang struktur tulang Humanoid 22 tulang NPC atau penambahan suku ke-7 ke atas pada versi v4.0 ini.
3. Papan peringkat (*leaderboard*) online berbasis server, integrasi API Twitch/YouTube Chat, atau mode multiplayer.
4. Perubahan rumus penilaian suara offline (`40% Kata + 60% Cengkok`).

### Hal yang Wajib Dihindari (Anti-Goals)
1. **Rusaknya Kontrak Scene & Rig:** Mengubah nama objek/pivot ruang loket yang dipakai `RoomStageController.cs` atau memutus 22 tulang Humanoid di `FbxAssetPipelineSetup.cs`.
2. **Motion Sickness di Stream:** Kamera bergoyang berlebihan atau tetap bergoyang saat pemain menyalakan opsi `Kurangi Gerak Kamera` (`ReducedMotion`, R-39).
3. **Pola AI Slop & Data Palsu:** Penggunaan tanda pisah panjang (*em dash*), kontras teks di bawah WCAG AA (R-25), lencana dekoratif tanpa fungsi (R-09), atau angka rekor palsu saat pemain belum pernah main Mode Lembur (R-17, R-27, R-38).
4. **Kebocoran Memori Audio di Sesi Panjang:** Sesi Mode Lembur 30+ tamu tidak boleh membocorkan objek `AudioClip` transient dari `PlayerVoiceReplayBuffer`.

---

## 3. Pendekatan Teknis yang Dipertimbangkan & Dipilih

| Pendekatan | Ringkasan | Trade-off | Keputusan |
| :--- | :--- | :--- | :--- |
| **A: Hybrid Blender + Unity** | Upgrade `Room_LoketUtama.fbx` (tekstur PBR + prop kantor) dan tambah 4 BlendShape wajah + normal map ke 6 `NPC_*.fbx` di Blender; upgrade 3-point lighting, ekspresi wajah, reaksi kamera, panorama HD, dan Mode Lembur di Unity Built-in RP. | Perlu 1 siklus ekspor ulang FBX dari Blender, tetapi menghasilkan lompatan kualitas klip/reaksi wajah terbesar tanpa risiko migrasi render pipeline. | **Dipilih** |
| **B: Unity-Only Upgrade** | Tanpa sentuh Blender; hanya pasang tekstur ke material ruangan yang ada, perbaiki lighting, dan tambah Mode Lembur. | Lebih cepat, tetapi wajah NPC tetap kaku (hanya `MouthOpen`, tanpa kedip/ekspresi) dan meja tetap sepi. | Ditolak |
| **C: Remodel Total + Migrasi URP** | Migrasi ke URP, remodel seluruh ruangan & NPC dari nol, plus animasi Mixamo unik per suku. | Kualitas maksimal, tetapi berisiko merusak pipeline v3.0 dan memundurkan rilis publik terlalu lama. | Ditolak |

---

## 4. Daftar Produksi Aset Blender (Checklist Kerja untuk Kreator)

Seluruh file hasil ekspor Blender diletakkan di `D:\LoketNusantara_Assets\FBX\` (dan tekstur di subfolder atau folder yang sama sesuai konvensi penamaan di bawah), lalu diimpor ke Unity lewat `Tools > Loket Nusantara > 1. Import & Configure 3D Assets`.

### 4.1. Upgrade Ruangan: `Room_LoketUtama.fbx`

#### A. Objek Wajib (JANGAN Ubah Nama, Hierarki Langsung di Root, atau Pivot)
`RoomStageController.cs` mencari objek berikut berdasarkan nama persis di bawah root `Room_LoketUtama`:
1. `Door_Loket` : daun pintu belakang; titik pivot WAJIB tetap di tepi engsel kiri (membuka lewat rotasi sumbu Y lokal `-85` derajat).
2. `Panorama_Screen` : bidang layar panorama; pastikan UV map rapi penuh `0..1` (rasio 16:9, tidak terbalik) agar gambar panorama tidak terpotong.
3. `Lamp_Desk_Bulb` : bohlam lampu indikator meja (material `M_IndicatorBulb_Desk`).
4. `Lamp_Door_Bulb` : bohlam lampu indikator pintu (material `M_IndicatorBulb_Door`).
5. `Service_Desk` : meja pelayanan utama (bounds dipakai untuk menentukan pusat meja dan posisi kamera).
6. `Room_Floor` : bidang lantai (titik `bounds.max.y` dipakai sebagai ketinggian kaki NPC).
7. `Desk_Nameplate` : papan nama meja (material `M_Nameplate_Face`, ditempeli UI nama NPC).
8. `Prop_SpawnPoint` : transform kosong di sisi kiri atas meja tempat properti khas daerah muncul. Jangan tutupi area radius `0.35m` di sekitar titik ini dengan prop statis baru.
9. `NPC_Chair` : kursi duduk tamu di seberang meja (pusat bounds dipakai sebagai posisi duduk NPC).

#### B. Prop Kantor Baru yang Perlu Dibuat (Statis di dalam `Room_LoketUtama.fbx`)
Fokus pada objek yang masuk ke sudut pandang kamera utama (`FOV 56`, menghadap meja dan NPC):
1. **Atas Meja Loket (sisi tepi, tidak menghalangi wajah NPC, `Desk_Nameplate`, maupun `Prop_SpawnPoint`):**
   - Bantalan tinta + stempel kayu bulat khas kantor pelayanan.
   - Tumpukan map berkas/folder kertas krem dengan tali pengikat di pojok meja.
   - Wadah kayu berisi pulpen/pensil.
   - Mikrofon meja bergaya kantor/vintage (opsional, memperkuat tema game tantangan suara).
2. **Dinding Belakang & Bingkai (area belakang NPC agar thumbnail terlihat padat dan otentik):**
   - Bingkai kayu jati berukir/berprofil di sekeliling `Panorama_Screen` (`Panorama_Frame`).
   - Jam dinding bundar klasik di sisi dinding kosong sebelah pintu atau panorama.
   - Papan penanda kecil bertuliskan `"LOKET PELAYANAN"` atau kotak nomor antrean klasik.
   - Lis kayu bawah dinding (*wainscoting* dengan panel cekung/timbul) dan lis plafon (*crown molding*) agar dinding tidak terlihat seperti kubus datar.
   - Detail bingkai kusen pintu dan gagang pintu kuningan pada `Door_Loket`.

#### C. Kontrak Material & Tekstur PBR Ruangan
Pertahankan nama slot material berikut agar langsung terpetakan oleh `FbxAssetPipelineSetup.cs`:
- `M_Wood_Teak` (meja pelayanan, bingkai panorama, kusen): siapkan tekstur kayu jati hangat (`M_Wood_Teak_BaseColor.png`, `M_Wood_Teak_Normal.png`).
- `M_Wood_Dark` (aksen kayu gelap, trim): `M_Wood_Dark_BaseColor.png`, `M_Wood_Dark_Normal.png`.
- `M_Room_Wall` (dinding atas): plester dinding krem hangat sedikit bertekstur (`M_Room_Wall_BaseColor.png`, `M_Room_Wall_Normal.png`).
- `M_Room_Wainscot` (panel dinding bawah): panel kayu bergaris (`M_Room_Wainscot_BaseColor.png`, `M_Room_Wainscot_Normal.png`).
- `M_Room_Floor` (lantai): ubin teraso / tegel klasik Nusantara (`M_Room_Floor_BaseColor.png`, `M_Room_Floor_Normal.png`).
- `M_Chair_Leather` (kursi NPC): kulit coklat tua berkerut halus (`M_Chair_Leather_BaseColor.png`, `M_Chair_Leather_Normal.png`).
- `M_Metal_Brass` & `M_Metal_DarkSteel`: boleh tetap solid metalik dengan tambahan `_Normal.png` brushed metal halus bila diinginkan.
- `M_OfficeProps_Atlas` *(material baru untuk seluruh prop kantor tambahan)*: 1 texture atlas `2048x2048` (`M_OfficeProps_Atlas_BaseColor.png`, `M_OfficeProps_Atlas_Normal.png`) agar jumlah draw call tetap ringan.
- **Wajib UV Unwrap:** Pastikan seluruh mesh dinding, lantai, meja, dan prop kantor sudah memiliki UV map yang rapi dan tidak tumpang tindih secara rusak.

---

### 4.2. Upgrade 6 Karakter NPC (`NPC_Batak`, `NPC_Jawa`, `NPC_Sunda`, `NPC_Minang`, `NPC_Papua`, `NPC_Bali`)

#### A. Aturan Rig & Skala (JANGAN Diubah)
- Pertahankan ke-22 tulang standar Unity Mecanim dengan ejaan persis: `Hips`, `Spine`, `Chest`, `UpperChest`, `Neck`, `Head`, `LeftShoulder`, `LeftUpperArm`, `LeftLowerArm`, `LeftHand`, `RightShoulder`, `RightUpperArm`, `RightLowerArm`, `RightHand`, `LeftUpperLeg`, `LeftLowerLeg`, `LeftFoot`, `LeftToes`, `RightUpperLeg`, `RightLowerLeg`, `RightFoot`, `RightToes`.
- Pertahankan tinggi karakter, titik origin di telapak kaki `(0,0,0)`, dan arah hadap yang sama seperti v1.0.

#### B. 5 Shape Keys / BlendShapes Wajib di Setiap NPC
Tambahkan 4 Shape Key baru pada objek `<Nama>_Mesh` (persis ejaan huruf besar/kecil berikut):
1. `MouthOpen` *(sudah ada, pertahankan)* : mulut terbuka saat berbicara mengikuti RMS suara.
2. `Blink` *(baru)* : kedua kelopak mata menutup rapat penuh di nilai `1.0`.
3. `Smile` *(baru)* : sudut bibir naik ramah, pipi terangkat ringan, alis santai (dipakai saat pemain Lulus).
4. `Frown` *(baru)* : alis mengerut ke dalam/bawah, sudut bibir turun atau cemberut jenaka (dipakai saat pemain Gagal / kena SP).
5. `Surprised` *(baru)* : alis naik tinggi, mata melebar, mulut sedikit membuka (dipakai sejenak saat skor sangat parah `< 40%` atau luar biasa `>= 92%`).

#### C. Tekstur Karakter NPC
- Pertahankan `NPC_<Suku>_BaseColor.png` (boleh diperjelas detail wajah, mata, dan motif pakaian adat pada resolusi `2048x2048`).
- Tambah `NPC_<Suku>_Normal.png` (opsional per suku, sangat dianjurkan): fokus pada lipatan kain, tekstur tenun/ulos/batik, dan kontur aksesoris kepala agar terkena pantulan *Rim Light*.

---

### 4.3. 6 Gambar Panorama Daerah (`Panorama_<Suku>.png`)
Ganti ke-6 gambar prosedural di `D:\LoketNusantara_Unity\Assets\Art\Panoramas\` dengan ilustrasi beresolusi `1920x1080` (PNG, rasio 16:9, gaya ilustrasi poster wisata klasik Nusantara bernuansa hangat agar menyatu dengan kayu jati):
1. `Panorama_Batak.png` (Danau Toba & Rumah Bolon)
2. `Panorama_Jawa.png` (Candi Prambanan / Merapi hangat)
3. `Panorama_Sunda.png` (Pegunungan Priangan & saung bambu)
4. `Panorama_Minang.png` (Ngarai Sianok & atap Rumah Gadang)
5. `Panorama_Papua.png` (Kepulauan karst Raja Ampat)
6. `Panorama_Bali.png` (Pura Ulun Danu & Candi Bentar)

---

### 4.4. Preset Ekspor FBX dari Blender ke Unity
Agar tidak terjadi bug rotasi terbalik, rig rusak, atau Shape Key hilang:
- **Format:** `.fbx` (Binary), Normal Map diekspor dalam format **OpenGL (+Y)**.
- **Room_LoketUtama.fbx:** `Apply Modifiers = ON`, `Bake Animation = OFF`, `Cameras/Lights = OFF`, pakai orientasi ekspor yang sama dengan file v1.0 yang sudah ada.
- **NPC_<Suku>.fbx:** `Apply Modifiers = OFF` (**KRITIS:** jika ON, Blender menghapus semua Shape Keys!), `Armature > Add Leaf Bones = OFF`, `Bake Animation = OFF`, `Cameras/Lights = OFF`.

---

## 5. Spesifikasi Teknis Sisi Unity (v4.0)

### FR-1: Auto-Binding Tekstur PBR di `FbxAssetPipelineSetup.cs`
- Perluas `BuildRoomPrefab` dan `BuildNpcPrefab` agar otomatis mencari file `*_BaseColor.png`, `*_Normal.png` (dikonfigurasi ke `TextureImporterType.NormalMap`), dan opsional `*_AO.png` di `Assets/Art/FBX/`.
- Jika tekstur untuk suatu material belum tersedia, fallback secara bersih ke warna solid `LoketTheme` / `Standard` yang lama tanpa error atau shader pink.
- Mendukung material tambahan `M_OfficeProps_Atlas` pada `Room_LoketUtama.fbx`.

### FR-2: 3-Point Cinema Lighting & Atmosfer (`LoketSceneAndBuildBuilder.cs`)
- Ubah `RenderSettings.ambientMode` dari `Flat` menjadi `Trilight` (Sky hangat lembut, Equator coklat kayu redup, Ground gelap) agar bayangan memiliki kedalaman.
- Ganti 2 lampu datar menjadi tata cahaya 3 titik:
  1. **Key Light (Warm):** lampu utama lembut dari depan-atas menyerong ke meja dan wajah NPC dengan `Soft Shadows`.
  2. **Fill Light (Soft Neutral):** lampu pengisi intensitas rendah dari sisi berlawanan agar bayangan wajah tidak terlalu hitam.
  3. **Rim Light (Warm-Gold Accent):** lampu tepi halus dari belakang-atas bahu NPC untuk memisahkan siluet karakter dari dinding belakang (efek thumbnail/stream yang tajam).
- Tambahkan 1 `ReflectionProbe` di tengah ruangan (mode `Baked` atau `Realtime / OnAwake`) agar kuningan (`M_Metal_Brass`), kulit kursi, dan permukaan kayu jati memantulkan warna ruangan.

### FR-3: Ekspresi Wajah & Auto-Blink (`NpcActorController.cs`)
- Pada `BindNpcInstance`, cari indeks BlendShape `MouthOpen`, `Blink`, `Smile`, `Frown`, dan `Surprised` secara aman (indeks `-1` diabaikan tanpa error jika belum ada di FBX).
- Jalankan timer **Auto-Blink** natural setiap `2.8` sampai `5.5` detik (durasi kedip `0.14s`) selama NPC aktif.
- Tambahkan API `SetExpression(NpcExpression expression, float holdSeconds = 2.5f)` dengan transisi bobot halus (`Lerp`/`MoveTowards`):
  - `Lulus (65..91%)`: `Smile` (`75` sampai `100`).
  - `Lulus Sempurna (>= 92%)`: `Surprised` singkat (`0.4s`) lalu `Smile` (`100`).
  - `Gagal (40..64%)`: `Frown` (`80`).
  - `Gagal Parah (< 40%)` atau `SP`: `Surprised` singkat (`0.35s`) lalu `Frown` (`100`).
  - Kembali ke `Neutral` secara halus saat pemain mulai percobaan baru atau tamu baru masuk.

### FR-4: Reaksi Kamera Komedi (`DeskCameraRig.cs`)
- Tambahkan `TriggerReactionPunch(CameraReactionKind kind)` (`None`, `RoastShock`, `PerfectPraise`, `WarningStamp`):
  - `RoastShock` (skor `< 45%`) & `PerfectPraise` (skor `>= 90%`): FOV turun halus dari `56` ke `49` dalam `0.18s`, tahan `0.25s`, kembali ke `56` dalam `0.35s`.
  - `RoastShock` & `WarningStamp` (kena SP): *micro-shake* rotasi kecil (`<= 1.2` derajat, durasi `0.22s`).
- **Kepatuhan Aksesibilitas (R-39):** Ketika `ReducedMotion == true` (sakelar *Kurangi Gerak Kamera* aktif), FOV dan *micro-shake* tidak dijalankan sama sekali.

### FR-5: Mode Lembur (*Endless Shift*), Streak Combo, & Papan Rekor Lokal
- **Entry Point Main Menu (`LoketHudView.cs`):**
  - Tambahkan tombol **`Mode Lembur (Endless)`** di Main Menu dengan gaya visual konsisten ("Loket Pelayanan Nusantara": kayu jati `#1A1410`, kuningan `#E0C068`, kertas gading `#FAF4E8`, kontras WCAG AA >= 4.5:1, lengkap dengan `KeyboardFocusRing` dan navigasi `Tab`/`Enter`, R-25, R-32).
  - Tampilkan ringkasan **Rekor Lembur Lokal** di kartu/panel rekor yang jujur:
    - **Empty State (R-27, R-17, R-38):** Jika belum pernah bermain Mode Lembur, tampilkan teks `"Belum ada rekor Mode Lembur. Selesaikan 1 sesi lembur untuk mencatat rekor."` tanpa angka palsu.
    - **Populated State:** Menampilkan *Tamu Terbanyak*, *Streak Tertinggi*, dan *Skor Rata-rata Terbaik* yang dibaca dari `LocalProgressStore`.
- **Aturan Mode Lembur (`ShiftSessionController.cs`, `ShiftDeckManager.cs`):**
  - Antrean tamu tidak berhenti di 6 tamu; tiap kali deck 6 suku habis, deck diacak ulang (*Fisher-Yates*) dengan syarat suku pertama siklus baru tidak sama dengan suku terakhir siklus sebelumnya.
  - Permainan berakhir hanya ketika pemain menerima **SP 3** (atau menekan *Akhiri Shift* dari menu jeda).
  - **Streak Counter:** Menghitung berapa tamu yang lulus berturut-turut tanpa gagal total (SP). Ditampilkan sebagai teks status fungsional `Streak: X` di HUD atas (bukan lencana dekoratif berkilau, R-09).
  - **Rapor Akhir Lembur:** Menggunakan layout rapor 2 kolom Pak Ketua Balai yang sudah ada, menampilkan total tamu dilayani, streak tertinggi sesi ini, status `"REKOR BARU!"` jika mengalahkan rekor sebelumnya, serta tombol `Putar Momen Terkocak` dan `Main Lembur Lagi`.
- **Keamanan Memori Audio:** `PlayerVoiceReplayBuffer` tetap membuang (`Destroy`) `AudioClip` tamu sebelumnya setiap berganti tamu sehingga sesi lembur 30+ tamu tidak membocorkan RAM audio.

---

## 6. Kriteria Verifikasi & Pengujian

1. **EditMode Unit Tests (`Assets/Tests/EditMode/`):**
   - `FbxAssetPipelineSetup` fallback aman ketika tekstur `_Normal.png` tidak ada dan otomatis memasang ketika ada.
   - `NpcActorController` melakukan transisi blendshape `Blink`/`Smile`/`Frown`/`Surprised` dengan aman dan tidak melempar error jika FBX hanya memiliki `MouthOpen`.
   - `DeskCameraRig` menjalankan reaksi FOV/shake saat `ReducedMotion == false` dan tetap diam penuh saat `ReducedMotion == true`.
   - `ShiftDeckManager` & `ShiftSessionController` pada Mode Lembur tidak berhenti di tamu ke-6, tidak mengulang suku berturut-turut di batas siklus, menghitung streak dengan akurat, dan menyimpan/memuat rekor lokal di `LocalProgressStore` secara hermetic.
   - Zero em dash (`\u2014`) dan zero en dash (`\u2013`) di seluruh string UI baru (R-02).
2. **Verifikasi Visual & Gameplay di Unity Editor / Build Win64:**
   - Re-import seluruh aset Blender tanpa warning rig/avatar maupun material merah muda.
   - Uji 1 sesi Shift Reguler dan 1 sesi Mode Lembur minimal 8 tamu dengan navigasi keyboard penuh (`Tab`, `Enter`, `Spasi`, `V`, `R`, `C`, `Esc`).

---

## 7. Bagian yang Diserahkan kepada Pelaksana Teknis (Left to the Builder)

1. Penalaan angka intensitas, warna Kelvin, dan koordinat persis untuk 3-point lighting serta resolusi `ReflectionProbe` di `LoketSceneAndBuildBuilder.cs`.
2. Pemilihan kurva easing untuk transisi BlendShape wajah dan kurva damping reaksi FOV/shake kamera.
3. Desain struktur field JSON pada `LocalProgressStore` untuk menyimpan rekor Mode Lembur dengan tetap backward-compatible terhadap save file v2.0/v3.0.
4. Penulisan test cases hermetic EditMode baru dan integrasinya ke script `.superpowers\sdd\run-editmode-tests.ps1`.
