using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using TaskTrackingSystem.Controllers;
using TaskTrackingSystem.Data;
using TaskTrackingSystem.Models;
using TaskTrackingSystem.Services;

namespace TaskTrackingSystem.Tests
{
    public class PasswordResetTests
    {
        private const string LinkStart = "https://ornek.test/Account/ResetPassword?token=";
        private const string NewPassword = "Yeni_Sifre1!";

        private readonly EmailQueue _queue = new();
        private readonly AppDbContext _context = new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        private AccountController CreateController(string? token = null)
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["App:BaseUrl"] = "https://ornek.test/" })
                .Build();
            var http = new DefaultHttpContext();
            http.Request.Host = new HostString("saldirgan.test");
            if (token != null)
            {
                http.Request.Form = new FormCollection(new Dictionary<string, StringValues>
                {
                    ["Token"] = token,
                    ["NewPassword"] = NewPassword,
                    ["ConfirmPassword"] = NewPassword
                });
            }
            return new AccountController(_context, configuration, _queue, NullLogger<AccountController>.Instance)
            {
                ControllerContext = new ControllerContext { HttpContext = http }
            };
        }

        private async Task<User> AddUserAsync()
        {
            var user = new User { Name = "Ayşe", Email = "ayse@example.com", PasswordHash = "eski" };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        private async Task<string> RequestTokenAsync()
        {
            await CreateController().ForgotPassword("ayse@example.com");
            Assert.True(_queue.Reader.TryRead(out var mail));
            var start = mail.Body.IndexOf(LinkStart, StringComparison.Ordinal);
            Assert.True(start >= 0, mail.Body);
            return mail.Body[(start + LinkStart.Length)..].Split('\r', '\n')[0];
        }

        [Fact]
        public async Task ForgotPassword_KayitliAdres_BaglantiyiKullaniciyaGonderir()
        {
            await AddUserAsync();

            await CreateController().ForgotPassword("ayse@example.com");

            Assert.True(_queue.Reader.TryRead(out var mail));
            Assert.Equal("ayse@example.com", mail.ToAddress);
            // Adres ayardan gelir, istekteki Host başlığından değil.
            Assert.Contains(LinkStart, mail.Body);
            Assert.DoesNotContain("saldirgan.test", mail.Body);
        }

        [Theory]
        [InlineData("yok@example.com")]
        [InlineData(null)]
        public async Task ForgotPassword_KayitsizAdres_AyniMesajiGosterirVeGondermez(string? email)
        {
            await AddUserAsync();

            var known = Assert.IsType<ViewResult>(await CreateController().ForgotPassword("ayse@example.com"));
            Assert.True(_queue.Reader.TryRead(out _));
            var unknown = Assert.IsType<ViewResult>(await CreateController().ForgotPassword(email));

            Assert.False(_queue.Reader.TryRead(out _));
            Assert.Equal(known.ViewData["Message"], unknown.ViewData["Message"]);
        }

        [Fact]
        public async Task ForgotPassword_ArtArdaIstek_TekEpostaGonderir()
        {
            await AddUserAsync();
            await RequestTokenAsync();

            await CreateController().ForgotPassword("ayse@example.com");

            Assert.False(_queue.Reader.TryRead(out _));
        }

        [Fact]
        public async Task ForgotPassword_TokenVeritabanindaAcikTutulmaz()
        {
            var user = await AddUserAsync();

            var token = await RequestTokenAsync();

            Assert.NotNull(user.PasswordResetToken);
            Assert.NotEqual(token, user.PasswordResetToken);
        }

        [Fact]
        public async Task ResetPassword_GecerliToken_SifreyiDegistirirVeTekKullanimliktir()
        {
            var user = await AddUserAsync();
            user.LockoutEnd = DateTime.UtcNow.AddHours(1);
            var token = await RequestTokenAsync();

            Assert.IsType<RedirectToActionResult>(await CreateController(token).ResetPasswordPost());

            Assert.True(BCrypt.Net.BCrypt.Verify(NewPassword, user.PasswordHash));
            Assert.Null(user.LockoutEnd);
            Assert.Equal("Şifre sıfırlandı", (await _context.AuditLogs.SingleAsync()).Action);
            Assert.IsType<ViewResult>(await CreateController(token).ResetPasswordPost());
        }

        [Fact]
        public async Task ResetPassword_SuresiDolmusToken_Reddedilir()
        {
            var user = await AddUserAsync();
            var token = await RequestTokenAsync();
            user.ResetTokenExpiry = DateTime.UtcNow.AddMinutes(-1);
            await _context.SaveChangesAsync();

            Assert.IsType<ViewResult>(await CreateController(token).ResetPasswordPost());

            Assert.Equal("eski", user.PasswordHash);
        }

        [Fact]
        public async Task ResetPassword_VeritabanindakiDegerTokenOlarakKullanilamaz()
        {
            var user = await AddUserAsync();
            await RequestTokenAsync();

            Assert.IsType<ViewResult>(await CreateController(user.PasswordResetToken!).ResetPasswordPost());

            Assert.Equal("eski", user.PasswordHash);
        }
    }
}
