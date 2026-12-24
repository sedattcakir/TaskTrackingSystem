# Görev Takip Sistemi

[![CI](https://github.com/sedattcakir/TaskTrackingSystem/actions/workflows/ci.yml/badge.svg)](https://github.com/sedattcakir/TaskTrackingSystem/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-Express%20ve%20%C3%BCzeri-CC2927)

Ekiplerin projelerini ve görevlerini tek yerden yönettiği, rol tabanlı web uygulaması. Yönetici projeleri, kullanıcıları ve görevleri düzenler; personel yalnızca kendisine atanan görevleri görür ve durumlarını günceller.

> **In English:** A role-based task management web app built with ASP.NET Core, Entity Framework Core and SQL Server. Admins manage projects, users and tasks; staff see only the tasks assigned to them and update their status. Includes account lockout, audit logging, email password reset, automated tests and CI against a real SQL Server.

![Yönetici görev listesi](docs/images/gorevler.png)

**İçindekiler:** [Özellikler](#özellikler) · [Ekran görüntüleri](#ekran-görüntüleri) · [Teknolojiler](#teknolojiler) · [Kurulum](#kurulum) · [Ayarlar](#ayarlar) · [Mimari](#mimari) · [Güvenlik](#güvenlik) · [API](#api) · [Testler](#testler)

## Özellikler

- Projeye bağlı görevler: öncelik, başlangıç ve bitiş tarihi, birden fazla kişiye atama
- **Bekliyor → Yapılıyor → Tamamlandı** durum akışı ve geciken görevlerin vurgulanması
- Profil resimli kullanıcı yönetimi
- E-postayla şifre sıfırlama
- Giriş denemelerinin ve şifre değişikliklerinin işlem kaydı

| Yetki | Admin | Personel |
|---|:---:|:---:|
| Görevleri görme | Tümü | Kendine atananlar |
| Görev ekleme, düzenleme, silme | ✅ | – |
| Görev durumunu güncelleme | ✅ | Kendine atananlar, yalnızca ileri yönde |
| Projeleri görme | ✅ | ✅ |
| Proje ekleme, silme | ✅ | – |
| Kullanıcı yönetimi | ✅ | – |
| İşlem kayıtları | ✅ | – |

## Ekran görüntüleri

| Yeni görev | Personel görünümü |
|---|---|
| ![Yeni görev formu](docs/images/yeni-gorev.png) | ![Personelin gördüğü görev listesi](docs/images/personel.png) |

<details>
<summary>Kullanıcı yönetimi</summary>

![Kullanıcı yönetimi](docs/images/kullanicilar.png)

</details>

## Teknolojiler

| Katman | Kullanılanlar |
|---|---|
| Backend | C#, .NET 10, ASP.NET Core MVC ve JSON API |
| Veri | Entity Framework Core 10, SQL Server |
| Arayüz | Razor, JavaScript, Bootstrap 5 |
| Güvenlik | Cookie authentication, BCrypt, reCAPTCHA, ASP.NET Core rate limiting |
| E-posta | MailKit |
| Test ve CI | xUnit, GitHub Actions |

## Kurulum

**Gerekenler:** [.NET 10 SDK](https://dotnet.microsoft.com/download) ve SQL Server (Express yeterli).

1. Projeyi indir:

   ```bash
   git clone https://github.com/sedattcakir/TaskTrackingSystem.git
   cd TaskTrackingSystem
   dotnet tool restore
   ```

2. İlk admin hesabını tanımla. Bu bilgiler projeye değil, bilgisayarındaki user-secrets deposuna yazılır:

   ```bash
   dotnet user-secrets set "AdminSettings:Email" "admin@ornek.com" --project TaskTrackingSystem
   dotnet user-secrets set "AdminSettings:Password" "<güçlü bir şifre>" --project TaskTrackingSystem
   ```

3. Veritabanını oluştur ve uygulamayı başlat:

   ```bash
   dotnet ef database update --project TaskTrackingSystem
   dotnet run --project TaskTrackingSystem --launch-profile https
   ```

Uygulama `https://localhost:7250` adresinde açılır. İlk girişte şifreni değiştirmen istenir.

## Ayarlar

Geliştirirken `dotnet user-secrets`, canlı ortamda ortam değişkeni kullan. Ortam değişkenlerinde `:` yerine `__` yazılır, örneğin `Smtp__Host`.

| Ayar | Açıklama | Varsayılan |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server bağlantı cümlesi | `.\SQLEXPRESS`, `TaskTrackingSystem` |
| `AdminSettings:Email`, `AdminSettings:Password` | İlk admin hesabı; sistemde admin yoksa zorunlu | – |
| `App:BaseUrl` | E-postadaki bağlantılarda kullanılan site adresi | Geliştirmede `https://localhost:7250` |
| `Smtp:Host`, `Smtp:Port` | E-posta sunucusu | –, `587` |
| `Smtp:UserName`, `Smtp:Password` | E-posta hesabı | – |
| `Smtp:FromAddress`, `Smtp:FromName` | Gönderen adresi ve adı | –, `Görev Takip Sistemi` |
| `Recaptcha:SiteKey`, `Recaptcha:SecretKey` | reCAPTCHA v2 anahtarları | Geliştirmede Google'ın test anahtarları |

### E-posta (şifre sıfırlama)

SMTP tanımlı değilse uygulama yine çalışır; geliştirme ortamında sıfırlama bağlantısı konsola yazılır. Gmail ile gerçek e-posta göndermek için:

```bash
dotnet user-secrets set "Smtp:Host" "smtp.gmail.com" --project TaskTrackingSystem
dotnet user-secrets set "Smtp:UserName" "<e-posta adresin>" --project TaskTrackingSystem
dotnet user-secrets set "Smtp:Password" "<uygulama şifresi>" --project TaskTrackingSystem
dotnet user-secrets set "Smtp:FromAddress" "<e-posta adresin>" --project TaskTrackingSystem
```

Gmail'de normal şifre değil, [uygulama şifresi](https://support.google.com/accounts/answer/185833) gerekir.

### reCAPTCHA

Geliştirme ortamındaki [test anahtarları](https://developers.google.com/recaptcha/docs/faq) her isteği kabul eder. Canlı ortamda kendi anahtarlarını tanımla.

## Mimari

```
TaskTrackingSystem/
  Controllers/   Sayfalar, JSON API ve oturum işlemleri
  Data/          EF Core veritabanı bağlamı
  Migrations/    Veritabanı şeması ve sabit kayıtlar
  Models/        Tablolar ve istek modelleri
  Services/      E-posta kuyruğu ve gönderimi
  Views/         Razor sayfaları
TaskTrackingSystem.Tests/   Birim testleri
```

```mermaid
erDiagram
    Projects ||--o{ Tasks : "içerir"
    Tasks ||--o{ TaskAssignments : "atanır"
    Users ||--o{ TaskAssignments : "üstlenir"
    Projects {
        guid Id PK
        string Title
        string Description
    }
    Tasks {
        guid Id PK
        guid ProjectId FK
        string Title
        int StatusCode
        int Priority
        datetime StartDate
        datetime CompletionDate
    }
    TaskAssignments {
        int Id PK
        guid TaskId FK
        guid UserId FK
    }
    Users {
        guid Id PK
        string Name
        string Email
        string Role
    }
```

E-postalar istek sırasında değil, arka plandaki bir kuyruktan gönderilir. Böylece posta sunucusu yavaşlasa da sayfa beklemez ve yanıt süresi bir adresin kayıtlı olup olmadığını belli etmez.

## Güvenlik

- **Şifreler:** BCrypt ile hash'lenir, hash hiçbir API yanıtında yer almaz.
- **Giriş:** 5 hatalı denemeden sonra hesap 120 dakika kilitlenir. Giriş ayrıca rate limit ve reCAPTCHA ile korunur.
- **Oturum:** `HttpOnly`, `Secure` ve `SameSite=Strict` cookie kullanılır. Rolü değişen veya silinen kullanıcının oturumu geçersiz olur.
- **Şifre sıfırlama:** Bağlantı 1 saat geçerli ve tek kullanımlıktır, veritabanında yalnızca özeti saklanır.
- **CSRF:** API'de veri değiştiren isteklerde token doğrulanır.
- **Gizli bilgiler:** Şifreler ve canlı ortam anahtarları kodda tutulmaz.

## API

Tüm adresler oturum gerektirir.

| Metot | Adres | Yetki |
|---|---|---|
| GET | `/api/me` | Tüm kullanıcılar |
| GET | `/api/tasks`, `/api/tasks/{id}` | Tüm kullanıcılar; personel yalnızca kendi görevleri |
| POST | `/api/tasks` | Admin |
| PUT | `/api/tasks/{id}` | Admin; personel yalnızca durum |
| PUT | `/api/tasks/{id}/assignments` | Admin |
| DELETE | `/api/tasks/{id}` | Admin |
| GET | `/api/projects`, `/api/statuses`, `/api/priorities` | Tüm kullanıcılar |
| POST, DELETE | `/api/projects`, `/api/projects/{id}` | Admin |
| GET, POST, DELETE | `/api/users`, `/api/users/{id}` | Admin |
| GET | `/api/auditlogs` | Admin |

## Testler

```bash
dotnet test
```

Testler görev kurallarını, rol yetkilerini, şifre kurallarını ve şifre sıfırlamayı doğrular. Her pull request'te GitHub Actions ayrıca migration'ları gerçek bir SQL Server üzerinde çalıştırır ve uygulamanın açıldığını kontrol eder.

## İlgili proje

[TaskTrackingMobile](https://github.com/sedattcakir/TaskTrackingMobile): aynı sistemin React Native ve Firebase ile geliştirilen mobil sürümü.

## Geliştirici

**Sedat Enes Çakır** · [Portfolyo](https://sedattcakir.github.io) · [LinkedIn](https://www.linkedin.com/in/sedatenescakir) · [GitHub](https://github.com/sedattcakir)
