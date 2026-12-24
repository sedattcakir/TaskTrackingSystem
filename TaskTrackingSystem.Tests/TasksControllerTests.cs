using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskTrackingSystem.Controllers;
using TaskTrackingSystem.Data;
using TaskTrackingSystem.Models;

namespace TaskTrackingSystem.Tests
{
    // İsimlendirme: Metot_Durum_BeklenenSonuç
    public class TasksControllerTests
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            ReferenceHandler = ReferenceHandler.IgnoreCycles
        };

        // Her test kendi veritabanını kullanır, testler birbirini etkilemez.
        private static AppDbContext CreateContext() =>
            new(new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);

        private static TasksController CreateController(AppDbContext context, User user) =>
            new(context)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                        {
                            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                            new Claim(ClaimTypes.Role, user.Role)
                        }, "Test"))
                    }
                }
            };

        private sealed record Seed(AppDbContext Context, User Admin, User Personel, Project Project, TaskItem Task);

        private static async Task<Seed> SeedAsync(SeedStatus status = SeedStatus.New)
        {
            var context = CreateContext();
            var admin = new User { Name = "Admin", Email = "admin@example.com", Role = "Admin", PasswordHash = "gizli-hash-admin" };
            var personel = new User { Name = "Personel", Email = "personel@example.com", PasswordHash = "gizli-hash-personel" };
            var project = new Project { Title = "Proje" };
            var task = new TaskItem
            {
                Title = "İlk görev",
                Description = "Görev açıklaması",
                ProjectId = project.Id,
                StatusCode = (int)status
            };
            task.TaskAssignments.Add(new TaskAssignment { TaskId = task.Id, UserId = personel.Id });

            context.AddRange(admin, personel, project, task);
            await context.SaveChangesAsync();
            return new Seed(context, admin, personel, project, task);
        }

        public enum SeedStatus { New = 0, InProgress = 1, Completed = 2 }

        private static UpdateTaskDto UpdateDto(Seed seed, int status) => new()
        {
            Title = "Değişen başlık",
            Description = "Değişen açıklama",
            ProjectId = seed.Project.Id,
            StatusCode = status,
            UserIds = new List<Guid> { seed.Personel.Id }
        };

        [Fact]
        public async Task CreateApi_GecerliGorev_CreatedDoner()
        {
            var seed = await SeedAsync();
            var controller = CreateController(seed.Context, seed.Admin);

            var result = await controller.CreateApi(new CreateTaskDto
            {
                Title = "Yeni görev",
                ProjectId = seed.Project.Id,
                UserIds = new List<Guid> { seed.Personel.Id }
            });

            var created = Assert.IsType<CreatedAtActionResult>(result);
            var task = Assert.IsType<TaskItem>(created.Value);
            Assert.Equal("Yeni görev", task.Title);
            Assert.Equal(0, task.StatusCode);
            Assert.Equal(2, await seed.Context.Tasks.CountAsync());
        }

        [Fact]
        public async Task CreateApi_BosBaslik_BadRequestDoner()
        {
            var seed = await SeedAsync();
            var controller = CreateController(seed.Context, seed.Admin);

            var result = await controller.CreateApi(new CreateTaskDto { Title = "", ProjectId = seed.Project.Id });

            Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal(1, await seed.Context.Tasks.CountAsync());
        }

        [Fact]
        public async Task EditApi_TamamlananGorevYapiliyorOlamaz_BadRequestDoner()
        {
            var seed = await SeedAsync(SeedStatus.Completed);
            var controller = CreateController(seed.Context, seed.Admin);

            var result = await controller.EditApi(seed.Task.Id, UpdateDto(seed, 1));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task EditApi_Admin_TumAlanlariGunceller()
        {
            var seed = await SeedAsync();
            var controller = CreateController(seed.Context, seed.Admin);

            var result = await controller.EditApi(seed.Task.Id, UpdateDto(seed, 1));

            Assert.IsType<OkObjectResult>(result);
            Assert.Equal("Değişen başlık", seed.Task.Title);
            Assert.Equal(1, seed.Task.StatusCode);
        }

        [Fact]
        public async Task EditApi_Personel_YalnizcaDurumuGunceller()
        {
            var seed = await SeedAsync();
            var controller = CreateController(seed.Context, seed.Personel);

            var result = await controller.EditApi(seed.Task.Id, UpdateDto(seed, 1));

            Assert.IsType<OkObjectResult>(result);
            Assert.Equal(1, seed.Task.StatusCode);
            Assert.Equal("İlk görev", seed.Task.Title);
            Assert.Equal("Görev açıklaması", seed.Task.Description);
        }

        [Fact]
        public async Task EditApi_AtanmamisPersonel_403Doner()
        {
            var seed = await SeedAsync();
            var other = new User { Name = "Başkası", Email = "baska@example.com" };
            var controller = CreateController(seed.Context, other);

            var result = await controller.EditApi(seed.Task.Id, UpdateDto(seed, 1));

            Assert.Equal(403, Assert.IsType<ObjectResult>(result).StatusCode);
            Assert.Equal(0, seed.Task.StatusCode);
        }

        [Fact]
        public async Task EditApi_PersonelDurumuGeriAlamaz_BadRequestDoner()
        {
            var seed = await SeedAsync(SeedStatus.InProgress);
            var controller = CreateController(seed.Context, seed.Personel);

            var result = await controller.EditApi(seed.Task.Id, UpdateDto(seed, 0));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task EditApi_TanimsizDurum_BadRequestDoner()
        {
            var seed = await SeedAsync();
            var controller = CreateController(seed.Context, seed.Personel);

            var result = await controller.EditApi(seed.Task.Id, UpdateDto(seed, 99));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        // Birim testleri yetki filtrelerini çalıştırmaz; bu yüzden filtre ayrıca kontrol edilir.
        [Fact]
        public void EditApi_YetkiFiltresi_PersoneliEngellemez()
        {
            var method = typeof(TasksController).GetMethod(nameof(TasksController.EditApi))!;

            Assert.DoesNotContain(method.GetCustomAttributes<AuthorizeAttribute>(), a => a.Roles == "Admin");
        }

        [Theory]
        [InlineData(nameof(TasksController.CreateApi))]
        [InlineData(nameof(TasksController.DeleteApi))]
        [InlineData(nameof(TasksController.CreateProject))]
        [InlineData(nameof(TasksController.DeleteUser))]
        public void YonetimIslemleri_YetkiFiltresi_SadeceAdmin(string methodName)
        {
            var method = typeof(TasksController).GetMethod(methodName)!;

            Assert.Contains(method.GetCustomAttributes<AuthorizeAttribute>(), a => a.Roles == "Admin");
        }

        [Fact]
        public async Task DeleteApi_VarOlanGorev_SilerVeOkDoner()
        {
            var seed = await SeedAsync();
            var controller = CreateController(seed.Context, seed.Admin);

            var result = await controller.DeleteApi(seed.Task.Id);

            Assert.IsType<OkObjectResult>(result);
            Assert.Empty(seed.Context.Tasks);
        }

        [Fact]
        public async Task CreateUser_Yanit_SifreHashIcermez()
        {
            var seed = await SeedAsync();
            var controller = CreateController(seed.Context, seed.Admin);

            var result = await controller.CreateUser(new CreateUserDto
            {
                Name = "Yeni",
                Email = "yeni@example.com",
                Password = "Ornek_Sifre1!"
            });

            var json = JsonSerializer.Serialize(Assert.IsType<OkObjectResult>(result).Value, JsonOptions);
            Assert.DoesNotContain("PasswordHash", json);
            Assert.DoesNotContain("$2", json);
        }

        [Fact]
        public async Task EditApi_Yanit_AtananKullanicininHashiniIcermez()
        {
            var seed = await SeedAsync();
            var controller = CreateController(seed.Context, seed.Personel);

            var result = await controller.EditApi(seed.Task.Id, UpdateDto(seed, 1));

            var json = JsonSerializer.Serialize(Assert.IsType<OkObjectResult>(result).Value, JsonOptions);
            Assert.DoesNotContain("gizli-hash", json);
        }

        [Theory]
        [InlineData("Guclu_Sifre1", true)]
        [InlineData("Kisa1!", false)]
        [InlineData("kucukharf_1", false)]
        [InlineData("BUYUKHARF_1", false)]
        [InlineData("Rakamsiz_Sifre", false)]
        [InlineData("OzelKarakter1", false)]
        public void ValidatePassword_KurallariUygular(string password, bool valid)
        {
            Assert.Equal(valid, AccountController.ValidatePassword(password) == null);
        }
    }
}
