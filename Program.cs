using System.Text.Json;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.Mvc;
using Azure.Identity;
using Azure.AI.OpenAI;

// Add Swagger services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "EvalSphere API", Version = "v1" });
    c.Description = "Language Model Benchmarking API for Azure OpenAI deployments";
    c.TagActionsBy(api => api.ControllerName);
});

var builder = WebApplication.CreateBuilder(args);

// ===== Application Insights =====
builder.Services.AddApplicationInsightsTelemetry();

// ===== Azure OpenAI Configuration =====
var openAIEndpoint = builder.Configuration["AzureOpenAI:Endpoint"];
var openAIKey = builder.Configuration["AzureOpenAI:Key"];

builder.Services.AddSingleton(_ =>
{
    AzureOpenAIClient client;
    if (!string.IsNullOrEmpty(openAIKey))
    {
        var credential = new Azure.KeyCredential(openAIKey);
        client = new AzureOpenAIClient(new Uri(openAIEndpoint), credential);
    }
    else
    {
        // Use Azure Managed Identity or Azure CLI token
        client = new AzureOpenAIClient(new Uri(openAIEndpoint));
    }
    return client;
});

builder.Services.Configure<AzureOpenAIOptions>(options =>
{
    options.DeploymentName = builder.Configuration["AzureOpenAI:DeploymentName"] ?? "gpt-4o";
});

// ===== API Controllers =====
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    });

// ===== CORS for frontend integration =====
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder.AllowAnyOrigin()
               .AllowAnyMethod()
               .AllowAnyHeader();
    });
});

var app = builder.Build();

// ===== Middleware Pipeline =====
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseCors("AllowAll");
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "EvalSphere API V1");
    });
}
else
{
    app.UseExceptionHandler("/api/error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// ===== Health Check =====
app.MapGet("/api/health", () => new { status = "OK", timestamp = DateTime.UtcNow });

// ===== Root endpoint =====
app.MapGet("/", () => new { message = "EvalSphere API is running", version = "1.0.0" });

app.Run("http://0.0.0.0:5000");