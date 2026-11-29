# Composta UI + PostgreSQL (Homework Modul 8)

Prototipe UI Composta (Avalonia, berjalan di macOS/Windows/Linux) yang terhubung ke PostgreSQL memakai Npgsql.
Model, enum, interface, `CarbonCalculatorService`, dan `CompostAdvisorService` diambil langsung dari `src/Composta`.

## Menyiapkan database
1. Buat database `composta` (lewat pgAdmin4 atau `createdb -U postgres composta`).
2. Jalankan `Database/composta_postgres.sql` pada database tersebut (Query Tool pgAdmin4, atau
   `psql -U postgres -d composta -f Database/composta_postgres.sql`).
   Script ini membuat tabel, fungsi `st_*`, dan data awal. `st_update_batch` dan `st_delete_batch` menerima `_user_id`
   sehingga batch hanya bisa diubah atau dihapus oleh pemiliknya.
3. Jalankan ulang script setiap kali isinya berubah setelah `git pull`. Data lama akan diganti dengan data awal.

## Connection string
Default: `Host=localhost;Port=5432;Username=postgres;Password=postgres;Database=composta` (di `AppData.cs`).
Jika server berbeda (misalnya PostgreSQL 18 di Windows memakai port 5434), ubah `DefaultConnstring`
atau atur environment variable `COMPOSTA_DB`.

## Menjalankan
Dari folder `src/CompostaUI`: `dotnet run`.

## Struktur folder
| Folder | Isi |
|---|---|
| `Views/` | Tampilan `.axaml`. Code-behind (`.axaml.cs`) hanya berisi `InitializeComponent()`. |
| `ViewModels/` | Data dan perintah yang ditampilkan View: `LoginViewModel`, `MainWindowViewModel`, `AddWasteViewModel`, `BatchItemViewModel`, `WeatherViewModel`, `Co2eChartViewModel`, `MaintenanceScheduleItemViewModel`, `ProfileViewModel`, `BadgeItemViewModel`, `MessageViewModel`. |
| `Data/` | Repository PostgreSQL. `PostgresRepository<T>` adalah kelas induk abstrak (encapsulation connection string, method abstrak `MapRow`). |
| `Services/` | `DialogService` (pesan, konfirmasi, membuka jendela), `UserSessionService`, `UserValidator`, `DatabaseErrorMessage`, dan `OfflineWeatherService`. `OpenWeatherMapService` ada di `src/Composta/Services`. |
| `Database/` | Script skema, fungsi `st_*`, dan data awal. Satu-satunya sumber skema database. |
| `../Composta/` | Model, enum, interface, `CarbonCalculatorService`, dan `CompostAdvisorService` yang dipakai bersama. |

## Pola MVVM
Aplikasi memakai pola MVVM dengan paket [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/).

- **Model** (`src/Composta/Models`): data dan aturan bisnis, misalnya `CompostBatch.CalculateRatio()`.
- **View** (`Views/*.axaml`): hanya tata letak dan tampilan. Tidak ada logika dan tidak ada akses database.
- **ViewModel** (`ViewModels/*.cs`): menyiapkan data untuk View dan menjalankan perintah. ViewModel tidak mengenal
  kontrol UI (`TextBlock`, `Button`, dll.), sehingga bisa diuji tanpa membuka jendela.

### Menambah data yang tampil di layar
```csharp
public partial class ContohViewModel : ObservableObject
{
    [ObservableProperty]
    private string _judul = string.Empty;
}
```
Atribut `[ObservableProperty]` membuat properti `Judul` secara otomatis. Setiap kali `Judul` diubah, layar ikut berubah.

```xml
<TextBlock Text="{Binding Judul}" />
```

### Menambah tombol
```csharp
[RelayCommand(CanExecute = nameof(BisaSimpan))]
private async Task SimpanAsync()
{
    await _dialogs.ShowMessageAsync("Berhasil", "Data tersimpan.");
}

private bool BisaSimpan()
{
    return !string.IsNullOrWhiteSpace(Judul);
}
```
Method `SimpanAsync` menghasilkan `SimpanCommand`. Tombol otomatis nonaktif ketika `BisaSimpan()` bernilai `false`.
Tambahkan `[NotifyCanExecuteChangedFor(nameof(SimpanCommand))]` pada properti yang memengaruhi `BisaSimpan()`.

```xml
<Button Content="Simpan" Command="{Binding SimpanCommand}" />
```

### Warna berdasarkan kondisi
Gunakan properti `bool` di ViewModel dan style class di `App.axaml`, bukan warna di ViewModel:
```xml
<Border Classes="pill" Classes.ready="{Binding IsReady}" />
```

### Aturan
- Setiap `Window` di `Views/` diberi `x:DataType` dan `x:CompileBindings="True"` agar salah ketik nama properti
  terdeteksi saat build.
- Pesan, konfirmasi, dan membuka jendela lain dilakukan lewat `IDialogService`, bukan langsung dari ViewModel.
- Jendela baru dibuat dari pasangan `Views/NamaWindow.axaml` dan `ViewModels/NamaViewModel.cs`, lalu dibuka lewat
  method baru di `IDialogService`.

## Kartu cuaca (#9)
- Isi nama lokasi (default Yogyakarta), lalu tekan **Muat ulang**. Lokasi pada judul menunjukkan lokasi
  permintaan terakhir yang selesai; mengedit kotak lokasi saja belum mengambil data baru.
- Saat mengambil cuaca, indikator **Memuat cuaca...** tampil dan input/refresh dinonaktifkan.
- Ikon mengikuti kondisi cerah, berawan, hujan, petir, salju, atau kabut. Kondisi tidak dikenal memakai `?`.
- Waktu pembaruan berasal dari `WeatherData.RetrievedAt`. Data offline diberi label **simulasi**,
  sehingga tidak dianggap sebagai cuaca aktual lokasi yang dimasukkan.
- Setelah refresh selesai, rekomendasi batch terpilih menggunakan objek cuaca yang sama dengan kartu.
- Panel kanan bisa digulir agar rekomendasi tetap dapat dibaca pada jendela kecil.

### Integrasi backend cuaca (#6)
`AppData.WeatherService` membaca API key dari environment variable `COMPOSTA_WEATHER_KEY`, atau jika kosong dari file
`composta-weather.txt` di folder aplikasi (disertakan di paket rilis, tidak ada di repository).
- Jika API key tersedia, aplikasi memakai `CachedWeatherService` yang membungkus `OpenWeatherMapService` (`src/Composta/Services/OpenWeatherMapService.cs`, di-link melalui `CompostaUI.csproj`) untuk mengambil cuaca aktual dari OpenWeatherMap API (default lokasi `Yogyakarta`).
- `CachedWeatherService` menyimpan cuaca saat ini dan prakiraan selama 10 menit per lokasi, sehingga kuota API lebih
  hemat. Kegagalan tidak disimpan, jadi permintaan berikutnya langsung mencoba lagi.
- Jika API key tidak tersedia, aplikasi otomatis memakai `OfflineWeatherService` tanpa error.
- Saat menggunakan `OpenWeatherMapService`, pemanggilan `GetCurrentWeather` dijalankan di background dengan batas waktu 10 detik. Jika internet terputus, timeout, atau API key tidak valid, kartu otomatis melakukan fallback ke `OfflineWeatherService` dengan label simulasi.

#### Mengatur API key cuaca (`COMPOSTA_WEATHER_KEY`)
1. Daftar dan buat API key gratis di [OpenWeatherMap](https://openweathermap.org/api).
2. Atur environment variable `COMPOSTA_WEATHER_KEY` sebelum menjalankan aplikasi (jangan menyimpan API key di dalam kode/repository):
  - **Windows (PowerShell):**
    ```powershell
    $env:COMPOSTA_WEATHER_KEY="api_key_anda"
    dotnet run
    ```
  - **Windows (Command Prompt / CMD):**
    ```cmd
    set COMPOSTA_WEATHER_KEY=api_key_anda
    dotnet run
    ```
  - **macOS / Linux:**
    ```bash
    export COMPOSTA_WEATHER_KEY="api_key_anda"
    dotnet run
    ```

### Pengujian kartu cuaca
```bash
dotnet test tests/CompostaUI.Tests/CompostaUI.Tests.csproj --filter FullyQualifiedName~WeatherViewModelTests
```
Jalankan dari root repo. Test ini tidak memerlukan database maupun API key: layanan cuaca pengganti
menguji lokasi, timestamp, ikon, loading, timeout, fallback/retry, dan pembaruan rekomendasi.

Cek manual: jalankan aplikasi, ubah lokasi lalu refresh; pastikan label simulasi tampil. Coba lokasi
kosong untuk melihat validasi. Pilih batch berbeda lalu refresh, dan kecilkan jendela untuk mengecek
scroll panel kanan. Setelah #6 tersedia, ulangi dengan API aktif serta koneksi internet terputus.


## Masuk, daftar akun, dan logout (#11)
Saat aplikasi dibuka, `LoginWindow` menampilkan tab **Masuk** (email dan password). Akun baru dibuat di tab
**Daftar akun baru** (nama, email, password minimal 8 karakter, dan ulangi password); setelah berhasil, pengguna
langsung masuk. Daftar pengguna tidak pernah ditampilkan karena database dipakai bersama secara online.

Validasi di aplikasi memakai `UserValidator.Validate` dan `UserValidator.ValidatePassword`. Pemeriksaan password
dilakukan di database oleh `st_login`, yang membandingkan hash bcrypt (`pgcrypto`) lalu mengembalikan token sesi acak.
Email tidak terdaftar dan password salah menghasilkan pesan yang sama, "Email atau password salah.". Setelah 5 kali
salah, akun dikunci 15 menit, kecuali akun demo (`users.is_demo`) yang password-nya dipublikasikan di README. Email yang sudah terdaftar ditolak saat pendaftaran.

Token disimpan di `DatabaseSession.Token` dan dikirim lewat `set_config('composta.session', ...)` setiap kali
repository membuka koneksi. Semua fungsi `st_*` menentukan pemilik data dari token tersebut melalui
`st_session_user()`, sehingga satu akun tidak bisa membaca atau mengubah data akun lain walaupun aplikasi mengirim ID
lain. Token berlaku 12 jam.

Setelah berhasil masuk, dashboard memakai user aktif melalui `AppData.Login`/`AppData.Load`.
Header menampilkan namanya. **Profil Saya** membuka ringkasan nama, email, tanggal bergabung,
total sampah, estimasi CO2e, serta jumlah seluruh batch (termasuk yang sudah dipanen).
Perhitungan memakai `CarbonCalculatorService` yang sama dengan dashboard.
**Ganti pengguna** memanggil `st_logout` untuk menghapus token, mengosongkan dashboard, lalu kembali ke layar masuk.

## Koleksi badge (#12)
Jendela Profil menampilkan semua badge dari tabel `badges` (dimuat lewat `AppData.GetUserBadges()` di background).
Badge yang sudah diperoleh tampil berwarna dengan tanggal perolehan dan diletakkan paling depan. Badge yang belum
diperoleh tampil abu-abu (style class `locked`) dengan progres menuju target, misalnya `4 / 10 kg`. Progres
dihitung oleh `Badge.GetProgress(user)`, aturan yang sama dengan `Badge.IsUnlocked`. Jika badge gagal dimuat,
profil tetap terbuka dan menampilkan pesan kesalahan di bagian koleksi. Pop-up badge baru setelah catat sampah,
buat batch, atau panen berasal dari #8.

### Struktur dan integrasi
- `LoginViewModel` berisi form masuk dan daftar, validasi, status proses/error, dan command.
- `IUserSessionService`/`UserSessionService` memanggil backend `AppData` di background agar UI tetap responsif.
- `ProfileViewModel` menyiapkan ringkasan khusus user aktif; `DialogService.ShowProfileAsync` membuka jendelanya.
- `App.axaml.cs` mengatur perpindahan jendela setelah `LoginSucceeded` atau `LogoutRequested`.
  Code-behind setiap View tetap hanya `InitializeComponent()`.
- Jika akun sudah tersimpan tetapi login otomatis setelah daftar gagal, layar kembali ke tab Masuk dengan email terisi
  sehingga pengguna bisa mencoba lagi tanpa membuat duplikat. Jendela login yang sudah ditutup tidak membuka dashboard
  dari hasil terlambat.
- Skema terkait: kolom `password_hash`, `failed_logins`, `locked_until` di `users`, tabel `sessions`, serta fungsi
  `st_login`, `st_logout`, `st_session_user`, dan `st_can_access_batch`.

### Pengujian login dan profil
Dari root repo:
```bash
dotnet test tests/CompostaUI.Tests/CompostaUI.Tests.csproj --filter "FullyQualifiedName~LoginViewModelTests|FullyQualifiedName~ProfileViewModelTests"
```
Tes tersebut tidak memerlukan database. Tes pada `LoginIntegrationTests`, `UserSessionTests`, dan
`SessionSecurityTests` memerlukan database
`COMPOSTA_TEST_DB`, mengikuti pengamanan fixture test yang sudah ada. Tes integrasi memeriksa
registrasi dengan PostgreSQL serta pergantian user sampai dashboard dan profil; jalankan dengan:
```bash
dotnet test tests/CompostaUI.Tests/CompostaUI.Tests.csproj --filter FullyQualifiedName~LoginIntegrationTests
```

`SessionSecurityTests` membuat role klien `composta_client_test` di server lokal untuk meniru `composta_app`, lalu
memeriksa bahwa koneksi tanpa token ditolak, token satu akun tidak bisa mengakses data akun lain, tabel dan hash
password tidak bisa dibaca, token palsu atau kedaluwarsa ditolak, dan akun terkunci setelah 5 kali salah password.

Cek manual setelah database siap: masuk dengan `nabil@composta.id` / `composta123`, buka Profil Saya, lalu Ganti
pengguna dan masuk dengan `demo@composta.id` / `demo1234`; pastikan batch dan ringkasan berubah. Daftar akun baru dan
pastikan dashboard berisi nol batch. Uji password salah, email kosong, format email salah, password kurang dari 8
karakter, konfirmasi password berbeda, dan email duplikat.
