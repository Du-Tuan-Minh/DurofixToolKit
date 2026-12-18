using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Domain.ValueObjects;

namespace DurofixToolKit.Infrastructure.Abstractions
{
    public interface IToolSessionFactory
    {
        IToolSession Create(ToolEndpoint endpoint);
    }
}
