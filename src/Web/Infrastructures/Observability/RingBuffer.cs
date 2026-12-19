namespace FTI.SQMS.Web.Infrastructures.Observability;

internal sealed class RingBuffer<T>
{
    private readonly T[] _buffer;
    private readonly Lock _lock = new();
    private int _head;
    private int _count;

    public int Capacity => _buffer.Length;
    public int Count
    {
        get
        {
            lock (_lock) return _count;
        }
    }

    public RingBuffer(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _buffer = new T[capacity];
    }

    public void Add(T item)
    {
        lock (_lock)
        {
            _buffer[_head] = item;
            _head = (_head + 1) % _buffer.Length;

            if (_count < _buffer.Length)
                _count++;
        }
    }

    public IReadOnlyList<T> GetSnapshot()
    {
        lock (_lock)
        {
            if (_count == 0)
                return [];

            var result = new T[_count];
            for (var i = 0; i < _count; i++)
            {
                var idx = (_head - 1 - i + _buffer.Length) % _buffer.Length;
                result[i] = _buffer[idx];
            }

            return result;
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            Array.Clear(_buffer);
            _head = 0;
            _count = 0;
        }
    }
}