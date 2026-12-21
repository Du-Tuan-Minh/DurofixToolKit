using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace DurofixToolKit.Infrastructure.Configuration
{
    public sealed class JsonControllerCatalog : IControllerCatalog
    {
        private readonly string _filePath;
        private readonly ILogger<JsonControllerCatalog> _logger;
        private readonly object _sync = new();
        private readonly List<SavedController> _saved = [];
        private bool _loaded;

        public JsonControllerCatalog(string filePath, ILogger<JsonControllerCatalog> logger)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            _filePath = filePath;
            _logger = logger;
        }

        public void Remember(ToolEndpoint endpoint)
        {
            lock (_sync)
            {
                EnsureLoaded();
                if (_saved.Any(controller =>
                        string.Equals(controller.Host, endpoint.Host, StringComparison.OrdinalIgnoreCase) &&
                        controller.Port == endpoint.Port))
                {
                    return;
                }

                var controller = new SavedController(endpoint.Host, endpoint.Port);
                _saved.Add(controller);
                try
                {
                    var directory = Path.GetDirectoryName(_filePath)!;
                    Directory.CreateDirectory(directory);
                    var temporaryPath = _filePath + ".tmp";
                    File.WriteAllText(temporaryPath, JsonSerializer.Serialize(_saved));
                    File.Move(temporaryPath, _filePath, overwrite: true);
                }
                catch (Exception exception)
                {
                    _saved.Remove(controller);
                    _logger.LogWarning(exception, "Cannot save controller list");
                }
            }
        }

        public IReadOnlyList<ToolEndpoint> Load()
        {
            lock (_sync)
            {
                EnsureLoaded();
                var endpoints = new List<ToolEndpoint>();
                foreach (var controller in _saved)
                {
                    try
                    {
                        endpoints.Add(new ToolEndpoint(controller.Host, controller.Port));
                    }
                    catch (ArgumentException)
                    {
                    }
                }

                return endpoints;
            }
        }

        private void EnsureLoaded()
        {
            if (_loaded)
                return;

            _loaded = true;
            if (!File.Exists(_filePath))
                return;

            try
            {
                var saved = JsonSerializer.Deserialize<List<SavedController>>(File.ReadAllText(_filePath)) ?? [];
                _saved.AddRange(saved);
            }
            catch (JsonException exception)
            {
                _logger.LogWarning(exception, "Cannot restore controller list");
            }
            catch (IOException exception)
            {
                _logger.LogWarning(exception, "Cannot restore controller list");
            }
        }

        private sealed record SavedController(string Host, int Port);
    }
}
