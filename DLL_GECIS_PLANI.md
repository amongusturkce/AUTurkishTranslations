# PC yamasını DLL moduna geçirme planı (2026-12-18, taslak)

## Denetim sonucu (PC yaması → mod karşılığı)
- 28 kozmik küp ismi: modda var (tr_cosmicubes.tsv, 28).
- Dokular (harita tabelaları, acil düğme, logo, twitch): modda 16 doku (Resources/Textures).
- Yazı tipleri (resources.assets 27 font + 27 doku, level2/level6/sharedassets9 font bileşenleri): modda fallback + SDF atlas.
- global-metadata.dat 50 sabit yazı: sürüm etiketi, "Other", "English", tuş adları (44 çift → ControlMapperPatch'e birebir eklendi). Açık: "today's code:" → "Günün kodu:".
- PC yamasının ayrıca kurduğu eklentiler: AutModDamga.dll (damga) + AutCeviriDuzeltme.dll (oyun sonu ekranı, rol adları, haberler, kozmetik; kaynak MOD_DAMGA\kaynak, Uzak.cs sessiz güncelleme tetiği).

## Geçiş için kritik riskler
1. Uzak.cs (oyun açılınca `schtasks /Run` ile sessiz güncelleyiciyi tetikler) yeni DLL'e TAŞINMAZSA geçişten sonra otomatik güncelleme durur.
2. Eski eklentiler (AutModDamga, AutCeviriDuzeltme) yeni DLL ile birlikte kalırsa çift yama olur → geçişte silinmeli (motorun Remove-EkKayitlari'si bunu yapabilir).
3. 16 yamalı oyun dosyası orijinale dönmeli: motorun Uninstall-Kurulum'u bunu doğrulanmış yedekten yapıyor (yedek doğrulanamazsa hiçbir şey değiştirmiyor, güvenli).
4. Epic/MSIX: BepInEx şimdiden PC kullanıcılarında var (Steam/Epic eklenti sistemiyle). MSIX'te eklenti sistemi yok (DEVIR_NOTU madde 3) → ilk sürüm sadece Steam+Epic.
5. Oyun güncellenince BepInEx interop uyumu: DLL modunda oyun dosyaları orijinal kalacağından fark paketi gerekmez ama modun yeni oyun sürümünde çalıştığı test edilmeli.

## Önerilen uygulama sırası
1. Modu PC kullanıcıları için tamamla: Uzak.cs (sessiz güncelleme tetiği), damga/sürüm etiketi, "Günün kodu".
2. Paket: dosyalar=[] + ekler = [BepInEx (mevcut), AUTurkishTranslations.dll]; eski iki eklentiyi kaldır.
3. Motorda "dll_modu" geçişi: önce Uninstall (dosyalar), sonra yeni ek kurulumu; tek işlem, hata olursa geri.
4. Sandbox (E:\AUTest) testi: 2.8.x yamalı → DLL modu; kaldır; yeniden kur.
5. Uygulama (C# UI) "dosya sayısı 0" durumunu bozuk saymamalı.
6. Yayın: kullanıcının "evet"i olmadan hiçbir şey yayınlanmaz.
