using FluentValidation;
using MediatR;

namespace SubPay.Core.Common;

public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    // O .NET injeta automaticamente TODOS os validadores registados que correspondam ao TRequest atual
    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Se não houver validadores configurados para este comando específico, segue viagem
        if (!_validators.Any())
        {
            return await next();
        }

        // Executa o contexto de validação contra o payload recebido
        var context = new ValidationContext<TRequest>(request);

        // Varre todos os validadores em paralelo para capturar os erros
        var validationResults = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(context, cancellationToken))
        );

        // Agrupa todas as falhas encontradas
        var failures = validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f != null)
            .ToList();

        // Se houver erros de validação, fazemos o CURTO-CIRCUITO lançando a exceção do FluentValidation
        if (failures.Count != 0)
        {
            throw new ValidationException(failures);
        }

        // Se o payload for 100% válido, autoriza o avanço para o respetivo Handler
        return await next();
    }
}
