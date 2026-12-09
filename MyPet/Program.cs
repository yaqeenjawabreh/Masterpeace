using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity: the AspNet* tables already exist in MyPetDB (database/01_create_mypet_database.sql), so there are no migrations.
// AddIdentity<IdentityUser, IdentityRole> = users AND roles (Owner, Provider, Admin), without Identity's ready-made pages:
// our AccountController has its own Login / Register pages (the cookie sends visitors to /Account/Login by default).
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;   // sign in straight after registering (no confirmation e-mail)
        options.User.RequireUniqueEmail = true;           // one account per e-mail
        options.Password.RequiredLength = 8;              // the sign-up page asks for 8 characters with a number
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();
builder.Services.AddControllersWithViews();

// the AI (Ollama, on this computer): the assistant and the AI reports get an OllamaService in their constructor
builder.Services.AddHttpClient<OllamaService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();   // who is signed in (the Identity cookie)
app.UseAuthorization();    // what they may open ([Authorize])

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
