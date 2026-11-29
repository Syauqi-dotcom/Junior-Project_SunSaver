using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SunSaver.Tests;

/// <summary>Uji integrasi Web API (endpoint yang tidak butuh internet).</summary>
public class ApiTests(WebApplicationFactory<Program> pabrik) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _c = pabrik.CreateClient();

    [Fact]
    public async Task Kesehatan_Mengembalikan200()
    {
        var r = await _c.GetAsync("/api/kesehatan");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("ok", (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Tarif_Mengembalikan7Golongan()
        => Assert.Equal(7, (await _c.GetFromJsonAsync<JsonElement>("/api/tarif")).GetArrayLength());

    [Fact]
    public async Task Kota_Mengembalikan12Kota()
        => Assert.Equal(12, (await _c.GetFromJsonAsync<JsonElement>("/api/kota")).GetArrayLength());

    [Theory]
    [InlineData("/api/estimasi?lat=95&lon=110")]
    [InlineData("/api/estimasi?lat=-7&lon=200")]
    [InlineData("/api/estimasi?lat=-7&lon=110&tagihan=-5")]
    [InlineData("/api/estimasi?lat=-7&lon=110&kodeTarif=TIDAKADA")]
    [InlineData("/api/prakiraan?lat=-7&lon=110&kwp=500")]
    [InlineData("/api/geocode?q=ab")]
    public async Task InputTidakValid_Mengembalikan400(string url)
    {
        var r = await _c.GetAsync(url);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.True((await r.Content.ReadFromJsonAsync<JsonElement>()).TryGetProperty("galat", out _));
    }

    [Fact]
    public async Task PostEstimasi_TagihanNol_Mengembalikan400()
    {
        var r = await _c.PostAsJsonAsync("/api/estimasi", new { latitude = -7.8, longitude = 110.4, tagihanBulananRp = 0 });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }
}
