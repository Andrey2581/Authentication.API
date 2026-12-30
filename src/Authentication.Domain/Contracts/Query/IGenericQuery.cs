using FluentResults;
using MediatR;

namespace Authentication.Domain.Contracts.Query;

public interface IGenericQuery<T> : IRequest<Result<T>>;
