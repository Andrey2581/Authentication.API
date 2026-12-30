using FluentResults;
using Authentication.Domain.Contracts.Command;
using Authentication.Domain.Contracts.Notification;
using Authentication.Domain.Contracts.Query;
using Authentication.Domain.Contracts.Responses;

namespace Authentication.Domain.Contracts.Mediator;

public interface IMediatorHandler
{
    Task<TD> SendEventStructResponse<T, TD>(T @event) where T : IGenericResponse where TD : struct;

    Task<TD> SendEventObjectResponse<T, TD>(T @event) where T : IGenericResponse where TD : class;

    Task PublishEvent<T>(T @event) where T : IGenericNotification;

    Task<Result> SendCommand(IGenericCommand command, CancellationToken cancellationToken = default);

    Task<Result<T>> SendCommand<T>(IGenericCommand<T> command, CancellationToken cancellationToken = default);

    Task<Result<T>> SendQuery<T>(IGenericQuery<T> query, CancellationToken cancellationToken = default);
}
