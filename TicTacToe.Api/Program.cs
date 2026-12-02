using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using TicTacToe.Api.Hubs;
using TicTacToe.Application;
using TicTacToe.Infrastructure;

namespace TicTacToe.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);


            builder.Services.AddControllers();
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();
            builder.Services.AddSignalR();

            builder.Services.AddCors(options =>
            {
                options.AddDefaultPolicy(policy =>
                {
                    policy.SetIsOriginAllowed(_ => true)
                          .AllowAnyMethod()
                          .AllowAnyHeader()
                          .AllowCredentials(); 
                });
            });


            builder.Services.AddApplicationServices();
            builder.Services.AddInfrastructureServices(builder.Configuration);

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
                app.MapScalarApiReference();
            }

            if (!app.Environment.IsDevelopment())
            {
                app.UseHttpsRedirection();
            }

            app.UseCors();


            app.UseAuthentication();
            app.UseAuthorization(); 


            app.MapControllers();
            app.MapHub<GameHub>("/gamehub");

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<TicTacToe.Infrastructure.Data.ApplicationDbContext>();
                db.Database.Migrate();
            }

            if (!ApplyMigrations(app))
            {
                return;
            }

            app.Run();
        }

        private static bool ApplyMigrations(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var logger = app.Logger;

            try
            {
                var db = scope.ServiceProvider.GetRequiredService<TicTacToe.Infrastructure.Data.ApplicationDbContext>();
                db.Database.Migrate();
                return true;
            }
            catch (Npgsql.PostgresException ex) when (ex.SqlState == "28P01")
            {
                logger.LogCritical(
                    "Database authentication failed (28P01). Check 'ConnectionStrings:DefaultConnection' in appsettings.json or your PostgreSQL password.");
                return false;
            }
            catch (Npgsql.NpgsqlException ex)
            {
                logger.LogCritical(
                    "Cannot connect to PostgreSQL: {Message}. Make sure the database / Docker container is running.",
                    ex.Message);
                return false;
            }
            catch (Exception ex)
            {
                logger.LogCritical("Database migration failed: {Message}", ex.Message);
                return false;
            }
        }
    }
}
