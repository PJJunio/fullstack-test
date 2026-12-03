namespace backend_fullstacktest.Exceptions;

/// <summary>
/// Tentativa de sacar um investimento que já foi sacado (saque parcial não é suportado).
/// </summary>
public class InvestmentAlreadyWithdrawnException(Guid investmentId)
    : DomainException($"O investimento {investmentId} já foi sacado.");
