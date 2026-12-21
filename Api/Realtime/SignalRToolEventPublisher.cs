using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Application.Mappings;
using DurofixToolKit.Domain.Entities;
using Microsoft.AspNetCore.SignalR;

namespace DurofixToolKit.Api.Realtime
{
    public sealed class SignalRToolEventPublisher : IToolEventPublisher
    {
        private readonly IHubContext<ToolEventsHub> _hub;

        public SignalRToolEventPublisher(IHubContext<ToolEventsHub> hub)
        {
            _hub = hub;
        }

        public Task SessionChangedAsync(ToolSessionSnapshot snapshot) =>
            _hub.Clients.All.SendAsync("SessionChanged", ApiMapper.ToDto(snapshot));

        public Task TighteningResultReceivedAsync(TighteningResult result) =>
            _hub.Clients.All.SendAsync("TighteningResultReceived", ApiMapper.ToDto(result));
    }
}
