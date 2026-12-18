using DurofixToolKit.Infrastructure.Configuration;

namespace DurofixToolKit.Application.Abstractions
{
    public interface ISettingsService
    {
        ApplicationSettings Current { get; }

        event EventHandler? SettingsChanged;

        void Update(ApplicationSettings settings);
    }
}
