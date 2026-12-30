using FluentResults;
using MediatR;

namespace Authentication.Domain.Contracts.Command;

public interface IGenericCommand : IRequest<Result>;

public interface IGenericCommand<T> : IRequest<Result<T>>;
