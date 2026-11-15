using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Factories;

namespace PersonalFinance.Tests.Entities;

public class EWalletAccountTests
{
    [Fact]
    public void Factory_CreatesEWalletAccount()
    {
        Account account = AccountFactory.Create(AccountKind.EWallet, Guid.NewGuid(), "MoMo", 200_000m);

        Assert.IsType<EWalletAccount>(account);
    }

    [Fact]
    public void Withdraw_MoreThanBalance_Throws()
    {
        var wallet = new EWalletAccount(Guid.NewGuid(), "MoMo", 200_000m);

        Assert.Throws<DomainException>(() => wallet.Withdraw(300_000m));
        Assert.Equal(200_000m, wallet.Balance);
    }
}
