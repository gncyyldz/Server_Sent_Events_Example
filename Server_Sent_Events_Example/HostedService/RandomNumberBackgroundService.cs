using Microsoft.Extensions.Hosting;
using System.Threading.Channels;

namespace Server_Sent_Events_Example.HostedService
{
    public class RandomNumberBackgroundService(ChannelWriter<int> _writer) : BackgroundService
    {
        protected async override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var random = new Random();

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    var number = random.Next();

                    await _writer.WriteAsync(number, stoppingToken);

                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                // graceful shutdown
            }
            finally
            {
                _writer.TryComplete();
            }
        }
    }
}
