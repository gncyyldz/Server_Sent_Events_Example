#define example2

using Microsoft.AspNetCore.Mvc;
using Server_Sent_Events_Example.HostedService;
using Server_Sent_Events_Example.Services;
using System.Net.ServerSentEvents;
using System.Threading.Channels;

var builder = WebApplication.CreateBuilder(args);

var channel = Channel.CreateUnbounded<int>();

builder.Services.AddSingleton(channel.Reader);
builder.Services.AddSingleton(channel.Writer);
builder.Services.AddSingleton<NumberEventBufferService>();

builder.Services.AddHostedService<RandomNumberBackgroundService>();

var app = builder.Build();

app.UseStaticFiles()
   .UseDefaultFiles();

#if example1
app.MapGet("/stream", (ChannelReader<int> channelReader, CancellationToken cancellationToken) =>
{
    return Results.ServerSentEvents
    (
        channelReader.ReadAllAsync(cancellationToken),
        eventType: "numbers"
    );
});
#elif example2
app.MapGet("/stream", (
    NumberEventBufferService bufferService,
    ChannelReader<int> channelReader,
    [FromHeader(Name = "Last-Event-ID")] string? lastEventId,
    CancellationToken cancellationToken) =>
{
    //Tüm süreci üstlenecek local function
    async IAsyncEnumerable<SseItem<int>> StreamEvents()
    {
        //Önce kaybolan verileri telafi et!
        if (int.TryParse(lastEventId, out int _lastEventId))
        {
            var missedEvents = bufferService.GetEventsSince(_lastEventId);
            foreach (var missedEvent in missedEvents)
                yield return missedEvent;
        }

        //Sonra stream'e devam et.
        await foreach (var number in channelReader.ReadAllAsync(cancellationToken))
        {
            var item = await bufferService.WriteToBufferAsync(number);
            yield return item;
        }
    }

    //Sonra stream'e devam et.
    return TypedResults.ServerSentEvents
    (
        StreamEvents()
    );
});
#endif

app.Run();