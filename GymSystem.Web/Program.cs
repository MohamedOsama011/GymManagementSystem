using GymSystem.BLL.Services.Implementations;
using GymSystem.BLL.Services.Interfaces;
using GymSystem.DAL.Data;
using GymSystem.DAL.UnitOfWork.Implementations;
using GymSystem.DAL.UnitOfWork.Interfaces;
using GymSystem.Web.BackgroundJobs;
using GymSystem.Web.Configuration;
using GymSystem.Web.Hubs;
using GymSystem.Web.Infrastructure.Email;
using GymSystem.Web.Infrastructure.Photos;
using GymSystem.Web.Infrastructure.RealTime;
using GymSystem.Web.Security;
using Hangfire;
using Hangfire.Dashboard;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;

namespace GymSystem.Web
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            Log.Logger = new LoggerConfiguration()
                .WriteTo.Console()
                .CreateBootstrapLogger();

            try
            {
                var builder = WebApplication.CreateBuilder(args);

                var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

                builder.Host.UseSerilog((context, services, configuration) => configuration
                    .ReadFrom.Configuration(context.Configuration)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext());

                // Add services to the container.
                builder.Services.AddControllersWithViews();
                builder.Services.AddSignalR();

                // DataBase
                builder.Services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlServer(connectionString));

                // Identity
                builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
                    {
                        options.Password.RequireDigit = true;
                        options.Password.RequiredLength = 8;
                        options.Password.RequireNonAlphanumeric = false;
                        options.Password.RequireUppercase = false;
                        options.User.RequireUniqueEmail = true;
                        options.Lockout.MaxFailedAccessAttempts = 5;
                        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                        options.Lockout.AllowedForNewUsers = true;
                    })
                    .AddEntityFrameworkStores<AppDbContext>()
                    .AddDefaultTokenProviders();

                // Cookie settings
                builder.Services.ConfigureApplicationCookie(options =>
                {
                    options.LoginPath = "/Account/Login";
                    options.AccessDeniedPath = "/Account/AccessDenied";
                    options.ExpireTimeSpan = TimeSpan.FromHours(8);
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SameSite = SameSiteMode.Lax;

                    // SignalR clients expect 401/403 instead of an HTML login redirect.
                    options.Events.OnRedirectToLogin = context =>
                    {
                        if (context.Request.Path.StartsWithSegments("/hubs"))
                        {
                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            return Task.CompletedTask;
                        }

                        context.Response.Redirect(context.RedirectUri);
                        return Task.CompletedTask;
                    };

                    options.Events.OnRedirectToAccessDenied = context =>
                    {
                        if (context.Request.Path.StartsWithSegments("/hubs"))
                        {
                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            return Task.CompletedTask;
                        }

                        context.Response.Redirect(context.RedirectUri);
                        return Task.CompletedTask;
                    };
                });

                builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
                builder.Services.AddScoped<IMemberService, MemberService>();
                builder.Services.AddScoped<ITrainerService, TrainerService>();
                builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
                builder.Services.AddScoped<IGymClassService, GymClassService>();
                builder.Services.AddScoped<IAttendanceService, AttendanceService>();
                builder.Services.AddScoped<IDashboardService, DashboardService>();
                builder.Services.AddScoped<IPhotoService, PhotoService>();
                builder.Services.AddScoped<IRealtimeNotifier, SignalRRealtimeNotifier>();

                // Background jobs & email
                builder.Services.Configure<BackgroundJobSettings>(builder.Configuration.GetSection("BackgroundJobs"));
                builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
                builder.Services.AddScoped<IEmailService, SmtpEmailService>();
                builder.Services.AddScoped<ExpireOverdueSubscriptionsJob>();
                builder.Services.AddScoped<SubscriptionExpiryReminderJob>();

                builder.Services.AddHangfire(config => config
                    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                    .UseSimpleAssemblyNameTypeSerializer()
                    .UseRecommendedSerializerSettings()
                    .UseSqlServerStorage(connectionString, new SqlServerStorageOptions
                    {
                        CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                        SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                        QueuePollInterval = TimeSpan.FromSeconds(15),
                        UseRecommendedIsolationLevel = true,
                        DisableGlobalLocks = true
                    }));
                builder.Services.AddHangfireServer();

                var app = builder.Build();

                // Apply pending migrations and seed the database on startup.
                // This runs before Hangfire initializes its storage (which requires the database to exist).
                using (var scope = app.Services.CreateScope())
                {
                    var services = scope.ServiceProvider;
                    var logger = services.GetRequiredService<ILogger<Program>>();

                    try
                    {
                        var context = services.GetRequiredService<AppDbContext>();
                        await context.Database.MigrateAsync();

                        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
                        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
                        var seedSection = builder.Configuration.GetSection("SeedAdmin");

                        await DbSeeder.SeedAsync(
                            context,
                            userManager,
                            roleManager,
                            seedSection["Email"],
                            seedSection["Password"],
                            builder.Configuration.GetValue<bool>("SeedDemoData"),
                            logger);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "An error occurred while migrating or seeding the database.");
                        throw;
                    }
                }

                // Configure the HTTP request pipeline.
                if (!app.Environment.IsDevelopment())
                {
                    app.UseExceptionHandler("/Home/Error");
                    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                    app.UseHsts();
                }

                app.UseHttpsRedirection();
                app.UseStaticFiles();

                app.UseSerilogRequestLogging(options =>
                {
                    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
                    options.GetLevel = (httpContext, elapsed, ex) =>
                    {
                        if (ex != null || httpContext.Response.StatusCode >= 500)
                        {
                            return LogEventLevel.Error;
                        }

                        if (elapsed > 500)
                        {
                            return LogEventLevel.Warning;
                        }

                        return LogEventLevel.Information;
                    };
                    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
                    {
                        diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
                        diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);

                        var user = httpContext.User?.Identity?.Name;
                        if (!string.IsNullOrEmpty(user))
                        {
                            diagnosticContext.Set("User", user);
                        }
                    };
                });

                app.UseRouting();

                app.UseAuthentication();
                app.UseAuthorization();

                app.UseHangfireDashboard("/hangfire", new DashboardOptions
                {
                    Authorization = new[] { new HangfireAdminAuthorizationFilter() },
                    DashboardTitle = "Gym Management - Background Jobs"
                });

                app.MapHub<DashboardHub>("/hubs/dashboard");

                app.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");

                // Register (or update) recurring Hangfire jobs. AddOrUpdate is idempotent across restarts.
                using (var scope = app.Services.CreateScope())
                {
                    var services = scope.ServiceProvider;
                    var logger = services.GetRequiredService<ILogger<Program>>();
                    var jobSettings = services.GetRequiredService<IOptions<BackgroundJobSettings>>().Value;
                    var recurringJobManager = services.GetRequiredService<IRecurringJobManager>();
                    var recurringJobOptions = new RecurringJobOptions
                    {
                        TimeZone = TimeZoneInfo.Local
                    };

                    recurringJobManager.AddOrUpdate<ExpireOverdueSubscriptionsJob>(
                        "expire-overdue-subscriptions",
                        job => job.ExecuteAsync(),
                        jobSettings.ExpireOverdueCron,
                        recurringJobOptions);

                    recurringJobManager.AddOrUpdate<SubscriptionExpiryReminderJob>(
                        "subscription-expiry-reminders",
                        job => job.ExecuteAsync(),
                        jobSettings.ReminderCron,
                        recurringJobOptions);

                    logger.LogInformation(
                        "Registered Hangfire recurring jobs: {ExpireJob} ({ExpireCron}), {ReminderJob} ({ReminderCron})",
                        "expire-overdue-subscriptions",
                        jobSettings.ExpireOverdueCron,
                        "subscription-expiry-reminders",
                        jobSettings.ReminderCron);
                }

                await app.RunAsync();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Application terminated unexpectedly");
                throw;
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}
