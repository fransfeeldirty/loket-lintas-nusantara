# Dokumen Desain: Loket Lintas Nusantara

## 1. Tujuan Utama dan Alasan Pembuatan (Intent & Why)

**Loket Lintas Nusantara** adalah game komedi tantangan suara sudut pandang orang pertama (*first-person voice-accent challenge*) untuk PC Windows yang dibagikan secara **gratis** kepada seluruh pemain. Terinspirasi dari format tantangan aksen meja wawancara (`@familyfriendly`), game ini mengajak pemain merasakan keseruan dan ketegangan menirukan logat, cengkok nada, serta kosakata sapaan khas dari berbagai suku di Indonesia di hadapan karakter NPC asal daerah tersebut.

Pemain berperan sebagai petugas baru masa percobaan di sebuah loket pelayanan lintas daerah. Aturan mainnya sederhana namun memicu tawa: setiap warga daerah yang datang ke loket wajib disambut dan dilayani memakai logat kampung halamannya agar merasa akrab. Bila logat pemain terdengar datar atau salah ucap, lampu loket menyala merah dan warga tersebut memprotes; bila cengkoknya pas, lampu menyala hijau dan warga memuji pemain sebelum berganti dengan warga suku berikutnya.

Karena game ini didistribusikan gratis untuk semua orang, seluruh pemrosesan suara dan penilaian logat wajib berjalan **100% lokal (offline) di komputer pemain** agar pembuat game tidak menanggung biaya server atau tagihan API sepeser pun meskipun game diunduh puluhan ribu pemain.

---

## 2. Sasaran, Batasan Ruang Lingkup, dan Hal yang Dihindari

### Sasaran (Goals)
1. Menghadirkan satu siklus permainan penuh (*1 Shift Pelayanan*) berisi antrean warga suku yang diacak dari kumpulan data suku terbuka (*data-driven deck*), dimulai dengan **6 suku awal pada v1.0** (Batak, Jawa, Sunda, Minang, Papua, dan Bali) di mana tiap suku memiliki **6 variasi kalimat tantangan acak** (rentang kapasitas 5 sampai 8 kalimat per suku) agar urutan maupun kalimat tidak dapat dihafal pemain.
2. Mengimpor dan menghidupkan ke-13 aset 3D kustom yang sudah tersedia di `D:\LoketNusantara_Assets\FBX` (1 ruangan loket dinamis, 6 karakter NPC ber-rig Unity Humanoid 22 tulang dengan *BlendShape* `MouthOpen`, dan 6 properti meja khas daerah).
3. Menyertakan **Paket Pemula Otomatis** sejak hari pertama berupa 6 gambar ilustrasi panorama daerah, 6 petikan instrumen tradisional sintetis berdurasi 3 detik, serta paket suara patokan awal berlabel `[CONTOH AWAL]` agar rumus penilaian penuh (40% Kata + 60% Cengkok Nada) dan gerak bibir NPC langsung aktif saat proyek pertama kali dijalankan.
4. Menilai ucapan mikrofon pemain secara offline menggunakan kombinasi pengenalan kata Bahasa Indonesia lokal (`whisper.unity`) dan pencocokan prosodi/cengkok suara C# (*Dynamic Time Warping* pada kurva nada dasar relatif, amplop energi tekanan suku kata, dan rasio tempo bicara) terhadap rekaman suara patokan tiap kalimat.
5. Menyediakan jendela **Reference Voice Recorder** di dalam Unity Editor (`Tools > Loket Nusantara > Reference Voice Recorder`) agar kreator atau pengisi suara manusia asli dapat merekam dan menimpa suara `.wav` per kalimat langsung di Editor sekaligus mengekstrak kurva prosodi patokannya secara otomatis.
6. Menghasilkan paket rilis PC Windows (`x86_64` `.exe` mandiri) yang langsung dapat dimainkan tanpa instalasi tambahan di sistem operasi pemain.

### Bukan Sasaran Rilis Pertama (Non-Goals)
1. Mode multiplayer online atau *voice chat* antar-pemain.
2. Porting ke Android, iOS, konsol, atau WebGL.
3. Eksplorasi berjalan bebas di luar kursi meja loket (*free-roam walking*).
4. Papan peringkat (*leaderboard*) berbasis server internet atau sistem akun pemain.

### Hal yang Wajib Dihindari (Anti-Goals)
1. **Ketergantungan Internet atau Biaya API**: Game gagal mencapai tujuannya apabila membutuhkan koneksi internet atau memanggil API cloud berbayar saat dimainkan.
2. **Karikatur Merendahkan**: Komedi game ini bersumber dari kepanikan pemain yang berusaha menirukan cengkok daerah secara fasih, bukan dari penggambaran merendahkan suku mana pun. Semua karakter NPC digambarkan ramah, bermartabat, bangga dengan daerahnya, dan jenaka secara wajar saat mengomentari logat pemain.
3. **Pemain Terjebak Buntu (*Soft-Lock*)**: Pemain tidak boleh tertahan selamanya pada satu NPC yang logatnya sulit mereka tirukan; setelah 3 kali gagal pada satu tamu, alur otomatis berlanjut dengan mekanisme Surat Peringatan (SP).
4. **Kegagalan Diam-Diam Tanpa Mikrofon**: Game tidak boleh tampak macet atau langsung menghukum pemain ketika mikrofon belum terpasang, izin mikrofon Windows ditolak, atau input suara terlalu kecil.
5. **Tampilan UI Generik AI (*AI Slop*)**: Dilarang memakai gradasi biru-ungu neon, *glassmorphism* berlebihan, lencana palsu, teks kontras rendah, atau karakter tanda pisah panjang (*em dash*) pada seluruh teks UI, dialog, maupun komentar kode.

---

## 3. Batasan Teknis, Aset Tersedia, dan Arah Visual

### Lingkungan Proyek & Mesin Game
1. **Mesin Game**: Unity 6 versi `6000.7.0f1` (`C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe`).
2. **Lokasi Proyek Unity**: `D:\LoketNusantara_Unity` (terpisah sepenuhnya dari proyek web di `D:\Coba Project`).
3. **Render Pipeline (Keputusan Builder)**: Menggunakan **Built-in 3D Render Pipeline** bawaan Unity 6. Alasannya: seluruh 13 file `.fbx` dari Blender langsung terbaca bersih dengan shader `Standard` beserta tekstur `*_BaseColor.png` dan properti `_EmissionColor` pada bohlam lampu indikator tanpa risiko material merah muda (*pink shader*) serta ukuran build Windows lebih ringkas.
4. **Target Build**: Windows Standalone `Win64` (`x86_64`), resolusi responsif rasio `16:9` utama (`1920x1080` referensi `CanvasScaler`, tetap rapi dari `1280x720` hingga `2560x1440`).

### Kontrak Aset 3D Terverifikasi (`D:\LoketNusantara_Assets\FBX`)
Seluruh aset berikut telah diverifikasi struktur objek dan materialnya, dan disalin ke `Assets/Art/FBX/` di dalam proyek Unity:
1. **`Room_LoketUtama.fbx`**:
   - `Door_Loket`: daun pintu belakang dengan titik *pivot* di tepi engsel kiri (dibuka/ditutup melalui rotasi sumbu Y lokal).
   - `Panorama_Screen`: bidang layar di dalam `Panorama_Frame` dengan material `M_PanoramaDynamic` (tekstur `_MainTex` diganti secara dinamis sesuai daerah asal NPC).
   - `Lamp_Desk_Bulb` (material `M_IndicatorBulb_Desk`) dan `Lamp_Door_Bulb` (material `M_IndicatorBulb_Door`): diubah warna dasar dan emisinya secara sinkron ke Netral/Putih Hangat, Merah Menyala (Gagal), atau Hijau Menyala (Lulus), didampingi komponen `Light` titik (*Point Light*) untuk memantulkan cahaya ke meja dan wajah NPC.
   - `Desk_Nameplate` (material `M_Nameplate_Face`): ditempeli komponen `TextMeshPro` *World-Space* di permukaannya untuk menampilkan nama NPC dan provinsi/daerah asal secara dinamis.
   - `Prop_SpawnPoint`: titik `Transform` di atas meja kiri tempat properti khas suku dimunculkan.
   - `NPC_Chair` dan `Service_Desk`: posisi acuan duduk NPC di seberang meja kamera pemain.
2. **Enam Karakter NPC (`NPC_Batak.fbx`, `NPC_Jawa.fbx`, `NPC_Sunda.fbx`, `NPC_Minang.fbx`, `NPC_Papua.fbx`, `NPC_Bali.fbx` + `*_BaseColor.png`)**:
   - Diatur ke `Animation Type: Humanoid` (`Avatar Definition: Create From This Model`). Keenamnya memiliki 22 tulang standar Unity Mecanim (`Hips`, `Spine`, `Chest`, `UpperChest`, `Neck`, `Head`, `LeftShoulder`..`RightToes`).
   - Objek `<Nama>_Mesh` memiliki `SkinnedMeshRenderer` dengan *BlendShape* `MouthOpen` (`0..100` di Unity) yang digerakkan otomatis secara *real-time* mengikuti RMS amplitudo `AudioSource` suara NPC (`NpcVoiceLipSync`).
3. **Enam Properti Meja (`Prop_Batak_KopiUlos.fbx`, `Prop_Jawa_BlangkonWedang.fbx`, `Prop_Sunda_Angklung.fbx`, `Prop_Minang_MiniGadang.fbx`, `Prop_Papua_Tifa.fbx`, `Prop_Bali_UkiranCanang.fbx` + `*_BaseColor.png`)**:
   - Titik *origin* berada tepat di dasar alas `(0, 0, 0)`, siap di-*instantiate* sebagai anak dari `Prop_SpawnPoint`.

### Arah Visual Antarmuka & Kepatuhan `antislop` (Mode DURING)
1. **Identitas Visual (R-37)**: Gaya **"Loket Pelayanan Nusantara"** yang menyatu dengan material kayu jati (`M_Wood_Teak`) dan kuningan (`M_Metal_Brass`) pada ruangan 3D. Tidak menggunakan efek futuristik neon atau *blur* berlapis.
   - Panel latar HUD & dialog: Kayu Jati Gelap Pekat `#1A1410` (opasitas 94% untuk keterbacaan penuh di atas latar 3D).
   - Teks utama & kalimat tantangan: Kertas Gading Hangat `#FAF4E8` (rasio kontras terhadap `#1A1410` terukur **16.65:1**, lulus WCAG AAA/AA).
   - Aksen fokus keyboard, bingkai aktif, & tombol utama: Kuningan Tua `#E0C068` dengan teks `#1A1410` pada tombol penuh atau teks `#E0C068` di atas `#1A1410` (rasio kontras terukur **10.34:1**, lulus WCAG AA).
   - Stempel/Banner Gagal (`ULANGI LAGI`): Latar Merah Stempel `#8F1D21` dengan teks `#FAF4E8` (rasio kontras terukur **8.10:1**, lulus WCAG AA).
   - Stempel/Banner Lulus (`LULUS`): Latar Hijau Stempel `#145932` dengan teks `#FAF4E8` (rasio kontras terukur **7.65:1**, lulus WCAG AA).
2. **Aturan Teks, Aksesibilitas, & Kejujuran Aset (R-02, R-23, R-25, R-27, R-32, R-38, R-39)**:
   - Karakter *em dash* dilarang muncul pada seluruh teks UI, dialog, dan komentar kode.
   - Indikator lulus/gagal tidak pernah mengandalkan warna lampu semata; selalu disertai teks status tegas (`LULUS (84%)` atau `ULANGI LAGI (51%)`) beserta alasan singkat (`Kata belum tepat`, `Logat masih terlalu datar`, atau `Tempo terlalu cepat`).
   - Seluruh tombol interaktif dapat dinavigasi memakai keyboard (`Tab` / panah, `Enter` / `Spasi`, cincin fokus `#E0C068` setebal `3px` yang jelas) selain klik mouse, serta pintasan langsung di dalam permainan (`Spasi` untuk *Dengar Contoh*, tahan `V` untuk *Bicara*, `Esc` untuk *Pengaturan & Jeda*).
   - Lima status UI wajib tersedia penuh: (a) Memuat Model Suara, (b) Siap / Menunggu Input Bicara, (c) Sedang Merekam Suara + Visualizer Gelombang Aktif, (d) Sedang Menilai Logat, dan (e) Status Galat / Mikrofon Tidak Terdeteksi (dilengkapi pemilih perangkat mikrofon dan tombol *Periksa Ulang Mikrofon*).
   - Suara patokan sintetis bawaan paket pemula menampilkan penanda jujur `[CONTOH AWAL]` di sudut tombol `Dengar Contoh` yang otomatis hilang begitu kalimat tersebut ditimpa dengan rekaman manusia asli (`isHumanRecorded = true`) lewat `Reference Voice Recorder`.

---

## 4. Perbandingan Pendekatan Teknis & Pilihan yang Disepakati

Tiga pendekatan mesin penilai suara offline telah dipertimbangkan sebelum desain ini dikunci:

1. **Pendekatan A: Pengenal Kata Lokal (`whisper.unity`) + Pencocok Prosodi/Cengkok C# (Dipilih Pengguna)**
   - Menggabungkan transkripsi Bahasa Indonesia lokal dari paket `whisper.unity` (model *tiny/base* kuantisasi ringan yang dibundel di `StreamingAssets`) dengan algoritma DSP C# (*Dynamic Time Warping* pada kontur nada dasar relatif F0, amplop energi RMS, dan tempo bicara) yang membandingkan rekaman pemain terhadap file `.wav` patokan.
   - *Pertukaran (Trade-off)*: Ukuran build bertambah sekitar 80 sampai 140 MB dan ada waktu hitung sekitar 0.4 sampai 0.8 detik seusai bicara, namun langsung berjalan di semua PC Windows tanpa instalasi paket bahasa sistem operasi, mencegah pemain curang dengan sekadar bergumam tanpa kata, sekaligus menolak bacaan datar tanpa cengkok daerah.
2. **Pendekatan B: Murni Pencocokan Akustik MFCC + Pitch DTW C# Tanpa Pengenal Kata (Ditolak)**
   - Ukuran build sangat kecil dan instan, namun rentan diakali dengan gumaman berirama apabila ambang warna vokal dilonggarkan untuk mengakomodasi perbedaan suara pria dan wanita.
3. **Pendekatan C: `UnityEngine.Windows.Speech` + Pencocok Prosodi C# (Ditolak)**
   - Ukuran build kecil, namun gagal mengenali kata pada banyak PC Windows di Indonesia yang tidak memasang paket bahasa suara Windows `id-ID`.

**Alasan Pemilihan Pendekatan A**: Untuk game PC gratis yang diunduh publik luas, keandalan langsung jalan (*zero-setup*) di segala PC Windows dan kejujuran penilaian kata + cengkok jauh lebih krusial dibanding penghematan ukuran unduhan 100 MB.

---

## 5. Rincian Desain Sistem & Alur Permainan

### A. Kontrol Kamera & Alur Satu Shift Pelayanan
1. **Kamera Meja Loket & Kursor (Keputusan Builder)**:
   - Pemain berada pada posisi duduk menghadap meja pelayanan dengan kursor mouse selalu bebas terbuka (`CursorLockMode.None`) sehingga tombol HUD dan menu dapat diklik langsung kapan saja tanpa konflik kamera FPS.
   - Kamera memiliki gerak lirik halus otomatis (*scripted framing*: melirik sedikit ke arah `Door_Loket` saat tamu masuk/keluar, lalu memusatkan bidikan ke NPC saat duduk di `NPC_Chair`) disertai goyangan paralaks halus mengikuti posisi kursor (`+/- 5` derajat, dilengkapi sakelar *Kurangi Gerak Kamera* di Pengaturan sesuai R-39).
2. **Menu Utama & Pengecekan Mikrofon**:
   - Menampilkan judul di atas pemandangan ruang loket, pemilih perangkat mikrofon aktif beserta indikator tes volume langsung, tombol `Mulai Shift Pelayanan`, `Pengaturan`, dan `Keluar`.
   - Bila tidak ada mikrofon terdeteksi di PC, banner peringatan jelas muncul dengan tombol `Periksa Ulang Mikrofon`.
3. **Pengacakan Antrean Suku & Kalimat (`ShiftDeckManager`)**:
   - Satu shift terdiri dari **6 tamu** (`guestsPerShift = 6`).
   - Sistem mengacak seluruh daftar `TribeProfile` aktif menggunakan *Fisher-Yates shuffle* dan mengambil 6 suku secara acak (mendukung penambahan hingga puluhan suku tanpa perubahan kode).
   - Untuk setiap tamu yang terpilih, sistem memilih 1 `PhraseEntry` secara acak dari 6 kalimat awal milik suku tersebut tanpa mengulang kalimat terakhir yang baru keluar.
4. **Urutan Masuk Tamu & Perubahan Suasana Ruangan (`RoomStageController`)**:
   - Saat giliran dimulai: tekstur `Panorama_Screen` diganti ke panorama daerah suku tersebut, properti meja lama dihapus dan properti 3D khas suku baru muncul di `Prop_SpawnPoint`, teks `Desk_Nameplate` diperbarui (misalnya `Bang Tigor - Sumatera Utara`), dan petikan instrumen tradisional daerah 3 detik diputar.
   - `Door_Loket` terbuka (`-85` derajat), karakter `NPC_<Suku>` berjalan dari balik pintu menuju `NPC_Chair`, pintu menutup kembali, lalu NPC duduk menghadap pemain.
   - Lampu indikator direset ke netral hangat, kesabaran tamu direset ke `3/3`, dan NPC mengucapkan dialog sapaan pembukanya disertai gerakan mulut `MouthOpen`.
5. **Interaksi Tantangan Suara**:
   - Panel HUD bawah menampilkan label asal logat (misalnya `TIRUKAN LOGAT BATAK (SUMATERA UTARA)`), kalimat tantangan dalam tanda kutip besar, visualizer gelombang suara 24 batang, tombol `Dengar Contoh [Spasi]`, serta tombol **Push-to-Talk** `Tahan [V] atau Klik & Tahan untuk Bicara` (durasi rekam 0.6 hingga 10.0 detik; *Push-to-Talk* menjadi bawaan agar tawa pemain tidak terekam tidak sengaja, dengan opsi *Deteksi Suara Otomatis* di menu Pengaturan).
6. **Evaluasi, Kesabaran Tamu, Perhitungan Skor, dan Surat Peringatan (SP)**:
   - Begitu pemain melepas tombol bicara, status HUD berubah ke `Menilai Logat...` lalu menghasilkan skor `0..100`:
     - **Lulus (`Skor >= 65`)**: Kedua lampu indikator menyala hijau, banner hijau `LULUS (Kemiripan XX%)` muncul, NPC memainkan animasi senang + kalimat pujian daerahnya, lalu berdiri keluar lewat `Door_Loket`.
     - **Gagal (`Skor < 65`)**: Kedua lampu menyala merah selama 2 detik, banner merah `ULANGI LAGI (Kemiripan XX%)` muncul bersama alasan spesifik (`Kata belum tepat`, `Logat masih terlalu datar`, atau `Tempo kurang pas`), kesabaran tamu berkurang 1, dan NPC memainkan reaksi kecewa + kalimat teguran jenaka khas daerahnya.
     - **Kesabaran Tamu Habis (`0/3`)**: Setelah 3 kali gagal pada tamu yang sama, tamu keluar dengan kesal, pemain mendapat **+1 Surat Peringatan (SP)**, dan antrean lanjut ke tamu berikutnya.
     - **Batas Kalah (`SP == 3`)**: Jika pemain mengantongi 3 Surat Peringatan sebelum 6 tamu selesai, shift langsung berakhir ke layar **DIPECAT (SP 3)** dengan tombol `Ulangi Shift Baru` dan `Kembali ke Menu`.
   - **Aturan Pencatatan Skor Shift (Keputusan Builder)**: Tamu yang lulus dicatat menggunakan nilai pada percobaan kelulusannya (`>= 65`), sedangkan tamu yang memicu SP dicatat dengan nilai `0%`. Rata-rata akhir shift dihitung sebagai rata-rata aritmetika murni dari ke-6 tamu (`total_skor_6_tamu / 6.0f`).
7. **Rapor Akhir Shift (Kondisi Menang)**:
   - Setelah 6 tamu selesai dilayani dengan `SP < 3`, layar menampilkan **Rapor Evaluasi Pegawai Loket**:
     - Rata-rata skor kemiripan logat, jumlah SP yang diterima, serta **Gelar Kelulusan**:
       - Rata-rata `>= 85%` dan `SP == 0`: **Duta Lidah Nusantara (Pangkat S)**
       - Rata-rata `75% - 84%`: **Pegawai Teladan Lintas Daerah (Pangkat A)**
       - Rata-rata `65% - 74%`: **Petugas Loket Lulus Percobaan (Pangkat B)**
       - Rata-rata `< 65%`: **Perantau Magang Tersesat (Pangkat C)**
     - Sorotan `Logat Paling Fasih` dan `Logat Paling Kaku`, beserta tombol `Main Shift Baru (Acak Lagi)`.

### B. Rumus Penilaian Hybrid Offline (`AccentEvaluator`)
1. **Pemotongan Hening (*Voice Activity Trimming*)**: Awal dan akhir rekaman mikrofon pemain (`16.000 Hz` mono) di bawah ambang kebisingan latar dipotong otomatis. Jika durasi suara bersih `< 0.35` detik atau puncak RMS terlalu pelan, sistem meminta pemain mengulang tanpa memotong kesabaran tamu (`Suara tidak terdengar, coba bicara lebih dekat ke mikrofon`).
2. **Skor Ketepatan Kata (`TextSimilarity`, Bobot 40%)**:
   - Rekaman PCM `16 kHz` ditranskripsi oleh `WhisperManager` lokal (`language = "id"`), dinormalisasi ke huruf kecil tanpa tanda baca, lalu dihitung kemiripan *Levenshtein* terhadap `targetPhrase` dan daftar ejaan alternatif `acceptedTranscriptAliases` (untuk mengakomodasi ejaan kata daerah seperti *"bah"*, *"rek"*, *"atuh"*, *"ondeh"*, *"pace"*, *"bli"*).
   - **Batas Pengaman Gumaman**: Bila `TextSimilarity < 0.45`, nilai akhir otomatis dibatasi maksimal `49` (tidak lulus).
3. **Skor Kemiripan Prosodi & Cengkok (`ProsodySimilarity`, Bobot 60%)**:
   - Ekstraktor C# (`ProsodyExtractor`) menghitung per jendela `25 ms` (*hop* `10 ms`):
     - **Kontur Nada Dasar F0 (*Pitch*)** pada rentang `75 Hz` sampai `450 Hz`, dikonversi ke semiton dan **dinormalisasi Z-score (rata-rata 0, simpangan baku 1)** agar perbedaan oktaf suara pria dan wanita tidak mengurangi skor selama bentuk lengkungan cengkoknya mirip.
     - **Amplop Tekanan Energi (*RMS Envelope*)** ternormalisasi `0..1` untuk menilai penekanan suku kata khas tiap daerah.
     - **Rasio Tempo Bicara**: rasio durasi ucap aktif pemain terhadap durasi rekaman patokan.
   - Dihitung dengan *Dynamic Time Warping (DTW)* berjendela Sakoe-Chiba:
     `ProsodySimilarity = 0.50 * PitchContourScore + 0.30 * EnergyContourScore + 0.20 * TempoScore`.
   - Skor akhir: `FinalScore = Round(0.40 * TextSimilarity * 100 + 0.60 * ProsodySimilarity * 100)`.
4. **Jaring Pengaman Suku Tambahan (`referenceVoiceClip == null`)**:
   - Bila di masa depan kreator menambahkan suku ke-7 baru sebelum sempat merekam suaranya, sistem tidak gagal dan otomatis beralih ke mode `[PLACEHOLDER]` (`TextSimilarity >= 0.70`).

### C. Paket Pemula Otomatis, Animasi Humanoid, & Alat Rekaman Editor (Keputusan Pengguna + Builder)
1. **Generator Paket Pemula (`StarterPackAssetGenerator` - Pilihan Opsi 1 Pengguna)**:
   - Membangkitkan **6 tekstur panorama daerah (`1280x720` PNG)** bergaya ilustrasi poster lanskap Nusantara (Danau Toba untuk Batak, Prambanan & Merapi untuk Jawa, Pegunungan Priangan untuk Sunda, Rumah Gadang & Ngarai untuk Minang, Kepulauan Raja Ampat untuk Papua, serta Pura Ulun Danu & Candi Bentar untuk Bali).
   - Mensintesis **6 petikan instrumen daerah 3 detik (`.wav` 44.1 kHz)** sesuai warna nada khas masing-masing daerah (Hasapi Batak, Gamelan Slendro Jawa, Suling Pentatonis Sunda, Talempong Minang, Tifa Papua, dan Rindik Bali).
   - Mensintesis **rekaman suara patokan awal `[CONTOH AWAL]` (`.wav` 16 kHz mono)** untuk seluruh dialog sapaan, 36 kalimat tantangan (6 kalimat x 6 suku), pujian lulus, dan teguran gagal menggunakan mesin TTS lokal Windows / prosodi sintetis berlabel `isHumanRecorded = false` serta memanggang kurva `ProsodyContour` awalnya sehingga permainan langsung aktif penuh 100% sejak hari pertama.
2. **Generator Klip Animasi Humanoid Bersama (`NpcAnimationGenerator` - Keputusan Builder)**:
   - Membangkitkan 6 aset `AnimationClip` berbasis kurva otot Humanoid Unity (`Walk`, `SitDown`, `SitIdle`, `TalkGesture`, `ReactFail`, `ReactPass`) pada satu `AnimatorController` bersama yang dipakai seluruh NPC, dan tetap kompatibel apabila kreator ingin menggantinya dengan klip animasi Humanoid dari Mixamo.
3. **Jendela Editor `Reference Voice Recorder`**:
   - Menampilkan daftar seluruh `TribeProfile` dan kalimatnya di Unity Editor; sekali klik `Rekam` dan `Simpan` dari mikrofon pengisi suara asli akan menimpa file `.wav`, mengubah status `isHumanRecorded = true` (menghapus label `[CONTOH AWAL]`), dan menghitung ulang kurva `ProsodyContour` patokannya.

---

## 6. Bagian yang Diserahkan kepada Pelaksana Teknis (Left to the Builder)

1. Struktur detail *namespace* C# dan pembagian *Assembly Definition* (`.asmdef`) antara kode *Runtime*, *DSP/Voice*, *Editor Tools*, dan *EditMode/PlayMode Tests*.
2. Pemilihan versi kuantisasi model `whisper.unity` Bahasa Indonesia (`ggml-tiny` atau `ggml-base`) beserta otomasi penempatannya di `StreamingAssets`.
3. Penalaan konstanta matematika internal DSP (lebar jendela Sakoe-Chiba DTW, kurva pemetaan jarak DTW ke skor `0..100`, dan faktor peredam gerak `MouthOpen`).
4. Penulisan kalimat lengkap untuk ke-36 kalimat tantangan awal (6 suku x 6 kalimat), sapaan, pujian, dan teguran ramah khas daerah beserta daftar `acceptedTranscriptAliases` awalnya.
