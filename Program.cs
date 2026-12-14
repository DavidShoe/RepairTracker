using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Configuration;
using Microsoft.Extensions.Options;

using RepairTracker.DBModels;
using System.Collections;
using System.Configuration;
using System.Diagnostics;
using RepairTracker.Areas.Identity.Data;

internal class Program
{
    private static void DumpAllEnvVariables(ILogger<Program> logger, IDictionary envVariables)
    {
        foreach (var envVar in envVariables.Cast<DictionaryEntry>())
        {
            logger.LogError($"{envVar.Key}"); // : {envVar.Value}
            logger.LogError($"\r\n");
        }
    }

    private static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Configuration.AddEnvironmentVariables();

        // Add logging services
  
        builder.Logging.AddConsole();

        // Obtain the logger factory from the service provider
        using var loggerFactory = LoggerFactory.Create(loggingBuilder =>
        {
            loggingBuilder.ClearProviders();
            loggingBuilder.AddConsole();
            loggingBuilder.AddDebug();
            loggingBuilder.AddConfiguration();
            loggingBuilder.SetMinimumLevel(LogLevel.Debug);
        });
        var logger = loggerFactory.CreateLogger<Program>();
        var connectionString = "";

        // Check if the environment is Production
        if (builder.Environment.IsProduction())
        {
            logger.LogDebug("I am in production");

            logger.LogDebug("reading GetEnvironmentVariable...");

            // Try the azure connection environment variable
            connectionString = Environment.GetEnvironmentVariable("SQLAZURECONNSTR_AZURE_SQL_CONNECTIONSTRING")!;
            if (string.IsNullOrEmpty(connectionString))
            {
                connectionString = builder.Configuration["AZURESQLCONNECTIONSTRING"];
            }
            else
            {
                logger.Log(LogLevel.Information, "SQLAZURECONNSTR_AZURE_SQL_CONNECTIONSTRING found");
            }

            if (string.IsNullOrEmpty(connectionString))
            {
                connectionString = builder.Configuration.GetConnectionString("AZURESQLCONNECTIONSTRING");
            }
            else
            {
                logger.Log(LogLevel.Information, " builder.Configuration.GetConnectionString AZURESQLCONNECTIONSTRING found");
            }

            if (string.IsNullOrEmpty(connectionString))
            {
                logger.LogError("Unable to find a connection string.");

                logger.LogError("# Environmental Variables \r\n");
                DumpAllEnvVariables(logger, Environment.GetEnvironmentVariables());

                throw new InvalidOperationException("Unable to find a connection string.");
            }
        }
        else
        {
            logger.LogDebug("I am in development");
            connectionString = "server=DEVX1\\SQLEXPRESS01;database=RepairTrackerAzure; Integrated Security=True;Connect Timeout=30;Encrypt=True;Trust Server Certificate=True;Application Intent=ReadWrite;Multi Subnet Failover=False";
//            connectionString = "server=DEVX1//SQLEXPRESS01; Initial Catalog = RepairTrackerAzure; Integrated Security = True; Trust Server Certificate = True";
            //connectionString = builder.Configuration["RepairTracker:ConnectionStrings:DevAzureConnection"];
            //connectionString = builder.Configuration["RepairTracker:ConnectionStrings:ProdAzureConnection"];

            if (string.IsNullOrEmpty(connectionString))
            {
                throw new InvalidOperationException("Local secret is not set.");
            }
        }

        builder.Services.AddDbContext<GameRepairContext>(options =>
            options.UseSqlServer(connectionString));

        // Add Identity DbContext
        builder.Services.AddDbContext<RepairTrackerIdentityContext>(options =>
            options.UseSqlServer(connectionString));

        // Add Identity services
        builder.Services.AddDefaultIdentity<RepairTrackerUser>(options => options.SignIn.RequireConfirmedAccount = true)
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<RepairTrackerIdentityContext>();

        var microsoftClientId = builder.Configuration["Authentication:Microsoft:ClientId"];
        var microsoftClientSecret = builder.Configuration["Authentication:Microsoft:ClientSecret"];
        var facebookAppId = builder.Configuration["Authentication:Facebook:AppId"];
        var facebookAppSecret = builder.Configuration["Authentication:Facebook:AppSecret"];
        var emailEndpoint = builder.Configuration["Email:CommunicationServicesEndpoint"];
        var emailSenderAddress = builder.Configuration["Email:SenderAddress"];

        if (builder.Environment.IsProduction())
        {
            var requiredSettings = new Dictionary<string, string?>
            {
                ["Authentication:Microsoft:ClientId"] = microsoftClientId,
                ["Authentication:Microsoft:ClientSecret"] = microsoftClientSecret,
                ["Authentication:Facebook:AppId"] = facebookAppId,
                ["Authentication:Facebook:AppSecret"] = facebookAppSecret,
                ["Email:CommunicationServicesEndpoint"] = emailEndpoint,
                ["Email:SenderAddress"] = emailSenderAddress
            };

            var missingSettings = requiredSettings
                .Where(setting => string.IsNullOrWhiteSpace(setting.Value))
                .Select(setting => setting.Key)
                .ToArray();

            if (missingSettings.Length > 0)
            {
                throw new InvalidOperationException(
                    $"Production authentication/email configuration is incomplete. Set: {string.Join(", ", missingSettings)}");
            }
        }

        var authentication = builder.Services.AddAuthentication();
        if (!string.IsNullOrWhiteSpace(microsoftClientId) && !string.IsNullOrWhiteSpace(microsoftClientSecret))
        {
            authentication.AddMicrosoftAccount(options =>
            {
                options.ClientId = microsoftClientId;
                options.ClientSecret = microsoftClientSecret;
                options.AuthorizationEndpoint = "https://login.microsoftonline.com/consumers/oauth2/v2.0/authorize";
                options.TokenEndpoint = "https://login.microsoftonline.com/consumers/oauth2/v2.0/token";
            });
        }
        else
        {
            logger.LogWarning("Microsoft account sign-in is disabled because its client ID or secret is not configured.");
        }

        if (!string.IsNullOrWhiteSpace(facebookAppId) && !string.IsNullOrWhiteSpace(facebookAppSecret))
        {
            authentication.AddFacebook(options =>
            {
                options.AppId = facebookAppId;
                options.AppSecret = facebookAppSecret;
            });
        }
        else
        {
            logger.LogWarning("Facebook sign-in is disabled because its app ID or secret is not configured.");
        }

        builder.Services.AddSingleton<IEmailSender, AcsEmailSender>();

        // Add services to the container.
        builder.Services.AddControllersWithViews(
            options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true
            );

        builder.Services.AddRazorPages();

        // Add session support
        builder.Services.AddDistributedMemoryCache();
        builder.Services.AddSession(options => {
//            options.IdleTimeout = TimeSpan.FromSeconds(10);
            options.IdleTimeout = TimeSpan.FromMinutes(30);
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
            }
        );
        
        // Register IHttpContextAccessor
        builder.Services.AddHttpContextAccessor();

        WebApplication app = builder.Build();

        // Seed roles on startup
        using (var scope = app.Services.CreateScope())
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            string[] roles = { "Admin", "Tech", "Owner", "Guest", "Client" };
            foreach (var role in roles)
            {
                if (!roleManager.RoleExistsAsync(role).GetAwaiter().GetResult())
                {
                    roleManager.CreateAsync(new IdentityRole(role)).GetAwaiter().GetResult();
                }
            }

            // Assign Guest role to all users who have no roles
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<RepairTrackerUser>>();
            foreach (var user in userManager.Users.ToList())
            {
                var userRoles = userManager.GetRolesAsync(user).GetAwaiter().GetResult();
                if (userRoles == null || !userRoles.Any())
                {
                    userManager.AddToRoleAsync(user, "Guest").GetAwaiter().GetResult();
                }
            }
        }

        // Log the server and database information
        var connectionBuilder = new SqlConnectionStringBuilder(connectionString);
        logger.LogInformation($"Connecting to server: {connectionBuilder.DataSource}, database: {connectionBuilder.InitialCatalog}");

        // Test our data connection context
        using (var scope = app.Services.CreateScope())
        {
            var services = scope.ServiceProvider;
            if (services == null)
            {
                logger.LogError("Service provider is null. Cannot create GameRepairContext.");
                throw new InvalidOperationException("Service provider is null. Cannot create GameRepairContext.");
            }

            using (var context = new GameRepairContext(
                    services.GetRequiredService<DbContextOptions<GameRepairContext>>()))
            {
                // Look for any data
                if (context.Parts.Any())
                {
                    Debug.WriteLine("Found data");
                    logger.LogDebug("Found data");
                }
                else
                {
                    Debug.WriteLine("Not finding data");
                    logger.LogDebug("Not finding data, seeding database");
                    SeedDb(services); // Call the seed function here
                    Debug.WriteLine("Done seeding databse");
                    logger.LogDebug("Done seeding database");
                }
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

        app.UseRouting();

        app.UseAuthentication();
        app.UseAuthorization();
        app.UseSession();
        app.UseMiddleware<SessionCheckMiddleware>(); // Use custom session check middleware

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        app.MapRazorPages();

        app.Run();
    }

    private static void SeedDb(IServiceProvider services)
    {
        var context = services.GetRequiredService<GameRepairContext>();
        var identityContext = services.GetRequiredService<RepairTrackerIdentityContext>();
        var userManager = services.GetRequiredService<UserManager<RepairTrackerUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        if (context == null)
        {
            throw new InvalidOperationException("GameRepairContext is null. Cannot seed database.");
        }
        if (identityContext == null)
        {
            throw new InvalidOperationException("RepairTrackerIdentityContext is null. Cannot seed database.");
        }
        if (userManager == null)
        {
            throw new InvalidOperationException("UserManager<RepairTrackerUser> is null. Cannot seed database.");
        }
        if (roleManager == null)
        {
            throw new InvalidOperationException("RoleManager<IdentityRole> is null. Cannot seed database.");
        }

        // Add the default administrator user if it doesn't exist
        string adminEmail = "David_Shoemaker@hotmail.com";
        RepairTrackerUser? adminUser = userManager.FindByEmailAsync(adminEmail).GetAwaiter().GetResult();
        if (adminUser != null)
        {
            Console.WriteLine("Admin user already exists: " + adminUser.UserName);
            return; // Exit if the admin user already exists
        }
        else
        {

            string adminUserName = "DavidShoe";
            var adminUserAdded = userManager.CreateAsync(new RepairTrackerUser
            {
                UserName = adminUserName,
                Email = adminEmail,
                EmailConfirmed = true,
                SecurityStamp = Guid.NewGuid().ToString()
            }).GetAwaiter().GetResult();
            if (adminUserAdded.Succeeded)
            {
                // Assign the Admin role to the user
                adminUser = userManager.FindByEmailAsync(adminEmail).GetAwaiter().GetResult();
                if (adminUser != null && !userManager.IsInRoleAsync(adminUser, "Admin").GetAwaiter().GetResult())
                {
                    userManager.AddToRoleAsync(adminUser, "Admin").GetAwaiter().GetResult();
                }
            }
            else
            {
                Console.WriteLine("Failed to create admin user: " + string.Join(", ", adminUserAdded.Errors.Select(e => e.Description)));
            }
        }

        //// Example: Log all Technicians and their linked IdentityUserId
        //foreach (var tech in context.UserIds.ToList())
        //{
        //    var user = userManager.FindByIdAsync(tech.IdentityUserId).GetAwaiter().GetResult();
        //    if (user != null)
        //    {
        //        Console.WriteLine($"Technician: {tech.UserIdName}, IdentityUserId: {tech.IdentityUserId}, UserName: {user.UserName}");
        //    }
        //    else
        //    {
        //        Console.WriteLine($"Technician: {tech.UserIdName}, IdentityUserId: {tech.IdentityUserId} (NO USER FOUND)");
        //    }
        //}

        // Add more seed/consistency logic as needed
    }
}