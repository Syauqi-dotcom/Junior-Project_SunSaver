using SunSaver.App.Core.Estimasi;
using SunSaver.App.Core.Kalkulasi;
using SunSaver.App.Core.Model;

namespace SunSaver.Tests;

/// <summary>Uji unit mesin kalkulasi (tanpa jaringan: data iklim sintetis).</summary>
public class KalkulasiTests
{
    private static readonly int[] HariBulan = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];

    private static RingkasanIklim IklimTetap(double psh = 4.5, double suhu = 27) => new(
        -7.7956, 110.3695, 100, "Asia/Jakarta", 2025,
        HariBulan.Select((h, i) => new IklimBulanan(i + 1, h, psh, 6, suhu, 60)).ToList());

    [Fact]
    public void LuasPanel_400Wp_Efisiensi20_Adalah2m2()
        => Assert.Equal(2.0, new SpesifikasiPanel(400, 20).LuasPanelM2, 6);

    [Fact]
    public void PshDariMj_36Mj_Adalah10()
        => Assert.Equal(10.0, KalkulatorEnergi.PshDariMj(36), 6);

    [Fact]
    public void Co2_SesuaiRumus_KwhKaliFaktor()
        => Assert.Equal(794, KalkulatorKarbon.Co2Kg(1000, 0.794), 6);

    [Fact]
    public void Produksi_TidakPernahNegatif()
        => Assert.Equal(0, KalkulatorEnergi.ProduksiHarianKwh(3, 0, 27));

    [Fact]
    public void PanelMaksAtap_100m2_Panel2m2_Adalah37()
        => Assert.Equal(37, KalkulatorEnergi.PanelMaksAtap(100, SpesifikasiPanel.Standar));

    [Theory]
    [InlineData(0, "Benih")]
    [InlineData(1, "Tunas Surya")]
    [InlineData(30, "Taman Kota")]
    [InlineData(500, "Penjaga Hutan")]
    public void Lencana_SesuaiAmbang(double pohon, string nama)
        => Assert.Equal(nama, KalkulatorKarbon.TentukanLencana(pohon).Nama);

    [Fact]
    public void Estimasi_Rumah500Rb_MenghasilkanSistemWajar()
    {
        var h = LayananEstimasi.Hitung(new EstimasiMasukan { Latitude = -7.7956, Longitude = 110.3695, TagihanBulananRp = 500_000 }, IklimTetap());
        Assert.InRange(h.Sistem.JumlahPanel, 5, 10);
        Assert.InRange(h.Sistem.CakupanPersen, 80, 100);
        Assert.Equal(12, h.Bulanan.Count);
        Assert.True(h.Finansial.HematTahunPertama > 0);
        Assert.True(h.Lingkungan.Co2TahunanKg > 0);
    }

    [Fact]
    public void Estimasi_AtapKecil_MembatasJumlahPanel()
    {
        var h = LayananEstimasi.Hitung(new EstimasiMasukan { Latitude = 0, Longitude = 100, TagihanBulananRp = 2_000_000, LuasAtapM2 = 12 }, IklimTetap());
        Assert.True(h.Sistem.DibatasiAtap);
        Assert.Equal(4, h.Sistem.JumlahPanel); // floor(12 × 0,75 / 2)
        Assert.NotEmpty(h.Catatan);
    }

    [Fact]
    public void Estimasi_ProduksiBulananDijumlahkanKeTahunan()
    {
        var h = LayananEstimasi.Hitung(new EstimasiMasukan { Latitude = 0, Longitude = 100 }, IklimTetap());
        Assert.Equal(h.Sistem.ProduksiTahunanKwh, h.Bulanan.Sum(b => b.ProduksiKwh), 3);
    }

    [Fact]
    public void Cicilan_Anuitas_Positif()
        => Assert.True(KalkulatorFinansial.CicilanBulanan(12_000_000, 10, 5) > 0);

    [Fact]
    public void DataReferensi_Punya7Tarif_Dan12Kota()
    {
        Assert.Equal(7, DataReferensi.Tarif.Count);
        Assert.Equal(12, DataReferensi.Kota.Count);
        Assert.Equal(1444.70, DataReferensi.CariTarif("R1-1300")!.TarifPerKwh);
        Assert.Null(DataReferensi.CariTarif("XXX"));
    }
}
