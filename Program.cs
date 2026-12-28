using Microsoft.EntityFrameworkCore;
using NearCafeFinder.Services;

namespace NearCafeFinder;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);


        builder.Services.AddControllersWithViews();
        builder.Services.AddHttpClient<AddressGeocoder>(client =>
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd("NearCafeFinder/1.0");
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        builder.Services.AddDistributedMemoryCache();
        builder.Services.AddSession(options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
        });
        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
                ?? "Data Source=NearCafeFinder.db"));

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.EnsureCreated();
            db.Database.ExecuteSqlRaw("""
                CREATE TABLE IF NOT EXISTS "Favourites" (
                    "UserId" INTEGER NOT NULL,
                    "CafeId" INTEGER NOT NULL,
                    CONSTRAINT "PK_Favourites" PRIMARY KEY ("UserId", "CafeId"),
                    CONSTRAINT "FK_Favourites_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE,
                    CONSTRAINT "FK_Favourites_Cafes_CafeId" FOREIGN KEY ("CafeId") REFERENCES "Cafes" ("Id") ON DELETE CASCADE
                );
                """);
            AppDbContext.Seed(db, builder.Configuration);
        }


        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");

            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();

        app.UseRouting();

        app.UseSession();
        app.UseAuthorization();

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        app.Run();
    }
}
