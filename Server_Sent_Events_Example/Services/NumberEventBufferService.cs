using System.Collections.Concurrent;
using System.Net.ServerSentEvents;

namespace Server_Sent_Events_Example.Services
{
    public class NumberEventBufferService
    {
        private readonly ConcurrentQueue<SseItem<int>> _buffer;
        private readonly int _maxBufferSize;
        private long _currentId = 0;

        public NumberEventBufferService(int maxBufferSize = 100)
        {
            _buffer = new();
            _maxBufferSize = maxBufferSize;
        }

        public async Task<SseItem<int>> WriteToBufferAsync(int value, CancellationToken cancellationToken = default)
        {
            var sseItem = new SseItem<int>(value, "numbers")
            {
                EventId = Interlocked.Increment(ref _currentId).ToString(),
                ReconnectionInterval = TimeSpan.FromSeconds(10)
            };

            _buffer.Enqueue(sseItem);

            //Eğer buffer'ın limiti dolduysa, ilk değer kuyruktan çıkarılmaktadır.
            while (_buffer.Count > _maxBufferSize)
                _buffer.TryDequeue(out _);

            return sseItem;
        }

        public List<SseItem<int>> GetEventsSince(int lastEventId)
            => _buffer
                .Where(item => int.Parse(item.EventId) > lastEventId)
                .OrderBy(item => int.Parse(item.EventId))
                .ToList();
    }
}
