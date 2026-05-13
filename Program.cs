using Castle.DynamicProxy;
using Lab6.Data;
using Lab6.Interceptors;
using Lab6.Logging;
using Lab6.Middlewares;
using Lab6.Repositories;
using Lab6.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, _, loggerConfiguration) =>
{
    var filePath = context.Configuration["Serilog:File:Path"] ?? "logs/app-.clef";
    var auditPath = context.Configuration["Serilog:File:AuditPath"] ?? "logs/audit-.clef";
    var retainedFileCountLimit = context.Configuration.GetValue<int?>("Serilog:File:RetainedFileCountLimit") ?? 30;
    var fileSizeLimitBytes = context.Configuration.GetValue<long?>("Serilog:File:FileSizeLimitBytes") ?? 52_428_800;
    var seqUrl = context.Configuration["SEQ_URL"]
        ?? context.Configuration["Seq:ServerUrl"]
        ?? "http://localhost:5341";
    var defaultLevel = context.HostingEnvironment.IsDevelopment()
        ? LogEventLevel.Debug
        : LogEventLevel.Information;

    loggerConfiguration
        .MinimumLevel.Is(defaultLevel)
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("System", LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithEnvironmentName()
        .Enrich.WithThreadId()
        .Enrich.WithProcessId()
        .Enrich.WithProperty("ApplicationName", context.Configuration["Serilog:ApplicationName"] ?? "ProjectManagementAPI")
        .Enrich.With<SensitiveDataMaskingEnricher>()
        .WriteTo.Console(restrictedToMinimumLevel: context.HostingEnvironment.IsDevelopment() ? LogEventLevel.Debug : LogEventLevel.Warning)
        .WriteTo.Async(configure => configure.File(
            formatter: new CompactJsonFormatter(),
            path: filePath,
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: retainedFileCountLimit,
            fileSizeLimitBytes: fileSizeLimitBytes,
            rollOnFileSizeLimit: true,
            shared: true))
        .WriteTo.Seq(seqUrl, restrictedToMinimumLevel: LogEventLevel.Information)
        .WriteTo.Logger(auditLogger => auditLogger
            .Filter.ByIncludingOnly(logEvent => logEvent.Properties.ContainsKey("IsAuditEvent"))
            .WriteTo.Async(configure => configure.File(
                formatter: new CompactJsonFormatter(),
                path: auditPath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: retainedFileCountLimit,
                fileSizeLimitBytes: fileSizeLimitBytes,
                rollOnFileSizeLimit: true,
                shared: true)));
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? builder.Configuration["DATABASE_CONNECTION_STRING"]
    ?? throw new InvalidOperationException("Database connection string is not configured.");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITaskRepository, TaskRepository>();
builder.Services.AddScoped<ICommentRepository, CommentRepository>();

builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<ICommentService, CommentService>();

builder.Services.AddSingleton<IProxyGenerator, ProxyGenerator>();
builder.Services.AddSingleton<ValidationInterceptor>();
builder.Services.AddSingleton<PerformanceInterceptor>();
builder.Services.AddSingleton<MethodLoggingInterceptor>();

builder.Services.Decorate<ITaskService>((inner, provider) =>
{
    var proxyGenerator = provider.GetRequiredService<IProxyGenerator>();
    var interceptors = new IInterceptor[]
    {
        provider.GetRequiredService<ValidationInterceptor>(),
        provider.GetRequiredService<PerformanceInterceptor>(),
        provider.GetRequiredService<MethodLoggingInterceptor>()
    };

    return proxyGenerator.CreateInterfaceProxyWithTarget<ITaskService>(inner, interceptors);
});

builder.Services.Decorate<ICommentService>((inner, provider) =>
{
    var proxyGenerator = provider.GetRequiredService<IProxyGenerator>();
    var interceptors = new IInterceptor[]
    {
        provider.GetRequiredService<ValidationInterceptor>(),
        provider.GetRequiredService<PerformanceInterceptor>(),
        provider.GetRequiredService<MethodLoggingInterceptor>()
    };

    return proxyGenerator.CreateInterfaceProxyWithTarget<ICommentService>(inner, interceptors);
});


builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();
app.UseMiddleware<PerformanceLoggingMiddleware>();

app.UseAuthorization();
app.MapControllers();

app.Run();


