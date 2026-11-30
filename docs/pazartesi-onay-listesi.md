# Pazartesi onay listesi

Sahip yokken (2026-11-06 – 2026-11-09) agent'ın aldığı ve sahibin onayını bekleyen kararlar ve işler. Her madde için: **onayla**, **değiştir** veya **geri al**. Karar verilince ilgili DEC satırı [karar-gunlugu-v2.md](karar-gunlugu-v2.md)'de `Accepted` yapılır.

Durum: Faz 1 işleri tamamlandı (P1-40 faz geçişi ve `v0.1.0` etiketi sahipte); Faz 2'de P2-F1 – P2-F7 bitti ve ana dala girdi (PR #43 – #65). P2-F8 başlamadı, sahibin ayrıntısını bekliyor. Faz geçişleri ve etiketler sahibe aittir, işaretlenmedi.

Karar sayısı: **33 soru** (aşağıda numaralı). Her sorunun sonundaki "Öneri", cevap verilmezse sürecek varsayılandır.

## Sahip kararı (2026-11-10)

Sahip bu listedeki **bütün önerileri onayladı**. Sonuç:

- **Soru 1–3, 5–16, 18–28, 30, 32, 33:** "Öneri" satırındaki seçenek geçerli; davranış değişmedi. Bölüm 5'teki kararlar ve ADR-0010 `Accepted` yapıldı, DEC-103'ün grafik ifadesi DEC-112'ye göre düzeltildi (#71). Soru 1'deki hukuki teyit ve soru 10'daki hatırlatma başlangıç tarihi sahipte kalır (SMTP hazır olunca).
- **Soru 4:** iptal penceresine gerekçeye kişisel veri yazılmaması uyarısı eklendi (#69).
- **Soru 29:** `e2e` ruleset'e beşinci zorunlu check olarak eklendi (main'deki son çalıştırmaların hepsi yeşil).
- **Soru 31:** şifre en az 12 karakter (DEC-369, #73); kod, testler ve politikayı anan dokümanlar güncellendi. Mevcut şifreler geçerli kalır, kural yeni şifre belirlemede uygulanır.
- **Soru 17 (P2-F8):** sahip önerilen varsayılanlarla ilerlenmesini istedi (2026-11-10). P2-F8 bu varsayılanlarla yapıldı (DEC-370 – DEC-376, **Proposed**, #75); varsayılanların onayı [bölüm 7](#7-p2-f8-aidat-kuralları-onay-bekleyen-varsayılanlar)'de açık.

Aşağıdaki metin karar anındaki hâliyle kayıt olarak bırakıldı.

## 1. Önce karar verilmesi gerekenler

### Veri saklama ve KVKK
1. **Saklama süresi (DEC-360; hukuki onay gerekli).** Ayrılan öğrencinin kişisel verisi için varsayılan saklama süresi 24 ay, okulun seçebileceği aralık 6–120 ay uygun mu? Ödeme kayıtları için 10 yıl (TTK md. 82; VUK 5 yıl) doğru yasal süre mi? Süreler aydınlatma metnine (NFR-PRV-06) de yazılmalı; gerçek veri döneminden (Faz 4) önce bir hukukçuya teyit ettirilmesi önerilir. Öneri: 24 ay, 6–120 ay, ödemeler 10 yıl; hukuki teyit Faz 4'ten önce.
2. **Cinsiyet (DEC-363).** Anonimleştirmede cinsiyet istatistik için tutuluyor; ad, doğum tarihi, iletişim, acil kişi, veliler ve belgeler siliniyor. Cinsiyet de silinsin mi? Öneri: tutulsun.
3. **Veli otomatik silme (DEC-365, DEC-368).** Başka öğrencisi kalmayan veli anonimleşmede tamamen siliniyor; öğrenciden ayrılan ve başka öğrencisi olmayan veli de hemen siliniyor. Davranış değişikliği: ayrılan veli artık telefonla bulunup kardeşe bağlanamaz. Onaylıyor musunuz? Öneri: evet (veri minimizasyonu).
4. **Ödeme iptal gerekçesi (DEC-367).** Gerekçe serbest metin ve kişi adı içerebilir; ödeme kayıtları değişmez olduğu için anonimleştirme onu silmiyor. Anonimleştirmede gerekçe silinsin mi (değişmezlik kuralına istisna), yoksa arayüzde "gerekçeye kişi adı yazmayın" uyarısı mı yeterli? Öneri: uyarı yeterli, kayıt değişmez.
5. **Ödemelerin yasal süre sonu (DEC-367).** Ödemeler 10 yıl sonunda silinsin mi, anonim kalsın mı? Bugün hiç silinmiyor. Öneri: bugünkü gibi kalsın; karar gerçek veri döneminden önce kesinleşsin.
6. **Dead-letter belge silmeleri (DEC-366).** Dead-letter olan belge silmeleri elle yeniden gönderiliyor (alarm ve not var). Otomatik yeniden deneme istenir mi? Öneri: şimdilik elle.
7. **Yetişkin telefon kuralı (DEC-151).** Reşit değilken telefonsuz kaydedilen bir öğrenci 18'ine bastıktan sonra, herhangi bir bilgisi (ör. sadece adı) düzenlenmeden önce kendi telefonunun girilmesi gerekir. Kabul edilebilir mi, yoksa yetişkin telefon kuralı sadece telefon/veli değiştiğinde mi kontrol edilsin? Öneri: bugünkü davranış kalsın.

### Hesap e-postaları ve hatırlatmalar
8. **Geçici şifre (DEC-351).** Hoş geldin e-postası (şifre belirleme bağlantısı) geldiğine göre yöneticiye gösterilen geçici şifre kaldırılsın mı (sadece bağlantı)? Bugün ikisi birlikte çalışıyor; kaldırmak US-01/US-05/US-08'i ve arayüzü değiştirir. Öneri: şimdilik ikisi birlikte.
9. **Hoş geldin bağlantısı ömrü (DEC-351).** Yöneticinin yanlış yazdığı bir e-posta adresi, hoş geldin bağlantısıyla hesabı bağlantı geçerli olduğu sürece o adresin sahibine verir. Ömür 24 saate indirildi; uygun mu, daha kısa mı olsun (ör. 12 sa), yoksa hesabın ilk girişinde e-posta doğrulaması mı istensin? Öneri: 24 sa.
10. **Hatırlatma başlangıç tarihi (DEC-355).** Hatırlatmalar varsayılan kapalı; hangi tarihten itibaren (`Billing:DuesReminders:StartsOn`) açılsın? (Açma adımları "Tek seferlik işlemler"de.) Öneri: SMTP hazır olduktan sonraki ayın 1'i.
11. **Son ödeme günü (DEC-355).** Aidatın son ödeme günü ayın 10'una sabit; okul bazında ayarlanabilir mi olmalı? Öneri: şimdilik sabit 10.
12. **Hatırlatma alıcıları (DEC-356).** Hatırlatmalar bütün e-postalı velilere gidiyor (yoksa yetişkin öğrencinin kendisine, reşit olmayana asla). "Birincil iletişim velisi" seçimi istenir mi? Öneri: şimdilik herkese.

### Ödeme (P2-F1)
13. **Admin paylaşımlı ödeme bağlantısı (DEC-348).** Veli portalı (Faz 3) gelene kadar Okul Admini ödeme bağlantısını paylaşıyor; bu asgari akış yeterli mi? Öneri: evet, Faz 3'e kadar.
14. **Fazla ödeme ve iade (DEC-342, DEC-346).** İade P2-F1 kapsamı dışı; geç gelen başarının yol açtığı fazla ödeme "Fazla ödeme" olarak işaretlenir ve loglanır, iade elle yapılır; online ödeme buradan iptal edilemez. İade akışı ne zaman ve nasıl istenir? Ayrıca peşin ödemeli kaydın erken bitirilmesi (DEC-184; güvenlik listesi, Fikirler 11) için iade veya uyarı istenir mi? Öneri: elle iade bu fazda yeterli, akış Faz 3'te.
    - **Faz 3 notu (2026-11-12, P3-13):** iade akışı yapıldı; ayrıntı [bölüm 10](#10-p3-13-online-ödeme-iadesi-2026-11-12).
15. **iyzico'ya giden ödeyen verisi (DEC-345; KVKK).** iyzico alıcı ve adres alanlarını zorunlu tutuyor; şimdilik sabit sandbox yer tutucuları gidiyor, öğrenci veya veli verisi hiç gitmiyor. Canlıdan önce hangi verinin gideceği kararlaştırılmalı. Öneri: veli portalıyla birlikte karar verilsin, o zamana kadar yer tutucu.
16. **Resmi iyzico paketi yerine `HttpClient` (DEC-345).** Resmi `iyzipay-dotnet` (MIT) eklenmedi; adaptör `HttpClient` ve dokümandaki IYZWSv2 imzasını kullanıyor (tedarik zinciri yüzeyi küçük). Onaylıyor musunuz? Öneri: evet.

### P2-F8
17. **Aidat kuralları ayrıntısı (P2-F8).** Roadmap'te "kardeş indirimi, dönem ortası değişiklik" yazıyor; ayrıntı gerektiği için başlanmadı: indirim oranı ve hangi kardeşe uygulanacağı, kardeş tanımı (aynı veli mi), dönem ortası grup değişikliğinde kıst veya ücret kuralı (bugün kıst yok, DEC-017, DEC-183), geçmiş aylara etkisi. Sahip önerilen varsayılanlarla ilerlenmesini istedi; seçilen varsayılanlar [bölüm 7](#7-p2-f8-aidat-kuralları-onay-bekleyen-varsayılanlar)'de onay bekliyor.

### Arayüz ve belgeler
18. **ADR-0010 ve arayüz teması (DEC-103, DEC-112).** ADR-0010 (Tailwind v4 + Angular CDK + lucide; grafik Apache ECharts) hâlâ **Proposed**. Tutarsızlık: DEC-103 grafikleri "ApexCharts" diye yazıyor, DEC-112 ve ADR-0010 ApexCharts'ı lisans nedeniyle reddedip ECharts seçiyor (kod ECharts kullanıyor). ADR-0010 kabul edilsin ve DEC-103'ün grafik ifadesi DEC-112'ye göre düzeltilsin mi? Öneri: evet.
19. **Production belge deposu ve yerel SeaweedFS (DEC-320).** Production belge deposu ne olacak (ör. Cloudflare R2, Hetzner Object Storage, AWS S3, kendi sunucunda SeaweedFS)? Gerçek veri dönemi için KVKK yurt dışı aktarım koşulu (NFR-PRV-07) seçimi etkiler. Yerelde MinIO yerine SeaweedFS kullanılmasını (MinIO topluluk sürümünün arşivlenmesi, AGPL-3.0) onaylıyor musunuz? Öneri: yerelde SeaweedFS evet; production seçimi Deploy bloğunda, yurt içi veya AB bölgesi tercihli.
20. **Sağlık raporlarına antrenör erişimi (DEC-324).** Sağlık raporlarını yalnız Okul Admini görüyor; antrenör sadece kendi grubundaki öğrencinin fotoğrafını görüyor. Antrenörün (ör. "spora uygundur" bilgisini görmek için) sağlık raporlarına erişmesi gerekir mi? Gerekirse rapor yerine sadece "rapor var / geçerlilik tarihi" gibi bir alan önerilir. Öneri: şimdilik hayır.
21. **Belge sınırları ve geçerlilik takibi (DEC-322).** Sınırlar uygun mu (rapor 5 MB, fotoğraf 2 MB, öğrenci başına 20 rapor)? Raporun geçerlilik tarihi/son kullanım takibi istenir mi? Öneri: sınırlar uygun; takip sonraki faz adayı.
22. **Fotoğraf yönü, görüntü işleme ve virüs taraması (DEC-322).** Fotoğraflardaki EXIF silindiği için telefon fotoğrafları yan görünebilir (yön bilgisi gider). Sunucuda görüntü işleme kütüphanesi (izinli lisanslı, ör. SkiaSharp MIT) eklenip fotoğraf döndürülerek yeniden kodlansın mı? Bu ayrıca virüs taraması (ClamAV, GPL-2.0, ayrı servis; güvenlik listesi, Fikirler 12) ile birlikte değerlendirilebilir. Öneri: sonraki faz, şimdilik yan görünme kabul.

### Arka plan işleri, cache ve CI
23. **Hangfire seçimleri (DEC-330 – DEC-335).** (a) Şema migrator migration'ıyla paketin kendi script'lerinden kurulur, API'nin DDL yetkisi yok (DEC-331); (b) panel erişimi kısa ömürlü (15 dk) çerezle, panel varsayılan salt okunur (DEC-332); (c) outbox varsayılan olarak Hangfire'a geçti, `Outbox:Enabled` yerine `Outbox:Scheduler` (`Worker` eski polling'i seçer) (DEC-333); (d) bitmiş oturumların refresh token'ları her gece silinir (DEC-334). Onaylıyor musunuz? Öneri: evet.
24. **Valkey ve cache tasarımı (DEC-310 – DEC-316).** Redis yerine Valkey (lisans), kişisel veri cache'lenmez, commit sonrası otomatik invalidation, L2 isteğe bağlı, kısa L1 ömürleri. Onaylıyor musunuz? Öneri: evet.
25. **Outbox tasarımı (DEC-300 – DEC-304).** Yeni paket yok; at-least-once teslim, dead-letter, 7 gün saklama. Onaylıyor musunuz? Öneri: evet.
26. **gitleaks CI aracı (DEC-200, DEC-250).** Yeni CI aracı (MIT, SHA-256'lı ikili) ve dar izin listesi onayınızı bekliyor. Öneri: kabul.
27. **GHCR imaj adları (DEC-260).** İmajlar `spor-akademi-v2-{api,migrator,admin}` oldu; eski `spor-akademi-*` paketlerine dokunulmadı. Onaylıyor musunuz? Öneri: evet.
28. **axe-core lisansı (DEC-240).** `@axe-core/playwright` MPL-2.0 (zayıf copyleft), dev bağımlılığı, dağıtılmaz. Kabul edilmezse e2e'deki axe adımları kaldırılır. Öneri: kabul.
29. **`e2e` zorunlu check (P1-36, DEC-240).** Ruleset bugün dört check istiyor (`backend`, `frontend`, `repo-checks`, `images`); `e2e` bilerek eklenmedi. Birkaç yeşil çalıştırmadan sonra ruleset'e eklensin mi? Öneri: evet.
30. **CODEOWNERS ve code-owner incelemesi.** `.github/CODEOWNERS` eklendi (CI, `.gitleaks.toml`, `docker/`, `scripts/`, `src/`, `tests/`, `docs/adr/`, paket dosyaları), ruleset değiştirilmedi. Code-owner incelemesini zorunlu yapmak sahibin kararı; zorunlu olursa hafta sonu otonom merge'leri (DEC-098) sahip onayı olmadan ilerleyemez. Sahip PR'ları kendisi açtığında GitHub kendi onayını code-owner onayı saymaz; ruleset'te bypass ya da ikinci bir inceleyici gerekir. Öneri: şimdilik zorunlu yapma, Faz 4'te yeniden değerlendir.
31. **Şifre uzunluğu (NFR-SEC-04).** Politika 10 karakter; ASVS L1 12 önerir. 12'ye çıkarılsın mı? Öneri: 12. **Onaylandı (2026-11-10): 12 karakter, DEC-369.**

### Toplu onay ve ertelenenler
32. **Proposed kararların toplu kabulü (DEC-099 – DEC-368, ADR-0010).** Bölüm 5'teki tablodaki kararlar (yukarıda ayrıca sorulanlar dahil) toplu `Accepted` yapılsın mı, itiraz ettikleriniz ayrı mı işaretlensin? Öneri: itirazı olmayanlar toplu kabul.
33. **Ertelenen fikirler.** [Güvenlik kontrol listesinin](guvenlik-kontrol-listesi.md) "Fikirler" bölümündeki adaylardan (HTTPS/HSTS, güvenlik başlıkları NFR-SEC-13, MFA, denetim kaydı, kişisel veri envanteri, arama terimi loglaması, yükleme bellek sınırı vb.) hangileri Faz 4'e alınsın? Takip notları: admin imajındaki geçici zlib/musl yükseltmeleri (DEC-104, DEC-202) base imaj düzelince kaldırılacak; dashboard'un 24 aylık yükleme maliyeti (DEC-210) ve duyuru/yoklama arayüzü erişilebilirlik cilaları (PR #43 incelemesi). Öneri: Faz 4 planlamasında ele alınsın.

## 2. Tek seferlik işlemler (sahip yapacak)

- **GHCR paketleri (DEC-260, DEC-089).** `publish` işinin ilk başarılı push'undan sonra her paket (`spor-akademi-v2-api`, `-migrator`, `-admin`) için bir kerelik: Package settings → Change visibility → Public; ve "Manage Actions access" altında bu reponun yazma izni olduğunu kontrol edin. Eski `spor-akademi-*` paketleri eski repoya bağlı görünüyor; dokunulmadı.
- **Aidat hatırlatmalarını açmak (DEC-355).** Varsayılan kapalı. Açmak için `Billing:DuesReminders:Enabled=true` ve bir başlangıç tarihi `Billing:DuesReminders:StartsOn` birlikte gerekir (bu tarihten önce vadesi gelen dönemlere hatırlatma gitmez). SMTP ayarlı olmalı (Deploy bloğuna bakın).
- **iyzico sandbox (DEC-340, DEC-345).** Sandbox hesabı açıp anahtarları ortam değişkeniyle verin: `Payments__Iyzico__ApiKey`, `Payments__Iyzico__SecretKey`, `Payments__Iyzico__CallbackUrl`; iyzico panelinde webhook adresini ve imza ayarını (`X-IYZ-SIGNATURE-V3`) tanımlayın. `.env`'e anahtar eklenmedi; `Payments` bölümü tamamen isteğe bağlı, anahtarsız Production'da online ödeme kapalıdır ve adaptör sadece sandbox adresine bağlanır.
- **Gerçek iyzico sandbox koşusu ve detay yanıtı imzası (DEC-345).** Adaptör sahte HTTP handler'la test edildi, gerçek sandbox'a karşı çalıştırılmadı. Uçtan uca bir sandbox ödemesi deneyin; iyzico detay yanıtındaki `signature` bugün doğrulanmıyor (formül güvenilir biçimde doğrulanamadı), gerçek yanıtla doğrulanıp eklenmeli.
- **Valkey (isteğe bağlı, DEC-316).** Bir kez `bash scripts/setup-env.sh` (sadece eksik `VALKEY_*` anahtarlarını ekler) ve `docker compose --profile cache up -d --wait`. `VALKEY_PASSWORD` olmayan eski `.env` hiçbir şeyi bozmaz.
- **Mailpit (isteğe bağlı, DEC-357).** Bir kez `bash scripts/setup-env.sh` (sadece eksik `MAILPIT_*` port anahtarlarını ekler) ve `docker compose --profile mail up -d --wait`; arayüz `http://127.0.0.1:58025`.
- **Belge deposu (isteğe bağlı, DEC-326).** `.env`'e elle bir şey eklemek gerekmez. Kullanmak için `bash scripts/setup-env.sh` (sadece eksik `STORAGE_*` anahtarlarını ekler) ve `docker compose --profile storage up -d --wait`.
- **Etiketler ve faz geçişleri.** `v0.0.1` (P0-35) ve `v0.1.0` (P1-40) etiketleri ve faz geçişleri sahipte.
- **Öğrenme günlüğü.** Not taslakları `docs/ogrenme-gunlugu.md`'de.

## 3. Deploy bloğuna bırakılanlar

- **ForwardedHeaders / KnownProxies (DEC-344, DEC-353).** API reverse proxy arkasında `X-Forwarded-For`'u işlemiyor; işlenmezse IP başına rate limit'ler (giriş, şifre sıfırlama, ödeme webhook ve callback'leri) bütün istemciler için tek kova olur. `ForwardedHeadersOptions` sadece gerçek proxy adresine güvenecek şekilde ayarlanmalı (proxy IP'si tahmin edilip yapılandırılmadı).
- **nginx `/jobs` yönlendirmesi (DEC-332).** Üretim nginx'i `/jobs`'u yönlendirmiyor (şimdilik sadece yerel dev proxy). Yönlendirilirken, panel oturumları süreç belleğinde olduğu için birden çok API örneğinde yapışkan oturum veya paylaşılan oturum deposu gerekir.
- **SMTP (DEC-350).** SMTP sağlayıcısı, gönderen adresi, SPF/DKIM ve `Email__AppBaseUrl` (Production'da https ve localhost olmayan adres zorunlu; şifresiz SMTP reddedilir).
- **Production belge deposu ve SSE (DEC-320).** Sağlayıcı seçimi (soru 19) ve `Storage:ServerSideEncryption` (varsayılan `true`, SSE-S3/AES256; SeaweedFS ve AWS S3 kabul eder, başlığı reddeden servis için sağlayıcıya göre ayarlanır).
- **CSP `img-src` (güvenlik listesi, Fikirler 12).** CSP gelince fotoğraf küçük resmi doğrudan imzalı URL'den yüklendiği için depo origin'i `img-src`'ye eklenmeli. CSP ve güvenlik başlıkları (NFR-SEC-13) ile HTTPS/HSTS (NFR-SEC-02) de Deploy bloğu veya Faz 4.
- **Production'da Valkey (DEC-310, DEC-316).** Yerelde isteğe bağlı; production'da L2 olarak çalıştırılıp çalıştırılmayacağı (yoksa sadece bellek) ve parolası Deploy bloğunda karara bağlanır.
- **SignalR hub'ı Caddy'de (P3-08, DEC-399, DEC-402).** `/hubs/*` API'ye `reverse_proxy` ile yönlendirilmeli (WebSocket upgrade'i Caddy kendiliğinden taşır; nginx imajları `/hubs`'a `404` döner). Caddy erişim logunda sorgu dizesindeki `access_token` silinmeli (`log { format filter { request>uri query { delete access_token } } }`), çünkü tarayıcı WebSocket'i token'ı orada taşır. Birden çok API instance'ı çalışacaksa Valkey backplane için `ConnectionStrings__Cache` verilmeli; kullanıcı başına bağlantı sınırı instance başınadır (DEC-400).
- **Production yedeği (P4-09, DEC-570 – DEC-577, [geri-yukleme-tatbikati.md](geri-yukleme-tatbikati.md) bölüm 5).** Betikler hazır ve tatbikatı yapıldı. Bağlanması gerekenler: günlük `backup-logical.sh` ve `backup-base.sh` zamanlayıcısı; `BACKUP_POST_HOOK` ile age şifreleme ve sunucu dışına (R2) gönderme; 30 gün saklama; WAL arşivi (`archive_timeout=300`) ve arşivin şifreli olarak en geç 10 dakikada bir sunucu dışına kopyalanması (15 dk RPO); iki yedek rolünün kurulması (`create-backup-role.sql`, parola rotasyonu da bununla), parolalarının gizli anahtar deposuna konması ve `pg_hba.conf`'ta `trust`'sız, role özel satırlar; deploy workflow'unda migration öncesi yedek; aylık production geri yükleme tatbikatı. pgBackRest (MIT) bu betiklerin yerine seçilebilir.
- **Canlı ödeme (DEC-345).** iyzico canlı adresi şu an uygulamayı başlatmıyor; canlı ödeme Deploy bloğu ve sahip onayı ister.

## 4. Paketler ve lisanslar

Bu repoya eklenen her paket ve imaj tek tabloda. Dokümandaki baz listeden gelenler (EF Core, Npgsql, EFCore.NamingConventions, xUnit v3, Shouldly, NSubstitute, Testcontainers, Respawn, FakeTimeProvider, NetArchTest, Coverlet; DEC-023, DEC-061, DEC-079) MIT / Apache-2.0 / BSD lisanslıdır. Ticari lisanslı paket yoktur.

| Paket / imaj | Tür | Neden | Lisans | Alternatifler / not |
| --- | --- | --- | --- | --- |
| `Hangfire.Core`, `Hangfire.NetCore`, `Hangfire.AspNetCore` 1.8.25 | NuGet | P2-F2 arka plan işleri ve iş paneli; doküman Hangfire'ı adıyla istiyor (DEC-330). Hangfire Pro kullanılmıyor | LGPL-3.0 (çoklu lisans; değiştirilmeden, NuGet ile dinamik bağlama) | Quartz.NET (Apache-2.0, panel yok), kendi `BackgroundService` döngüleri |
| `Hangfire.PostgreSql` 1.21.1 (geçişli `Dapper` 2.0.123, `Dapper.AOT` 1.0.48) | NuGet | Hangfire'ın PostgreSQL deposu, `hangfire` şeması (DEC-331) | LGPL-3.0 (Dapper'lar Apache-2.0) | `Hangfire.Pro.Redis` (ticari, yasak), Redis |
| `Newtonsoft.Json` 13.0.4 (merkezi geçişli sabitleme) | NuGet | `Hangfire.Core`'un istediği 11.0.1 GHSA-5crp-9r3c-p9vr açığını taşıyor | MIT | — |
| `Microsoft.Extensions.Caching.Hybrid` 10.11.0 | NuGet | P2-F7: L1 + L2 cache, etiketle invalidation, stampede koruması (DEC-310) | MIT | `IMemoryCache` + `IDistributedCache` elle, FusionCache (MIT) |
| `Microsoft.Extensions.Caching.StackExchangeRedis` 10.0.14 | NuGet | HybridCache L2'si için Redis protokolüyle `IDistributedCache` (Valkey ile çalışır) | MIT | Kendi `IDistributedCache` uygulaması |
| `StackExchange.Redis` 2.13.17 (+ `Pipelines.Sockets.Unofficial`, `System.IO.Hashing`) | NuGet | Redis/Valkey istemcisi; doğrudan referans `AbortOnConnectFail`/`BacklogPolicy` için. 3.x değil (üstteki paket 2.x'e karşı derlenmiş) | MIT | NRedisStack (MIT), Valkey GLIDE (Apache-2.0, .NET henüz olgun değil) |
| `MailKit` 4.18.2 (geçişli `MimeKit` 4.18.2, `BouncyCastle.Cryptography` 2.7.0, `System.Security.Cryptography.Pkcs`, `System.Formats.Asn1` 10.0.13) | NuGet | P2-F4 SMTP ile e-posta (DEC-350); sadece `Infrastructure.Notifications`'ta | MIT (geçişliler de MIT) | `System.Net.Mail.SmtpClient`, sağlayıcı SDK'ları, FluentEmail |
| `AWSSDK.S3` 4.0.104.8 (→ `AWSSDK.Core` 4.0.102.14) | NuGet | P2-F6 belge deposu istemcisi; `IDocumentStorage` arkasında (DEC-320) | Apache-2.0 | Minio .NET SDK (Apache-2.0), FluentStorage (MIT), elle SigV4 |
| `@playwright/test` 1.64.1 (+ `playwright-core` 1.64.1 `overrides`) | npm (dev) | P1-36 uçtan uca testler, NFR-CMP-01 (Chromium/Firefox/WebKit) (DEC-240) | Apache-2.0 | Cypress (WebKit yok), WebdriverIO |
| `@axe-core/playwright` 4.14.0 (→ `axe-core` 4.14.0) | npm (dev) | NFR-USA-02: e2e'de otomatik axe kontrolü; dağıtılmaz (DEC-240) | MPL-2.0 (zayıf copyleft) | Pa11y, Lighthouse CI; reddedilirse axe adımları kaldırılır |
| Apache ECharts + ngx-echarts | npm | Yönetici paneli grafikleri (DEC-112) | Apache-2.0 / MIT | ApexCharts (çift lisanslı, reddedildi) |
| iyzico için paket yok | — | Resmi `iyzipay-dotnet` (MIT) eklenmedi; `HttpClient` kullanılıyor (DEC-345) | — | — |
| `chrislusf/seaweedfs:4.51` (compose `storage` servisi ve Testcontainers) | imaj | P2-F6 yerel/CI S3 uyumlu belge deposu (DEC-320); production deposu Deploy bloğunda | Apache-2.0 | Digest ile sabit; yayın 2026-10-25 |
| `valkey/valkey:9.1.3-alpine` | imaj | P2-F7 L2 cache sunucusu: yerel compose ve Testcontainers (DEC-310, DEC-316). Redis ≥ 7.4 izinli lisanslı değil (RSAL/SSPL/AGPL) | BSD-3-Clause | Tag + digest |
| `axllent/mailpit:v1.32.0` | imaj | P2-F4 yerel e-posta yakalayıcı: `mail` profili (isteğe bağlı) ve Testcontainers SMTP testi (DEC-357); hiçbir şeyi dışarı iletmez | MIT | Tag + digest |
| gitleaks `v8.30.1` | CI aracı | NFR-SEC-09: repo geçmişinde gizli bilgi taraması, `repo-checks` işinde (DEC-200) | MIT | Resmi sürüm ikilisi + SHA-256 (`ci.yml`) |
| `e2e` CI işi (Playwright tarayıcıları `npx playwright install --with-deps`) | CI işi | P1-36: kritik akışlar gerçek API + PostgreSQL'e karşı, beş proje (DEC-240) | Apache-2.0 | Tarayıcılar Playwright sürümüyle sabit; action'lar SHA'lı |

## 5. Önerilen (Proposed) kararlar

[karar-gunlugu-v2.md](karar-gunlugu-v2.md)'deki bütün `Proposed` kararlar (143 DEC) ve ADR-0014 – ADR-0017, alanlara göre; ADR-0010 sahip onayıyla (2026-11-10) `Accepted` oldu. Özetler günlükteki ilk cümleden kısaltılmıştır; tam metin ve gerekçe günlüktedir. DEC-097 ve DEC-098 zaten `Accepted`.

### ADR

| ID | Özet |
| --- | --- |
| ADR-0010 | **Accepted (2026-11-10).** Admin arayüzü UI kütüphanesi: Tailwind CSS v4 + Angular CDK + lucide, grafikler Apache ECharts ([adr/0010-ui-kutuphanesi.md](adr/0010-ui-kutuphanesi.md)). |
| ADR-0014 | **Proposed.** Gerçek verinin barındırma konumu (Türkiye / AB); karar sahipte ([adr/0014-veri-konumu.md](adr/0014-veri-konumu.md)). |
| ADR-0015 | **Proposed.** Altyapı kodu OpenTofu + `azurerm` ([adr/0015-altyapi-kodu-araci.md](adr/0015-altyapi-kodu-araci.md)). |
| ADR-0016 | **Proposed.** Entegrasyon event'leri için RabbitMQ ([adr/0016-entegrasyon-event-leri-rabbitmq.md](adr/0016-entegrasyon-event-leri-rabbitmq.md)). |
| ADR-0017 | **Proposed.** Bildirim tüketicileri ayrı worker'da ([adr/0017-bildirim-worker.md](adr/0017-bildirim-worker.md)). |

#### Altyapı, CI ve imajlar

| ID | Özet |
| --- | --- |
| DEC-099 | Docker Compose proje adı `spor-akademi-v2` (eski projenin `spor-akademi_postgres-data` volume'u ile çakışmasın diye). |
| DEC-100 | Uygulama rolünün migration geçmiş tablosuna erişimi, `public` şemasında `USAGE` yetkisi kaldırılarak engellenir (init script `REVOKE ALL ON SCHEMA public FROM PUBLIC`). |
| DEC-101 | Trivy `v0.76.1` (doküman sürümü); `v0.76.2` 2026-11-05'te çıktığı için 7 günlük cooldown'a takılıyor. |
| DEC-102 | `IDE0005` (gereksiz using) build'de hata olarak zorlanmıyor: `GenerateDocumentationFile` gerektiriyor; bunun yerine CI'daki `dotnet format --verify-no-changes`… |
| DEC-104 | Admin imajında geçici `apk upgrade --no-cache zlib` (CVE-2026-85091, HIGH). |
| DEC-200 | CI `repo-checks` işinde gitleaks ile gizli bilgi taraması: MIT lisanslı gitleaks `v8.30.1` (2026-03-21; 7 günlük bekleme süresini geçmiş) resmi sürüm ikilisi SHA-256 ile… |
| DEC-201 | Log gizliliği testi için Serilog yapılandırmasına `ReadFrom.Services` eklendi: DI'a `ILogEventSink` olarak kaydedilen sink'ler de tüm olayları alır (production'da… |
| DEC-202 | Admin imajında geçici `musl`/`musl-utils` >= 1.2.6-r3 yükseltmesi (CVE-2026-107891, HIGH); DEC-104 ile aynı kural: sabit sürüm bulunamazsa build hata verir, base imaj… |
| DEC-250 | gitleaks izin listesi (DEC-200'ü daraltır): yol glob'u (`^tests/`, `*.spec.ts`) ve repo genelinde geçerli değer kalıpları kaldırıldı. |
| DEC-260 | GHCR imaj adları `spor-akademi-v2-{api,migrator,admin}` olarak değişti. `publish` işi ilk günden beri `denied: permission_denied: write_package` ile kırılıyordu; en… |

#### Platform, kimlik ve çok kiracılık

| ID | Özet |
| --- | --- |
| DEC-105 | `User` global tenant filter'a tabi değildir (Platform Admin'in okulu yok; giriş e-postayla okullar arası arama gerektirir). |
| DEC-106 | Domain event işleyici arayüzünün adı `IDomainEventConsumer<T>`: CA1711 `EventHandler` sonekini yasaklıyor ve analyzer kapatılmıyor. |
| DEC-107 | JWT süre doğrulaması `TimeProvider` üzerinden yapılır (`LifetimeValidator`); böylece 15 dk / 7 gün / 30 gün kuralları testte saat ilerletilerek doğrulanır. |
| DEC-108 | Tenant yazma koruması: token'da okul varsa sadece o okulun satırları eklenir/değişir/silinir, bir satırın tenant'ı asla değişmez; ihlal `TenantIsolationException` (500,… |
| DEC-109 | Çerçevenin ürettiği çıplak yanıtlar da kodlu ProblemDetails döner. |
| DEC-110 | Token tutarlılık kuralı: `PlatformAdmin` token'ında `tenant_id` olmaz, diğer rollerde geçerli bir `tenant_id` zorunludur; aksi halde kimlik doğrulama başarısız (401). |
| DEC-111 | 1 MB gövde sınırı Kestrel ayarına ek olarak `Content-Length` kontrol eden bir middleware ile de uygulanır (sunucudan bağımsız ve test edilebilir). |
| DEC-113 | `IKeepChangesOnFailure` ile işaretli command'lar, beklenen bir hata döndürseler de transaction'ı commit eder (`IUnitOfWork.ExecuteInTransactionAsync(...,… |
| DEC-114 | Reuse detection sadece rotate edilmiş (`ReplacedByTokenId` dolu) bir token tekrar gönderilince tetiklenir ve kullanıcının tüm token'larını iptal eder. |
| DEC-115 | Kullanıcı sayımını önlemek için bilinmeyen e-posta, yanlış şifre ve biçimsiz e-posta aynı `Auth.InvalidCredentials`'ı alır; bilinmeyen e-postada sahte bir hash… |
| DEC-116 | Access token'ı imzalayan `JwtAccessTokenIssuer`, `JwtOptions` ve bearer doğrulamasıyla birlikte `Api/Authentication`'dadır (imza ve doğrulama tek yerde; Infrastructure'a… |
| DEC-117 | Yeni hata kodu eklenmedi: `X-Requested-With` eksikse `400 Validation.Failed` + `errors["X-Requested-With"] = ["Field.Required"]`; giriş rate limit'i `429` ProblemDetails… |
| DEC-118 | Admin şifre sıfırlama: Okul Admini sadece kendi okulunun antrenörlerini (`POST /coaches/{id}/reset-password`), Platform Admin sadece rotadaki okulun Okul Adminlerini… |
| DEC-119 | `identity.users.tenant_id`, `tenancy.schools.id`'ye `RESTRICT` FK ile bağlıdır (şemalar arası FK). `identity.refresh_tokens` kendi `xmin` concurrency token'ına sahiptir:… |
| DEC-120 | Yeni hata kodu `Auth.PasswordUnchanged` (Validation, alan `newPassword`): yeni şifre mevcut şifreyle aynıysa şifre değiştirme reddedilir. |
| DEC-121 | Güvenlik incelemesi sonrası: şifre değiştirmede yanlış mevcut şifre, girişteki 15 dk'da 5 deneme kilidine sayılır (`ChangePasswordCommand` da `IKeepChangesOnFailure`);… |
| DEC-122 | Okul oluşturma (US-01): Tenancy önce slug'ı kontrol edip okulu ekler, sonra `IIdentityModule.CreateSchoolAdminAsync` ile aynı transaction'da ilk Okul Adminini açar;… |
| DEC-123 | İlk Platform Admin seed'i uygulama açılışında çalışan bir hosted service'tir: Platform Admin yoksa ve `PlatformAdmin:Email` + `PlatformAdmin:InitialPassword` verilmişse,… |
| DEC-124 | Antrenörler (US-08): e-posta sadece oluştururken verilir (giriş kimliğidir), `PUT` ad ve telefonu `version` ile günceller; boş telefon "telefon yok" demektir. |
| DEC-125 | Groups için okuma sözleşmesi `ICoachDirectory` (`FindAsync`, `GetManyAsync`), Infrastructure'da `CoachDirectory` olarak uygulanır: User tenant filtresine tabi… |
| DEC-126 | Pasif bir kullanıcının profili düzenlenemez: `PUT /coaches/{id}` pasif antrenör için `422 User.AlreadyInactive` döner (yeni kod eklenmedi; "bu kullanıcı zaten pasif"… |
| DEC-130 | `Facility.NameTaken` (409) hata koduna eklendi: tesis adları da okul bazında büyük-küçük harf duyarsız benzersiz (US-07, branşla aynı kural). |
| DEC-131 | Branş ve tesis silme kontrolü Groups modülünün `IGroupUsage` sözleşmesi üzerinden yapılır; Groups (P1-18) gelene kadar yer tutucu "kullanımda değil" der. |
| DEC-132 | Command'lar sadece id döner; endpoint ardından query ile güncel DTO'yu (yeni `version` dahil) okur. |
| DEC-133 | Benzersizlik ihlalleri (23505) kısıt adına göre beklenen hataya eşlenir (`School.SlugTaken`, `Sport.NameTaken`, `Facility.NameTaken`, `User.EmailTaken`): handler… |
| DEC-134 | Sürümlü güncellemeler her zaman `xmin` koşullu UPDATE çalıştırır (değişiklik olmasa bile); eksik `version` 400 `Field.Required`. |

#### Arayüz

| ID | Özet |
| --- | --- |
| DEC-103 | Admin arayüzü teması sahibin başka projesindeki görsel dilden (slate nötrler, kart/tablo/sidebar kalıpları) uyarlanır, ana renk mavi; grafikler ApexCharts. |
| DEC-112 | Grafik kütüphanesi Apache ECharts + ngx-echarts (Apache-2.0/MIT). |

#### Gruplar ve program

| ID | Özet |
| --- | --- |
| DEC-140 | Grubun program saatleri ayrı tablo yerine `groups.groups.schedule_slots` jsonb sütununda, EF Core 10 complex collection olarak tutulur (`ScheduleSlot` ve `TimeRange`… |
| DEC-141 | Yeni hata kodu `Group.NameTaken` (409): grup adları okul bazında, Türkçe kurallarıyla büyük-küçük harf duyarsız benzersiz (branş ve tesisle aynı kural,… |
| DEC-142 | Grup oluştururken ve düzenlerken antrenör isteğe bağlıdır (`coachId` null olabilir; okulun henüz antrenörü olmayabilir, pasif antrenörün grupları zaten boş kalır). |
| DEC-143 | Antrenör çakışması (`Schedule.CoachUnavailable`, `groupName`) program değiştirilirken ve grubun antrenörü veya tesisi değiştirilirken kontrol edilir; tesis uyarısı… |
| DEC-144 | Arşivleme tarihi `archivedOn` olarak saklanır: okulun saat dilimindeki bugün (`ITenancyModule.TodayAsync`), `GroupArchived` event'iyle aktif kayıtlar bu tarihle sonlanır… |
| DEC-145 | `GET /groups/{id}/sessions` `from` ve `to` zorunlu, iki uç dahil, en fazla 62 gün (aşarsa `400`, `errors.to`). `/groups/{id}/sessions`, `/me/groups` ve `/me/sessions`… |
| DEC-146 | DEC-133'ün devamı: gruplardan branş ve tesise giden bileşik FK'ler `RESTRICT`; silmede oluşan ihlal (PostgreSQL `23001`, ve `23503`) sadece silinen satır o türdense… |
| DEC-147 | `UserDeactivated` işleyicisi (Groups) antrenörün gruplarındaki `CoachId`'yi boşaltır; tenant filtresine dayanır, yani pasifleştirmeyi yapan Okul Admininin isteğinde… |
| DEC-148 | Antrenör müsaitlik kontrolü antrenör başına serileştirilir: program değişikliği (grubun antrenörü varsa) ve antrenör değiştiren düzenleme, çakışma kontrolünden önce unit… |

#### Öğrenciler ve kayıt

| ID | Özet |
| --- | --- |
| DEC-150 | Öğrenci araması `students.search_key` sütununda (`TextNormalization.SearchKey("ad soyad")`: küçük harf, Türkçe harfler ASCII'ye katlanmış) alt dize eşleşmesiyle yapılır;… |
| DEC-151 | Reşitlik: yaş (ay, gün) karşılaştırmasıyla hesaplanır; 18. doğum günü yetişkin sayılır; 29 Şubat doğumlular artık yıl olmayan yıllarda 1 Mart'ta reşit olur. "Bugün"… |
| DEC-152 | Veli bağlantısı girdisi ya `guardianId` (okulun mevcut velisi) ya `newGuardian` (yeni veli bilgisi) taşır, ikisi birden/hiçbiri `Field.Invalid`… |
| DEC-153 | Yeni hata kodu eklenmedi. `Student.EmergencyContactRequired` (Validation) diğer alan kodları gibi `400 Validation.Failed` içinde `errors.emergencyContact` altında döner… |
| DEC-154 | `GET /guardians?phone=` sayfa biçiminde 0 veya 1 öğe döner (telefon okulda benzersiz; bulunamaması hata değil, API §1.6 liste biçimi); `phone` zorunlu ve geçerli olmalı. |
| DEC-155 | Students, Groups'un eklediği Enrollments sözleşmelerini kullanır (`Application/Enrollments/Contracts/EnrollmentContracts.cs`): tek `IEnrollmentEnder` hem grubun… |
| DEC-156 | `PUT /students/{id}/guardians` da `version` ister (API §1.7); sürümlü güncelleme öğrenci satırını her zaman günceller, böylece sadece veli bağlantısı değişse de… |
| DEC-157 | Aynı yeni veli telefonuyla eşzamanlı iki kayıt (veya veli değiştirme) ikisi de telefonu bulamayıp veliyi eklemeye çalışabilir; ikincisi `ix_guardians_tenant_id_phone`… |
| DEC-158 | `POST /students/{id}/leave` ve `/reactivate` `version` almaz (diğer aksiyon endpoint'leri gibi). |
| DEC-160 | Kayıt tarihleri: başlangıç isteğe bağlı (varsayılan okulun bugünü), bitiş zorunlu; ikisi de bugünden sonra olamaz ve 2000–2100 yılları arasında olmalı (aksi halde `400… |
| DEC-161 | `EnrollmentPolicy` kuralları şu sırayla uygulanır: öğrenci aktif değil, grup arşivli, zaten kayıtlı, doğum yılı aralık dışı (`year`/`from`/`to`), grup dolu, program… |
| DEC-162 | ADR-0005 uygulaması: `IEnrollmentLocks` ham SQL `SELECT id ... FOR UPDATE` çalıştırır, okul koşulu SQL'de açıkça yazılır (§5.4), her zaman önce öğrenci sonra grup;… |
| DEC-163 | Antrenör roster'ı (`GET /groups/{id}/roster`, US-14) sadece `firstName`, `lastName`, `birthYear`, `emergencyContactPhone` döner; öğrenci ID'si de yoktur. |
| DEC-164 | Oluşturma yanıtının `Location` hedefi için `GET /enrollments/{id}` (SA) eklendi (Ek D §2.8). `GET /groups/{id}/enrollments` sayfalıdır (en yeni başlangıç önce,… |
| DEC-165 | `Student.InvalidLeaveDate` (422): ayrılma tarihi öğrencinin herhangi bir aktif kaydının başlangıcından önceyse `StudentLeft` işleyicisindeki `IEnrollmentEnder` hatayı… |
| DEC-166 | Kilitlenme (deadlock) önlemi: toplu kayıt bitirme (grup arşivi, öğrencinin ayrılması) kayıtları ID sırasıyla günceller; yine de PostgreSQL bir deadlock'u (`40P01`)… |

#### Yoklama

| ID | Özet |
| --- | --- |
| DEC-170 | Yoklamada "o tarihte kayıtlı": `StartDate <= tarih <= EndDate` (bitiş günü dahil), bir istisnayla: öğrenci bitiş gününde başka bir kayda (başka grup veya aynı grubun… |
| DEC-171 | Antrenman anahtarı `YYYY-MM-DDTHH:mm` (yıl 2000–2100); bozuk anahtar rota parçası olduğu için alan hatası değil, doğrudan `400 Attendance.InvalidSessionKey`. |
| DEC-172 | `PUT .../attendance` gövdesi `{ records: [{ studentId, status }] }` (en fazla 1000): sadece listelenen öğrencilerin durumu yazılır, diğerleri korunur; durum silinemez. |
| DEC-173 | Aynı antrenmanın eşzamanlı kaydı: yoklama kaydı, antrenmanı okumadan önce `(grup, tarih, başlangıç)` için transaction kapsamlı bir PostgreSQL advisory lock alır… |
| DEC-174 | Geçmiş (US-21). |
| DEC-175 | Yoklama listesi satırı (`SessionStudentDto`) sadece `studentId`, `firstName`, `lastName`, `status` taşır (DEC-163'ün devamı, NFR-PRV-02); bir contract testi alan… |

#### Aidat ve duyuru

| ID | Özet |
| --- | --- |
| DEC-180 | Grup aidatları, program saatlerinden (DEC-140, jsonb) farklı olarak ayrı `groups.group_fees` tablosunda, `Group` aggregate'ının alt entity'si (`GroupFee`) olarak tutulur. |
| DEC-181 | Para API'de her yerde `MoneyDto` (`{ "amount": "1250.00", "currency": "TRY" }`, iki ondalıklı metin, DEC-066) olarak taşınır; girdi en fazla iki ondalık, nokta ayraçlı,… |
| DEC-182 | Ödeme: istekte öğrenci verilmez, kayıttan türetilir; `StudentId` ve `GroupId` (kaydın grubu hiç değişmez) raporlama ve filtre için denormalize tutulur, bileşik FK'lerle… |
| DEC-183 | Borçlar (US-24): `DueCalculator` kaydın en az bir gün aktif olduğu her ay için, okulun içinde bulunulan ayına kadar, o ayın aidatının tamamını borç sayar (kıst yok,… |
| DEC-184 | Billing yarışları: ödeme kaydı kaydın satırını `FOR NO KEY UPDATE` ile kilitler (`IEnrollmentDirectory.FindLockedAsync`), böylece eşzamanlı kayıt bitirme ödeme commit… |
| DEC-185 | Ödemenin denormalize öğrenci ve grubu, `(tenant_id, enrollment_id, student_id, group_id)` → `enrollments (tenant_id, id, student_id, group_id)` bileşik FK'siyle kayda… |
| DEC-186 | `billing.payments` üzerinde `trg_payments_guard` trigger'ı (migration'da `migrationBuilder.Sql`): hangi rolle bağlanılırsa bağlanılsın `DELETE` ve… |
| DEC-190 | Duyuru (US-25): Ek B'deki `CreatedBy`/`CreatedAt` domain'de `AuthorId`/`PublishedAt` adıyla tutulur, çünkü her tabloda aynı adlı gölge denetim sütunları vardır… |
| DEC-191 | Duyuru erişimi: yayınlama Okul Admini, grup var ve arşivlenmemiş olmalı (`404 Group.NotFound`, `422 Group.Archived`). `GET /groups/{id}/announcements` Okul Admini her… |
| DEC-192 | Duyuru başlık/metin uzunlukları, domain'in sakladığı biçimle aynı normalleştirmeden sonra doğrulanır (`Announcement.CleanTitle` boşlukları sadeleştirir, `CleanBody`… |

#### Dashboard, demo verisi ve testler

| ID | Özet |
| --- | --- |
| DEC-210 | Okul Admini ana sayfası `GET /dashboard` (P3-F4'ün öne alınmış MVP sürümü, Ek D §2.12) tek istekte döner; okulun büyüklüğünden bağımsız sabit sayıda sorgu (bugün 11),… |
| DEC-211 | Dashboard para alanları: "bu ay tahsil edilen" ve aylık serideki `collected` ödeme tarihine göredir (`paidOn` ayı, sadece `Recorded`; nakit esası), `due` ise o dönemin… |
| DEC-212 | Dashboard oranları 0–1 arası, 4 ondalık; bölünecek bir şey yoksa `null`. |
| DEC-220 | Demo verisi (P1-38) ayrı bir konsol projesi `src/SporAkademi.DemoSeed` ile yüklenir (`bash scripts/seed-demo.sh`), API'ye `seed-demo` komutu eklenmez: demo kodu API… |
| DEC-230 | Tenant izolasyon paketi (P1-35, NFR-SEC-08): `CrossTenantEndpointTests` uç noktaları elle seçmez, çalışan API'nin `EndpointDataSource`'undan okur ve B okulunu A okulunun… |
| DEC-240 | Uçtan uca testler (P1-36): Playwright (`@playwright/test` 1.64.1, Apache-2.0, yayın 2026-10-14; `playwright`/`playwright-core` 1.64.1 aynı gün) ve axe… |

#### P2-F3 Outbox

| ID | Özet |
| --- | --- |
| DEC-300 | Transactional outbox (P2-F3): dışarı çıkan yan etkiler (e-posta, webhook, ...) `outbox.messages` tablosuna iş değişikliğiyle aynı transaction'da yazılır ve commit'ten… |
| DEC-301 | Outbox serileştirmesi ve tip kaydı: System.Text.Json (web varsayılanları, camelCase, enum'lar adıyla, eksik constructor parametresi ve null'a izin verilmeyen alan hata). |
| DEC-302 | Outbox işleyicisi: `OutboxProcessor.ProcessBatchAsync` bir transaction'da `next_attempt_at <= şimdi` olan bekleyen mesajlardan bir parti (varsayılan 20) `ORDER BY… |
| DEC-303 | Outbox saklama ve gözlemlenebilirlik: işlenmiş mesajlar `Outbox:Retention` (7 gün) sonra silinir, temizlik `Outbox:CleanupInterval` (1 sa) aralıkla worker'da çalışır;… |
| DEC-304 | İlk outbox kullanımı: `StudentLeft` domain event'i `PublishStudentLeft` tüketicisiyle `students.student-left.v1` (`StudentId`, `LeftOn`) mesajına dönüşür;… |

#### P2-F7 Cache

| ID | Özet |
| --- | --- |
| DEC-310 | Cache (P2-F7): `HybridCache` (L1 süreç içi bellek + L2 dağıtık cache). |
| DEC-311 | Cache'lenenler: okulun branş ve tesis listeleri (`GET /sports`, `GET /facilities`; sayfa ve `includeArchived` başına), okulun saat dilimi (`ITenancyModule`; neredeyse… |
| DEC-312 | Tenant güvenliği: cache'e sadece `ITenantCache` üzerinden ve sadece `TenantCacheKey.For(okul, alan, ...)` ile oluşturulan anahtarla erişilir. |
| DEC-313 | Invalidation otomatik ve commit'ten sonradır: `CacheInvalidationInterceptor` (EF Core `ISaveChangesInterceptor` + `IDbTransactionInterceptor`) her kayıtta change… |
| DEC-314 | Ömürler (L2 / L1): okul ayarları 30 dk / 10 dk, branş ve tesis listeleri 30 dk / 1 dk, dashboard 1 dk / 30 sn. |
| DEC-315 | L2 isteğe bağlıdır ve isteği hiçbir zaman düşürmez: `ConnectionStrings:Cache` yoksa (testler, yerel çalıştırma, CI smoke) sadece L1 kullanılır. |
| DEC-316 | Yerel Valkey isteğe bağlıdır: compose'da `cache` profilindeki `valkey` servisi (`docker compose --profile cache up -d --wait`); düz `docker compose up`, `up postgres`,… |

#### P2-F6 Belgeler

| ID | Özet |
| --- | --- |
| DEC-320 | Belge deposu (P2-F6): dokümandaki MinIO yerine yerel geliştirme ve testlerde SeaweedFS (`chrislusf/seaweedfs:4.51`, yayın 2026-10-25, digest ile sabit, Apache-2.0; `weed… |
| DEC-321 | Yükleme akışı: dosya API üzerinden `multipart/form-data` ile gelir (önceden imzalı PUT ile doğrudan depoya değil). |
| DEC-322 | Tür ve boyut kuralları: Sağlık raporu PDF/JPEG/PNG, en fazla 5 MB, öğrenci başına en fazla 20 (`Document.LimitReached`, 422; yüklemeden önce hızlı bir sayım, ardından… |
| DEC-323 | İndirme: yetki kontrolünden sonra 5 dakikalık imzalı GET bağlantısı (`Storage:DownloadLinkLifetime`, 1 sn – 15 dk). |
| DEC-324 | Erişim: Okul Admini kendi okulunun öğrencilerinin belgelerini yükler, listeler, açar ve siler. |
| DEC-325 | Silme kalıcıdır (hard delete). |
| DEC-326 | Depo isteğe bağlıdır. |

#### P2-F2 Hangfire ve iş paneli

| ID | Özet |
| --- | --- |
| DEC-330 | Arka plan işleri (P2-F2) Hangfire ile: `Hangfire.Core`, `Hangfire.NetCore`, `Hangfire.AspNetCore` 1.8.25 (LGPL-3.0, yayın 2026-08-28) ve `Hangfire.PostgreSql` 1.21.1… |
| DEC-331 | Hangfire şeması migrator rolüyle oluşturulur, API'nin DDL yetkisi gerekmez: `AddHangfireSchema` migration'ı Hangfire.PostgreSql'in paket içindeki kendi kurulum… |
| DEC-332 | İş paneli (Hangfire Dashboard, `/jobs`) bütün okulların işlerini gösterdiği için sadece aktif Platform Admin açabilir. |
| DEC-333 | Tekrarlayan işler (hepsi UTC): `outbox-process` (`Jobs:OutboxCron`, varsayılan 10 sn'de bir `*/10 * * * * *`; dolu olmayan bir parti gelene kadar, en çok… |
| DEC-334 | Okul verisine dokunan iş sadece `TenantJobRunner.ForEachSchoolAsync` ile çalışır: okullar açıkça listelenir (aktif/askıda hepsi, ID sırasıyla) ve iş her okul için yeni… |
| DEC-335 | `/health/ready`'ye `jobs` kontrolü: bu süreç sunucu çalıştırıyorsa ve kendi sunucusunun (süreç başına benzersiz `ServerName`) heartbeat'i yoksa veya… |

#### P2-F1 Online ödeme

| ID | Özet |
| --- | --- |
| DEC-340 | Online aidat ödemesi (P2-F1) bir sağlayıcı soyutlamasıyla: `IPaymentProvider` (hosted checkout aç, sağlayıcıya durumu sor, webhook imzasını doğrula). |
| DEC-341 | Idempotency: `POST /online-payments` `Idempotency-Key` başlığı ister (8–100 karakter, `[A-Za-z0-9._:-]`; yoksa veya bozuksa `400`). |
| DEC-342 | Ödeme durum makinesi ve çift alacaklandırmanın önlenmesi: `OnlinePayment` (`billing.online_payments`) `Created → Pending → Succeeded / Failed / Expired`. |
| DEC-343 | Webhook'lar (`POST /api/v1/payment-webhooks`): önce `X-IYZ-SIGNATURE-V3` doğrulanır (iyzico'nun hosted checkout formülü `hex(HMACSHA256(secretKey, secretKey +… |
| DEC-344 | Anonim sağlayıcı uç noktaları ve tenant çözümü: `POST /payment-webhooks`, `POST /payment-callbacks` (tarayıcının hosted checkout'tan form `POST` ile dönüşü) ve `POST… |
| DEC-345 | iyzico adaptörü: resmi `iyzipay-dotnet` paketi (MIT lisanslı) yerine düz `HttpClient` (`IHttpClientFactory`, paylaşılan ASP.NET Core çerçevesinden; yeni paket yok):… |
| DEC-346 | Online ödemeler `POST /payments/{id}/cancel` ile iptal edilemez (`422 Payment.OnlineNotCancellable`; para gerçekten çekildi, iptal borcu ikinci bir tahsilata açardı) ve… |
| DEC-347 | Fake sağlayıcı: token ve sağlayıcı ödeme ID'si denemenin ID'sinden türetilir, durum bellekte tutulur (API yeniden başlarsa kaybolur), webhook'ları iyzico'nun hosted… |
| DEC-348 | Veli portalı (Faz 3) yokken asgari akış: Okul Admini "Ödenmemiş borçlar"da bir borç için Online ödeme başlatır (her tıklama yeni bir `Idempotency-Key`), uygulama onu… |
| DEC-349 | API ve hata kodları (Ek D §2.10, Ek E): `GET /online-payments`, `POST /online-payments`, `GET /online-payments/{id}` (SA); anonim `POST /payment-webhooks`, `POST… |

#### P2-F4 E-posta

| ID | Özet |
| --- | --- |
| DEC-350 | E-posta gönderimi (P2-F4): `IEmailSender` soyutlaması (Application) sadece outbox handler'larından, iş değişikliği commit edildikten sonra çağrılır; istek içinde e-posta… |
| DEC-351 | Hoş geldin e-postası: yeni bir hesap (`User.Create`) `UserCreated` domain event'ini çıkarır, `PublishAccountOpened` aynı transaction'da `identity.account-opened.v1`… |
| DEC-352 | Şifre belirleme bağlantısı (sıfırlama ve hoş geldin): 256 bit rastgele, base64url token; sadece SHA-256 hash'i `identity.password_tokens`'ta (benzersiz hash index'i,… |
| DEC-353 | `POST /api/v1/auth/password-reset/request` (`email`, anonim): biçimi uygun her istek `202 Accepted` ve boş gövde döner; hesabın var olup olmadığını, pasif olduğunu,… |
| DEC-354 | Admin arayüzü: `/forgot-password` ("Şifremi unuttum"; sadece çıkış yapmış kullanıcı, giriş sayfasında bağlantısı var) her durumda aynı onay metnini gösterir;… |
| DEC-355 | Aidat hatırlatmaları: günlük Hangfire işi `billing-dues-reminders` (`Jobs:DuesReminderCron`, varsayılan `0 6 * * *` UTC = 09:00 İstanbul),… |
| DEC-356 | Hatırlatmanın alıcısı: dokümanda velinin e-postası var (Ek B 4.7 `Guardian.Email?`) ama "aidat iletişim kişisi" yok. |
| DEC-357 | Yerel e-posta yakalayıcı Mailpit (`axllent/mailpit:v1.32.0`, digest sabit, MIT, yayın 2026-10-22): compose'da `mail` profilinde ve isteğe bağlı (`docker compose… |
| DEC-358 | Gizlilik (NFR-PRV-03): outbox mesajları sadece ID taşır (`UserId`, `ReminderId`, `RecipientId`); adres, ad ve bağlantı handler çalışırken okunur ve hiçbir yerde… |

#### P2-F5 Anonimleştirme

| ID | Özet |
| --- | --- |
| DEC-360 | Varsayılan saklama süresi (P2-F5): ayrılan öğrencinin kişisel verisi ayrılma tarihinden 24 ay sonra anonimleştirilir; ödeme kayıtları 10 yıl saklanır (TTK md. 82 ticari… |
| DEC-361 | Okul Admini sadece kişisel veri süresini değiştirir: `GET/PUT /api/v1/settings/data-retention` (xmin versiyonlu; rotada ve gövdede okul ID'si yok, her zaman kendi okulu). |
| DEC-362 | Anonimleştirme işi: Hangfire tekrarlayan işi `students-anonymization`, her gün 02:00 UTC (05:00 İstanbul, `Jobs:StudentAnonymizationCron`), `TenantJobRunner` ile okul… |
| DEC-363 | Neler silinir: ad `Anonim`, soyad `Öğrenci #` + ID'nin son 8 hex hanesi (UUIDv7'nin rastgele kısmı, zaman damgası değil), arama anahtarı yeniden hesaplanır; doğum… |
| DEC-364 | Her çalışma kaydedilir: `students.anonymization_runs` (okul, başlama zamanı, süre ms, kesim tarihi, uygulanan ay, anonimleştirilen ve ertelenen sayısı,… |
| DEC-365 | Veliler ve kullanıcılar: anonimleşen öğrencinin veli bağlantıları silinir; veli başka hiçbir öğrenciye bağlı değilse veli kaydı (ad, telefon, e-posta, adres) tamamen… |
| DEC-366 | Belgeler (P2-F6 ile): anonimleşen öğrencinin bütün belgeleri (sağlık raporları, fotoğraf) aynı transaction'da metadata olarak silinir ve her biri için mevcut… |
| DEC-367 | Ödemeler ve aidatlar: ödeme ve kayıt satırları silinmez, değişmez (tutar, dönem, ödeme tarihi, yöntem, durum kalır); kişisel veriyle bağ öğrencinin anonimleşmesiyle… |
| DEC-368 | Öğrencisi kalmayan veli silinir (KVKK veri minimizasyonu): `ReplaceGuardians` bir veliyi öğrenciden ayırınca `StudentGuardiansUnlinked` domain event'i yayınlanır; o veli… |

#### P2-F8 Aidat kuralları (2026-11-10)

| ID | Özet |
| --- | --- |
| DEC-370 | Aidat kuralları grup aidatı gibi sürümlüdür: dönem başına tek sürüm, geçmiş dönem reddedilir, sürüm yoksa hesap bugünküyle aynı; `GET/POST /api/v1/settings/billing-rules`. |
| DEC-371 | Kardeş = ortak veliye (geçişli) bağlı öğrenciler; o ayki toplam aidata göre sıralanır, en yüksek aidatlı tam öder, 2. kardeş %p2, 3. ve sonrası %p3; kuruşa yuvarlama. |
| DEC-372 | Grup değişikliğinde tek aidat: ay içinde biten kaydın ardından aynı ay (bitiş gününde veya sonra) başlayan kayıt o ay ücretlendirilmez; çakışan kayıtlar ikisi de öder; kıst yok. |
| DEC-373 | Tek hesap servisi (`DueCharges`): borç listesi, dashboard, online ödeme, elle ödeme ve hatırlatmalar aynı tutarı görür; borç satırı `listFee` ve `discount` taşır. |
| DEC-374 | Kardeşlik bugünkü veli bağlantılarından hesaplanır (geçmiş yok); kapanmış ayın borcu hiçbir yönde değişmez, yalnızca açık aylar (bu ay ve sonrası) güncel bağlantıları izler. |
| DEC-375 | Ay kapanışı: günlük `billing-close-periods` işi kural sürümü olan geçmiş ayların borçlarını `billing.charge_snapshots`'a dondurur, ayı `billing.closed_periods`'a yazar; tablolar değiştirilemez. Kapanmış aya geç eklenen kardeş dondurulmuşlardan sonra sıralanır; kapanmayan ay `/health/ready`'de `billing-close` uyarısı verir. |
| DEC-376 | Form gelecek ayı önerir, bu ay seçilirse onay ister; başlamamış sürüm `DELETE /api/v1/settings/billing-rules/{effectiveFrom}` ile geri alınır, başlamış sürüm `422 BillingRules.AlreadyStarted`. |

#### Oturum dayanıklılığı (2026-11-12)

| ID | Özet |
| --- | --- |
| DEC-446 | Refresh token tekrarında 30 sn tolerans: rotasyondan sonraki 30 sn içinde ve halef hiç kullanılmamışken eski token aynı ailede yeni token alır, hiçbir şey iptal edilmez; pencere dışında ya da halef kullanılmışsa bütün oturumlar kapanır (DEC-405'teki "sunucu penceresi yok" kararını değiştirir). |
| DEC-447 | Admin açılışı yalnız `401`/`403`'te oturumsuz açılır; ağ, `409`, `5xx` hatasında 500 ms sonra bir kez yeniden dener (`429` denemez); 5 sn bekleme refresh isteğini iptal etmez, geç başarı (giriş başlamadıysa) giriş sayfasından `returnUrl`'e götürür; o arada başlayan giriş eski geri yüklemenin sonucunu düşürür ve çağrının bitmesini (en çok 15 sn) bekler. 15 sn sonrası kalan risk istemcide kapatıldı: refresh token'ının `sub`'ı oturumdaki kullanıcıyla uyuşmazsa oturum biter (`/login?expired=1`); interceptor dönemi istek gönderilirken yakalar, eski dönemin `401`'i yeni girişi bitirmez. |

## 6. Sapmalar / bilgilendirme

- **`docker image inspect` (P2-F6).** P2-F6 sırasında bir agent, herkese açık SeaweedFS imajı üzerinde bir kez `docker image inspect` çalıştırdı (sadece metadata; belirtilen kurala aykırıydı). Tekrarlanmadı.
- **gitleaks bütün dalları tarar.** Tarama tüm git geçmişini ve bütün dalları kapsadığı için sentetik test şifreleri izin listesine dar biçimde alındı: her `[[allowlists]]` girdisi tek bir sentetik değeri sadece onu tutan dosyalarda kabul eder (`condition = "AND"`, `targetRules = ["generic-api-key"]`, sabit `^…$` kalıpları; DEC-250). Yeni bir sentetik değer kendi girdisiyle eklenir; gerçek sızıntı listeye eklenmez.
- **gitleaks CI çıktısı.** CI'daki gitleaks artık `--verbose` ile `--redact` birlikte çalışır: bulgunun kuralı, dosyası ve satırı görünür, sır değeri maskelenir.
- **Otonom merge (DEC-098).** PR #43 – #65, dört zorunlu check yeşil ve bağımsız agent incelemesiyle agent tarafından squash merge edildi; inceleme özetleri PR yorumlarındadır.
- **iyzico gerçek sandbox'ta çalıştırılmadı.** Anahtar olmadığı için yalnızca sahte HTTP handler'la test edildi (bkz. "Tek seferlik işlemler").
- **CI `backend` süre sınırı 15 → 25 dakika (P2-F8 PR'ı, 2026-11-10).** Entegrasyon paketi (~740 test, her biri ayrı API host'u, sıralı) hosted runner'larda 8–13,5 dakika sürüyor; restore ve build'le birlikte 15 dakika sınırı `main`'de bile (6a47840, paket geçmişken) ve P2-F8 dalında iki kez işi iptal etti. Asıl çözüm paketi hızlandırmak (paylaşılan host veya paralel koleksiyonlar); fikir olarak açık.
- **Roadmap ve CHANGELOG.** Faz geçişi kapıları ve etiketler işaretlenmedi; Faz 2 `v0.2.0` etiketi sahipte.

## 7. P2-F8 aidat kuralları: onay bekleyen varsayılanlar

Soru 17'ye cevap olarak sahip "önerilen varsayılanlarla ilerle" dedi (2026-11-10). Aşağıdakiler kodda böyle çalışıyor; her biri için **onayla** veya **değiştir**. Ayrıntı: DEC-370 – DEC-376.

1. **İndirim oranları.** Kurallar okul bazında ve bir aydan itibaren tanımlanıyor; formdaki varsayılan **2. kardeş %10, 3. ve sonraki kardeşler %15**. Okul 0–100 arası istediği oranı girebilir (0 = kapalı). Bu varsayılanlar uygun mu?
2. **Kim tam öder (sıralama).** O ay en yüksek toplam aidatlı kardeş tam öder; eşitlikte en erken kayıt başlangıcı, sonra öğrenci ID'si. İndirim, sıralamadaki kardeşin o ayki **bütün** aidatlarına uygulanır; ücretsiz gruptaki kardeş sıra almaz. Kardeş = en az bir ortak veli (geçişli). "En pahalı çocuk tam öder" kuralı uygun mu, yoksa ör. en büyük/ilk kaydolan çocuk mu tam ödesin?
3. **Grup değişikliği.** Ay içinde grup değiştiren öğrencinin o ayı yalnızca eski grubun aidatıyla ücretlendiriliyor (yeni grup ertesi aydan; kıst yok, DEC-017). İki gruba aynı anda kayıtlı öğrenci ikisini de öder. Okul bu kuralı kapatabilir (o zaman iki kayıt da o ayı öder). Uygun mu, yoksa ay yeni grubun (veya yüksek olanın) aidatıyla mı ücretlendirilsin?
4. **Geçmiş aylar ve bağlantı geçmişi.** Kardeşlik bugünkü veli bağlantılarından hesaplanıyor (bağlantı geçmişi yok). Bunun yerine kural sürümü olan her geçmiş ay, bittikten sonraki gece kapanıyor ve borçları donduruluyor (DEC-375): **kapanmış bir ayın borcu hiçbir yönde değişmez**; veli ayrılsa veya silinse, öğrenci anonimleşse ya da sonradan yeni kardeş bağlansa da ödenmiş ay yeniden borçlanmaz, gecikme e-postası gitmez, fazla ödeme oluşmaz. Değişebilen yalnızca **açık aylardır** (içinde bulunulan ay ve sonrası): bağlantı değişirse bu ayın borcu güncel bağlantılara göre yeniden hesaplanır. Bu ayrım uygun mu, yoksa bağlantı geçmişi (geçerlilik tarihli veli bağlantısı) da istenir mi?
5. **Bu ay için kural ve geri alma (DEC-376).** Form gelecek ayı öneriyor; bu ay seçilirse bu ayın açık borçlarının hemen değişeceği söylenip onay isteniyor. Başlamamış (gelecek ay) bir sürüm geri alınabiliyor, başlamış sürüm alınamıyor (hata bir sonraki ay için yeni sürümle düzeltilir). Uygun mu?

## 8. Faz 2 sürüm hazırlığı (2026-11-11)

1. **e2e ortamı (DEC-241).** Online ödemenin uçtan uca testi için e2e API'si `Production` yerine `Staging` ortamında, açıkça `Payments__Provider=Fake` ile çalışıyor (Fake Production'da hiç seçilemez). Kodda iki ortam arasında e2e'yi etkileyen başka fark yok; Production yapılandırma kuralları entegrasyon testlerinde kalıyor. Öneri: onayla. Alternatif: Production'da kalıp online ödeme e2e'sini ayrı bir Staging API'siyle çalıştırmak (ikinci sunucu ve porta değer bulunmadı).

## 9. Faz 2 geçişi ve açık soruların cevabı (2026-11-11)

Sahip **Faz 2 geçişini onayladı** (2026-11-11). Bölüm 7 ve 8'deki açık soruları spor okulu yöneticisi, antrenör ve yazılımcı gözüyle agent'ın cevaplamasını istedi. Cevaplar aşağıda; ilgili kararlar `Accepted` yapıldı. `v0.2.0` etiketi ve hukuki teyitler sahipte kalır.

**Bölüm 7 (P2-F8):**

1. **İndirim oranları: onay (%10 / %15).**
   - *Yönetici:* Türkiye'deki futbol ve basketbol okullarında kardeş indirimi çoğunlukla %10–%20 arasındadır. %10 / %15 kasayı zorlamaz, veliye de anlamlı gelir.
   - Oran okul bazında değiştirilebiliyor. Kampanya dönemleri yeni bir sürümle karşılanır.
2. **En yüksek aidatlı kardeş tam öder: onay.**
   - *Yönetici:* İndirimin ucuz gruba düşmesi okulun gelirini korur, yaygın uygulama da budur. Alternatif olan "en büyük çocuk tam öder" kuralında, büyük çocuk ucuz bir gruptaysa indirim pahalı gruptaki kardeşe uygulanır ve okul gereksiz gelir kaybeder.
   - *Yazılımcı:* Sıralama deterministik; eşitlikte en erken kayıt, sonra öğrenci kimliği belirliyor. Veli itiraz ederse borç satırındaki "Kardeş indirimi %10" ipucu neyin neden uygulandığını gösteriyor.
3. **Grup değişikliğinde o ay eski grubun aidatı: onay.**
   - *Antrenör:* Ay ortasında üst gruba alınan çocuk çoğunlukla gelişim nedeniyle terfi eder. Veliye o ay ek fark çıkarmak yanlış mesaj verir.
   - *Yönetici:* Kıst hesabı (DEC-017) tahsilatı karmaşıklaştırır. Ertesi ay yeni grubun aidatı başlar. Kuralı uygun bulmayan okul onu kural sürümünde kapatabilir.
   - İki gruba aynı anda kayıtlı öğrencinin ikisini de ödemesi doğru, çünkü iki ayrı hizmet alıyor.
4. **Kapanmış ay değişmez, bağlantı geçmişi tutulmaz: onay.**
   - *Yönetici:* Muhasebe açısından kapanmış ay kapanmıştır. Sonradan bağlanan kardeş için geriye dönük indirim ya da borç doğmaması veliyle tartışmayı önler.
   - *Yazılımcı:* Geçerlilik tarihli veli bağlantısı veri modelini ve bütün sorguları ağırlaştırır. Ay kapanışı aynı güvenceyi daha basit sağlıyor. İhtiyaç doğarsa Faz 4 adayıdır.
5. **Bu ay için onaylı kural, başlamış sürümün geri alınamaması: onay.**
   - *Yönetici:* Ay ortasında geriye dönük fiyat değişikliği velide güven kaybı yaratır. Onay penceresi yanlışlıkla yapılmasını önlüyor; hata bir sonraki ayın sürümüyle düzeltilir.

**Bölüm 8:**

1. **e2e ortamı Staging + Fake (DEC-241): onay.**
   - *Yazılımcı:* Fake sağlayıcı Production'da yapılandırma doğrulamasıyla engelli ve bu entegrasyon testleriyle kanıtlı. E2e'nin dayandığı başka hiçbir davranış ortama bağlı değil (bağımsız inceleme, PR #78).
   - İkinci bir API sunucusu e2e süresini ve karmaşıklığını artırırdı, karşılığında bir kazanç sağlamazdı.

**Faz 3 için not:** soru 13'teki "Admin paylaşımlı ödeme bağlantısı", veli portalı (P3-F2) geldiğinde velinin kendi ödemesiyle tamamlanır. Admin bağlantısı, e-postası olmayan veliler için kalır.

## 10. P3-13 online ödeme iadesi (2026-11-12)

Soru 14'ün Faz 3 adımı. Sahip kararları agent'a bıraktı (futbol okulu yöneticisi ve para işleyen yazılımcı gözüyle); kararlar DEC-416 – DEC-425, `Accepted (agent, sahip yetkisiyle 2026-11-12)`. Sahibin bakması iyi olacak noktalar:

1. **Yalnız tam iade, yalnız online ödeme (DEC-416).** Kısmi iade yok; nakit ve havale elle iade edilip kaydı iptal edilir.
   - *Yönetici:* veliler iadeyi ay bazında ister; fazla ödeme de bir denemenin tamamıdır.
2. **İade edilen ödeme borçtan düşer (DEC-420).** Kayıt o ay hâlâ aktifse borç yeniden açılır. Fazla ödemenin iadesinde borç ödenmiş kalır. Erken bitirilmiş peşin ödemede borç oluşmaz.
3. **Kapanmış ayın ödemesi de iade edilebilir (DEC-421).** Donmuş borç değişmez, borç yeniden açık görünür. Yasaklamak okulu sistem dışı iadeye iterdi.
4. **Erken bitirmede uyarı, otomatik iade yok (DEC-422).** Kayıt bitirme penceresi peşin ödenmiş ayları listeler; iade kararı okulda kalır.
5. **Açık konu (DEC-418, DEC-424):** iyzico iadesi gerçek sandbox'ta denenmedi (anahtar yok). Sonucu kaybolan iade artık ödeme detayıyla kurtarılıyor: iyzico'nun her reddi kontrol ediliyor, kesin değilse iade "İnceleme gerekli" olarak bekliyor ve yönetici "Sağlayıcıda kontrol et" ile sonuçlandırıyor. iyzico iade uç noktası, ret kodları ve raporlama API'sinin alanları gerçek sandbox denemesinde DEC-345'teki imza konusuyla birlikte doğrulanmalı.

## 11. Faz 4 (2026-11-13)

### P4-01 Güvenlik başlıkları ve tam CSP (DEC-500 – DEC-502)

1. **Admin'de stil için `'unsafe-inline'` (DEC-502).** Veli uygulamasında satır içi stil tamamen kapalı; admin'de Angular CDK diyalogları ve ECharts araç ipuçları satır içi stil kullandığı için açık. Script tarafı iki uygulamada da yalnız kendi origin'inden.
   - *Yazılımcı:* nonce, nginx'in her yanıtta `index.html`'i yeniden yazmasını ve önbelleği kapatmasını gerektirirdi; stil enjeksiyonu tek başına kod çalıştırmaz. Onay ya da "nonce'a geçelim" kararı.
2. **HSTS: 1 yıl, alt alan adları ve preload yok (DEC-501).** Alan adları Deploy bloğunda kesinleşince `includeSubDomains` yeniden değerlendirilir. Admin ve veli imajları HSTS'yi kendileri gönderir; API bilinen proxy'nin `X-Forwarded-Proto`'suyla gönderir (DEC-507).
3. **Depo origin'i (DEC-502).** Admin imajı `STORAGE_PUBLIC_ORIGIN` ister (ör. `https://dosya.alanadi`); boşsa fotoğraf küçük resimleri görünmez. Deploy'da `Storage:PublicUrl`'ün origin'iyle aynı verilmeli.

### P4-02 API rate limiting (DEC-503 – DEC-507)

1. **Varsayılan limitler (DEC-504):** kullanıcı başına dakikada 300 istek, okul başına dakikada 300 yazma, token'sız istekler için IP başına dakikada 120. `RateLimiting` bölümünden değişir.
   - *Yönetici:* en yoğun ekranlarda bile bir kişi dakikada 100 isteği zor geçer; sınır yalnız betikleri ve ele geçirilmiş hesabı yavaşlatır.
2. **Sınırlar instance başına, Valkey'de değil (DEC-506).** İki instance'la etkili sınır iki katına kadar çıkabilir. Kalıcı olarak birden fazla instance çalıştırıldığında giriş ve okul yazma sınırları Valkey'e taşınır. Onay ya da "şimdi taşıyalım" kararı.
3. **Proxy arkasında IP (DEC-507, Deploy bloğunda zorunlu).** API `X-Forwarded-For`'a yalnız `ForwardedHeaders:KnownProxies`'teki adresten güvenir. Caddy'nin adresi yazılmazsa bütün anonim trafik proxy'nin tek kovasına düşer ve dakikada 120 istekle herkes kilitlenir; Production açılışında uyarı loglanır.

### P4-04 Row Level Security (DEC-520 – DEC-528)

1. **Platform bayrağı kullanıcı ve outbox tablolarını okulsuz işe tamamen açar (DEC-521).** Giriş, refresh ve Platform Admin, kullanıcıları e-postayla okullar arasında bulmak zorunda (DEC-105). Bu yüzden `identity.users` okulsuz kapsamda bütün okulları gösterir; okula bağlı kapsamda yalnız kendi okulunu. Daha dar bir seçenek, kimlik akışlarının tamamını `SECURITY DEFINER` fonksiyonlarına taşımaktı.
   - *Yönetici:* bir okul kullanıcısı artık veritabanı düzeyinde de başka okulun kullanıcılarını göremez. Girişte bir değişiklik yok.
   - *Yazılımcı:* kimlik akışlarını fonksiyonlara taşımak giriş, refresh, şifre bağlantıları ve Platform Admin uçlarını yeniden yazmak demekti. Platform bayrağı okul tablolarını açmıyor ve okulsuz okul kullanıcısına hiç verilmiyor. Öneri: böyle kalsın.
2. **Migrator da RLS'ye tabi, kimsede `BYPASSRLS` yok (DEC-522, DEC-528).** Migration'lar bakım anahtarını kendiliğinden açar, veri migration'ları bütün satırları görür.
   - *Yazılımcı:* yedek (`pg_dump`) DEC-571'deki ayrı, salt okunur `spor_akademi_backup_dump` rolüyle (`BYPASSRLS` + `pg_read_all_data`, varsayılan `row_security=off`) alınır; P4-09 tatbikatı bunu kanıtlıyor. `--enable-row-security` yolu seçilmedi: bakım ayarı unutulduğunda hata vermeden satırsız yedek üretiyor (tatbikatta denendi) ve yazma yetkili sahip rolünün parolasını yedek sunucusuna koyuyor.
3. **Bağlantı açılışı başına bir ek gidiş-dönüş (DEC-524).** Ayar her bağlantı açılışında yazılıyor. Politika ifadesi index kullanıyor (testli).
   - *Yazılımcı:* maliyet küçük ama ölçülmedi. Öneri: k6 maddesinde (NFR-PRF-01/02) ölçülsün, gerekirse ayar komutla birleştirilsin.
4. **Tehdit modeli (DEC-525).** RLS uygulama hatalarına karşı ikinci katmandır. Uygulama rolüyle keyfi SQL çalıştırabilen biri okul ayarını da değiştirebilir. Öneri: kabul; proje dokümanı 5.4 ve Ek C'ye sahip onayından sonra işlensin.
5. **Anonim kimlik uçları RLS'de token'dan bağımsız olarak platform kapsamında çalışır (DEC-526).** Giriş, refresh, şifre bağlantıları ve ödeme sağlayıcısı uçları `UsesPlatformData()` ile işaretli.
   - *Yazılımcı:* yeni bir anonim uç okullar arası arama yapacaksa bu işareti almalıdır; işaret yalnız RLS oturumunu etkiler. Öneri: kabul.

### P4-05 Kişisel veri audit log'u (DEC-530 – DEC-537)

1. **Saklama süresi 2 yıl, veritabanında sabit (DEC-536).** Süre `audit.purge_expired` fonksiyonunun içinde; uygulama rolü kesim tarihini seçemez ve tabloda `DELETE` yetkisi yoktur. Süreyi değiştirmek bir migration ister.
   - *Yönetici:* bir şikâyet veya ihlal iki yıl geriye doğru incelenebilir; okulların varsayılan veri saklama süresiyle (24 ay) aynı ufuk.
   - *Yazılımcı:* ele geçirilmiş bir uygulama kendi izini silemez. Onay ya da farklı süre.
2. **Hangi okumalar kaydediliyor (DEC-532).** Öğrenci ayrıntısı, öğrenci listesi/araması (sorgu başına bir satır), veli telefon araması, belge listesi ve belge açma, fotoğraf (antrenör dahil), antrenör listesi/ayrıntısı ve veri dışa aktarma. Veli uygulaması ve antrenörün yoklama/kadro ekranları kaydedilmiyor.
   - *Yönetici:* "bu öğrencinin verisine kim baktı" sorusu Ayarlar > Erişim kayıtları ekranından cevaplanır. Antrenör ekranlarının da kaydı istenirse tek satırlık bir ekleme.
   - *Yazılımcı:* audit satırı yazılamazsa okuma 500 ile biter (kapalı başarısızlık). Onay ya da "açık başarısızlık" (veri gösterilir, hata loglanır) tercihi.
3. **Kapsam dışı (DEC-531).** Ödeme, yoklama ve kayıt satırlarının değişiklikleri audit'e girmez (kendi `recorded_by`/iptal/iade izleri var); kullanıcının giriş sayaçları da girmez. Öneri: kabul.
4. **RLS'de platform tablosu (DEC-535).** E-posta bağlantısıyla şifre belirleme ve Platform Admin'in okula yönetici açması okulsuz kapsamda çalıştığı için audit tablosu platform tablosu gibi korunur (okulsuz kapsam bütün okullara yazabilir ve okuyabilir). Okula bağlı kapsam yalnız kendi okulunu görür. Öneri: kabul.

### P4-06 KVKK ilgili kişi başvuruları (DEC-538 – DEC-548)

1. **Belgeler zip değil, kısa ömürlü imzalı bağlantıyla (DEC-539).** Dışa aktarılan JSON belgelerin bağlantılarını taşır; bağlantılar `Storage:DownloadLinkLifetime` sonunda (varsayılan 5 dakika, en çok 15) geçersizdir.
   - *Yönetici:* belgeleri dışa aktarmadan hemen sonra indirmek gerekir; gerekirse dışa aktarma tekrarlanır (her biri audit'e yazılır).
   - *Yazılımcı:* zip, büyük dosyaları API'den geçirir; gerekirse akışlı zip sonra eklenir. Onay ya da "zip isteriz".
2. **Aktif öğrenci silinince bugün ayrılır (DEC-542).** Önce ayrıl, sonra sil diye iki adım istenmedi; onay penceresi bu etkiyi yazar. İleri tarihli kayıt varsa işlem yapılmaz (`422`). Öneri: kabul.
3. **Başvuruyu okul yürütür (DEC-545).** Veli uygulamasında self servis dışa aktarma veya silme yok; veli okula başvurur, okul yöneticisi kimliği doğrulayıp işlemi yapar. Öneri: kabul; self servis istenirse ayrı madde.
4. **Aydınlatma metni taslağı (DEC-543).** `docs/aydinlatma-metni.md` şablon; hukuki teyit ve okul başına doldurma sahipte. Uygulamalardaki `/aydinlatma-metni.html` kopyası metinle birlikte güncellenmeli.
5. **Veri konumu: ADR-0014 (DEC-544, karar sahipte).** Öneri Türkiye'de barındırma (veritabanı, belgeler, yedekler). AB seçilirse standart sözleşme ve 5 iş günü içinde Kurul'a bildirim gerekir. Deploy bloğundan önce karar.
6. **Para hareketi sürerken silme yok (DEC-546).** Bitmemiş online ödeme veya iade varken silme `Student.OpenPaymentActivity` ile reddedilir; yönetici sonucu bekler (mutabakat işi açık denemeleri süre sonunda kapatır). Öneri: kabul.
7. **Aydınlatma metni tek kaynaktan (DEC-543).** HTML sayfaları md'den betikle üretilir, CI farkı yakalar. Metin artık ödeme iptal/iade açıklamalarının serbest metin olduğunu ve silinmediğini yazıyor (DEC-367); hukuki teyitte bu cümleye bakılmalı.

### P4-07 OpenTelemetry ve hata takibi (DEC-550 – DEC-557)

Kararlar `Proposed (agent, 2026-11-13)`. Sahibin bakması gerekenler:

1. **Yerel yığın Jaeger + Prometheus + Perses, `grafana/otel-lgtm` değil (DEC-554).**
   - *Yazılımcı:* LGTM tek konteyner ve daha tanıdık bir arayüz sunardı. Ama Grafana, Loki ve Tempo AGPL-3.0; repo AGPL'yi yerelde de kullanmıyor (DEC-320). Seçilen üç imaj Apache-2.0. Uygulama yalnız OTLP konuştuğu için backend değişirse kod değişmez.
   - *Yönetici:* production'daki gözlem servisi (yönetilen bir OTLP servisi ya da kendi kurulumu) ve maliyeti Deploy bloğunda seçilir.
2. **Alarm eşikleri (DEC-555).** 5xx > %2 (5 dk), p95 > 500 ms (10 dk), dead-letter > 0, dakikada 30'dan fazla başarısız giriş vb.
   - *Yönetici:* eşikler küçük bir okul trafiğine göre seçildi; gece tek bir hata kimseyi uyandırmaz (trafik koşulu var). Bildirim kanalı ve kimin haber alacağı Deploy bloğunda belirlenir.
   - *Yazılımcı:* p95 eşiği P4-08'in yük testi ölçümünden sonra route bazında sıkılaştırılabilir.
3. **Sentry yalnız sunucu tarafında, DSN olmadan kapalı (DEC-556, DEC-557).**
   - *Yönetici:* Sentry'ye giden olayda kişisel veri yok: exception mesajı, istek gövdesi, header, cookie, query ve kullanıcı gönderilmez. SaaS seçilirse AB veri bölgesi ve KVKK yurt dışı aktarım koşulu Deploy bloğunda değerlendirilir.
   - *Yazılımcı:* tarayıcı tarafı (Angular/React) eklenmedi. URL'deki token'lar ve session replay KVKK açısından ayrı karar ister; öneri DEC-557'de.
4. **Metriklerde okul (tenant) etiketi yok (DEC-552).**
   - *Yönetici:* "hangi okulda hata var" sorusu metrikten değil, trace ve loglardan cevaplanır; loglarda tenant ID zaten var.
   - *Yazılımcı:* okul sayısı arttıkça seri sayısı artmaz. Metrik deposu okul bazında veri tutmaz.
5. **Dead-letter'ı yeniden kuyruğa alma aracı yok.** Alarm geliyor, ama şimdilik müdahale SQL ile yapılıyor (`docs/gozlemlenebilirlik.md`). Faz 4 içinde küçük bir Platform Admin uç noktası adayı.

**Yeni paketler ve imajlar:**

| Paket / imaj | Tür | Neden | Lisans | Not |
| --- | --- | --- | --- | --- |
| `OpenTelemetry.Extensions.Hosting` 1.20.1 (→ `OpenTelemetry`, `OpenTelemetry.Api`, `OpenTelemetry.Api.ProviderBuilderExtensions`) | NuGet | Trace ve metrik SDK'sı (DEC-550) | Apache-2.0 | 1.21.0 cooldown'da (2026-11-11) |
| `OpenTelemetry.Exporter.OpenTelemetryProtocol` 1.20.1 | NuGet | OTLP exporter | Apache-2.0 | — |
| `OpenTelemetry.Instrumentation.AspNetCore` 1.20.2, `OpenTelemetry.Instrumentation.Http` 1.20.2 | NuGet | Gelen istek ve HttpClient span'leri | Apache-2.0 | EF Core ve Hangfire instrumentation beta olduğu için eklenmedi |
| `OpenTelemetry.Exporter.InMemory` 1.20.1 | NuGet (test) | Telemetri testleri | Apache-2.0 | — |
| `Sentry.AspNetCore` 6.12.1 (→ `Sentry`, `Sentry.Extensions.Logging`) | NuGet | Sunucu tarafı hata takibi (DEC-556) | MIT | 6.13.0 ve 7.0.0 cooldown'da |
| `jaegertracing/jaeger:2.23.0` | imaj | `observability` profili: OTLP alıcısı, trace arayüzü (DEC-554) | Apache-2.0 | Tag + digest |
| `prom/prometheus:v3.16.0` | imaj | `observability` profili: metrikler ve alarm kuralları | Apache-2.0 | Tag + digest |
| `persesdev/perses:v0.55.1` | imaj | `observability` profili: dashboard'lar | Apache-2.0 | Tag + digest |
### P4-09 Yedekten geri yükleme tatbikatı (DEC-570 – DEC-577)

1. **Dump rolünde `BYPASSRLS` (DEC-571, DEC-522'ye istisna).** RLS'li şemada migrator ile alınan yedek ya hata veriyor ya da bakım anahtarı unutulursa sessizce satırsız çıkıyor. Bu yüzden iki ayrı yedek rolü kuruldu: yalnız okuyabilen dump rolü (`BYPASSRLS`, `pg_read_all_data`) ve yalnız replication yapabilen taban yedek rolü (`REPLICATION`).
   - *Yönetici:* yedek her okulun bütün verisini içerir. Yedek parolası sızarsa okunabilir, ama hiçbir şey değiştirilemez.
   - *Yazılımcı:* alternatif, migrator'ı `app.maintenance=on` ile kullanmaktı. Bu, yazma yetkili şema sahibinin parolasını yedek sunucusuna koyar ve tek bir ayar unutulursa boş yedek üretir. Öneri: ayrı rol kalsın.
2. **RPO ayarı (DEC-573); NFR-REL-04 tasarlandı, Deploy'da tamamlanır.** `archive_timeout=300`, arşivde en fazla 5 dakikalık boşluk bırakır. 15 dakikalık hedef, arşivin sunucu dışına en geç 10 dakikada bir kopyalanmasına bağlı (Deploy bloğu).
3. **Tatbikat takvimi (DEC-576, DEC-577).** CI'da her hafta, zorunlu olmayan `restore-drill` workflow'u çalışıyor. Faz geçişlerinde elle tatbikat yapılıyor; Deploy'dan sonra ayda bir production yedeğiyle (sahip). Karar: workflow ruleset'e eklensin mi? Öneri: hayır; haftalık kırmızı sonuç incelenir, PR'ları bekletmez.
4. **Ölçüm (DEC-577, sentetik veri, tek makine; production süresi değil).** 393 MB'lık RLS'li veritabanı felaketten sonra tam yedekle 19,6 sn'de, PITR ile 19,5 sn'de geri geldi ve kaynakla birebir eşleşti. RTO'yu insan ve altyapı adımları belirliyor; runbook bütçesi yaklaşık 2–2,5 saat, hedef 4 saat.
5. **Not:** P4-04 (#135) bu PR açıldığında main'de değildi. Tatbikat, #135 yerelde birleştirilerek RLS'li şemada da çalıştırıldı (#135'in güncel hâlinde 27 tabloda `FORCE`, 54 politika korunuyor). #135 merge edildikten sonra CI'daki `restore-drill` aynı şemada tekrar çalışacak.

### P4-08 Yük testi ve performans bütçesi (DEC-560 – DEC-569)

1. **Bütçe tutuyor (`docs/performans.md`).** 300 eşzamanlı kullanıcı, 14 okul, 5 845 öğrenci: okuma p95 12,9 ms (hedef 300), yazma p95 72,5 ms (hedef 500), hata %0. İki API örneğiyle de aynı.
   - *Yönetici:* yerel makinede, sentetik veriyle ölçüldü. Production donanımı ve ağı farklı olacak, ama pay çok geniş.
   - *Yazılımcı:* kapasite sınırını bulan stres testi yapılmadı; Deploy sunucusunda yapılması önerilir.
2. **k6 AGPL-3.0, yalnız ayrı konteyner olarak (DEC-560).** Uygulamaya bağlanmıyor ve dağıtılmıyor; repoda yalnız bizim senaryolarımız var. Karar: bu kullanım kabul mü?
   - *Yönetici:* lisans yükümlülüğü değiştirilmiş k6'yı başkalarına sunmaya bağlı; biz yalnız aracı çalıştırıyoruz.
   - *Yazılımcı:* alternatif Gatling (Apache-2.0, JVM). Gerekirse senaryolar taşınabilir; eşikler ve karışım `docs/performans.md`'de.
3. **Rate limit'ler yalnız yük testi ortamında yükseltiliyor (DEC-561).** Giriş ve veli API'si limitleri artık yapılandırılabilir; varsayılanlar production değerleri (10 ve 60).
4. **SignalR birden çok örnekte hub yakınlığı ister (DEC-565).** Deploy'da birden çok API örneği çalıştırılırsa Caddy'de `/hubs/*` için `lb_policy cookie` zorunlu. Round robin'de canlı bildirim bağlantılarının hepsi kuruluşta başarısız oldu.
   - *Yazılımcı:* alternatif, istemcilerde `skipNegotiation` + yalnız WebSocket. Long polling yedeği kaybolur, öneri proxy yakınlığı.
5. **RLS'nin bedeli ölçüldü, değişiklik yok (DEC-567).** İstek başına ~1 ms; en büyük kalem bağlantı açılışı başına `set_config`. Üç optimizasyon değerlendirildi, biri güvenlik nedeniyle reddedildi. Karar: veritabanı ayrı sunucuya taşınınca yeniden ölçülsün.
6. **Rate limit'te bulunan hata düzeltildi (DEC-569).** Aynı istemci adresinin iki yazımı (IPv4-mapped) ve IPv6 adres değiştirme, giriş sınırını aşmaya izin veriyordu. Bu yalnız iki örnek testinde göründü.
7. **CI'da elle tetiklenen `load-smoke` workflow'u (DEC-568).** Zorunlu değil, PR'da çalışmaz. Karar: ruleset'e eklenmesin (paylaşımlı runner'da p95 gürültülü).
8. **`pg_stat_statements` compose PostgreSQL'inde yüklü (DEC-563).** Yerel konteyner bir kez yeniden başlar; uygulama rolüne yetki verilmedi. Production'da da açılması Deploy bloğu için önerilir.

**Yeni imajlar (yalnız yerel/CI aracı, uygulama paketi yok):**

| İmaj | Neden | Lisans | Not |
| --- | --- | --- | --- |
| `grafana/k6:2.3.0` | Yük testi (DEC-560) | AGPL-3.0 | Ayrı konteyner, `k6` profili; tag + digest. 2.4.0 cooldown'da |
| `caddy:2.11.8-alpine` | Yük testinin reverse proxy'si, `scale` profili (DEC-564) | Apache-2.0 | Tag + digest; Deploy bloğundaki Caddy ile aynı ürün |

### P4-10 Feature flag'ler (DEC-580 – DEC-585)

1. **Paket yok, küçük kendi servisimiz (DEC-580).** `Microsoft.FeatureManagement` değerlendirildi, eklenmedi. Okul başına veritabanı değeri için pakette de özel provider ve ayrı bir 404 kapısı yazmak gerekiyordu.
   - *Yazılımcı:* yüzdelik yayın ya da zaman pencereli bayrak gerekirse paket yeniden değerlendirilir. Öneri: kabul.
2. **İlk iki bayrak: `reports` ve `parent-online-payments`, ikisi de varsayılan açık (DEC-580, DEC-582).** Bugünkü davranış değişmez; bir okulda raporlar ya da veli ödemesi tek tıkla kapatılabilir.
   - *Yönetici:* örneğin ödeme sağlayıcısında sorun yaşayan bir okulda veli ödemesi geçici olarak kapatılabilir; veli "okulunuza ödeyebilirsiniz" notunu görür. Öneri: kabul.
3. **Bayrak tablosu RLS'de platform tablosu (DEC-581).** Platform Admin bütün okulların değerlerini görür ve yazar; okul yalnız kendininkini görür.
   - *Yazılımcı:* `RowLevelSecurityTests` listesine eklendi. Öneri: kabul.
4. **Kapalı özellik `404` döner, menüden kalkar; anlık SignalR bildirimi yok (DEC-584, DEC-585).** Açık bir ekran değişikliği bir sonraki yüklemede ya da girişte görür; API o ana kadar zaten `404` döner.
   - *Yönetici:* bir okulda özelliği kapattığınızda kullanıcı en geç sayfayı yenileyince menünün değiştiğini görür. Öneri: kabul; ihtiyaç olursa bildirim sonra eklenir.
5. **e2e yok.** Bayrağı kapatıp menünün kaybolması admin ve veli birim testleriyle, `404` ve cache invalidation entegrasyon testleriyle doğrulandı. Paylaşılan e2e okulunda bayrak kapatmak paralel çalışan başka e2e testlerini kırabilirdi. Öneri: gerekirse ayrı bir okulla P4-11'de eklensin.
### P4-11 Test ve CI iyileştirmeleri (DEC-590 – DEC-594)

1. **Sahip işlemi: `a11y` check'ini ruleset'e ekleyin (DEC-591).** WCAG denetimi `e2e` job'undan ayrı `a11y` job'una taşındı; `a11y` zorunlu değilken bir erişilebilirlik gerilemesi merge'ü durdurmaz.
   - *Yönetici:* önceden `e2e` zorunlu olduğu için denetim de kapıdaydı; ruleset'e eklenince kapsam aynı kalır, `e2e` yaklaşık yarıya iner (10,5–13 dk yerine ~6 dk 20 sn; `a11y` paralel ~9 dk, PR #140 CI koşusu).
2. **Çıkışla yarışan eski token'ın yeniden denemesi (DEC-594).** Çıkış her iki sırada da kazanıyor (DEC-593). Ancak çıkışla yarışıp `409` alan sekmenin tek yeniden denemesi, belgelenmiş yeniden kullanım kuralı gereği kullanıcının diğer cihazlarındaki oturumları da kapatıyor. Davranış değişmedi.
   - *Yazılımcı:* yalnız çıkışla kapanan ailede alarmı kapatmak, iptal nedenini saklamayı (migration) gerektirir. Onay ya da "değiştirelim" kararı.

### P4-03 OWASP Top 10 ve ASVS L2 incelemesi (DEC-510 – DEC-518)

Sonuç: **yüksek bulgu yok.** Ayrıntı ve kanıt `guvenlik-kontrol-listesi.md` Bölüm 4'te.

1. **MFA ne zaman (DEC-517, soru 33).** Yönetici hesapları (özellikle tüm okulları gören Platform Admin) yalnız şifreyle korunuyor; ASVS L2 yönetici MFA ister. Öneri: gerçek veriden önce en az Platform Admin için TOTP, Faz 5'in ilk işi.
   - *Yönetici:* bir yöneticinin şifresi sızarsa saldırgan bütün okulların kayıtlarına girer; MFA bunu tek başına kapatır. Yönetici için giriş bir adım uzar.
   - *Yazılımcı:* TOTP (RFC 6238, yeni paket gerektirebilir), kurtarma kodları ve "telefon kayboldu" akışı tasarım ister; küçük bir iş değil. Onay ya da zamanlama kararı.
2. **Oturum süresi (DEC-517).** ASVS L2 yeniden girişi 12 saatte (ya da 30 dk hareketsizlikte) ister; bizde 7 gün kayan / 30 gün mutlak. Veli uygulaması (mobil) için sık giriş istenmiyor.
   - *Yönetici:* çalınan bir cihaz bir hafta açık kalabilir. Yönetici rolleri için süreyi kısaltmak (ör. 12 saat) veli deneyimini etkilemez.
   - *Yazılımcı:* rol bazlı oturum süresi küçük bir değişiklik. Onay ya da "kısaltalım" kararı.
3. **Şifre değişikliği e-postası (DEC-512, yeni davranış).** Şifre değişince, sıfırlanınca ya da yönetici geçici şifre verince hesabın e-postasına bildirim gider. İlk şifre seçimi (karşılama ya da davet) bildirim üretmez. *Yönetici:* hesap ele geçirilirse sahibi fark eder. Öneri: kabul.
4. **Yükleme eşzamanlılık sınırı (DEC-514).** Okul başına 3 eşzamanlı yükleme; fazlası `429`. *Yönetici:* toplu fotoğraf yüklemesinde bir kerede en çok 3 dosya işlenir, ekran kalanı yeniden dener. Öneri: kabul; sayı `RateLimiting:ConcurrentUploadsPerSchool` ile değişir.
5. **Deploy bloğu için yeni maddeler (DEC-516, DEC-518).** `AllowedHosts` alan adlarıyla verilmeli; Caddy erişim günlüğünde sorgu dizesi (arama terimi) atılmalı; JWT anahtarı için döndürme runbook'u; yeni alarmlar (`RefreshFailureSpike`, `AuthorizationFailureSpike`) için bildirim kanalı mevcut alarmlarla birlikte.
6. **Başka okulun e-postası sızıntısı (DEC-516, O5).** Okul Admini bir antrenör eklerken adres başka bir okulda kayıtlıysa `409` alır; yani adresin sistemde olduğunu öğrenir. Kapatmak ürün değişikliği (okul başına e-posta ya da giriş formunda okul seçimi). Öneri: şimdilik kabul.
7. **Trivy/gitleaks checksum (DEC-515).** Zaten sabitti; resmi dosyalarla doğrulandı, ek iş yok. CI'da `persist-credentials: false` ve bağlam değerlerinin ortam değişkeniyle verilmesi eklendi; `ci.yml` değiştiği için bu PR code-owner incelemesine girer.

## 12. Faz 5 (2026-11-17)

### P5-01 Yöneticiler için MFA, TOTP (DEC-600 – DEC-609)

Sonuç: Platform Admin artık yalnız şifreyle giriş yapamaz; Okul Admini isteğe bağlı açar. Telefon kaybı için kurtarma kodu, Platform Admin sıfırlaması ve (kimse kalmazsa) veritabanı betiği var.

1. **Zorunluluk ve yerel geliştirme (DEC-604, DEC-606, DEC-608).** Platform Admin her girişte şifreden sonra kod girer; ilk girişte kurulum şarttır. Yerelde (`Development`) zorunluluk kapalıdır, başka ortamda kapatılırsa API açılmaz.
   - *Yönetici:* tüm okulları gören hesap artık şifre sızsa da açılmaz; bedeli, yönetici başına bir telefon ve girişte bir adım. Önceden açılmış oturumlar ilk yenilemede (en çok 15 dk) düşer.
   - *Yazılımcı:* demo/e2e için sabit bir TOTP sırrı tohumlamadım (repoya ve gitleaks'e girerdi); e2e gerçek akışı yapar. Onay ya da "başka türlü olsun" kararı.
2. **Antrenör ve veli MFA dışı (DEC-604).** Antrenörün kodunu kaybetmesi halinde onu sıfırlayacak bir akış yazılmadı; kurtarılamayan hesap bırakmamak için antrenöre MFA açılmadı. *Yönetici:* antrenör hesabı hâlâ yalnız şifreyle korunuyor; erişimi tek grupla sınırlı. Okul Admini'nin antrenör MFA'sını sıfırlaması istenirse küçük bir ek iş.
3. **Anahtar yönetimi (DEC-602).** TOTP sırları AES-256-GCM ile şifreli; anahtar `Mfa:EncryptionKey`, verilmezse JWT anahtarından türetilir. *Yönetici/Deploy:* Production'a ayrı bir `Mfa:EncryptionKey` verilmeli (P5-05 altyapı kodunda uygulamanın sırlarına `Mfa__EncryptionKey` eklenmeli; şimdilik eklenmedi); türetilen anahtarla JWT anahtarını döndürmek bütün MFA sırlarını geçersiz kılar (herkes yeniden kurar). Anahtar döndürme (eskiyle çöz, yeniyle şifrele) yapılmadı.
   - *Yazılımcı:* ASP.NET Core Data Protection seçilmedi (anahtar halkasının kalıcılığı ve yedeği gerekirdi). Onay ya da "Data Protection olsun" kararı.
4. **Sıfırlama denetimi (DEC-605).** Platform Admin bir hesabın MFA'sını sabit bir nedenle (`Telefon kayboldu`, `Hesap ele geçirilmiş olabilir`, `Diğer`) sıfırlar; Okul Admini hedefinde okulun denetim kaydına düşer, e-posta gider. *Sınır:* hedef başka bir Platform Admin ise okulu olmadığı için denetim kaydı girdisi olmaz (yalnız e-posta ve komut günlüğü). Platform Admin kendi MFA'sını sıfırlayamaz. Platform Admin için ayrı bir denetim kaydı Faz 5'te istenebilir.
5. **Son Platform Admin her şeyini kaybederse (DEC-605).** API'de yol yok; `guvenlik-kontrol-listesi.md` 4.6'daki SQL betiği veritabanı sahibi rolüyle çalışır. *Yönetici:* bu işlem bir değişiklik talebine bağlanmalı. Bilinçli olarak uygulamaya bir "kurtarma anahtarı" eklenmedi.
6. **Bilinen eksikler.** Kurtarma kodlarını yenileme uç noktası yok (kodlar bitince MFA kapatılıp açılır ya da sıfırlama istenir); MFA'lı hesap için "güvenilir cihaz" yok; Platform Admin için listede sıfırlama düğmesi yok (API var; okul listesindeki ilk Okul Admini için düğme var).

**Yeni paket (DEC-609):** `qrcode-generator` 2.0.4, npm (`web/admin`), MIT, yayın 2025-08-07 (7 günlük beklemeyi geçti), bağımlılığı yok. QR'ı admin panelinde SVG olarak çizer; alternatif: sunucuda QRCoder (MIT). Yeni NuGet paketi yok (TOTP `HMACSHA1` ile kendi kodumuz).

### P5-02 Rol bazlı oturum süresi (DEC-610 – DEC-614)

Sonuç: Platform Admin, Okul Admini ve Antrenör oturumları girişten 12 saat sonra ve 30 dakikalık hareketsizlikte biter; veli oturumu aynı (7 gün kayan / 30 gün mutlak). ASVS 3.3.2 sapması yönetici rolleri için kapandı.

1. **Antrenör de kısa oturumda (DEC-610, DEC-614).** Görev yalnız "yönetici" demiyordu; antrenör panelde ve okul sahasında ortak cihaz kullanabildiği için panel politikasına koydum. *Yönetici:* antrenör gün içinde en çok 12 saatte bir, ara verirse 15-30 dakikada yeniden şifre girer; sporun yoğun saatinde sık giriş şikâyeti olabilir. Gevşetmek yapılandırma değeri (`Sessions:Panel:*`), kod değişikliği değil.
2. **Hareketsizlik sunucuda ölçülemiyor, yenilemeden ölçülüyor (DEC-611).** Erişim token'ı 15 dakika, istemci yalnız 401'de yenilediği için sınır "son yenilemeden 30 dakika": fiilen hareketsizlik 15-30 dakika arasında bir yerde ölçülür (hiçbir zaman 30'u geçmez). *Yazılımcı:* kesin ölçüm her istekte `last_activity_at` yazmak demek (sıcak satır güncellemesi); bedeline göre yapmadım. Onay ya da "kesin ölçülsün" kararı.
3. **Mevcut oturumlar (DEC-611).** Yeni sürüm yayımlanınca açık yönetici oturumları bir sonraki yenilemede (en çok 15 dk) yeni kurala bakılır; çoğu hemen düşer. Migration `family_started_at` ekler; eski satırlar 30 günlük oturum varsayımıyla doldurulur.
4. **Boşta sekme oturumu uzatmaz (DEC-612).** Gerçek zamanlı bağlantının arka planda yeniden bağlanması son 10 dakikada kullanıcı etkinliği yoksa token yenilemez. Admin istemcisinde zamanlayıcıyla yenileme zaten yok.
5. **Süre dolunca ileti (DEC-613).** Açık sekmede giriş sayfasında "oturum süresi doldu" görünür; diğer cihazlara ve alarma (`RefreshFailureSpike`) dokunmaz. *Sınır:* 30 dakika sonra çerez tarayıcıdan düştüğü için sayfayı yenileyen kullanıcı iletisiz giriş sayfasına düşer. İstenirse küçük bir ek iş.
6. **Veli uygulaması (DEC-610).** Bilinçli olarak değişmedi (mobil, sık giriş kabul edilmedi). Parent için de kısaltma istenirse yalnız `Sessions:Parent:*` değerleri.

### P5-06 Bulut çalıştırmaya hazırlık (DEC-650 – DEC-657)

Bulut hesabı yok: her şey yerelde ve CI'da kanıtlandı, Azure'da hiçbir şey çalıştırılmadı. Adım adım taşıma: [docs/bulut-tasima-runbook.md](bulut-tasima-runbook.md).

1. **Yeni paketler ve imaj (DEC-650).** `Azure.Storage.Blobs` 12.30.1 (MIT), `Azure.Identity` 1.21.0 (MIT), test için `Testcontainers.Azurite` 4.16.0 (MIT) ve Azurite imajı 3.36.0 (MIT, digest ile `compose.yaml`'da). Ticari ya da copyleft paket yok. Öneri: kabul.
2. **Belge deposu Azure'da anahtarsız (DEC-650).** API yönetilen kimlikle Blob'a yazar, indirme bağlantısı kısa ömürlü kullanıcı delegasyonlu SAS'tır; hesap anahtarı hiçbir yerde yok. S3 varsayılan kalır ve değişmedi. *Yönetici:* bir okulun belgesi yalnız kısa süreli bağlantıyla açılır, bağlantı kendiliğinden ölür. *Yazılımcı:* Azurite bu imza türünü desteklemediği için testte yalnız test projesindeki paylaşılan anahtarlı imzalayıcı kullanıldı; gerçek doğrulama ilk staging'dir. Öneri: kabul.
3. **İstemci IP'si açığı kapandı (DEC-651, DEC-652).** `ForwardedHeaders:ForwardLimit` ayarı (varsayılan 1, Azure'da 2 önerilir). Alt ağ güveni korunuyor, "herkese güven" yok. *Yazılımcı:* `2` Azure giriş zincirine dair bir varsayım; runbook bölüm 8'deki iki ağdan deneme staging'de yapılmalı, yanlışsa yalnız ayar değişir. Gerçek veriden önce şart. Öneri: kabul ve staging doğrulaması.
4. **Migrator hatası bulundu ve düzeltildi (DEC-653).** Belge `ConnectionStrings__Migrator` diyordu ama imaj bunu okumuyordu (yalnız `--connection`); Container Apps işi için işe yaramazdı. Düzeltildi, CI duman testi artık bu değişkenle çalışıyor, yerelde de denendi. Öneri: kabul.
5. **Sağlık sondaları (DEC-654).** Hazırlık yalnız veritabanı için `503`; depo, RabbitMQ gibi isteğe bağlı bağımlılıklar `Degraded` (HTTP 200). P5-03/P5-04 yeni denetim eklerse `Degraded` olmalı. Öneri: kabul.
6. **JWT anahtarı hex olmalı (DEC-655).** P5-05 belgesi "32 bayt rastgele" diyordu (düzeltildi); uygulama 64 karakterlik hex ister (`openssl rand -hex 32`). Yanlış biçim API'yi başlatmaz. *Yönetici:* ilk kurulumda sır yazarken bu biçime dikkat. Öneri: kabul.
7. **Veri taşıma (DEC-656).** Yönetilen PostgreSQL'de yönetici süper kullanıcı değil, bu yüzden `restore-logical.sh` çalışmaz; yerine migrator rolüyle `pg_restore` önerilir (yerelde denendi, Flexible Server'da denenmedi). Belge dosyaları için `scripts/copy-documents-to-blob.sh`. *Yönetici:* taşıma sırasında API'yi durdurmak (bakım penceresi) gerekir. Öneri: kabul; staging'de provası şart.
8. **`infra/` güncellendi (DEC-657).** P5-05 birleştiği için `Storage__*`, `ForwardLimit` ve kimliğin istemci kimliği modüle eklendi. `tofu validate` yerelde çalıştırılamadı, CI doğrular; ilk gerçek doğrulama staging `plan`'ıdır. Öneri: kabul.
### P5-03 Entegrasyon event'leri için RabbitMQ (DEC-620 – DEC-629, ADR-0016)

1. **Yeni paket ve lisansları.** `RabbitMQ.Client` 7.2.1 (Apache-2.0 / MPL-2.0 ikili lisans), test için `Testcontainers.RabbitMq` 4.16.0 (MIT); broker imajı `rabbitmq:4.4.0-management-alpine` (MPL-2.0). MassTransit bilerek yok: v9+ ticari lisanslı (DEC-620, ADR-0016).
   - *Yönetici:* lisans maliyeti sıfır, ama topolojiyi ve hata yollarını kendimiz yazıyoruz; kod küçük ve gerçek broker'lı testlerle korunuyor.
2. **Broker isteğe bağlı, varsayılan süreç içi teslim (DEC-620, DEC-628).** Bağlantı dizesi yoksa hiçbir şey değişmez; yerelde `docker compose --profile messaging up -d --wait`. Production'da RabbitMQ'yu kimin, nerede çalıştıracağı (kendi VM'imiz, yönetilen servis, ya da Azure'da Service Bus'a geçiş) Deploy bloğu ve P5-F3 kararı.
   - *Yazılımcı:* taşıyıcıyı değiştirmek yalnız yayım çağrısı ve tüketici hizmeti; outbox, inbox ve mesaj sözleşmesi aynı kalır.
3. **At-least-once, exactly-once yok (DEC-622, DEC-623).** Broker kapalıyken mesajlar outbox'ta bekler ve deneme hakkı tüketmez; çökme anında bir mesaj iki kez gidebilir. Veritabanı içi etkiler `outbox.inbox` ile tam bir kez olur; e-posta gibi dış etkiler için handler'lardaki `MessageId` korumasına güveniyoruz. *Yönetici:* nadir bir "çift e-posta" ihtimali kalır; kabul mü, yoksa e-posta için ayrı bir gönderim kaydı mı?
4. **Yeni tablo `outbox.inbox` (migration `AddInbox`, DEC-623).** Tüketici adı, mesaj ve okul ID'si, zaman; kişisel veri yok; RLS'li platform tablosu; 14 gün saklanır (`RabbitMq:InboxRetention`).
5. **Sıra garantisi yok (DEC-629).** Mesajlar yalnız ID taşıdığı için bugünkü handler'lar için sorun değil; sıra gerektiren bir tüketici eklenirse yeniden tasarlanır.
6. **Ölü mektup kuyruğu elle işlenir (DEC-621, DEC-627).** Alarm var; mesajı geri yükleme yönetim arayüzünden (shovel) yapılır. Otomatik yeniden oynatma aracı yok. *Yönetici:* gerekirse küçük bir yönetim komutu eklenebilir.
7. **Bilinen eksik (DEC-625), V1-04 ile kapandı (DEC-695 – DEC-699).** İz artık mesajı üreten istekten başlar.
### P5-04 Bildirim modülünün ayrı servise çıkarılması (DEC-630 – DEC-639, ADR-0017)

1. **Yalnız e-posta ayrıldı, yeni paket yok.** Yedi e-posta handler'ı `notifications` grubunda; worker (`src/SporAkademi.Notifications`) yalnız onları RabbitMQ'dan tüketir. Gerçek zamanlı push'lar API'de (hub orada, DEC-637). *Yönetici:* kullanıcıya görünen bir değişiklik yok; kazanç hata yalıtımı (yavaş ya da çöken SMTP API'yi tutmaz) ve e-postayı ayrı ölçeklemek, bedel ek bir sürekli açık konteyner ve ek işletme yükü. *Yazılımcı:* ADR-0017, "ne zaman bölünmez" bölümüyle birlikte; bu ölçekte (tek ekip, düşük hacim) bölmek bir öğrenme ve sınır çizme yatırımıdır, zorunluluk değil. Öneri: kabul, ama production'da worker'ı gerçek e-posta hacmi görülene kadar kapalı tutmak da makul (`enable_notifications_worker=false` iken her şey API'de çalışır).
2. **`ExcludeGroups` ile API'de dışlama (DEC-630, DEC-631).** Roadmap `Modules` ile dışlamayı öngörüyordu; modül süzgeci e-posta handler'larını (identity ve billing'e dağılmış) push ve belge silmeden ayıramadığı için tüketici grubu eklendi. Yeni bir e-posta handler'ı etiketi unutursa mimari test kırılır. Öneri: kabul.
3. **Dışlama unutulursa çift e-posta olmaz (DEC-631).** İki süreç aynı kuyruğu bölüşür, mesaj yine tek kez işlenir; yalnız e-postanın hangi süreçten çıktığı belirsizleşir. *Yönetici:* yanlış yapılandırma veri kaybı ya da çift e-posta doğurmaz.
4. **P5-03'te bir hata bulundu ve düzeltildi (DEC-636).** Tüketici kataloğu handler'ları oluşturuyordu; belge deposu ayarsız bir worker'da düşüyordu. Artık kayıtları okuyor. API davranışı aynı.
5. **Gizlilik süzgeçleri paylaşılıyor (DEC-634).** Telemetri ve Sentry süzgeçleri Infrastructure'a taşındı; API ve worker aynı sınıfı kullanır (ilk sürümdeki daha zayıf kopya incelemede yakalandı ve kaldırıldı). Host kurulumu (OTLP, günlük) iki yerde; worker'da API'nin sağlık gauge'ları yok. Öneri: kabul; kurulum için ortak proje P5-07 retrospektifine.
6. **SMTP zorunlu (DEC-635).** Worker `Email:Smtp:Host` olmadan Development dışında başlamaz ve `infra/` planı e-posta ana bilgisayarı olmadan reddedilir: aksi halde e-postalar sessizce kaybolurdu. Hazırlık probe'u bilerek yok (girişsiz kopya; broker kesintisi revizyonu oynatmasın). *Sahip:* production'da SMTP sağlayıcısı seçimi.
7. **Altyapı (DEC-635, DEC-639).** `enable_notifications_worker` yalnız `enable_rabbitmq` ile birlikte kabul edilir ve API'ye dışlamayı verir; yeni Key Vault sırrı `conn-rabbitmq` (broker URI'si), e-posta ayarları `email_env`/`email_secret_env` ile. `tofu fmt` ve `validate` yerelde temiz, `plan`/`apply` yok (bulut hesabı yok). *Sahip:* production'da broker ve worker açma kararı (yaklaşık +9 USD/ay broker, DEC-645, ve worker kopyası) ve SMTP sağlayıcısı seçimi. Öneri: staging'de birlikte aç, production'ı gerçek veriye kadar kapalı bırak.
### P5-05 Azure için altyapı kodu (DEC-640 – DEC-649, ADR-0015)

Bulut hesabı yok: kod ve belge hazır, hiçbir kaynak oluşturulmadı, `plan`/`apply` çalıştırılmadı. Ayrıntı: [docs/bulut-altyapisi.md](bulut-altyapisi.md).

1. **Bölge ve KVKK (DEC-649, ADR-0014).** Azure'un Türkiye bölgesi yok; Azure demek ADR-0014'te seçenek B (AB'de barındırma, standart sözleşme, Kurul'a 5 iş günü içinde bildirim, aydınlatma metninde aktarım). Kodda `westeurope` yalnız yer tutucu, coğrafi yedek kapalı. *Yönetici:* "verileriniz Türkiye'de" cümlesi kurulamaz; çocuk ve sağlık verisi için okullara anlatılacak sözleşme yükü doğar. *Yazılımcı:* bölge değişkeni, taşıma yedekten geri yüklemedir. Öneri: A'dan vazgeçilecekse hukuki teyit alındıktan sonra bölge seçilsin (Frankfurt ya da Hollanda); A korunacaksa Azure yerine Türkiye'de bir sağlayıcı için modüller yeniden yazılır.
2. **Bütçe (DEC-648, NFR-CST-01).** 20 USD/ay tutmuyor: staging ~27 + production ~62 = ~89 USD/ay (2026-11-17 perakende fiyatı, tahmin); RabbitMQ ve Redis açılınca ~114. Fiyat listesindeki yeni Container Apps "ortam yönetimi" kalemi (0,1 USD/saat) ortamlara uygulanırsa +146; doğrulanamadı. *Yönetici:* Azure, tek VPS'e göre yaklaşık 4 – 5 kat pahalı; karşılığında yönetilen veritabanı ve yedek, çoklu kopya olanağı. *Yazılımcı:* PostgreSQL ve `api`'nin hep açık kopyası bütçeyi bitirir, kod ile düşürülemez. Öneri: Faz 5 için bütçeyi staging ~30 / production ~65 USD'ye çıkar, staging'i yalnız gerektiğinde kur; ya da Azure'u yalnız production'da kullan.
3. **Terraform yerine OpenTofu (ADR-0015, DEC-642, DEC-643).** Terraform BSL-1.1, OpenTofu MPL-2.0 (azurerm ve random sağlayıcıları MPL-2.0). *Yazılımcı:* aynı HCL; CI'da sabit sürüm ve SHA-256 ile indirilen ikili, sağlayıcı kilit dosyası commit'li. Yeni paket yok (araç CI'da çalışır, uygulamaya girmez). Öneri: kabul. Sağlayıcı güncellemeleri şimdilik elle (Dependabot'un OpenTofu desteği denenmedi).
4. **RabbitMQ barındırma (DEC-645).** Azure Files'lı tek kopya container app (varsayılan kapalı; +~9 USD/ay). SMB üstünde kırılgan olabilir; Azure Service Bus AMQP 1.0 konuştuğu için RabbitMQ istemcisiyle uyuşmaz. *Yazılımcı:* P5-04 aracı seçince karar yeniden açılır. Öneri: P5-04'ün çıktısına göre karar; şimdilik kapalı.
5. **Gerçek veriden önce kapatılacak açık (DEC-644).** Gateway iki vekil zinciri yaratıyor, `ForwardLimit = 1` sabit olduğundan API istemci IP'sini yanlış görür (oran sınırı ve kilitlenme bozulur). Çözüm küçük bir kod işi (`ForwardedHeaders:ForwardLimit` ayarı); ayrı issue olarak açılmalı. Öneri: P5-06 ile birlikte yap.
6. **Güvenlik tarayıcısı bulguları (DEC-641).** Key Vault ağ ACL'i ve belge deposunun genel uç noktası, gerekçeleriyle kabul edildi (RBAC/Entra, anahtarsız, kısa ömürlü SAS); özel uç nokta (~7 USD/ay) sonraki adım. Öneri: kabul.
7. **Sahibin ilk `apply` işleri:** abonelik ve kullanıcı yetkisi, uzak state hesabı (`backend.tf` yorumunu doldurmak), Key Vault sırları (`conn-app`, `conn-migrator`, `mfa-encryption-key`, `jwt-signing-key`), rol kurulumu ve alan adı. Sıralı kontrol listesi docs/bulut-altyapisi.md bölüm 10'da.

### P5-07 Son mimari inceleme ve `v1.0.0` retrospektifi (DEC-660 – DEC-663)

Yalnız doküman; kod değişmedi. Belge: [v1-mimari-inceleme.md](v1-mimari-inceleme.md) (durum, modül sınırları, kararların geriye dönük değerlendirmesi, "neyi farklı yapardık", borç listesi, metrikler). Sahibin `v1.0.0` için vereceği kararlar:

1. **Veri konumu (ADR-0014) ve Azure bölgesi (DEC-649).** Azure'da Türkiye bölgesi yok; Azure demek AB'de barındırma. *Yönetici:* "verileriniz Türkiye'de" cümlesi kurulamaz, çocuk ve sağlık verisi için sözleşme ve Kurul bildirimi yükü doğar. Karar verilmeden gerçek veri girilmemeli. Öneri: hukuki teyitten sonra karar; teyit gelene kadar gerçek veri yok.
2. **Hukuki inceleme.** Aydınlatma metni (DEC-543), saklama süreleri (DEC-360) ve veri işleme sözleşmeleri sahipte; gerçek veriden önce şart.
3. **Bütçe (DEC-648).** ~89 USD/ay (staging ~27 + production ~62) hedef olan 20 USD'nin üstünde. *Yönetici:* kabul, ya da tek VPS'e dönüş. Öneri: Faz 5 için bütçeyi onayla ya da bilinçli olarak Azure'dan vazgeç; `infra/` ikinci durumda da kayıp değil.
4. **Deploy bloğu ve staging doğrulamaları.** Hesap/abonelik, alan adı, uzak state, Key Vault sırları, SMTP, Caddy `/hubs`, canlı iyzico ve günlük yedek zamanlayıcısı sahipte; hiçbiri gerçek ortamda denenmedi. İlk iş: staging'de `ForwardLimit` iki ağdan doğrulaması (DEC-651) ve migration bundle'ın job olarak çalışması.
5. **Yönetilen PostgreSQL'de `BYPASSRLS`'li yedek rolü (DEC-571).** Verilemiyorsa yedek stratejisi yeniden tasarlanır. *Yazılımcı:* ilk staging'de denenmeli.
6. **MFA anahtar döndürme ve kurtarma kodu yenileme (DEC-602, DEC-604).** İkisi de yok; production'a ayrı `Mfa:EncryptionKey` verilmeli. Öneri: anahtar döndürme gerçek veriden önce, kod yenileme ilk ayda.
7. **`npm audit` istisnası (picomatch) 2026-12-17'de bitiyor.** Ayrıntı ve karar: aşağıdaki "CI: npm audit istisnası (DEC-670, DEC-671)" bölümü; burada yalnız takvim hatırlatması.
8. **`v1.0.0` etiketinin kapsamı (DEC-662).** Öneri: sürüm notu "kod ve altyapı kodu tamam, gerçek veri ve production yok" desin. Etiket ve zamanı sahibin (P5-R2).
9. **Paylaşılan dokümanlarda parça dosya düzeni (DEC-661).** Faz 6'da denensin mi? Öneri: evet.
10. **Mimari test boşlukları (DEC-660).** Modül sınırı testi Domain ve Infrastructure'ı kapsamıyor; ayrı issue olarak yapılsın mı? Öneri: evet, Faz 6'nın ilk işi.
11. **Tek istemci yığını sorusu (belge bölüm 3, madde 10).** Veli uygulaması React, admin Angular: öğrenme için tutuldu, ürün için iki yığın pahalı. Öneri: şimdilik dokunma; Faz 6'da gerçek kullanımla yeniden bak.

Yeni paket yok.

### CI: npm audit istisnası (DEC-670, DEC-671)

1. **Süreli istisna listesi (DEC-670).** `picomatch` ReDoS (GHSA-fc5q-39xc-vjpf, high) için yamalı sürüm yok; `frontend` ve `parent` audit adımları main'i kırmızı yaptı. Eşiği düşürmek ya da adımı kapatmak yerine `.github/npm-audit-allowlist.json` eklendi: kayıt gerekçe, bitiş tarihi ve uygulama taşır; süresi geçen, bozuk ya da bayat kayıt build'i kırar. *Yazılımcı:* `scripts/npm-audit.mjs` düz Node, yeni paket yok; karar mantığı `repo-checks`'te test edilir. *Yönetici:* risk "geliştirme aracında, saldırgan desen vermeden istismar edilemeyen açık"; üretim imajına girmez. Öneri: kabul. Her yeni kayıt sahibin gözünden geçmeli (CODEOWNERS).
2. **Bitiş tarihi 2026-12-17 (DEC-671).** O güne kadar yamalı `picomatch` çıkarsa yükseltilip kayıt silinmeli (kayıt kullanılmayınca zaten kırmızı olur); çıkmazsa sahip süreyi yeniler. Aksi halde 2026-12-18'de CI kırılır, bu bilinçli bir hatırlatmadır.
3. **`ci.yml` değişti:** iki audit adımının adı aynı, komutu betik. Zorunlu check adları değişmedi; `repo-checks`'e `node --test` adımı eklendi. Dosya CODEOWNERS kapsamında olduğundan kod sahibi incelemesi gerekir.

## 13. v1.0 sonrası (2026-11-27)

### V1-03 MFA anahtar döndürme, kurtarma kodu yenileme ve e2e kapsamı (DEC-685 – DEC-693)

1. **Anahtar döndürme (DEC-685, DEC-686, DEC-692).** Kod ve runbook hazır; **gerçek veriden önce** (v1-mimari-inceleme madde 5) staging'de bir kez denenmeli: yeni anahtar yaz, `mfa_key_id = "k2"` ve `mfa_previous_key_ids = ["k1"]`, günlükte `0 still under other keys` gör, eskisini sil. *Yazılımcı:* biçim `v2.<kimlik>.`, eski `v1.` metinler okunmaya ve taşınmaya devam eder; hiçbir kullanıcıdan bir şey istenmez. *Yönetici:* anahtar sızıntısı ya da yetki değişikliği artık kesintisiz bir işlemdir (önceki anahtarın silinmesi hariç: `M = 0` olmadan silinirse o kullanıcıların MFA'sını sıfırlamak gerekir). Öneri: kabul; döndürme sıklığı (yılda bir?) sahibin kararı. `tofu fmt`/`validate` burada çalıştırılamadı, `repo-checks` doğrular.
2. **Kurtarma kodu yenileme (DEC-687).** Yenilemek için authenticator'daki güncel kod şart, kurtarma kodu yetmez (çalınmış tek kodla set yenilenemesin); oturumlar kapanmaz, hesaba e-posta gider. Öneri: kabul.
3. **Okulsuz denetim girdisi (DEC-689).** `audit.audit_entries.tenant_id` artık boş olabilir; hiçbir okul bu satırları göremez, yalnız platform kapsamı görür, **okuyan arayüz yok**. *Yazılımcı:* migration tek `DROP NOT NULL`, RLS değişmedi, testli. *Yönetici:* 'Platform yöneticisi başka birinin MFA'sını sıfırladı' kaydı artık gerçekten tutuluyor; ama bakmak için veritabanı erişimi lazım. Öneri: kabul; bir platform denetim listesi ayrı iş (Faz 6'ya).
4. **Platform yöneticileri sayfası (DEC-688).** `GET /api/v1/platform/admins` yeni ve yalnız Platform Admin'e açık; kişisel veri: ad ve e-posta (platform ekibinin). Öneri: kabul.
5. **'Oturum süresi doldu' iletisi için tarayıcıda `sa-signed-in=1` bayrağı (DEC-690).** Çerez `HttpOnly` olduğundan sunucu ilk ziyaret ile süresi dolmuş oturumu ayırt edemez; bayrak kişisel veri taşımaz. Öneri: kabul. Alternatifi (sunucu tarafında ayırt etmek) çerezi okunur yapmayı gerektirir; önerilmez.
6. **Oturum süresi e2e'de beklemeyle değil çerez düşürülerek sınandı (DEC-691).** En kısa boşta kalma süresi 5 dakika; paketi yavaşlatmamak için. Sunucu tarafı entegrasyon testlerinde saat ilerletilerek kanıtlı. Öneri: kabul. Ayrıca e2e yerelde koşturulamadı (çalışma ağacında `.env` yok); CI'daki `e2e` işi ilk gerçek koşudur, kırmızı çıkarsa spec düzeltilir.

Yeni paket yok.

## 14. SaaS abonelik ve paket yönetimi (2026-11-30)

### S-01 Tasarım (DEC-711 – DEC-731; iş kararları DEC-710 sahipten)

1. **Tenancy modülünde, yeni modül yok (DEC-711).** *Yazılımcı:* abonelik tenant'ın özelliği; modül listesi ve mimari testleri değişmez. Öneri: kabul.
2. **Aboneliği olmayan okul tam erişimli (DEC-715, DEC-724).** Mevcut okullar kendiliğinden kısıtlanmaz; Platform Admin her okula paket atamalı. *Yönetici:* atanmamış okul ücretsiz çalışmaya devam eder. Öneri: kabul; satıştan önce tüm okullara paket atanır.
3. **Dönem ortasında paket değişikliğinde kıst yok (DEC-713).** Yeni ücret bir sonraki dönemde; limitler hemen. Öneri: kabul.
4. **Salt okunur modda veli online ödemesi ve KVKK başvuruları açık (DEC-716, DEC-726).** Okulun aidat geliri kesilmesin, yasal yükümlülük aksamasın. Askıda aidat tahakkuku ve anonimleştirme sürer, hatırlatma e-postaları durur (DEC-725). Öneri: kabul.
5. **Limit yumuşak (DEC-718).** Eşzamanlı eklemeler limiti birkaç kayıt aşabilir. Öneri: kabul.
6. **Fiyatlar KDV hariç, fatura uygulama dışında (DEC-713).** e-Fatura entegrasyonu ayrı iş. *Yönetici:* muhasebe ve e-fatura kararınız gerekli.
7. **Paket düzenlemesi tüm abonelere uygulanır (DEC-730).** Paketler sürümlenmez; fiyat değişikliği bir sonraki dönemde herkese yansır. Farklı fiyat isteyen okul için okula özel fiyat kullanılır. Öneri: kabul.
8. **Ödeme notu okula görünür (DEC-731).** Dahili not alanı yok. Öneri: kabul.
9. **Salt okunur modda Okul Admini'nin elden aidat kaydı ve iade sorgusu kapalı (DEC-726).** `POST /api/v1/payments`, `POST /api/v1/payments/{id}/refund/check` ve Okul Admini'nin başlattığı online ödeme salt okunur modda `403`. *Yönetici:* okul ödemesini yapmayana kadar elden tahsilatı sisteme giremez. İstisna yapılsın mı? Öneri: elden aidat kaydı ve iade sorgusu da açılsın (okulun gelir kaydı).
10. **iyzico ile otomatik abonelik tahsilatı** (kart saklama, dönem başında çekim) ayrı iş; gerçek iyzico hesabı açılınca planlanır.

### S-06 Ekranlar (DEC-733)

1. **Platform Admin girişte Özet sayfasına düşer (DEC-733).** Önceden okul listesiydi; menüde Özet ilk sırada. Öneri: kabul.
2. **Varsayılan paket varken aboneliksiz okul açılamaz (DEC-724, DEC-733).** Okul oluşturma ekranı varsayılan paketi seçili getirir; aboneliksiz okul için önce varsayılan işaret kaldırılmalı. Öneri: kabul.

Yeni paket yok.
