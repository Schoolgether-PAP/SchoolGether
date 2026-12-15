using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MySql.Data.MySqlClient;
using SchoolGether.Application.Identity;
using SchoolGether.Application.Audit;
using SchoolGether.Application.Institutions;
using SchoolGether.Domain.Identity;
using SchoolGether.Domain.Institutions;
using SchoolGether.Infrastructure.Identity;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Api.IntegrationTests;

public sealed class IdentityFactory : WebApplicationFactory<Program>
{
    public const string Password = "Test-Only-Password42!";
    private readonly SqliteConnection connection;
    private readonly bool concurrentSqlite;
    private readonly IInstitutionDirectory? institutionDirectory;
    private readonly string? mySqlConnectionString;
    private readonly bool onboardingEnabled;
    private readonly bool supportEnabled;
    private readonly string? migrationTarget;
    private readonly IAuditWriter? auditWriter;
    private readonly Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor[] interceptors;
    private readonly string supportFilesRoot = Path.Combine(Path.GetTempPath(), "schoolgether-support-test-" + Guid.NewGuid().ToString("N"));
    public string PrivateKey { get; }
    public int InstitutionA { get; private set; }
    public int InstitutionB { get; private set; }

    public IdentityFactory(IInstitutionDirectory? institutionDirectory = null, string? mySqlConnectionString = null, bool onboardingEnabled = false, IAuditWriter? auditWriter = null, string? migrationTarget = null, bool supportEnabled = false, bool concurrentSqlite = false, Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor[]? interceptors = null)
    {
        this.interceptors = interceptors ?? [];
        this.concurrentSqlite = concurrentSqlite;
        if (concurrentSqlite) Directory.CreateDirectory(supportFilesRoot);
        connection = new SqliteConnection(concurrentSqlite ? $"Data Source={Path.Combine(supportFilesRoot, "database.sqlite")};Pooling=False;Default Timeout=10" : "Data Source=:memory:");
        this.institutionDirectory = institutionDirectory;
        this.migrationTarget = migrationTarget;
        this.onboardingEnabled = onboardingEnabled;
        this.supportEnabled = supportEnabled;
        this.auditWriter = auditWriter;
        this.mySqlConnectionString = mySqlConnectionString;
        if (mySqlConnectionString is null)
        {
            connection.Open();
            // SQLite só normaliza ASCII por omissão; alinhar o lower SQL com Unicode do MySQL.
            connection.CreateFunction<string?, string?>("lower", value => value?.ToLowerInvariant(), isDeterministic: true);
        }
        else
        {
            var settings = new MySqlConnectionStringBuilder(mySqlConnectionString);
            if (settings.Database != "schoolgether_test_identity" ||
                settings.Server is not ("localhost" or "127.0.0.1"))
                throw new ArgumentException("O teste MySQL exige a base schoolgether_test_identity num servidor local.");
        }
        using var rsa = RSA.Create(2048);
        PrivateKey = rsa.ExportRSAPrivateKeyPem();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Logging:EventLog:LogLevel:Default"] = "None", ["Jwt:PrivateKeyPem"] = PrivateKey, ["Onboarding:Enabled"] = onboardingEnabled.ToString(), ["Support:Enabled"] = supportEnabled.ToString(), ["Support:FilesRoot"] = supportFilesRoot, ["ProfilePhotos:FilesRoot"] = Path.Combine(supportFilesRoot, "profile-photos") }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<SchoolGetherDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<SchoolGetherDbContext>>();
            services.AddDbContext<SchoolGetherDbContext>(options =>
            {
                options.AddInterceptors(interceptors);
                if (mySqlConnectionString is null) { if (concurrentSqlite) options.UseSqlite(connection.ConnectionString); else options.UseSqlite(connection); }
                else options.UseMySQL(mySqlConnectionString);
            });
            if (auditWriter is not null)
            {
                services.RemoveAll<IAuditWriter>();
                services.AddSingleton<IAuditWriter>(auditWriter);
            }
            if (institutionDirectory is not null)
            {
                services.RemoveAll<IInstitutionDirectory>();
                services.AddSingleton<IInstitutionDirectory>(institutionDirectory);
            }
        });
    }

    public async Task SeedAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>();
        if (mySqlConnectionString is null) await db.Database.EnsureCreatedAsync();
        else await db.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>().MigrateAsync(migrationTarget);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var platform = new ApplicationUser { UserName = "platform@example.test", Email = "platform@example.test",
            Name = "Plataforma", IsPlatformAdmin = true, LockoutEnabled = true };
        platform.PromoteMaster();
        Assert.True((await users.CreateAsync(platform, Password)).Succeeded);
        var a = new Institution("Instituição A", platform.Id);
        var b = new Institution("Instituição B", platform.Id);
        db.Institutions.AddRange(a, b);
        await db.SaveChangesAsync();
        InstitutionA = a.Id;
        InstitutionB = b.Id;
        // Contexto explícito do administrador para preparar os dados, sem contornar a guarda de escrita.
        await using var seedDb = new SchoolGetherDbContext(
            scope.ServiceProvider.GetRequiredService<DbContextOptions<SchoolGetherDbContext>>(), new SeedAccount(platform.Id));
        foreach (var (email, institution, role) in new[] {
            ("admin-a@example.test", a.Id, AccountRole.InstitutionAdmin),
            ("admin-b@example.test", b.Id, AccountRole.InstitutionAdmin),
            ("student-a@example.test", a.Id, AccountRole.Student),
            ("teacher-a@example.test", a.Id, AccountRole.Teacher),
            ("student-b@example.test", b.Id, AccountRole.Student) })
        {
            var user = new ApplicationUser { UserName = email, Email = email, Name = email, LockoutEnabled = true };
            Assert.True((await users.CreateAsync(user, Password)).Succeeded);
            seedDb.Members.Add(new InstitutionMember(user.Id, institution, email, role, platform.Id));
        }
        await seedDb.SaveChangesAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) { connection.Dispose(); DeleteSupportTestFiles(); }
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await connection.DisposeAsync();
        DeleteSupportTestFiles();
    }

    private void DeleteSupportTestFiles()
    {
        var absolute = Path.GetFullPath(supportFilesRoot);
        var parent = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
        if (Path.GetDirectoryName(absolute) != parent || !Path.GetFileName(absolute).StartsWith("schoolgether-support-test-", StringComparison.Ordinal))
            throw new InvalidOperationException("UnsafeTestCleanup");
        if (Directory.Exists(absolute)) Directory.Delete(absolute, recursive: true);
    }
    private sealed class SeedAccount(int userId) : ICurrentAccount
    {
        public int? UserId => userId;
        public int? InstitutionId => null;
        public string? Role => nameof(AccountRole.PlatformAdmin);
    }
}
