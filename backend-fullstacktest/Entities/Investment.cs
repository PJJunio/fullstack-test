using backend_fullstacktest.Exceptions;

namespace backend_fullstacktest.Entities;

/// <summary>
/// Investimento de um dono. Saldo, ganho e imposto não são armazenados:
/// são calculados a partir do valor e das datas (criação e saque).
/// </summary>
public class Investment
{
    public Guid Id { get; private set; }
    public string Owner { get; private set; } = string.Empty;
    public DateOnly CreationDate { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly? WithdrawalDate { get; private set; }

    public bool IsWithdrawn => WithdrawalDate is not null;

    // Usado pelo EF Core para materializar a entidade.
    private Investment()
    {
    }

    public static Investment Create(string owner, DateOnly creationDate, decimal amount, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(owner))
        {
            throw new DomainException("O dono do investimento é obrigatório.");
        }

        if (amount <= 0)
        {
            throw new DomainException("O valor do investimento deve ser maior que zero.");
        }

        // Valores monetários em centavos: frações de centavo (ex.: 100.999) distorceriam ganhos e impostos.
        // O HasPrecision(18, 2) do EF Core não é imposto pelo SQLite, então a regra fica aqui.
        if (decimal.Round(amount, 2) != amount)
        {
            throw new DomainException("O valor do investimento deve ter no máximo 2 casas decimais.");
        }

        if (creationDate > today)
        {
            throw new DomainException("A data de criação não pode estar no futuro.");
        }

        return new Investment
        {
            Id = Guid.NewGuid(),
            Owner = owner.Trim(),
            CreationDate = creationDate,
            Amount = amount,
        };
    }

    /// <summary>
    /// Saca o valor total (inicial + ganhos). Saque parcial não é suportado.
    /// </summary>
    public void Withdraw(DateOnly withdrawalDate, DateOnly today)
    {
        if (IsWithdrawn)
        {
            throw new InvestmentAlreadyWithdrawnException(Id);
        }

        if (withdrawalDate < CreationDate)
        {
            throw new DomainException("A data do saque não pode ser anterior à data de criação.");
        }

        if (withdrawalDate > today)
        {
            throw new DomainException("A data do saque não pode estar no futuro.");
        }

        WithdrawalDate = withdrawalDate;
    }
}
