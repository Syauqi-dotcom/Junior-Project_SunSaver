# SunSaver — Panduan Singkat

SunSaver memperkirakan potensi, penghematan, dan dampak lingkungan panel surya atap dari alamat Anda.
Terdiri dari **aplikasi desktop** (`SunSaver.exe`) dan **Web API** (`SunSaver.Api.exe`, opsional).

## 1. Instalasi (±2 menit)

1. Ekstrak `SunSaver-1.0.zip` ke folder mana saja (mis. `C:\SunSaver`). Tidak perlu install .NET.
2. Klik dua kali **`Jalankan-SunSaver.bat`**. Aplikasi berjalan di **mode lokal** (tanpa akun).
3. Perlu koneksi internet (data cuaca Open-Meteo, citra satelit, pencarian alamat).

Persyaratan: Windows 10/11 64-bit.

## 2. Konfigurasi basis data (opsional, untuk simpan data ke cloud)

**A. Supabase (disarankan)**
1. Buat project di supabase.com → **SQL Editor** → tempel isi `database\20261022000000_skema_awal.sql` → *Run*.
2. Salin *Project URL* dan *publishable key* (Project Settings → API Keys).
3. Di aplikasi: **Pengaturan** → isi URL + key → *Uji koneksi* → *Simpan* → **Masuk / Daftar**.
   (Jangan pakai *secret/service_role key*; aplikasi menolaknya.)

**Akun demo** (sudah terdaftar di project Supabase SunSaver):

| Email | Kata sandi |
|---|---|
| `user1@gmail.com` | `12345678` |

Di aplikasi: **Masuk** → tab **Masuk** → isi email dan kata sandi di atas.

**B. PostgreSQL langsung**
1. Buat database, jalankan `database\stub_auth_lokal.sql` lalu `database\20261022000000_skema_awal.sql`.
2. Atur env `SUNSAVER_PG_CONNECTION`, mis. `Host=localhost;Port=5432;Database=sunsaver;Username=postgres;Password=...`
   (atau isi `Postgres:ConnectionString` di `app\appsettings.json`).

Data lokal (cache, instalasi, sesi) ada di folder `app\data`. Ganti lokasinya dengan env `SUNSAVER_DATA_DIR`.

## 3. Cara memakai aplikasi

1. **Beranda** — ketik alamat (mis. *Jl. Kaliurang, Sleman*) atau koordinat `-7.7956, 110.3695`, lalu **Cek atap saya**.
2. **Atap Anda** — klik **Gambar atap**, klik sudut-sudut atap, klik titik hijau/Enter untuk menutup. Luas atap dihitung otomatis. Atur slider tagihan listrik dan golongan tarif.
3. **Estimasi penghematan** — **Lihat penghematan saya**; geser jumlah panel atau **Pakai rekomendasi**; bandingkan **Beli tunai** vs **Cicilan**; lihat dampak lingkungan (CO₂, setara pohon, lencana).
4. **Simpan ke Instalasi Saya** — menyimpan hasil. Halaman **Instalasi Saya** mendukung tambah, ubah, hapus.
5. **Dashboard Dampak** — pilih instalasi: kondisi saat ini, prakiraan 7 hari, kurva per jam, hutan virtual; **Simpan snapshot** untuk riwayat.
6. **Jelajah Data** — peringkat potensi surya 12 kota Indonesia. **Tentang** — rumus dan referensi.

Masalah umum: alamat tak ditemukan → tulis lebih umum atau masukkan koordinat. Aplikasi galat → lihat `app\data\galat.log`.

## 4. Web API

Jalankan **`Jalankan-API.bat`** → `http://localhost:5080`. Contoh:

```bash
curl "http://localhost:5080/api/kesehatan"
curl "http://localhost:5080/api/estimasi?lat=-7.7956&lon=110.3695&tagihan=500000&luasAtap=216"
curl "http://localhost:5080/api/prakiraan?lat=-7.7956&lon=110.3695&kwp=2.8"
curl -X POST http://localhost:5080/api/estimasi -H "Content-Type: application/json" \
     -d '{"latitude":-6.2088,"longitude":106.8456,"tagihanBulananRp":1000000}'
```

| Endpoint | Fungsi |
|---|---|
| `GET /api/kesehatan` | Cek layanan hidup |
| `GET /api/tarif` · `GET /api/kota` | Data referensi (7 golongan tarif, 12 kota) |
| `GET/POST /api/estimasi` | Estimasi sistem, produksi, finansial 20 tahun, dampak karbon |
| `GET /api/prakiraan` | Kondisi saat ini + prakiraan 7 hari + kurva per jam |
| `GET /api/jelajah` | Peringkat potensi surya 12 kota |
| `GET /api/geocode?q=` | Alamat → koordinat (Nominatim) |

Kode status: `200` sukses, `400` input tidak valid (`{"galat":"..."}`), `502` layanan pihak ketiga gagal.

## 5. Membangun dari sumber

```bash
dotnet test SunSaver.Tests                       # 24 uji otomatis
dotnet run --project SunSaver.Api                # Web API
powershell -ExecutionPolicy Bypass -File paket\buat-paket.ps1   # membuat dist\SunSaver-1.0.zip
```
