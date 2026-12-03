namespace backend_fullstacktest.Exceptions;

/// <summary>
/// Violação de uma regra de negócio (ex.: valor negativo, data no futuro).
/// </summary>
public class DomainException(string message) : Exception(message);
