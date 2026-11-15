using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Factories;

namespace PersonalFinance.Tests.Factories;

public class FactoryTests
{
    private static readonly DateOnly SomeDay = new(2026, 10, 15);

    private readonly Account _wallet = new CashAccount(Guid.NewGuid(), "Ví", 500_000m);
    private readonly Account _bank = new BankAccount(Guid.NewGuid(), "Lương", 500_000m, "BIDV");
    private readonly Category _food = new(Guid.NewGuid(), "Ăn uống", CategoryKind.Expense);
    private readonly Category _salary = new(Guid.NewGuid(), "Lương", CategoryKind.Income);

    [Fact]
    public void AccountFactory_CreatesClassMatchingKind()
    {
        Account cash = AccountFactory.Create(AccountKind.Cash, Guid.NewGuid(), "Ví", 0m);
        Account bank = AccountFactory.Create(AccountKind.Bank, Guid.NewGuid(), "Lương", 0m, bankName: "BIDV");
        Account credit = AccountFactory.Create(AccountKind.Credit, Guid.NewGuid(), "Visa", 0m, creditLimit: 5_000_000m);

        Assert.IsType<CashAccount>(cash);
        Assert.Equal("BIDV", Assert.IsType<BankAccount>(bank).BankName);
        Assert.Equal(5_000_000m, Assert.IsType<CreditAccount>(credit).CreditLimit);
    }

    [Fact]
    public void AccountFactory_BankWithoutBankName_Throws()
    {
        Assert.Throws<DomainException>(() => AccountFactory.Create(AccountKind.Bank, Guid.NewGuid(), "Lương", 0m));
    }

    [Fact]
    public void AccountFactory_CreditWithoutLimit_Throws()
    {
        Assert.Throws<DomainException>(() => AccountFactory.Create(AccountKind.Credit, Guid.NewGuid(), "Visa", 0m));
    }

    [Fact]
    public void TransactionFactory_CreatesClassMatchingKind()
    {
        Transaction income = TransactionFactory.Create(
            TransactionKind.Income, Guid.NewGuid(), SomeDay, 1_000m, _wallet, category: _salary);
        Transaction expense = TransactionFactory.Create(
            TransactionKind.Expense, Guid.NewGuid(), SomeDay, 1_000m, _wallet, category: _food);
        Transaction transfer = TransactionFactory.Create(
            TransactionKind.Transfer, Guid.NewGuid(), SomeDay, 1_000m, _bank, toAccount: _wallet);

        Assert.IsType<IncomeTransaction>(income);
        Assert.IsType<ExpenseTransaction>(expense);
        Assert.IsType<TransferTransaction>(transfer);
    }

    [Fact]
    public void TransactionFactory_ExpenseWithoutCategory_Throws()
    {
        Assert.Throws<DomainException>(
            () => TransactionFactory.Create(TransactionKind.Expense, Guid.NewGuid(), SomeDay, 1_000m, _wallet));
    }

    [Fact]
    public void TransactionFactory_TransferWithoutDestination_Throws()
    {
        Assert.Throws<DomainException>(
            () => TransactionFactory.Create(TransactionKind.Transfer, Guid.NewGuid(), SomeDay, 1_000m, _bank));
    }
}
