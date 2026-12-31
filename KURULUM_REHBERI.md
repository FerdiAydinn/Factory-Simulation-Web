# Digital Factory Simulator (DFS) — Kurulum Rehberi

Bu proje klasörünü bilgisayarınıza indirdikten sonra aşağıdaki adımlarla dakikalar içinde kurup çalıştırabilirsiniz.

## 1. Hızlı Kurulum (Kendi Bilgisayarınız — Önerilen)

1. Proje klasöründeki **`Kurulum.bat`** dosyasına çift tıklayın.
2. Açılan pencerede **`1`** (Hızlı Yerel Kurulum) seçeneğini seçip **Enter**'a basın.
3. Kurulum sihirbazı otomatik olarak:
   - Bilgisayarınızda `.NET 8 SDK` yoksa yönetici izni gerektirmeden `%USERPROFILE%\.dotnet` klasörüne kurar.
   - Frontend (React) ve Backend (ASP.NET Core 8.0) katmanlarını derleyip `./publish` klasörüne paketler.
   - `./publish/DFS_Baslat.bat` dosyasını ve masaüstünüzde **Digital Factory Simulator** kısayolunu oluşturur.
4. Kurulum sonunda **"Uygulamayı şimdi başlatmak ister misiniz? (E/H)"** sorusuna **`E`** yazın veya masaüstündeki kısayola çift tıklayın.
5. Tarayıcınız otomatik olarak `http://localhost:5050` adresinde açılacaktır.

### Varsayılan Demo Giriş Bilgileri
- **Yönetici (Admin):** `admin@dfs.local` / `Demo123!`
- **Mühendis (Engineer):** `muhendis@dfs.local` / `Demo123!`
- **Operatör (Operator):** `operator@dfs.local` / `Demo123!`
- **Görüntüleyici (Viewer):** `izleyici@dfs.local` / `Demo123!`

> Kendi firmanız için giriş ekranındaki **"Yeni organizasyon oluşturun"** bağlantısından sıfır bir organizasyon da açabilirsiniz.

---

## 2. IIS (Internet Information Services) Kurulumu

Uygulamayı Windows IIS üzerinde barındırmak için:

1. Sunucuda **.NET 8 Hosting Bundle** kurulu olduğundan emin olun.
2. **`Kurulum.bat`** dosyasını **Yönetici olarak** çalıştırıp **`2`** (IIS Kurulumu) seçeneğini seçin (veya PowerShell ile `.\setup.ps1 -Mode IIS` çalıştırın).
3. Kurulum betiği yayın dosyalarını `C:\inetpub\wwwroot\DFS` dizinine çıkarır ve `App_Data` klasörüne `IIS_IUSRS` yazma izni tanımlar.
4. **IIS Manager** üzerinden:
   - **Application Pools** → Yeni havuz ekleyin, `.NET CLR Version` olarak **`No Managed Code`** seçin.
   - **Sites** → **Add Website** ile fiziksel yol olarak `C:\inetpub\wwwroot\DFS` klasörünü gösterin.
5. İçerideki `web.config` dosyası `AspNetCoreModuleV2` için hazırdır.

---

## 3. Verilerin Saklanması ve Yedekleme

- DFS harici bir veritabanı sunucusu gerektirmez.
- Tüm organizasyon, fabrika, 2D yerleşim, makine, çalışan, vardiya, stok, ürün, iş emri, bakım, senaryo ve simülasyon verileri uygulamanın çalıştığı klasördeki **`App_Data\db\`** dizininde JSON dosyaları olarak tutulur.
- Yedek almak için **`App_Data\db\`** klasörünü kopyalamanız yeterlidir.
