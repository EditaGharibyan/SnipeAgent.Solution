using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SnipeAgent.Application.Services;
namespace SnipeAgent.Infrastructure.Services
{
    public class AgentWorker : BackgroundService
    {
        private readonly AgentService _agent;
        private readonly ILogger<AgentWorker> _logger;

        private static readonly TimeOnly ScheduledTime = new(12, 0, 0);

        public AgentWorker(AgentService agent, ILogger<AgentWorker> logger)
        {
            _agent = agent;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("[Worker] SnipeAgent started");
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            await _agent.RunSyncAsync(stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                var delay = GetDelayUntilNextRun();
                _logger.LogInformation("[Worker] Next sync in {Delay:hh\\:mm\\:ss}", delay);
                await Task.Delay(delay, stoppingToken);

                if (!stoppingToken.IsCancellationRequested)
                    await _agent.RunSyncAsync(stoppingToken);
            }

            _logger.LogInformation("[Worker] SnipeAgent stopped");
        }

        private static TimeSpan GetDelayUntilNextRun()
        {
            var now = DateTime.Now;
            var next = DateTime.Today.Add(ScheduledTime.ToTimeSpan());
            if (now >= next) next = next.AddDays(1);
            return next - now;
        }
    }
}
