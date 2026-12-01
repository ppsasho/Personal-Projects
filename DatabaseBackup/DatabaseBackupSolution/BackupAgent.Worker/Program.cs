using BackupAgent.Worker.Options;
using BackupAgent.Worker.Services;
using Hangfire;
using Hangfire.SqlServer;
using Microsoft.Extensions.Options;

namespace BackupAgent.Worker
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = Host.CreateApplicationBuilder(args);

            builder.Services.AddWindowsService();
            builder.Services.AddHttpClient();

            builder.Services.Configure<BackupJobOptions>(
                builder.Configuration.GetSection("BackupJob"));

            builder.Services.AddScoped<IBackupService, BackupService>();
            builder.Services.AddHostedService<Worker>();

            var hangfireConnection = builder.Configuration.GetConnectionString("HangfireConnection");

            if (!string.IsNullOrWhiteSpace(hangfireConnection))
            {
                builder.Services.AddHangfire(config => config
                    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                    .UseSimpleAssemblyNameTypeSerializer()
                    .UseRecommendedSerializerSettings()
                    .UseSqlServerStorage(hangfireConnection, new SqlServerStorageOptions
                    {
                        CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                        SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                        QueuePollInterval = TimeSpan.Zero,
                        UseRecommendedIsolationLevel = true,
                        DisableGlobalLocks = true
                    }));

                builder.Services.AddHangfireServer();
            }

            var host = builder.Build();

            //            Tried to auto create Hangfire database for convenience purposes, but a lot of errors came by.
            //            So, I commented this out. You can create the Hangfire database manually using the connection string in appsettings.json.

            //            if (builder.Environment.IsDevelopment() &&
            //                !string.IsNullOrWhiteSpace(hangfireConnection))
            //            {
            //                await HangfireDBHelper.EnsureHangfireDatabaseExistsAsync(hangfireConnection);
            //            }

            if (!string.IsNullOrWhiteSpace(hangfireConnection))
            {
                var jobOptions = host.Services
                    .GetRequiredService<IOptions<BackupJobOptions>>().Value;

                var recurringJobManager = host.Services
                    .GetRequiredService<IRecurringJobManager>();

                var backgroundJobClient = host.Services
                    .GetRequiredService<IBackgroundJobClient>();

                recurringJobManager.AddOrUpdate<IBackupService>(
                    recurringJobId: "weekly-friday-db-backup",
                    methodCall: service => service.ExecuteBackupAsync(CancellationToken.None),
                    cronExpression: Cron.Weekly(
                        DayOfWeek.Friday,
                        jobOptions.FridayHour,
                        jobOptions.FridayMinute),
                    options: new RecurringJobOptions
                    {
                        TimeZone = TimeZoneInfo.Local
                    });

                //Test backup immediately after the line below executes

                //backgroundJobClient.Enqueue<IBackupService>(
                //    service => service.ExecuteBackupAsync(CancellationToken.None));
            }

            await host.RunAsync();
        }
    }
}
