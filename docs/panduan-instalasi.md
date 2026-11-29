# Panduan Instalasi dan Penggunaan Composta

Composta adalah aplikasi desktop untuk mencatat sampah organik, memberi saran pengomposan berdasarkan cuaca,
dan menghitung emisi CO2e yang berhasil dicegah.

## 1. Yang perlu disiapkan
- Koneksi internet. Data disimpan di database PostgreSQL online (Supabase), jadi tidak perlu memasang PostgreSQL.
- Paket aplikasi yang dibagikan tim (tidak dipublikasikan di GitHub karena berisi konfigurasi database online dan
  API key cuaca):
  - Windows: `Composta-Windows.zip` (berisi `Composta.exe`, tidak perlu install .NET)
  - macOS (Apple Silicon): `Composta-macOS.zip`

Tanpa paket tersebut, aplikasi dapat dijalankan dari source code dengan database lokal (lihat bagian 5 dan README).

## 2. Menjalankan aplikasi
- **Windows:** ekstrak `Composta-Windows.zip`, lalu klik dua kali `Composta.exe`. Jika muncul peringatan Windows
  SmartScreen, pilih **More info → Run anyway**.
- **macOS:** ekstrak `Composta-macOS.zip`, buka Terminal di folder tersebut, lalu jalankan `./Composta`. Jika macOS
  memblokir aplikasi, buka **System Settings → Privacy & Security → Open Anyway**, atau jalankan
  `xattr -dr com.apple.quarantine .` di folder tersebut.

File `composta-db.txt` berisi alamat database online dan `composta-weather.txt` berisi API key cuaca. Biarkan
keduanya di folder yang sama dengan aplikasi.

## 3. Akun demo
| Email | Password | Isi |
|---|---|---|
| `nabil@composta.id` | `composta123` | Data demo lengkap: 4 batch, jadwal terlambat, 4 badge |
| `demo@composta.id` | `demo1234` | Satu batch aktif dan satu badge |

Akun baru bisa dibuat lewat **Daftar akun baru** (nama, email, password minimal 8 karakter). Password disimpan dalam
bentuk hash bcrypt, tidak pernah disimpan sebagai teks biasa. Setelah 5 kali salah password, akun dikunci 15 menit.
Akun demo di atas dikecualikan dari penguncian karena password-nya memang dipublikasikan, sehingga demo tidak bisa
diganggu dengan sengaja salah password.

## 4. Cuaca aktual
Paket dari tim sudah berisi API key OpenWeatherMap di file `composta-weather.txt`, jadi cuaca aktual langsung
tampil tanpa pengaturan. Jika file tersebut dihapus, internet terputus, atau kuota API sedang penuh, aplikasi tetap
berjalan memakai data cuaca simulasi yang diberi label "simulasi". Data cuaca disimpan sementara selama 10 menit per lokasi,
sehingga membuka dashboard atau berpindah batch berulang kali tidak menghabiskan kuota API.

Untuk memakai API key sendiri (gratis dari [OpenWeatherMap](https://openweathermap.org/api)), isi
`composta-weather.txt` dengan key tersebut, atau atur variabel `COMPOSTA_WEATHER_KEY` yang lebih diutamakan:
- Windows (Command Prompt): `setx COMPOSTA_WEATHER_KEY "api_key_anda"`, lalu buka ulang aplikasi.
- macOS: `export COMPOSTA_WEATHER_KEY="api_key_anda"` sebelum `./Composta`.

API key baru dari OpenWeatherMap biasanya aktif beberapa menit sampai 2 jam setelah dibuat.

## 5. Memakai database sendiri (untuk pengembang)
Urutan koneksi yang dipakai aplikasi:
1. Variabel lingkungan `COMPOSTA_DB`.
2. File `composta-db.txt` di folder aplikasi.
3. Database lokal `Host=localhost;Port=5432;Username=postgres;Password=postgres;Database=composta`.

Untuk menyiapkan database baru (lokal maupun online), jalankan `composta_postgres.sql` pada database tersebut,
misalnya lewat SQL Editor Supabase, Query Tool pgAdmin4, atau `psql -d composta -f composta_postgres.sql`.
Skrip `setup-database.bat` / `setup-database.command` membantu membuat database lokal. Menjalankan ulang
`composta_postgres.sql` mengembalikan data ke kondisi awal demo.

Paket rilis dibuat dengan `COMPOSTA_APP_DB="<connection string>" scripts/build-release.sh`; connection string
ditulis ke `composta-db.txt` dan tidak disimpan di repository. Jika `COMPOSTA_WEATHER_KEY` diatur saat build, key
tersebut ditulis ke `composta-weather.txt`. Connection string di paket memakai user database
`composta_app` yang hanya boleh menjalankan fungsi `st_*`, tidak bisa membaca tabel secara langsung, mengubah
struktur, maupun menghapus tabel. Setiap fungsi juga mewajibkan token sesi dari `st_login`, sehingga data hanya bisa
diakses oleh pemiliknya. User `postgres` hanya dipakai pengembang untuk memasang skema.

Membuat user `composta_app` (sekali saja, sebagai `postgres`):
```sql
CREATE ROLE composta_app LOGIN PASSWORD '<password acak>';
```
Lalu jalankan ulang `composta_postgres.sql` agar hak aksesnya diatur.

## 6. Cara menggunakan
| Langkah | Cara |
|---|---|
| Masuk | Isi email dan password akun demo (bagian 3), klik **Masuk**. Akun baru bisa dibuat di **Daftar akun baru**. |
| Pengingat jadwal | Setelah masuk, muncul daftar jadwal perawatan yang terlambat atau jatuh tempo hari ini. |
| Dashboard | Menampilkan total CO2e dicegah, jumlah batch berjalan, total sampah, grafik CO2e akumulatif, dan daftar batch. |
| Rekomendasi | Pilih batch untuk melihat saran perawatan berdasarkan rasio brown/green, kelembapan, jadwal, dan cuaca. |
| Batch baru | Klik **+ Batch Baru**. Estimasi waktu matang dihitung dari prakiraan cuaca dan jadwal perawatan dibuat otomatis. |
| Catat sampah | Klik **+ Catat Sampah**, isi nama, kategori, jenis brown/green, berat, dan kelembapan, lalu simpan ke batch Aktif. Plastik dan kaca/logam ditandai tidak dapat dikompos. |
| Jadwal perawatan | Pada batch terpilih, klik **Selesai** di jadwal yang sudah dikerjakan. Jadwal terlambat diberi tanda merah. |
| Cuaca | Klik **Ubah lokasi** untuk mengganti kota, **↻ Muat ulang** untuk mengambil data terbaru. |
| Panen dan hapus | **Panen batch** aktif saat batch berstatus Siap Panen. **Hapus batch** meminta konfirmasi dulu. |
| Profil dan badge | Buka menu nama pengguna → **Lihat profil** untuk ringkasan dan koleksi badge. Badge baru diumumkan lewat pop-up. |
| Ganti pengguna | Menu nama pengguna → **Ganti pengguna**, lalu masuk dengan akun lain. |

## 7. Masalah umum
| Pesan | Penyebab dan solusi |
|---|---|
| Tidak dapat terhubung ke server PostgreSQL | Tidak ada koneksi internet, atau `composta-db.txt` hilang sehingga aplikasi mencari database lokal. |
| Email atau password salah | Periksa kembali email dan password, atau gunakan akun demo di bagian 3. |
| Akun dikunci sementara | Terlalu banyak percobaan password salah. Tunggu 15 menit. |
| Sesi tidak valid atau sudah berakhir | Sesi lebih dari 12 jam. Keluar lewat **Ganti pengguna** lalu masuk kembali. |
| Database ... belum dibuat | Database lokal belum disiapkan. Jalankan skrip setup database. |
| Skema database ... belum sesuai | Database memakai skema lama. Jalankan ulang `composta_postgres.sql`. |
| permission denied for table users | Skema dijalankan memakai user lain. Jalankan ulang skrip setup sebagai user `postgres`. |
| API key cuaca tidak valid | Key salah atau belum aktif. Aplikasi tetap memakai data simulasi. |
