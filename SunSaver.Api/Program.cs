using SunSaver.App.Core;
using SunSaver.App.Core.Cuaca;
using SunSaver.App.Core.Estimasi;
using SunSaver.App.Core.Kalkulasi;
using SunSaver.App.Core.Lokasi;
using SunSaver.App.Core.Model;

// SunSaver Web API (Worksheet 10) — layanan estimasi PLTS atap yang bisa dipakai aplikasi lain (web/mobile).
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(new OpenMeteoClient());
builder.Services.AddSingleton<LayananIklim>();
builder.Services.AddSingleton<LayananEstimasi>();
builder.Services.AddSingleton<NominatimGeocoder>();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);

var app = builder.Build();
app.UseCors();

// Galat validasi → 400, galat layanan pihak ketiga (Open-Meteo/Nominatim) → 502.
app.Use(async (ctx, next) =>
{
    try { await next(); }
    catch (ArgumentException e) { ctx.Response.StatusCode = 400; await ctx.Response.WriteAsJsonAsync(new { galat = e.Message }); }
    catch (LayananLuarException e) { ctx.Response.StatusCode = 502; await ctx.Response.WriteAsJsonAsync(new { galat = e.Message }); }
});

static void PeriksaKoordinat(double lat, double lon)
{
    if (double.IsNaN(lat) || lat is < -90 or > 90) throw new ArgumentException("Latitude harus antara -90 dan 90.");
    if (double.IsNaN(lon) || lon is < -180 or > 180) throw new ArgumentException("Longitude harus antara -180 dan 180.");
}

static EstimasiMasukan Validasi(EstimasiMasukan m)
{
    PeriksaKoordinat(m.Latitude, m.Longitude);
    if (m.TagihanBulananRp <= 0) throw new ArgumentException("Tagihan bulanan harus lebih dari 0.");
    if (m.TarifPerKwh <= 0) throw new ArgumentException("Tarif per kWh harus lebih dari 0.");
    if (m.DayaPanelWp is <= 0 or > 1000) throw new ArgumentException("Daya panel harus antara 0 dan 1000 Wp.");
    if (m.EfisiensiPersen is <= 0 or > 100) throw new ArgumentException("Efisiensi panel harus antara 0 dan 100 persen.");
    if (m.LuasAtapM2 is < 0) throw new ArgumentException("Luas atap tidak boleh negatif.");
    if (m.JumlahPanel is < 1) throw new ArgumentException("Jumlah panel minimal 1.");
    return m;
}

app.MapGet("/", () => Results.Ok(new
{
    layanan = "SunSaver Web API",
    versi = "1.0.0",
    endpoint = new[]
    {
        "GET  /api/kesehatan",
        "GET  /api/tarif",
        "GET  /api/kota",
        "GET  /api/estimasi?lat=&lon=&tagihan=&kodeTarif=&luasAtap=&jumlahPanel=",
        "POST /api/estimasi  (body JSON: EstimasiMasukan)",
        "GET  /api/prakiraan?lat=&lon=&kwp=&kodeTarif=",
        "GET  /api/jelajah   (peringkat potensi surya 12 kota)",
        "GET  /api/geocode?q=",
    },
}));

app.MapGet("/api/kesehatan", () => Results.Ok(new { status = "ok", waktu = DateTime.UtcNow }));

app.MapGet("/api/tarif", () => Results.Ok(DataReferensi.Tarif));
app.MapGet("/api/kota", () => Results.Ok(DataReferensi.Kota));

app.MapGet("/api/estimasi", async (double lat, double lon, double? tagihan, string? kodeTarif,
    double? luasAtap, int? jumlahPanel, LayananEstimasi svc, CancellationToken ct) =>
{
    var tarif = DataReferensi.CariTarif(kodeTarif ?? "R1-1300")
        ?? throw new ArgumentException($"Kode tarif '{kodeTarif}' tidak dikenal. Lihat /api/tarif.");
    var m = Validasi(new EstimasiMasukan
    {
        Latitude = lat, Longitude = lon,
        TagihanBulananRp = tagihan ?? 500_000,
        KodeTarif = tarif.Kode, TarifPerKwh = tarif.TarifPerKwh,
        LuasAtapM2 = luasAtap, JumlahPanel = jumlahPanel,
    });
    return Results.Ok(await svc.HitungAsync(m, ct));
});

app.MapPost("/api/estimasi", async (EstimasiMasukan masukan, LayananEstimasi svc, CancellationToken ct)
    => Results.Ok(await svc.HitungAsync(Validasi(masukan), ct)));

app.MapGet("/api/prakiraan", async (double lat, double lon, double? kwp, string? kodeTarif, LayananEstimasi svc, CancellationToken ct) =>
{
    PeriksaKoordinat(lat, lon);
    if (kwp is <= 0 or > 100) throw new ArgumentException("kwp harus antara 0 dan 100.");
    var tarif = DataReferensi.CariTarif(kodeTarif ?? "R1-1300")
        ?? throw new ArgumentException($"Kode tarif '{kodeTarif}' tidak dikenal. Lihat /api/tarif.");
    return Results.Ok(await svc.PrakiraanAsync(lat, lon, kwp ?? 3.2, tarif.TarifPerKwh, KalkulatorKarbon.FaktorEmisiDefault, ct: ct));
});

app.MapGet("/api/jelajah", async (LayananIklim iklim, CancellationToken ct) =>
{
    var hasil = await Task.WhenAll(DataReferensi.Kota.Select(async k =>
    {
        var r = await iklim.RingkasanTahunanAsync(k.Lat, k.Lon, ct);
        return new { k.Nama, k.Provinsi, hasilSpesifikKwhPerKwp = KalkulatorEnergi.HasilSpesifikTahunan(r), pshRataHarian = r.PshRataHarian };
    }));
    return Results.Ok(hasil.OrderByDescending(h => h.hasilSpesifikKwhPerKwp).Select((h, i) => new { peringkat = i + 1, h.Nama, h.Provinsi, h.hasilSpesifikKwhPerKwp, h.pshRataHarian }));
});

app.MapGet("/api/geocode", async (string q, NominatimGeocoder geo, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 3) throw new ArgumentException("Parameter q minimal 3 karakter.");
    return Results.Ok(await geo.CariAsync(q, ct));
});

app.Run();

public partial class Program;
