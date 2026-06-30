using FastEndpoints;
using FastEndpoints.Swagger;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddProblemDetails();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.SwaggerDocument();

builder.Services.AddOpenApi();

builder.Services.AddFastEndpoints();

var app = builder.Build();

// Serve everything under /api so the app sits cleanly behind the gateway's
// /api prefix (gateway + dev proxy now forward /api/* WITHOUT stripping).
// Result: routes, OpenAPI doc, and Scalar all live under /api, and the
// generated OpenAPI server URL includes /api -> Scalar's "try it" calls the
// correct path through the gateway.
app.UsePathBase("/api");

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapDefaultEndpoints();

app.UseFastEndpoints();

app.UseSwaggerGen(options =>
{
    options.Path = "/openapi/{documentName}.json";
});
app.MapScalarApiReference();

app.Run();
