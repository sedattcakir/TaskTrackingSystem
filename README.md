# Görev Takip Sistemi

[![CI](https://github.com/sedattcakir/TaskTrackingSystem/actions/workflows/ci.yml/badge.svg)](https://github.com/sedattcakir/TaskTrackingSystem/actions/workflows/ci.yml)

Ekiplerin proje ve görevlerini yönettiği, rol tabanlı bir web uygulaması. ASP.NET Core (.NET 10), Entity Framework Core ve SQL Server ile geliştirildi.

> **In English:** A role-based task management web app built with ASP.NET Core, EF Core and SQL Server. Admins manage projects, users and tasks; staff update the status of the tasks assigned to them.

Mobil sürüm: [TaskTrackingMobile](https://github.com/sedattcakir/TaskTrackingMobile) (React Native + Firebase)

## Özellikler

| | Admin | Personel |
|---|:---:|:---:|
| Tüm görevleri görme | ✅ | Yalnızca kendine atananlar |
| Görev ekleme, düzenleme, silme | ✅ | – |
| Görev durumunu güncelleme | ✅ | Kendine atananlar, yalnızca ileri yönde |
| Projeleri görme | ✅ | ✅ |
| Proje ekleme, silme | ✅ | – |
| Kullanıcı yönetimi | ✅ | – |
| İşlem kayıtları | ✅ | – |

## Güvenlik

- Şifreler **BCrypt** ile hash'lenir, hash hiçbir API yanıtında yer almaz.
- 5 hatalı girişten sonra hesap **120 dakika kilitlenir**; giriş ayrıca rate limit ve reCAPTCHA ile korunur.
- Oturum `HttpOnly`, `Secure` ve `SameSite=Strict` cookie ile tutulur. Rolü değişen veya silinen kullanıcının oturumu geçersiz olur.
- API'deki veri değiştiren isteklerde **CSRF** token'ı doğrulanır.
- Giriş denemeleri ve şifre değişiklikleri IP adresiyle kaydedilir.
- Şifre sıfırlama bağlantısı 1 saat geçerli ve tek kullanımlıktır; veritabanında yalnızca özeti saklanır.
- Gizli bilgiler repoda tutulmaz.

## Teknolojiler

- **Backend:** C#, ASP.NET Core MVC + JSON API, Entity Framework Core
- **Veritabanı:** SQL Server
- **Arayüz:** Razor, JavaScript, Bootstrap
- **Test ve CI:** xUnit, GitHub Actions

## Kurulum

Gerekenler: [.NET 10 SDK](https://dotnet.microsoft.com/download) ve SQL Server (Express yeterli).

```bash
git clone https://github.com/sedattcakir/TaskTrackingSystem.git
cd TaskTrackingSystem
dotnet tool restore

# İlk admin hesabı (repoya yazılmaz)
dotnet user-secrets set "AdminSettings:Email" "admin@ornek.com" --project TaskTrackingSystem
dotnet user-secrets set "AdminSettings:Password" "<güçlü bir şifre>" --project TaskTrackingSystem

# Veritabanını oluştur ve çalıştır
dotnet ef database update --project TaskTrackingSystem
dotnet run --project TaskTrackingSystem --launch-profile https
```

Uygulama `https://localhost:7250` adresinde açılır. İlk girişte admin şifresini değiştirmen istenir.

SQL Server'ın farklı bir adresteyse bağlantı cümlesini de user-secrets ile ver:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<bağlantı cümlesi>" --project TaskTrackingSystem
```

### E-posta (şifre sıfırlama)

SMTP tanımlı değilse uygulama yine çalışır; geliştirme ortamında sıfırlama bağlantısı konsola yazılır. Gerçek e-posta göndermek için:

```bash
dotnet user-secrets set "Smtp:Host" "smtp.gmail.com" --project TaskTrackingSystem
dotnet user-secrets set "Smtp:UserName" "<e-posta adresin>" --project TaskTrackingSystem
dotnet user-secrets set "Smtp:Password" "<uygulama şifresi>" --project TaskTrackingSystem
dotnet user-secrets set "Smtp:FromAddress" "<e-posta adresin>" --project TaskTrackingSystem
```

Gmail'de normal şifre değil, [uygulama şifresi](https://support.google.com/accounts/answer/185833) gerekir. Canlı ortamda aynı ayarları `Smtp__Host` gibi ortam değişkenleriyle, sitenin adresini de `App__BaseUrl` ile ver.

### reCAPTCHA

Geliştirme ortamında Google'ın [herkese açık test anahtarları](https://developers.google.com/recaptcha/docs/faq) kullanılır, bunlar her isteği kabul eder. Canlı ortamda kendi anahtarlarını `Recaptcha__SiteKey` ve `Recaptcha__SecretKey` ortam değişkenleriyle ver.

## Testler

```bash
dotnet test
```

Testler görev kurallarını, rol yetkilerini, şifre kurallarını, şifre sıfırlamayı ve yanıtlarda hash bulunmadığını doğrular. CI her pull request'te ayrıca migration'ları gerçek bir SQL Server üzerinde çalıştırır.

## API

| Metot | Adres | Yetki |
|---|---|---|
| GET | `/api/tasks`, `/api/tasks/{id}` | Giriş yapmış kullanıcı |
| POST | `/api/tasks` | Admin |
| PUT | `/api/tasks/{id}` | Admin; personel yalnızca durum |
| PUT | `/api/tasks/{id}/assignments` | Admin |
| DELETE | `/api/tasks/{id}` | Admin |
| GET | `/api/projects` | Giriş yapmış kullanıcı |
| POST, DELETE | `/api/projects`, `/api/projects/{id}` | Admin |
| GET, POST, DELETE | `/api/users`, `/api/users/{id}` | Admin |
| GET | `/api/auditlogs` | Admin |
