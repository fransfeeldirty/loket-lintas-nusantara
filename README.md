# Loket Lintas Nusantara

Game komedi tantangan suara dan logat daerah Indonesia sudut pandang orang pertama (*first-person voice-accent challenge*) untuk PC Windows. Berjalan **100% offline** di komputer pemain tanpa biaya server atau API.

## Tentang Permainan
Kamu bertugas di Loket 01 Pelayanan Lintas Daerah. Setiap warga dari 6 suku awal (**Batak, Jawa, Sunda, Minang, Papua, dan Bali**) datang ke mejamu dan harus disapa memakai logat kampung halamannya. Penilaian menggabungkan pengenalan kata Bahasa Indonesia lokal (`whisper.unity`) dan pencocokan cengkok/nada suara (*Prosody DTW*).

### Fitur Utama (v4.0 Streamer-Ready)
- **6 Suku Daerah dengan Suara Manusia Asli:** Batak, Jawa, Sunda, Minang, Papua, dan Bali (masing-masing 6 variasi kalimat acak).
- **Dengar Suaramu `[R]` & Asli vs Kamu `[C]`:** Bandingkan langsung rekaman suaramu dengan penutur asli, lengkap dengan komentar *roast* dan pemutar *Momen Terkocak* di akhir sesi.
- **Mode Shift Reguler (6 Tamu) & Mode Lembur (*Endless Shift*):** Bertahan selama mungkin sampai SP 3, kejar *Streak Combo*, dan catat rekor lokal offline.
- **Ruang Loket PBR & Ekspresi Wajah NPC:** Ruang kantor pelayanan bertekstur PBR dengan 3-point lighting, panorama daerah HD, kedip mata otomatis, ekspresi wajah reaktif (`Smile`, `Frown`, `Surprised`), dan reaksi kamera (mendukung opsi *Kurangi Gerak Kamera*).
- **Kontrol Keyboard Penuh:** `V` (tahan untuk bicara), `Spasi` (dengar contoh), `R` (dengar suaramu), `C` (asli vs kamu), `Tab` / `Enter` (navigasi), `Esc` (pengaturan & jeda).

## Cara Main (Untuk Pemain & Streamer)
1. Buka halaman **Releases** di sisi kanan repositori ini.
2. Unduh file **`LoketLintasNusantara-v4.0-Win64.zip`**.
3. Ekstrak seluruh isi file ZIP ke satu folder (jangan dijalankan langsung dari dalam ZIP).
4. Jalankan **`LoketLintasNusantara.exe`** dan pastikan mikrofon PC sudah terhubung.

## Pengembangan Lokal (Unity)
- **Engine:** Unity 6 (`6000.7.0f1`), Built-in 3D Render Pipeline.
- **Model Whisper Lokal:** Unduh `ggml-tiny.bin` dan letakkan di `Assets/StreamingAssets/Whisper/ggml-tiny.bin` (file `.bin` di-ignore oleh Git agar repositori tetap ringan).
- **Build & Test:**
  - `Tools > Loket Nusantara > 1. Import & Configure 3D Assets`
  - `Tools > Loket Nusantara > 3. Build LoketMain Scene`
  - `Tools > Loket Nusantara > 4. Build Win64 Release`
