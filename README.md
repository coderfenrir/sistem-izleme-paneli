# 📊 Sistem İzleme Paneli

![Sistem İzleme Paneli](panel.png)

C# ile yazılmış, terminalde çalışan canlı ve renkli sistem izleme paneli.

## Özellikler

- İşlemci, bellek ve disk için renkli doluluk çubukları
- İşlemci ve indirme hızı geçmiş grafikleri
- Anlık ve oturum boyunca toplam ağ trafiği
- İşlemleri belleğe veya işlemciye göre sıralama
- Yüksek kullanım uyarısı
- 4 renk teması, duraklatma, ayarlanabilir yenileme hızı
- Metin raporu kaydetme (rapor bilgisayar adını içerir, paylaşırken dikkat et)
- Dış paket gerektirmez

## Tuşlar

| Tuş | İşlev |
|---|---|
| `P` | Duraklat / devam et |
| `S` | İşlem sıralamasını değiştir |
| `T` | Tema değiştir |
| `R` | Rapor kaydet |
| `+` `-` | Yenilemeyi hızlandır / yavaşlat |
| `Q` `Esc` | Çıkış |

## Çalıştırma

[.NET SDK](https://dotnet.microsoft.com/download) 8 veya üzeri gerekir. Windows ve Linux içindir. Proje klasöründe:

```bash
dotnet run
```

En iyi görünüm için Windows Terminal kullanın.

---

Developed by: [@coderfenrir](https://github.com/coderfenrir)
