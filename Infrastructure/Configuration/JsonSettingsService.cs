using DurofixToolKit.Application.Abstractions;
using System.Text.Json;

namespace DurofixToolKit.Infrastructure.Configuration
{
    public sealed class JsonSettingsService : ISettingsService
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
        private readonly string _filePath;
        private readonly object _sync = new();
        private ApplicationSettings _current;

        public JsonSettingsService(string filePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            _filePath = filePath;
            _current = Load(filePath);
            InMemorySettingsService.Validate(_current);
        }

        public event EventHandler? SettingsChanged;

        public ApplicationSettings Current => Volatile.Read(ref _current);

        public void Update(ApplicationSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            InMemorySettingsService.Validate(settings);

            lock (_sync)
            {
                var directory = Path.GetDirectoryName(_filePath)!;
                Directory.CreateDirectory(directory);
                var temporaryPath = _filePath + ".tmp";
                File.WriteAllText(temporaryPath, JsonSerializer.Serialize(settings, JsonOptions));
                File.Move(temporaryPath, _filePath, overwrite: true);
                Interlocked.Exchange(ref _current, settings);
            }

            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        private static ApplicationSettings Load(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                    return new ApplicationSettings();

                return JsonSerializer.Deserialize<ApplicationSettings>(File.ReadAllText(filePath), JsonOptions)
                       ?? new ApplicationSettings();
            }
            catch (JsonException)
            {
                return new ApplicationSettings();
            }
            catch (IOException)
            {
                return new ApplicationSettings();
            }
        }
    }
}
