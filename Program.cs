using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

const string Imza = "Developed by: @coderfenrir";
const string Sifirla = "\u001b[0m";
const string Kalin = "\u001b[1m";
const string Gri = "\u001b[38;5;245m";
const string Yesil = "\u001b[38;5;84m";
const string Sari = "\u001b[38;5;220m";
const string Kirmizi = "\u001b[38;5;203m";
const int En = 74; // panel genişliği

if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux())
{
    Console.WriteLine("Bu uygulama yalnızca Windows ve Linux'ta çalışır.");
    return;
}

Console.OutputEncoding = Encoding.UTF8;
Sistem.RenkleriAc();

(string Ad, string Renk)[] temalar =
{
    ("Mor", "\u001b[38;5;141m"), ("Mavi", "\u001b[38;5;81m"),
    ("Yeşil", "\u001b[38;5;48m"), ("Turuncu", "\u001b[38;5;214m")
};
int[] araliklar = { 500, 1000, 2000, 5000 };
int tema = 0, aralik = 1;
bool calisiyor = true, duraklat = false, islemciyeGore = false, ciz = false;
string mesaj = "";
Console.CancelKeyPress += (_, e) => { e.Cancel = true; calisiyor = false; };

// Son ölçümler
double yuk = 0, indirme = 0, yukleme = 0, bellekKullanilan = 0, bellekToplam = 1;
List<(string Ad, double Kullanilan, double Toplam)> diskler = Sistem.Diskler();
List<(string Ad, int Adet, double Bellek, double Islemci)> islemler = new List<(string Ad, int Adet, double Bellek, double Islemci)>();
Queue<double> yukGecmisi = new Queue<double>();
Queue<double> agGecmisi = new Queue<double>();

var oncekiIslemci = Sistem.IslemciSayaci();
var baslangicAg = Sistem.Ag();
var oncekiAg = baslangicAg;
var oncekiSureler = new Dictionary<int, TimeSpan>();
var sure = Stopwatch.StartNew();

// Eski Windows konsolunda panelin tamamı görünsün diye pencereyi büyütür
if (OperatingSystem.IsWindows() && !Console.IsOutputRedirected)
{
    try
    {
        Console.SetWindowSize(
            Math.Max(Console.WindowWidth, Math.Min(80, Console.LargestWindowWidth)),
            Math.Max(Console.WindowHeight, Math.Min(30, Console.LargestWindowHeight)));
    }
    catch (Exception e) when (e is IOException or ArgumentOutOfRangeException) { } // desteklenmiyorsa boyut aynı kalır
}

Console.Write("\u001b[?1049h\u001b[?25l\u001b[?7l"); // ayrı ekran, imleç ve satır kaydırma kapalı
try
{
    IslemleriOku(0);
    Console.Write("\u001b[H\u001b[2JÖlçülüyor...");
    Bekle(1000);

    while (calisiyor)
    {
        if (!duraklat) Olc();
        Ciz();
        Bekle(araliklar[aralik]);
    }
}
finally
{
    Console.Write("\u001b[?7h\u001b[?25h\u001b[?1049l"); // eski ekranı geri getir
}
Console.WriteLine($"Görüşürüz! {Imza}");

void Olc()
{
    double saniye = Math.Max(0.1, sure.Elapsed.TotalSeconds);
    sure.Restart();

    var islemci = Sistem.IslemciSayaci();
    double fark = islemci.Toplam - oncekiIslemci.Toplam;
    if (fark > 0) yuk = Math.Clamp(100 * (1 - (islemci.Bosta - oncekiIslemci.Bosta) / fark), 0, 100);
    oncekiIslemci = islemci;

    var ag = Sistem.Ag();
    indirme = Math.Max(0, ag.Alinan - oncekiAg.Alinan) / saniye;
    yukleme = Math.Max(0, ag.Gonderilen - oncekiAg.Gonderilen) / saniye;
    oncekiAg = ag;

    (bellekKullanilan, bellekToplam) = Sistem.Bellek();
    diskler = Sistem.Diskler();
    IslemleriOku(saniye);

    Ekle(yukGecmisi, yuk);
    Ekle(agGecmisi, indirme);
}

static void Ekle(Queue<double> kuyruk, double deger)
{
    kuyruk.Enqueue(deger);
    if (kuyruk.Count > 62) kuyruk.Dequeue();
}

// Aynı adlı işlemleri toplayarak bellek ve işlemci kullanımını okur
void IslemleriOku(double saniye)
{
    var toplamlar = new Dictionary<string, (int Adet, double Bellek, double Islemci)>();
    var sureler = new Dictionary<int, TimeSpan>();

    foreach (var p in Process.GetProcesses())
    {
        using (p)
        {
            if (p.Id == 0) continue; // Windows "Idle" işlemi
            try
            {
                string ad = p.ProcessName;
                double bellek = p.WorkingSet64, cpu = 0;
                try
                {
                    TimeSpan simdi = p.TotalProcessorTime;
                    sureler[p.Id] = simdi;
                    if (saniye > 0 && oncekiSureler.TryGetValue(p.Id, out var once))
                        cpu = Math.Max(0, (simdi - once).TotalSeconds) / saniye / Environment.ProcessorCount * 100;
                }
                catch (Win32Exception) { } // yetki gerektiren sistem işlemi

                toplamlar.TryGetValue(ad, out var t);
                toplamlar[ad] = (t.Adet + 1, t.Bellek + bellek, t.Islemci + cpu);
            }
            catch (InvalidOperationException) { } // işlem bu arada kapanmış
        }
    }

    oncekiSureler = sureler;
    islemler = toplamlar.Select(x => (x.Key, x.Value.Adet, x.Value.Bellek, x.Value.Islemci)).ToList();
}

// Bekler ve tuşları dinler
void Bekle(int ms)
{
    for (int gecen = 0; gecen < ms && calisiyor; gecen += 50)
    {
        while (!Console.IsInputRedirected && Console.KeyAvailable)
        {
            var tus = Console.ReadKey(true);
            ciz = true;
            if (tus.Key is ConsoleKey.Q or ConsoleKey.Escape) calisiyor = false;
            else if (tus.Key == ConsoleKey.P) duraklat = !duraklat;
            else if (tus.Key == ConsoleKey.S) islemciyeGore = !islemciyeGore;
            else if (tus.Key == ConsoleKey.T) tema = (tema + 1) % temalar.Length;
            else if (tus.Key == ConsoleKey.R) RaporKaydet();
            else if (tus.KeyChar == '+') aralik = Math.Max(0, aralik - 1);
            else if (tus.KeyChar == '-') aralik = Math.Min(araliklar.Length - 1, aralik + 1);
        }
        if (ciz && calisiyor && yukGecmisi.Count > 0) Ciz();
        ciz = false;
        Thread.Sleep(50);
    }
}

List<string> Satirlar()
{
    string renk = temalar[tema].Renk;
    string Baslik(string ad) => $"{renk}{Kalin}{ad} {Sifirla}{Gri}{new string('─', En - ad.Length - 1)}{Sifirla}";

    const string Ad = "■ SİSTEM İZLEME PANELİ";
    var s = new List<string>
    {
        $"{renk}{Kalin}{Ad}{Sifirla}{new string(' ', En - Ad.Length - Imza.Length)}{renk}{Imza}{Sifirla}",
        $"{Gri}{Environment.MachineName} | {Kisalt(RuntimeInformation.OSDescription, 32)} | {Environment.ProcessorCount} çekirdek | açık: {Sure(Environment.TickCount64)}{Sifirla}",
        Baslik("Kullanım"),
        $"İşlemci  {Cubuk(yuk)}",
    };

    double bellekYuzde = 100 * bellekKullanilan / bellekToplam;
    s.Add($"Bellek   {Cubuk(bellekYuzde)}  {Gri}{Boyut(bellekKullanilan)} / {Boyut(bellekToplam)}{Sifirla}");
    foreach (var d in diskler)
        s.Add($"{Kisalt(d.Ad, 8),-8} {Cubuk(100 * d.Kullanilan / d.Toplam)}  {Gri}{Boyut(d.Kullanilan)} / {Boyut(d.Toplam)}{Sifirla}");

    double ortalama = yukGecmisi.DefaultIfEmpty().Average(), tepe = yukGecmisi.DefaultIfEmpty().Max();
    s.Add(Baslik("İşlemci geçmişi"));
    s.AddRange(Grafik(yukGecmisi, 100, 4, renk));
    s.Add($"{Gri}Ortalama %{ortalama:F0}   En yüksek %{tepe:F0}{Sifirla}");

    var ag = Sistem.Ag();
    s.Add(Baslik("Ağ"));
    s.Add($"↓ {Boyut(indirme) + "/sn",-14} ↑ {Boyut(yukleme) + "/sn",-14} {Gri}Oturum: ↓ {Boyut(Math.Max(0, ag.Alinan - baslangicAg.Alinan))}  ↑ {Boyut(Math.Max(0, ag.Gonderilen - baslangicAg.Gonderilen))}{Sifirla}");
    s.AddRange(Grafik(agGecmisi, Math.Max(1024, agGecmisi.DefaultIfEmpty().Max()), 2, renk));

    s.Add(Baslik(islemciyeGore ? "İşlemler (işlemciye göre)" : "İşlemler (belleğe göre)"));
    s.Add($"{Gri}  {"Ad",-30} {"Adet",5} {"Bellek",12} {"İşlemci",9}{Sifirla}");
    var sirali = islemciyeGore ? islemler.OrderByDescending(x => x.Islemci).ThenByDescending(x => x.Bellek) : islemler.OrderByDescending(x => x.Bellek);
    foreach (var p in sirali.Take(5))
        s.Add($"  {Kisalt(p.Ad, 30),-30} {p.Adet,5} {Boyut(p.Bellek),12} {"%" + p.Islemci.ToString("F1"),9}");

    var uyarilar = new List<string>();
    if (yuk >= 85) uyarilar.Add("işlemci");
    if (bellekYuzde >= 85) uyarilar.Add("bellek");
    uyarilar.AddRange(diskler.Where(d => d.Kullanilan / d.Toplam >= 0.85).Select(d => "disk " + d.Ad));
    s.Add(uyarilar.Count == 0
        ? $"{Yesil}● Her şey yolunda{Sifirla}"
        : $"{Kirmizi}! Yüksek kullanım: {Kisalt(string.Join(", ", uyarilar), 50)}{Sifirla}");
    return s;
}

void Ciz()
{
    var satirlar = Satirlar();
    string durum = duraklat ? $"{Sari}DURAKLATILDI{Sifirla}" : $"{Gri}yenileme {araliklar[aralik] / 1000.0} sn{Sifirla}";
    string[] alt =
    {
        $"{Gri}[P] Duraklat [S] Sırala [T] Tema [R] Rapor [+/-] Hız [Q] Çıkış{Sifirla}",
        mesaj != "" ? $"{Yesil}{mesaj}{Sifirla}" : $"{durum}{Gri} | tema: {temalar[tema].Ad}{Sifirla}"
    };

    // Pencere kısaysa orta kısım kırpılır, tuş bilgisi hep görünür
    int yukseklik = Console.IsOutputRedirected || Console.WindowHeight <= 3 ? 100 : Console.WindowHeight;
    var gorunen = satirlar.Take(Math.Max(1, yukseklik - alt.Length)).Concat(alt);

    var ekran = new StringBuilder("\u001b[H");
    ekran.Append(string.Join("\n", gorunen.Select(x => x + "\u001b[K"))).Append("\u001b[J");
    Console.Write(ekran.ToString());
}

void RaporKaydet()
{
    string dosya = $"rapor-{DateTime.Now:yyyyMMdd-HHmmss}.txt";
    try
    {
        var temiz = Satirlar().Select(x => Regex.Replace(x, "\u001b\\[[0-9;]*m", ""));
        File.WriteAllLines(dosya, temiz.Prepend($"Rapor tarihi: {DateTime.Now:dd.MM.yyyy HH:mm:ss}"), Encoding.UTF8);
        mesaj = $"Rapor kaydedildi: {dosya}";
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
    {
        mesaj = "Rapor kaydedilemedi: bu klasöre yazılamıyor.";
    }
}

// Yalnızca eski Windows konsolunda da görünen karakterlerle çubuk grafik
static IEnumerable<string> Grafik(Queue<double> veri, double enBuyuk, int yukseklik, string renk)
{
    for (int satir = yukseklik - 1; satir >= 0; satir--)
    {
        var s = new StringBuilder("  " + renk);
        foreach (double v in veri)
        {
            int seviye = (int)Math.Round(v / enBuyuk * yukseklik * 2);
            if (satir == 0) seviye = Math.Max(seviye, 1);
            s.Append(seviye >= satir * 2 + 2 ? '█' : seviye == satir * 2 + 1 ? '▄' : ' ');
        }
        yield return s.Append(Sifirla).ToString();
    }
}

static string Cubuk(double yuzde)
{
    const int Genislik = 30;
    int dolu = (int)Math.Round(Math.Clamp(yuzde, 0, 100) / 100 * Genislik);
    string renk = yuzde < 60 ? Yesil : yuzde < 85 ? Sari : Kirmizi;
    return $"{renk}{new string('█', dolu)}{Gri}{new string('░', Genislik - dolu)}{Sifirla} {"%" + yuzde.ToString("F0"),-4}";
}

static string Boyut(double bayt)
{
    string[] birimler = { "B", "KB", "MB", "GB", "TB" };
    int i = 0;
    while (bayt >= 1024 && i < birimler.Length - 1) { bayt /= 1024; i++; }
    return $"{bayt:0.#} {birimler[i]}";
}

static string Sure(long ms)
{
    var t = TimeSpan.FromMilliseconds(ms);
    return $"{(int)t.TotalDays}g {t.Hours}s {t.Minutes}dk";
}

static string Kisalt(string metin, int uzunluk) =>
    metin.Length <= uzunluk ? metin : metin[..(uzunluk - 2)] + "..";
