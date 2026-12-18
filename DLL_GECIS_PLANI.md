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

## İlerleme (2026-12-18 gece)
- Motor (ATR\kaynak\atr.ps1, yedek: atr.ps1.yedek_20261218_dll, ATR.bat yeniden derlendi 5.4.0): pakette `dll_modu: true` varsa (a) durum kontrolü eski dosya yaması varsa "GÜNCELLEME GEREKLİ" der, (b) kurulum önce mevcut Uninstall-Kurulum ile eski yamayı doğrulanmış yedekten geri alır (eski eklentileri siler), sonra yeni ekleri kurar. Geri alma doğrulanamazsa hiçbir dosyaya dokunmaz.
- Paket üreteci: E:\AmongUs\v300\paket_dll.py → v300\paket\{steam,epic,msix}\atr-yama-3.0.0-*.zip + latest.json + stable.latest.json (3.0.0, dosyalar=[], dll_modu).
- Sandbox (E:\AUTest, Steam dosyaları) testi GEÇTİ: 2.8.1 yamalı (20 dosya + AutModDamga + AutCeviriDuzeltme) → 3.0.0 DLL modu: 20 dosya orijinal hash, 2 eski eklenti silindi, yeni DLL kuruldu; tekrar çalıştır = güncel; kaldır = temiz; temiz kurulum OK. Epic ve msix paketleri de kur/kaldır OK (dosya geçişi aynı kod yolu, o platformların gerçek yamalı dosyalarıyla denenmedi).
- Test kopyası: scratchpad atr_test.ps1 (oyun açık kontrolü kapalı). Gerçek makinede -KurulumlarSadece ile sadece sandbox'a dokun, yoksa gerçek Steam/MSIX de taranır.
- KALAN: C# uygulama (gomulu paketler 3.0.0, dosya sayısı 0 durumu, arayüz metinleri, yeni sürüm), Linux betiği (au-turkce-linux.py: dll_modu), gerçek Epic/MSIX yamalı dosyalarla geçiş denemesi, gerçek oyunda açılış testi (sandbox oyun dosyaları orijinal), manifest/CI doğrulaması (dagitim deposunun validate-distribution.yml ekler/dosyalar kuralları), yayın (kullanıcı "evet").

## İlerleme 2 (2026-12-18 gece, devam)
- Motor ATR 5.5.0; paketlerde `yama.minimum_atr=5.5.0` → eski uygulama/motor 3.0.0'ı REDDEDER ("uygulamayı güncelleyin"), yani eski sürümler bozulmaz. Uygulama 1.0.14 (csproj), Release derlendi; gömülü paketler (uygulama\gomulu) 3.0.0'a çevrildi (yedek: uygulama\yedek\20261218-gomulu-2.8.1).
- Köprü atr_kopru.ps1 (yedek .yedek_20261218): dosya sayısı 0 + ekler varsa "kurulu/yedek var/doğrulama başarılı" sayılır (sandbox kaydıyla denendi).
- Paketlere `geri_alma` listesi eklendi (hedef, orijinal hash, bilinen yamalı hash'ler) → Linux betiği eski yamayı güvenle geri alır.
- Linux betiği (public/linux/au-turkce-linux.py, yedek uygulama\yedek\au-turkce-linux.py.20261218): dll_modu → eski yamayı yalnız hash eşleşirse geri al, eski eklentileri sil, xdelta3 gerekmez, geri-al yedeksiz çalışır. Sahte oyun klasöründe kur + geri-al denendi (3 dosya orijinale döndü, eski eklentiler silindi).
- DLL, açılışta eski AutModDamga/AutCeviriDuzeltme eklentilerini kendisi siler (eski Linux betiğiyle üstüne kurulursa çakışmasın).
- Dağıtım deposu validate-distribution.yml: v2.7 / 3.0.0 / dll_modu kuralı (commit EDİLMEDİ).
- KALAN: gerçek oyunda DLL moduyla açılış testi (kullanıcı), Linux'ta gerçek Proton testi (yapılamaz), gerçek Epic/MSIX geçişi, DIAG temizliği, yayın ("evet"): GitHub release 3.0.0 + manifest + app 1.0.14 + Linux betiği + site/haberler.

## İlerleme 3 (12-18 gece): yayın paketi HAZIR, YAYINLANMADI
- Setup: E:\AmongUs\AmongUsTurkce\dagitim\AU-Turkce-Ceviri-1.0.14-ADAY\AU-Turkce-Ceviri-1.0.14-Setup.exe (SHA-256 730fc4e1…10e, 104.5 MiB, içinde 3.0.0 gömülü).
- Site (dagitim\amongusturkce-website): kurulum.html/index.html/vercel.json 1.0.14 + yeni hash, haberler.json (v2.7 + yeni yama sistemi maddesi). Commit edilmedi.
- Dagitim deposu (E:\AmongUs\AmongUsTurkce-Dagitim): updates/stable/latest.json (3.0.0, önceki: E:\AmongUs\v281\stable.latest.json.onceki), application/stable/latest.json (1.0.14), CI kuralı. Commit edilmedi.
- Yayın sırası ("evet" sonrası): GitHub release 3.0.0 (3 paket zip + bepinex linki 2.6.0 release'inde zaten var) → release app-v1.0.14 (Setup) → Linux betiği → manifest+site push → Telegram.
