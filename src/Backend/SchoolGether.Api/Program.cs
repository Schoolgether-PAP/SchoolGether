using SchoolGether.Infrastructure.Coursework;
using SchoolGether.Infrastructure.Conversations;
using SchoolGether.Infrastructure.Learning;
using SchoolGether.Infrastructure.Calendar;
using SchoolGether.Api.Calendar;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using SchoolGether.Api;
using SchoolGether.Api.Diagnostics;
using SchoolGether.Api.Identity;
using SchoolGether.Api.Platform;
using SchoolGether.Infrastructure.Persistence;
using SchoolGether.Infrastructure.Billing;
using SchoolGether.Api.Onboarding;
using SchoolGether.Api.Support;
using SchoolGether.Api.Academic;
using SchoolGether.Infrastructure.Academic;

var bootstrap = args.Contains("--bootstrap-admin");
var setupKey = args.Contains("--setup-identity-key");
var promoteMaster = args.Contains("--promote-master");
var reconcileLearningFiles = args.Contains("--reconcile-learning-files");
var builder = WebApplication.CreateBuilder(args.Where(arg => arg is not ("--bootstrap-admin" or "--setup-identity-key" or "--promote-master" or "--reconcile-learning-files")).ToArray());

if (builder.Configuration.GetValue<bool>("LearningFiles:Enabled"))
{
    var fileRoot = builder.Configuration["LearningFiles:Root"];
    if (string.IsNullOrWhiteSpace(fileRoot) || !Path.IsPathFullyQualified(fileRoot)) throw new InvalidOperationException("LearningFiles:Root exige uma pasta privada absoluta.");
    var privateRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(fileRoot));
    var publicRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(builder.Environment.WebRootPath ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot")));
    var applicationRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(builder.Environment.ContentRootPath));
    if (privateRoot.Equals(publicRoot, StringComparison.OrdinalIgnoreCase) || privateRoot.StartsWith(publicRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || privateRoot.Equals(applicationRoot, StringComparison.OrdinalIgnoreCase) || privateRoot.StartsWith(applicationRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || privateRoot == Path.GetPathRoot(privateRoot))
        throw new InvalidOperationException("LearningFiles:Root deve ficar fora da aplicação e da raiz pública e não pode ser a raiz do volume.");
}

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddControllers(options => { options.Filters.Add<AdministrativeValidationAuditFilter>(); options.Filters.Add<AcademicValidationAuditFilter>(); }).ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var messages = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<ApiMessages>>();
        foreach (var entry in context.ModelState.Values)
            if (entry.Errors.Count > 0)
            {
                entry.Errors.Clear();
                entry.Errors.Add(messages["InvalidField"]);
            }
        var problem = new ValidationProblemDetails(context.ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = messages["ValidationFailed"],
            Instance = context.HttpContext.Request.Path
        };
        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
        var result = new BadRequestObjectResult(problem);
        result.ContentTypes.Add("application/problem+json");
        return result;
    };
});
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>(
    "mysql", failureStatus: HealthStatus.Unhealthy, tags: ["ready"], timeout: TimeSpan.FromSeconds(5));
builder.Services.AddApiIdentity();
builder.Services.AddBillingModule();
builder.Services.AddApiOnboarding();
builder.Services.AddApiSupport();
builder.Services.AddAcademicModule();
builder.Services.AddCalendarModule();
builder.Services.AddLearningPlans();
builder.Services.AddLearningMaterials();
builder.Services.AddConversations();
builder.Services.AddCoursework();
builder.Services.AddExceptionHandler<SchoolGether.Api.Coursework.CourseworkExceptionHandler>();
builder.Services.AddExceptionHandler<SchoolGether.Api.Learning.LearningMaterialExceptionHandler>();
builder.Services.AddExceptionHandler<CalendarExceptionHandler>();
builder.Services.AddScoped<AcademicRefusalAudit>();
builder.Services.AddExceptionHandler<AcademicExceptionHandler>();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        var messages = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<ApiMessages>>();
        context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
        context.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
        context.ProblemDetails.Title = context.ProblemDetails.Status switch
        {
            StatusCodes.Status404NotFound => messages["NotFound"],
            StatusCodes.Status405MethodNotAllowed => messages["MethodNotAllowed"],
            StatusCodes.Status500InternalServerError => messages["UnexpectedError"],
            StatusCodes.Status429TooManyRequests => messages["TooManyRequests"],
            StatusCodes.Status413PayloadTooLarge when context.ProblemDetails.Title is null => messages["SignupBodyTooLarge"],
            StatusCodes.Status401Unauthorized when context.ProblemDetails.Title is null or "Unauthorized" => messages["InvalidSession"],
            StatusCodes.Status403Forbidden when context.ProblemDetails.Title is null or "Forbidden" => messages["Forbidden"],
            _ => context.ProblemDetails.Title
        };
        if (context.ProblemDetails.Status == StatusCodes.Status500InternalServerError)
        {
            context.ProblemDetails.Detail = null;
        }
    };
});

builder.Services.AddCors();
builder.Services.AddOptions<CorsOptions>().Configure<IConfiguration>((options, configuration) =>
    options.AddDefaultPolicy(policy => policy.WithOrigins(configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
        .AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

if (reconcileLearningFiles)
{
    await using var scope = app.Services.CreateAsyncScope();
    var removed = await scope.ServiceProvider.GetRequiredService<LearningFileCleanup>().RunOnceAsync(CancellationToken.None);
    Console.WriteLine($"Ficheiros sem referência removidos: {removed}");
    return;
}

if (promoteMaster)
{
    if (!await MasterSetupConsole.RunAsync(app.Services, app.Environment.IsDevelopment(), Console.In, Console.Out, CancellationToken.None))
        Environment.ExitCode = 1;
    return;
}

if (bootstrap || setupKey)
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("O assistente inicial só está disponível em Development.");
    if (setupKey) await IdentitySetupConsole.RunAsync(app.Configuration, app.Environment.ContentRootPath,
        app.Services.GetRequiredService<IStringLocalizer<ApiMessages>>());
    else await BootstrapConsole.RunAsync(app.Services);
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("../openapi/v1.json", "SchoolGether API v1");
        options.DocumentTitle = "SchoolGether API";
    });
}
else
{
    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseSupportLiveOriginGuard();
app.UseCors();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api/v1/onboarding"))
        context.Response.Headers.CacheControl = "no-store";
    await next(context);
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseOnboardingBodyLimit();

app.MapControllers();
app.MapSupportLive();

app.Run();

// Permite que os testes iniciem a API com WebApplicationFactory.
public partial class Program;
