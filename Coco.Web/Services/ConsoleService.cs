namespace Coco.Web.Services
{
    public class ConsoleService
    {
        private readonly List<string> _logs = new();
        private readonly object       _lock = new();

        public event Action? OnLogAdded;
        public event Action? OnChange;

        // return a snapshot copy so Razor can enumerate safely
        public IReadOnlyList<string> Logs
        {
            get { lock (_lock) return _logs.ToList(); }
        }

        public void AddLog(string message)
        {
            lock (_lock)
            {
                _logs.Add(message);
                if (_logs.Count > 1000) _logs.RemoveAt(0); // optional size cap
            }

            OnLogAdded?.Invoke();
        }

        public void Clear()
        {
            lock (_lock)
            {
                _logs.Clear();
            }

            OnLogAdded?.Invoke();
        }

        public void WriteLine(string message)
        {
            lock (_lock)
            {
                _logs.Add($"{DateTime.Now:HH:mm:ss} {message}");
            }

            OnChange?.Invoke();
        }

        public Task WriteLineAsync(string message)
        {
            WriteLine(message);
            return Task.CompletedTask;
        }
    }
}


// namespace Coco.Web.Services;
//
// public class ConsoleService
// {
//     private readonly List<string> _logs     = new();
//
//     public event Action? OnLogAdded;
//     public event Action? OnChange;
//
//     public IReadOnlyList<string> Logs => _logs.AsReadOnly();
//
//     public void AddLog(string message)
//     {
//         _logs.Add(message);
//         OnLogAdded?.Invoke();
//     }
//
//     public void Clear()
//     {
//         _logs.Clear();
//         OnLogAdded?.Invoke();
//     }
//     
//     public void WriteLine(string message)
//     {
//         _logs.Add($"{DateTime.Now:HH:mm:ss} {message}");
//         OnChange?.Invoke();
//     }
//
//     public Task WriteLineAsync(string message)
//     {
//         WriteLine(message);
//         return Task.CompletedTask;
//     }
// }