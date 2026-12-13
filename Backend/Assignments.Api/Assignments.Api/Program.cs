using System.Diagnostics;
using Assignments.Api.BackgroundServices;
using Assignments.Api.Configuration;
using Assignments.Api.Data;
using Assignments.Api.Middleware;
using Assignments.Api.Options;
using Assignments.Core.Interfaces;
using Assignments.Core.Services;
using Assignments.Infrastructure.Persistence;
using Assignments.Infrastructure.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var problemDetails = new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred.",
                Detail = "See the errors property for details.",
                Instance = context.HttpContext.Request.Path
            };

            problemDetails.Extensions["traceId"] =
                Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;

            return new BadRequestObjectResult(problemDetails)
            {
                ContentTypes = { "application/problem+json" }
            };
        };
    });

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
        context.ProblemDetails.Extensions["traceId"] =
            Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
    };
});

builder.Services.AddConfiguredCors(builder.Configuration);
builder.Services.AddJwtSecurity();

builder.Services
    .AddOptions<ArchiveSettings>()
    .Bind(builder.Configuration.GetSection(ArchiveSettings.SectionName))
    .Validate(
        settings => settings.CheckIntervalMinutes > 0,
        "ArchiveSettings:CheckIntervalMinutes must be greater than zero.")
    .ValidateOnStart();

builder.Services
    .AddOptions<SeedDataSettings>()
    .Bind(builder.Configuration.GetSection(SeedDataSettings.SectionName));

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

builder.Services.AddDbContext<AssignmentsDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddScoped<IAssignmentRepository, AssignmentRepository>();
builder.Services.AddScoped<ITaskTypeRepository, TaskTypeRepository>();
builder.Services.AddScoped<IAssignmentService, AssignmentService>();
builder.Services.AddScoped<ITaskTypeService, TaskTypeService>();
builder.Services.AddScoped<IArchiveService, ArchiveService>();
builder.Services.AddScoped<DevelopmentDataSeeder>();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddHostedService<AssignmentArchiveWorker>();

builder.Services.AddApiDocumentation();

var app = builder.Build();

await app.SeedDevelopmentDataAsync();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseRouting();
app.UseCors(PolicyNames.AngularClient);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
