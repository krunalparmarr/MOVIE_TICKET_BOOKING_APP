using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShowService.BackgroundServices;
using ShowService.Data;
using ShowService.Domain;
using ShowService.Middleware;
using ShowService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(kv => kv.Value is { Errors.Count: > 0 })
            .ToDictionary(
                kv => kv.Key,
                kv => kv.Value!.Errors
                    .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage)
                    .ToArray());

        var problem = new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation failed",
            Detail = "One or more validation errors occurred."
        };
        problem.Extensions["code"] = "ValidationFailed";
        problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
        return new BadRequestObjectResult(problem);
    };
});

var connectionString = builder.Configuration.GetConnectionString("ShowDb")
    ?? throw new InvalidOperationException("Connection string 'ShowDb' is not configured.");

builder.Services.AddDbContext<ShowDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.Configure<ShowOptions>(builder.Configuration.GetSection(ShowOptions.SectionName));
builder.Services.AddScoped<SeatHoldService>();
builder.Services.AddHostedService<ExpiredHoldCleanupService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

const string corsPolicy = "AngularDev";
builder.Services.AddCors(options => options.AddPolicy(corsPolicy, policy =>
    policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(corsPolicy);
app.MapControllers();

await DbInitializer.InitializeAsync(app.Services, app.Logger);

app.Run();
