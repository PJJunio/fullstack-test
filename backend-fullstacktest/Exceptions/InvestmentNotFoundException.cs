namespace backend_fullstacktest.Exceptions;

public class InvestmentNotFoundException(Guid investmentId)
    : Exception($"Investimento {investmentId} não encontrado.");
