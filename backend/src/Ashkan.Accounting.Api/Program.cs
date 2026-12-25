using System.Text;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Identity;
using Ashkan.Accounting.Api.Reporting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.Configure<Ashkan.Accounting.Api.Notifications.EmailOptions>(builder.Configuration.GetSection("Email"));
var emailProvider = builder.Configuration["Email:Provider"] ?? "Smtp";
if (emailProvider.Equals("Smtp", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddTransient<Ashkan.Accounting.Api.Notifications.IEmailSender, Ashkan.Accounting.Api.Notifications.SmtpEmailSender>();
else if (emailProvider.Equals("SendGrid", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddHttpClient("sendgrid", client => client.Timeout = TimeSpan.FromSeconds(30));
    builder.Services.AddTransient<Ashkan.Accounting.Api.Notifications.IEmailSender, Ashkan.Accounting.Api.Notifications.SendGridEmailSender>();
}
else
    throw new InvalidOperationException($"Unsupported Email:Provider '{emailProvider}'. Supported values: Smtp, SendGrid.");
builder.Services.AddSingleton<Ashkan.Accounting.Api.Notifications.EmailTemplateRenderer>();

builder.Services.AddHttpClient("webhooks", client => { client.Timeout = TimeSpan.FromSeconds(15); }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<ReportViewerTicketService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHostedService<Ashkan.Accounting.Api.Workflow.WorkflowSlaMonitor>();
builder.Services.AddScoped<Ashkan.Accounting.Api.Workflow.IBankAccountingJobProcessor, Ashkan.Accounting.Api.Workflow.BankAccountingJobProcessor>();
builder.Services.AddHostedService<Ashkan.Accounting.Api.Workflow.BankAccountingAutomationWorker>();
builder.Services.AddSingleton<Ashkan.Accounting.Api.Workflow.IAccountingOutboxHandler, Ashkan.Accounting.Api.Workflow.AuditLogOutboxHandler>();
builder.Services.AddScoped<Ashkan.Accounting.Api.Workflow.IAccountingOutboxHandler, Ashkan.Accounting.Api.Workflow.WorkflowAutomationActionHandler>();
builder.Services.AddScoped<Ashkan.Accounting.Api.Workflow.IAccountingOutboxHandler, Ashkan.Accounting.Api.Workflow.WebhookOutboxHandler>();
builder.Services.AddScoped<Ashkan.Accounting.Api.Workflow.IAccountingOutboxHandler, Ashkan.Accounting.Api.Workflow.EmailOutboxHandler>();
builder.Services.AddHostedService<Ashkan.Accounting.Api.Workflow.AccountingOutboxDispatcher>();
builder.Services.AddHostedService<Ashkan.Accounting.Api.Workflow.AccountingAutomationScheduler>();
builder.Services.AddHostedService<Ashkan.Accounting.Api.Workflow.EmailCampaignScheduler>();
builder.Services.AddHostedService<Ashkan.Accounting.Api.Security.SecurityDetectionWorker>();
builder.Services.AddHostedService<Ashkan.Accounting.Api.Security.SecurityIncidentSlaWorker>();
builder.Services.AddDbContext<AccountingDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("Accounting")));
builder.Services.AddIdentityCore<AppUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 10; options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true; options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.MaxFailedAccessAttempts = 5; options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddRoles<AppRole>().AddEntityFrameworkStores<AccountingDbContext>().AddSignInManager().AddDefaultTokenProviders();
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Secret) || Encoding.UTF8.GetByteCount(jwt.Secret) < 32)
    throw new InvalidOperationException("Jwt:Secret must be configured with at least 32 bytes. Use user-secrets or environment variables.");
builder.Services.AddScoped<TokenService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters { ValidateIssuer = true, ValidIssuer = jwt.Issuer, ValidateAudience = true, ValidAudience = jwt.Audience, ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)), ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(30), NameClaimType = System.Security.Claims.ClaimTypes.Name, RoleClaimType = System.Security.Claims.ClaimTypes.Role };
});
builder.Services.AddAuthorization();
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"]).AllowAnyHeader().AllowAnyMethod()));
var stimulsoftLicense = Environment.GetEnvironmentVariable("STIMULSOFT_LICENSE_KEY");
if (!string.IsNullOrWhiteSpace(stimulsoftLicense)) Stimulsoft.Base.StiLicense.Key = stimulsoftLicense;
var app = builder.Build();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseHttpsRedirection(); app.UseCors("Frontend"); app.UseAuthentication(); app.UseMiddleware<Ashkan.Accounting.Api.Security.CompanyIpPolicyMiddleware>(); app.UseAuthorization(); app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "Ashkan Accounting API", version = "0.21.0" })).WithName("HealthCheck").WithTags("System");
app.Run();
