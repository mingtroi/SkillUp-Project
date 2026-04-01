using Microsoft.EntityFrameworkCore;
using SkillUp.Infrastructure.Data;
using SkillUp.Infrastructure.Repositories;
using SkillUp.Application.Interfaces;
using SkillUp.Application.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using AutoMapper;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel to use PORT from environment (for Render.com)
// Render automatically sets PORT env var, use it or default to 8080
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port))
{
    builder.WebHost.UseUrls($"http://+:{port}");
}
// If PORT is not set, let ASP.NET Core use default (useful for local development)

// Add services to the container.
builder.Services.AddDbContext<SkillUpDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),
        b => b.MigrationsAssembly("SkillUp.Infrastructure")));

// Register repositories and services
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<ILearningPathService, LearningPathService>();
builder.Services.AddScoped<ILearningPathItemService, LearningPathItemService>();
builder.Services.AddScoped<ILearningPathEnrollmentService, LearningPathEnrollmentService>();
builder.Services.AddScoped<IProgressService, ProgressService>();
builder.Services.AddScoped<ILessonService, LessonService>();
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
builder.Services.AddScoped<IQuizService, QuizService>();
builder.Services.AddScoped<IFeedbackService, FeedbackService>();
builder.Services.AddScoped<ICommentService, CommentService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();
builder.Services.AddScoped<ILookupService, LookupService>();
builder.Services.AddScoped<ISubLessonService, SubLessonService>();
builder.Services.AddScoped<IEmailService, SendGridEmailService>();
builder.Services.AddScoped<ISystemSettingService, SystemSettingService>();

// Add Memory Cache for SystemSettings
builder.Services.AddMemoryCache();

// Configure OpenRouter AI (replacing Gemini)
builder.Services.Configure<SkillUp.Application.Services.OpenRouterOptions>(
    builder.Configuration.GetSection("OpenRouter"));
// Keep GeminiOptions commented for rollback
// builder.Services.Configure<SkillUp.Application.Services.GeminiOptions>(
//     builder.Configuration.GetSection("Gemini"));
builder.Services.AddHttpClient<SkillUp.Application.Services.IAIService, SkillUp.Application.Services.AIService>();

// Chọn một trong hai: Azure Blob Storage hoặc Cloudinary
// Option 1: Dùng Azure Blob Storage (khuyến nghị nếu đã dùng Azure)
builder.Services.AddScoped<IStorageService, AzureBlobStorageService>();

// Option 2: Dùng Cloudinary (uncomment dòng dưới và comment dòng trên)
// builder.Services.AddScoped<IStorageService, CloudinaryStorageAdapter>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Support both camelCase (frontend) and PascalCase (backend)
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;

        // Enums are serialized as integers (0,1,2,3) by default - this is what we want
        // Frontend expects: 0=SingleChoice, 1=MultipleChoice, 2=TrueFalse, 3=Text
    });

// FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddFluentValidationClientsideAdapters();
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

// AutoMapper
builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());

// Add CORS - Allow frontend for testing
var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] {
        "http://localhost:4200",
        "https://localhost:4200",
        "http://localhost:4200/",  // With trailing slash
        "https://localhost:4200/",  // With trailing slash
        "https://skillup.id.vn",
        "https://pc5qpskx-4200.asse.devtunnels.ms"
    };

builder.Services.AddCors(options =>
{
    // Policy for frontend with credentials (HTTP-only cookies)
    options.AddPolicy("AllowSpecificOrigins", policy =>
    {
        policy.WithOrigins(corsOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials(); // Required for HTTP-only cookies
    });
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SkillUp API", Version = "v1" });

    // Include XML comments
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
    }

    // Add JWT Authentication to Swagger
    c.AddSecurityDefinition("Bearer", new()
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new()
    {
        {
            new()
            {
                Reference = new()
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    // Configure file upload support
    c.MapType<IFormFile>(() => new Microsoft.OpenApi.Models.OpenApiSchema
    {
        Type = "string",
        Format = "binary"
    });
});

// JWT Authentication
var jwtSection = builder.Configuration.GetSection("Jwt");
var secret = jwtSection["Secret"]!;
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSection["Issuer"],
        ValidAudience = jwtSection["Audience"],
        IssuerSigningKey = key,
        ClockSkew = TimeSpan.Zero
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
// Enable Swagger in all environments (can be restricted if needed)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SkillUp API v1");
    c.RoutePrefix = "swagger"; // Access at /swagger
});

// Disable HTTPS redirection in production (Render handles HTTPS automatically)
if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// Add CORS - Always use specific origins policy (required for credentials/cookies)
// Cannot use AllowAnyOrigin() when credentials are included (CORS security)
app.UseCors("AllowSpecificOrigins");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Health check endpoint for Render.com
app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    timestamp = DateTime.UtcNow,
    environment = app.Environment.EnvironmentName
}))
    .WithName("HealthCheck")
    .WithTags("Health")
    .AllowAnonymous();

//Apply migrations and seed data
//TODO: Re-enable after fixing connection string
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<SkillUpDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    
    try
    {
        // Apply pending migrations
        logger.LogInformation("Applying database migrations...");
        await context.Database.MigrateAsync();
        logger.LogInformation("Database migrations applied successfully.");
        
        // Seed data
        await SeedData.SeedAsync(context);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while migrating or seeding the database.");
        throw;
    }
}

app.Run();
