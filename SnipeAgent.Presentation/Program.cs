using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SnipeAgent.Application.Services;
using SnipeAgent.Domain.Interfaces;
using SnipeAgent.Infrastructure.Hardware;
using SnipeAgent.Infrastructure.Services;
using SnipeAgent.Infrastructure.SnipeIT;
using SnipeAgent.Infrastructure.Storage;
using SnipeAgent.Presentation.Forms;
using System.Security.Principal;
using System.Windows.Forms;
namespace SnipeAgent.Presentation;
//dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:UseWindowsForms=true

internal static class Program
{
    [STAThread]
    public static async Task Main(string[] args)
    {
        RegisterStartup();

        bool isSystem = WindowsIdentity.GetCurrent().IsSystem;

        if (!isSystem && !IsAdministrator())
        {
            MessageBox.Show(
                "SnipeAgent-ը պահանջում է ադմինիստրատորի իրավունքներ։\n" +
                "Խնդրում ենք գործարկել «Run as administrator»։",
                "Մուտք մերժված", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var regStore = new JsonRegistrationStore(
            LoggerFactory.Create(b => b.AddConsole())
                         .CreateLogger<JsonRegistrationStore>());

        if (!isSystem && !regStore.Exists())
        {
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);

            using var form = new RegistrationForm();
            if (form.ShowDialog() != DialogResult.OK || form.Result == null)
            {
                MessageBox.Show("Գրանցումը չի կատարվել։ Ծրագիրը կփակվի։",
                    "Գրանցում", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var nic = System.Net.NetworkInformation.NetworkInterface
    .GetAllNetworkInterfaces()
    .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up
             && n.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback
             && n.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Tunnel
             && n.GetPhysicalAddress().ToString() != "")
    .OrderByDescending(n => n.Speed)
    .FirstOrDefault();
            if (nic != null)
            {
                var bytes = nic.GetPhysicalAddress().GetAddressBytes();
                form.Result.MacAddress = string.Join(":", bytes.Select(b => b.ToString("X2")));
            }

            await regStore.SaveAsync(form.Result);
        }

        var host = Host.CreateDefaultBuilder(args)
            .UseWindowsService(options =>
            {
                options.ServiceName = "SnipeAgent";
            })
            .ConfigureAppConfiguration(cfg =>
            {
                cfg.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            })
            .ConfigureServices((ctx, services) =>
            {
                services.Configure<SnipeItConfig>(
                    ctx.Configuration.GetSection("SnipeIT"));

                services.AddHttpClient<ISnipeItClient, SnipeItHttpClient>();
                services.AddSingleton<IHardwareCollector, WindowsHardwareCollector>();
                services.AddSingleton<IOfflineQueue, JsonFileOfflineQueue>();
                services.AddSingleton<IRegistrationStore, JsonRegistrationStore>();
                services.AddSingleton<AgentService>();
                services.AddHostedService<AgentWorker>();
            })
            .ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddConsole();
                logging.SetMinimumLevel(LogLevel.Information);
            })
            .Build();

        await host.RunAsync();
    }
    private static void RegisterStartup()
    {
        try
        {
            var taskName = "SnipeAgent";

            var check = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "schtasks.exe",
                    Arguments = $"/query /tn \"{taskName}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };
            check.Start();
            check.WaitForExit();

            if (check.ExitCode == 0) return; 

            var exePath = Environment.ProcessPath ??
                          System.Diagnostics.Process.GetCurrentProcess().MainModule!.FileName;

            var create = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "schtasks.exe",
                    Arguments = $"/create /tn \"{taskName}\" /tr \"\\\"{exePath}\\\"\" /sc onstart /ru SYSTEM /rl HIGHEST /f",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };
            create.Start();
            create.WaitForExit();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Startup] {ex.Message}");
        }
    }
    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }
}