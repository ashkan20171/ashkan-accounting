using Ashkan.Accounting.Api.Domain.Entities;
using Xunit;

namespace Ashkan.Accounting.Api.Tests;

public sealed class AccountingDomainTests
{
    [Fact]
    public void NewJournalEntry_StartsAsDraft()
    {
        var entry = new JournalEntry();
        Assert.Equal(JournalEntryStatus.Draft, entry.Status);
        Assert.NotEqual(Guid.Empty, entry.Id);
    }

    [Fact]
    public void Account_DefaultsToActive()
    {
        var account = new Account();
        Assert.True(account.IsActive);
        Assert.False(account.AllowsPosting);
    }

    [Fact]
    public void JournalEntryLine_UsesDecimalAmounts()
    {
        var line = new JournalEntryLine { Debit = 1250.75m, Credit = 0m };
        Assert.Equal(1250.75m, line.Debit);
        Assert.Equal(0m, line.Credit);
    }
}
