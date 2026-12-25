using Ashkan.Accounting.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Ashkan.Accounting.Api.Identity;

namespace Ashkan.Accounting.Api.Data;

public sealed class AccountingDbContext(DbContextOptions<AccountingDbContext> options) : IdentityDbContext<AppUser, AppRole, Guid>(options)
{
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<CompanyMembership> CompanyMemberships => Set<CompanyMembership>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<LoginSecurityEvent> LoginSecurityEvents => Set<LoginSecurityEvent>();
    public DbSet<SecurityOperationsEvent> SecurityOperationsEvents => Set<SecurityOperationsEvent>();
    public DbSet<SecurityIncident> SecurityIncidents => Set<SecurityIncident>();
    public DbSet<SecurityDetectionRule> SecurityDetectionRules => Set<SecurityDetectionRule>();
    public DbSet<SecurityDetectionRun> SecurityDetectionRuns => Set<SecurityDetectionRun>();
    public DbSet<SecurityComplianceEvaluation> SecurityComplianceEvaluations => Set<SecurityComplianceEvaluation>();
    public DbSet<SecurityComplianceCheckResult> SecurityComplianceCheckResults => Set<SecurityComplianceCheckResult>();
    public DbSet<SecurityRiskPolicy> SecurityRiskPolicies => Set<SecurityRiskPolicy>();
    public DbSet<SecurityResponseAction> SecurityResponseActions => Set<SecurityResponseAction>();
    public DbSet<SecurityIncidentActivity> SecurityIncidentActivities => Set<SecurityIncidentActivity>();
    public DbSet<SecurityIncidentSlaPolicy> SecurityIncidentSlaPolicies => Set<SecurityIncidentSlaPolicy>();
    public DbSet<TrustedDevice> TrustedDevices => Set<TrustedDevice>();
    public DbSet<CompanyAccessPolicy> CompanyAccessPolicies => Set<CompanyAccessPolicy>();
    public DbSet<StepUpGrant> StepUpGrants => Set<StepUpGrant>();
    public DbSet<FiscalYear> FiscalYears => Set<FiscalYear>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();
    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<TreasuryTransaction> TreasuryTransactions => Set<TreasuryTransaction>();
    public DbSet<BankStatementLine> BankStatementLines => Set<BankStatementLine>();
    public DbSet<BankStatementMatchLink> BankStatementMatchLinks => Set<BankStatementMatchLink>();
    public DbSet<BankStatementImportBatch> BankStatementImportBatches => Set<BankStatementImportBatch>();
    public DbSet<BankStatementAllocation> BankStatementAllocations => Set<BankStatementAllocation>();
    public DbSet<BankReconciliationPeriod> BankReconciliationPeriods => Set<BankReconciliationPeriod>();
    public DbSet<BankAccountingPosting> BankAccountingPostings => Set<BankAccountingPosting>();
    public DbSet<BankAccountingRule> BankAccountingRules => Set<BankAccountingRule>();
    public DbSet<BankAccountingAutomationJob> BankAccountingAutomationJobs => Set<BankAccountingAutomationJob>();
    public DbSet<AccountingOutboxMessage> AccountingOutboxMessages => Set<AccountingOutboxMessage>();
    public DbSet<BankAccountingJobAttempt> BankAccountingJobAttempts => Set<BankAccountingJobAttempt>();
    public DbSet<AutomationWorkerHeartbeat> AutomationWorkerHeartbeats => Set<AutomationWorkerHeartbeat>();
    public DbSet<Cheque> Cheques => Set<Cheque>();
    public DbSet<BusinessPartner> BusinessPartners => Set<BusinessPartner>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<InvoiceSettlement> InvoiceSettlements => Set<InvoiceSettlement>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<InventoryAccountMapping> InventoryAccountMappings => Set<InventoryAccountMapping>();
    public DbSet<InventoryPostingBatch> InventoryPostingBatches => Set<InventoryPostingBatch>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmploymentContract> EmploymentContracts => Set<EmploymentContract>();
    public DbSet<PayrollComponent> PayrollComponents => Set<PayrollComponent>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<PayrollLine> PayrollLines => Set<PayrollLine>();
    public DbSet<PayrollLineItem> PayrollLineItems => Set<PayrollLineItem>();
    public DbSet<FixedAssetCategory> FixedAssetCategories => Set<FixedAssetCategory>();
    public DbSet<FixedAsset> FixedAssets => Set<FixedAsset>();
    public DbSet<AssetDepreciation> AssetDepreciations => Set<AssetDepreciation>();
    public DbSet<FixedAssetEvent> FixedAssetEvents => Set<FixedAssetEvent>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<BudgetLine> BudgetLines => Set<BudgetLine>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<CostCenter> CostCenters => Set<CostCenter>();
    public DbSet<CashOpeningBalance> CashOpeningBalances => Set<CashOpeningBalance>();
    public DbSet<CashForecastItem> CashForecastItems => Set<CashForecastItem>();
    public DbSet<WorkflowApproval> WorkflowApprovals => Set<WorkflowApproval>();
    public DbSet<WorkflowApprovalStep> WorkflowApprovalSteps => Set<WorkflowApprovalStep>();
    public DbSet<InAppNotification> InAppNotifications => Set<InAppNotification>();
    public DbSet<WorkflowPolicy> WorkflowPolicies => Set<WorkflowPolicy>();
    public DbSet<WorkflowAuditEvent> WorkflowAuditEvents => Set<WorkflowAuditEvent>();
    public DbSet<WorkflowAutomationRule> WorkflowAutomationRules => Set<WorkflowAutomationRule>();
    public DbSet<AccountingScheduledAutomation> AccountingScheduledAutomations => Set<AccountingScheduledAutomation>();
    public DbSet<AccountingOutboxDeliveryAttempt> AccountingOutboxDeliveryAttempts => Set<AccountingOutboxDeliveryAttempt>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    public DbSet<WebhookSubscription> WebhookSubscriptions => Set<WebhookSubscription>();
    public DbSet<WebhookDelivery> WebhookDeliveries => Set<WebhookDelivery>();
    public DbSet<EmailDelivery> EmailDeliveries => Set<EmailDelivery>();
    public DbSet<ManagedEmailTemplate> ManagedEmailTemplates => Set<ManagedEmailTemplate>();
    public DbSet<EmailSuppression> EmailSuppressions => Set<EmailSuppression>();
    public DbSet<EmailAllowlist> EmailAllowlists => Set<EmailAllowlist>();
    public DbSet<EmailConsent> EmailConsents => Set<EmailConsent>();
    public DbSet<EmailConsentAudit> EmailConsentAudits => Set<EmailConsentAudit>();
    public DbSet<EmailPrivacyRequest> EmailPrivacyRequests => Set<EmailPrivacyRequest>();
    public DbSet<DataRetentionPolicy> DataRetentionPolicies => Set<DataRetentionPolicy>();
    public DbSet<DataRetentionExecution> DataRetentionExecutions => Set<DataRetentionExecution>();
    public DbSet<SensitiveOperationApproval> SensitiveOperationApprovals => Set<SensitiveOperationApproval>();
    public DbSet<SensitiveOperationAudit> SensitiveOperationAudits => Set<SensitiveOperationAudit>();
    public DbSet<EmailCampaign> EmailCampaigns => Set<EmailCampaign>();
    public DbSet<EmailCampaignRecipient> EmailCampaignRecipients => Set<EmailCampaignRecipient>();
    public DbSet<EmailRateLimitSlot> EmailRateLimitSlots => Set<EmailRateLimitSlot>();
    public DbSet<EmailProviderEvent> EmailProviderEvents => Set<EmailProviderEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.Property(x => x.DisplayName).HasMaxLength(160).IsRequired();
            entity.HasIndex(x => x.NormalizedEmail).IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");
        });
        modelBuilder.Entity<CompanyMembership>(entity =>
        {
            entity.ToTable("CompanyMemberships"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Role).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => new { x.UserId, x.CompanyId }).IsUnique();
            entity.HasOne(x => x.User).WithMany(x => x.Memberships).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<StepUpGrant>(entity =>
        {
            entity.ToTable("StepUpGrants"); entity.HasKey(x => x.Id);
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Purpose).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.ExpiresAtUtc, x.ConsumedAtUtc });
        });
        modelBuilder.Entity<TrustedDevice>(entity =>
        {
            entity.ToTable("TrustedDevices"); entity.HasKey(x => x.Id);
            entity.Property(x => x.DeviceKeyHash).HasMaxLength(64).IsRequired();
            entity.Property(x => x.DeviceName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.LastIpAddress).HasMaxLength(64);
            entity.HasIndex(x => new { x.UserId, x.DeviceKeyHash }).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.RevokedAtUtc, x.ExpiresAtUtc });
        });
        modelBuilder.Entity<CompanyAccessPolicy>(entity =>
        {
            entity.ToTable("CompanyAccessPolicies"); entity.HasKey(x => x.Id);
            entity.Property(x => x.AllowedIpRangesJson).HasMaxLength(4000).IsRequired();
            entity.HasIndex(x => x.CompanyId).IsUnique();
        });
        modelBuilder.Entity<LoginSecurityEvent>(entity =>
        {
            entity.ToTable("LoginSecurityEvents"); entity.HasKey(x => x.Id);
            entity.Property(x => x.EmailFingerprint).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Outcome).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(80).IsRequired();
            entity.Property(x => x.IpAddress).HasMaxLength(64);
            entity.Property(x => x.UserAgent).HasMaxLength(500);
            entity.HasIndex(x => new { x.UserId, x.OccurredAtUtc });
            entity.HasIndex(x => new { x.EmailFingerprint, x.OccurredAtUtc });
            entity.HasIndex(x => new { x.CompanyId, x.OccurredAtUtc });
        });
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshTokens"); entity.HasKey(x => x.Id);
            entity.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
            entity.Property(x => x.IpAddress).HasMaxLength(64);
            entity.Property(x => x.UserAgent).HasMaxLength(500);
            entity.Property(x => x.DeviceName).HasMaxLength(120);
            entity.HasIndex(x => new { x.UserId, x.RevokedAtUtc, x.ExpiresAtUtc });
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Company>(entity =>
        {
            entity.ToTable("Companies"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.LegalName).HasMaxLength(250);
            entity.Property(x => x.NationalIdentifier).HasMaxLength(20);
            entity.Property(x => x.TaxIdentifier).HasMaxLength(30);
            entity.Property(x => x.RegistrationNumber).HasMaxLength(40);
            entity.Property(x => x.Email).HasMaxLength(254);
            entity.Property(x => x.Phone).HasMaxLength(30);
            entity.Property(x => x.Address).HasMaxLength(500);
            entity.Property(x => x.TimeZoneId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.DefaultLanguage).HasMaxLength(5).IsRequired();
        });
        modelBuilder.Entity<FiscalYear>(entity =>
        {
            entity.ToTable("FiscalYears"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Title).HasMaxLength(100).IsRequired();
            entity.HasOne(x => x.Company).WithMany(x => x.FiscalYears).HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.CompanyId, x.StartDate, x.EndDate });
            entity.HasIndex(x => x.CompanyId).IsUnique().HasFilter("[IsActive] = 1 AND [IsClosed] = 0");
        });
        modelBuilder.Entity<Branch>(entity =>
        {
            entity.ToTable("Branches"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Address).HasMaxLength(500);
            entity.Property(x => x.Phone).HasMaxLength(30);
            entity.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            entity.HasOne(x => x.Company).WithMany(x => x.Branches).HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Accounts"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            entity.HasOne(x => x.Parent).WithMany(x => x.Children).HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<JournalEntry>(entity =>
        {
            entity.ToTable("JournalEntries"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Number).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500);
            entity.HasIndex(x => new { x.CompanyId, x.FiscalYearId, x.Number }).IsUnique();
            entity.HasMany(x => x.Lines).WithOne(x => x.JournalEntry).HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<BankAccount>(entity =>
        {
            entity.ToTable("BankAccounts"); entity.HasKey(x => x.Id);
            entity.Property(x => x.BankName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.AccountTitle).HasMaxLength(160).IsRequired();
            entity.Property(x => x.AccountNumber).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Iban).HasMaxLength(40);
            entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.AccountNumber }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Account>().WithMany().HasForeignKey(x => x.LedgerAccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<TreasuryTransaction>(entity =>
        {
            entity.ToTable("TreasuryTransactions"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Amount).HasPrecision(19, 4);
            entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(x => x.ReferenceNumber).HasMaxLength(60).IsRequired();
            entity.Property(x => x.BankExecutionReference).HasMaxLength(100);
            entity.Property(x => x.Counterparty).HasMaxLength(180);
            entity.Property(x => x.Description).HasMaxLength(500);
            entity.HasIndex(x => new { x.CompanyId, x.TransactionDate });
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<FiscalYear>().WithMany().HasForeignKey(x => x.FiscalYearId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.BankAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<JournalEntry>().WithMany().HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BankStatementLine>(entity =>
        {
            entity.ToTable("BankStatementLines"); entity.HasKey(x => x.Id);
            entity.Property(x => x.ExternalReference).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(19, 4);
            entity.HasIndex(x => new { x.CompanyId, x.BankAccountId, x.ExternalReference }).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.TransactionDate });
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.BankAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TreasuryTransaction>().WithMany().HasForeignKey(x => x.MatchedTreasuryTransactionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BankStatementMatchLink>(entity =>
        {
            entity.ToTable("BankStatementMatchLinks"); entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.CompanyId, x.TreasuryTransactionId }).IsUnique();
            entity.HasIndex(x => new { x.BankStatementLineId, x.TreasuryTransactionId }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BankStatementLine>().WithMany().HasForeignKey(x => x.BankStatementLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TreasuryTransaction>().WithMany().HasForeignKey(x => x.TreasuryTransactionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BankStatementImportBatch>(entity =>
        {
            entity.ToTable("BankStatementImportBatches"); entity.HasKey(x => x.Id);
            entity.Property(x => x.FileName).HasMaxLength(260).IsRequired(); entity.Property(x => x.FileType).HasMaxLength(10).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(24).IsRequired(); entity.Property(x => x.ErrorSummary).HasMaxLength(2000);
            entity.HasIndex(x => new { x.CompanyId, x.BankAccountId, x.ImportedAtUtc });
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.BankAccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BankStatementAllocation>(entity =>
        {
            entity.ToTable("BankStatementAllocations"); entity.HasKey(x => x.Id); entity.Property(x => x.AllocatedAmount).HasPrecision(19,4);
            entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.BankStatementLineId, x.TreasuryTransactionId }).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.TreasuryTransactionId });
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BankStatementLine>().WithMany().HasForeignKey(x => x.BankStatementLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TreasuryTransaction>().WithMany().HasForeignKey(x => x.TreasuryTransactionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BankReconciliationPeriod>(entity =>
        {
            entity.ToTable("BankReconciliationPeriods"); entity.HasKey(x => x.Id);
            entity.Property(x => x.OpeningBalance).HasPrecision(19,4); entity.Property(x => x.ClosingBalance).HasPrecision(19,4);
            entity.Property(x => x.StatementMovement).HasPrecision(19,4); entity.Property(x => x.CalculatedClosingBalance).HasPrecision(19,4); entity.Property(x => x.Difference).HasPrecision(19,4);
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired(); entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => new { x.CompanyId, x.BankAccountId, x.PeriodStart, x.PeriodEnd }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.BankAccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BankAccountingRule>(entity =>
        {
            entity.ToTable("BankAccountingRules"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.DescriptionContains).HasMaxLength(120);
            entity.Property(x => x.CurrencyCode).HasMaxLength(3);
            entity.Property(x => x.MinimumAmount).HasPrecision(19,4); entity.Property(x => x.MaximumAmount).HasPrecision(19,4);
            entity.HasIndex(x => new { x.CompanyId, x.IsEnabled, x.Priority });
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Account>().WithMany().HasForeignKey(x => x.DebitAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Account>().WithMany().HasForeignKey(x => x.CreditAccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BankAccountingPosting>(entity =>
        {
            entity.ToTable("BankAccountingPostings"); entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceReference).HasMaxLength(100).IsRequired();
            entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(x => x.ForeignAmount).HasPrecision(19, 4); entity.Property(x => x.BaseAmount).HasPrecision(19, 4); entity.Property(x => x.ExchangeRate).HasPrecision(19, 8);
            entity.HasIndex(x => new { x.CompanyId, x.EventType, x.SourceReference }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.BankAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<FiscalYear>().WithMany().HasForeignKey(x => x.FiscalYearId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<JournalEntry>().WithMany().HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Cheque>(entity =>
        {
            entity.ToTable("Cheques"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Number).HasMaxLength(60).IsRequired();
            entity.Property(x => x.BankName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.PartyName).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(19, 4);
            entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.Number, x.Direction }).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.DueDate, x.Status });
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.BankAccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BusinessPartner>(entity =>
        {
            entity.ToTable("BusinessPartners"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(30).IsRequired(); entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.NationalId).HasMaxLength(20); entity.Property(x => x.EconomicCode).HasMaxLength(30);
            entity.Property(x => x.Phone).HasMaxLength(30); entity.Property(x => x.Email).HasMaxLength(254); entity.Property(x => x.Address).HasMaxLength(500);
            entity.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.ToTable("Invoices"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Number).HasMaxLength(40).IsRequired(); entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(x => x.Subtotal).HasPrecision(19,4); entity.Property(x => x.DiscountTotal).HasPrecision(19,4); entity.Property(x => x.TaxTotal).HasPrecision(19,4); entity.Property(x => x.GrandTotal).HasPrecision(19,4);
            entity.Property(x => x.Notes).HasMaxLength(1000); entity.HasIndex(x => new { x.CompanyId, x.FiscalYearId, x.Number }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<FiscalYear>().WithMany().HasForeignKey(x => x.FiscalYearId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BusinessPartner>().WithMany().HasForeignKey(x => x.PartnerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<JournalEntry>().WithMany().HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Lines).WithOne(x => x.Invoice).HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<InvoiceLine>(entity =>
        {
            entity.ToTable("InvoiceLines"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Description).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(19,4); entity.Property(x => x.UnitPrice).HasPrecision(19,4); entity.Property(x => x.DiscountAmount).HasPrecision(19,4);
            entity.Property(x => x.TaxRate).HasPrecision(9,4); entity.Property(x => x.LineSubtotal).HasPrecision(19,4); entity.Property(x => x.TaxAmount).HasPrecision(19,4); entity.Property(x => x.LineTotal).HasPrecision(19,4);
            entity.HasOne<Account>().WithMany().HasForeignKey(x => x.RevenueExpenseAccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Sku).HasMaxLength(50).IsRequired(); entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Unit).HasMaxLength(30).IsRequired(); entity.Property(x => x.ReorderLevel).HasPrecision(19,4); entity.Property(x => x.AverageCost).HasPrecision(19,4);
            entity.HasIndex(x => new { x.CompanyId, x.Sku }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.ToTable("Warehouses"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(30).IsRequired(); entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.ToTable("StockMovements"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Quantity).HasPrecision(19,4); entity.Property(x => x.UnitCost).HasPrecision(19,4); entity.Property(x => x.TotalCost).HasPrecision(19,4);
            entity.Property(x => x.Reference).HasMaxLength(80).IsRequired(); entity.Property(x => x.Notes).HasMaxLength(500);
            entity.HasIndex(x => new { x.CompanyId, x.ProductId, x.WarehouseId, x.MovementDate });
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.DestinationWarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StockMovement>().WithMany().HasForeignKey(x => x.ReversalOfMovementId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CostCenter>().WithMany().HasForeignKey(x => x.CostCenterId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<TreasuryTransaction>(entity =>
        {
            entity.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CostCenter>().WithMany().HasForeignKey(x => x.CostCenterId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CostCenter>().WithMany().HasForeignKey(x => x.CostCenterId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PayrollRun>(entity =>
        {
            entity.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CostCenter>().WithMany().HasForeignKey(x => x.CostCenterId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<FixedAsset>(entity =>
        {
            entity.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CostCenter>().WithMany().HasForeignKey(x => x.CostCenterId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CashOpeningBalance>(entity =>
        {
            entity.ToTable("CashOpeningBalances"); entity.HasKey(x => x.Id);
            entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(19, 4);
            entity.Property(x => x.Source).HasMaxLength(180);
            entity.HasIndex(x => new { x.CompanyId, x.CurrencyCode, x.AsOfDate }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<InAppNotification>(entity =>
        {
            entity.ToTable("InAppNotifications"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Category).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Message).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.ResourceType).HasMaxLength(40);
            entity.HasIndex(x => new { x.CompanyId, x.UserId, x.ReadAtUtc, x.CreatedAtUtc });
            entity.HasIndex(x => new { x.CompanyId, x.UserId, x.ResourceType, x.ResourceId, x.Title })
                .IsUnique().HasFilter("[ResourceType] = 'SecurityIncidentSla' AND [ResourceId] IS NOT NULL");
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<WorkflowPolicy>(entity =>
        {
            entity.ToTable("WorkflowPolicies"); entity.HasKey(x => x.Id);
            entity.Property(x => x.DocumentType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.ApprovalRolesJson).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.DocumentType }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<WorkflowAuditEvent>(entity =>
        {
            entity.ToTable("WorkflowAuditEvents"); entity.HasKey(x => x.Id);
            entity.Property(x => x.EventType).HasMaxLength(60).IsRequired();
            entity.Property(x => x.Details).HasMaxLength(1500).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.ApprovalId, x.OccurredAtUtc });
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<WorkflowApproval>(entity =>
        {
            entity.ToTable("WorkflowApprovals"); entity.HasKey(x => x.Id);
            entity.Property(x => x.DocumentType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.DocumentTitle).HasMaxLength(200).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.DocumentType, x.DocumentId });
            entity.HasIndex(x => new { x.CompanyId, x.Status, x.SubmittedAtUtc });
            entity.HasMany(x => x.Steps).WithOne(x => x.Approval).HasForeignKey(x => x.ApprovalId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<WorkflowApprovalStep>(entity =>
        {
            entity.ToTable("WorkflowApprovalSteps"); entity.HasKey(x => x.Id);
            entity.Property(x => x.RequiredRole).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Comment).HasMaxLength(1000);
            entity.HasIndex(x => new { x.Status, x.DueAtUtc });
            entity.HasIndex(x => new { x.ApprovalId, x.Sequence }).IsUnique();
        });
        modelBuilder.Entity<CashForecastItem>(entity =>
        {
            entity.ToTable("CashForecastItems"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Title).HasMaxLength(180).IsRequired();
            entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(19, 4);
            entity.Property(x => x.ProbabilityPercent).HasPrecision(5, 2);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => new { x.CompanyId, x.ExpectedDate });
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CostCenter>().WithMany().HasForeignKey(x => x.CostCenterId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<JournalEntryLine>(entity =>
        {
            entity.ToTable("JournalEntryLines"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Debit).HasPrecision(19, 4);
            entity.Property(x => x.Credit).HasPrecision(19, 4);
            entity.Property(x => x.Description).HasMaxLength(300);
            entity.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.AccountId);
        });

        modelBuilder.Entity<InvoiceSettlement>(entity =>
        {
            entity.ToTable("InvoiceSettlements");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Amount).HasPrecision(19, 4);
            entity.HasIndex(x => new { x.CompanyId, x.InvoiceId });
            entity.HasIndex(x => x.TreasuryTransactionId).IsUnique();
            entity.HasOne(x => x.Invoice).WithMany().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.TreasuryTransaction).WithMany().HasForeignKey(x => x.TreasuryTransactionId).OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("Employees"); entity.HasKey(x => x.Id);
            entity.Property(x => x.EmployeeNumber).HasMaxLength(40).IsRequired();
            entity.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(254); entity.Property(x => x.Phone).HasMaxLength(30);
            entity.Property(x => x.Department).HasMaxLength(120); entity.Property(x => x.JobTitle).HasMaxLength(120);
            entity.HasIndex(x => new { x.CompanyId, x.EmployeeNumber }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<EmploymentContract>(entity =>
        {
            entity.ToTable("EmploymentContracts"); entity.HasKey(x => x.Id);
            entity.Property(x => x.ContractNumber).HasMaxLength(50).IsRequired();
            entity.Property(x => x.BaseSalary).HasPrecision(19,4); entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.ContractNumber }).IsUnique();
            entity.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PayrollComponent>(entity =>
        {
            entity.ToTable("PayrollComponents"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(40).IsRequired(); entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Value).HasPrecision(19,6);
            entity.HasIndex(x => new { x.CompanyId, x.Code, x.EffectiveFrom }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PayrollRun>(entity =>
        {
            entity.ToTable("PayrollRuns"); entity.HasKey(x => x.Id);
            entity.Property(x => x.PeriodCode).HasMaxLength(30).IsRequired();
            entity.Property(x => x.TotalEarnings).HasPrecision(19,4); entity.Property(x => x.TotalDeductions).HasPrecision(19,4); entity.Property(x => x.NetPay).HasPrecision(19,4);
            entity.HasIndex(x => new { x.CompanyId, x.FiscalYearId, x.PeriodCode }).IsUnique();
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.PayrollRunId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<FiscalYear>().WithMany().HasForeignKey(x => x.FiscalYearId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PayrollLine>(entity =>
        {
            entity.ToTable("PayrollLines"); entity.HasKey(x => x.Id);
            entity.Property(x => x.BaseSalary).HasPrecision(19,4); entity.Property(x => x.GrossEarnings).HasPrecision(19,4);
            entity.Property(x => x.TotalDeductions).HasPrecision(19,4); entity.Property(x => x.NetPay).HasPrecision(19,4);
            entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.PayrollLineId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PayrollLineItem>(entity =>
        {
            entity.ToTable("PayrollLineItems"); entity.HasKey(x => x.Id);
            entity.Property(x => x.ComponentCode).HasMaxLength(40).IsRequired(); entity.Property(x => x.ComponentName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(19,4);
            entity.HasOne<PayrollComponent>().WithMany().HasForeignKey(x => x.PayrollComponentId).OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<FixedAssetCategory>(entity =>
        {
            entity.ToTable("FixedAssetCategories"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(40).IsRequired(); entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.AssetAccountCode).HasMaxLength(40); entity.Property(x => x.AccumulatedDepreciationAccountCode).HasMaxLength(40); entity.Property(x => x.DepreciationExpenseAccountCode).HasMaxLength(40);
            entity.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<FixedAsset>(entity =>
        {
            entity.ToTable("FixedAssets"); entity.HasKey(x => x.Id);
            entity.Property(x => x.AssetNumber).HasMaxLength(50).IsRequired(); entity.Property(x => x.Name).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000); entity.Property(x => x.SerialNumber).HasMaxLength(100);
            entity.Property(x => x.Location).HasMaxLength(160); entity.Property(x => x.Custodian).HasMaxLength(160);
            entity.Property(x => x.AcquisitionCost).HasPrecision(19,4); entity.Property(x => x.ResidualValue).HasPrecision(19,4);
            entity.Property(x => x.DecliningRatePercent).HasPrecision(9,4); entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.AssetNumber }).IsUnique();
            entity.HasOne<FixedAssetCategory>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AssetDepreciation>(entity =>
        {
            entity.ToTable("AssetDepreciations"); entity.HasKey(x => x.Id);
            entity.Property(x => x.PeriodCode).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(19,4); entity.Property(x => x.AccumulatedAmount).HasPrecision(19,4); entity.Property(x => x.BookValueAfter).HasPrecision(19,4);
            entity.HasIndex(x => new { x.CompanyId, x.FixedAssetId, x.PeriodCode }).IsUnique();
            entity.HasOne<FixedAsset>().WithMany().HasForeignKey(x => x.FixedAssetId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<FiscalYear>().WithMany().HasForeignKey(x => x.FiscalYearId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<FixedAssetEvent>(entity =>
        {
            entity.ToTable("FixedAssetEvents"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Reference).HasMaxLength(100); entity.Property(x => x.Notes).HasMaxLength(1000); entity.Property(x => x.Proceeds).HasPrecision(19,4);
            entity.HasOne<FixedAsset>().WithMany().HasForeignKey(x => x.FixedAssetId).OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<Project>(entity =>
        {
            entity.ToTable("Projects"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(180).IsRequired();
            entity.Property(x => x.CustomerName).HasMaxLength(180);
            entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(x => x.ContractValue).HasPrecision(19, 4);
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CostCenter>(entity =>
        {
            entity.ToTable("CostCenters"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Department).HasMaxLength(120);
            entity.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<JournalEntryLine>(entity =>
        {
            entity.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CostCenter).WithMany().HasForeignKey(x => x.CostCenterId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.ProjectId);
            entity.HasIndex(x => x.CostCenterId);
        });

        modelBuilder.Entity<Budget>(entity => {
            entity.ToTable("Budgets"); entity.HasKey(x=>x.Id);
            entity.Property(x=>x.Name).HasMaxLength(180).IsRequired(); entity.Property(x=>x.VersionCode).HasMaxLength(30).IsRequired(); entity.Property(x=>x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.HasIndex(x=>new{x.CompanyId,x.FiscalYearId,x.VersionCode}).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(x=>x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<FiscalYear>().WithMany().HasForeignKey(x=>x.FiscalYearId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x=>x.Lines).WithOne().HasForeignKey(x=>x.BudgetId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<BudgetLine>(entity => {
            entity.ToTable("BudgetLines"); entity.HasKey(x=>x.Id);
            entity.Property(x=>x.AccountCode).HasMaxLength(40).IsRequired(); entity.Property(x=>x.AccountName).HasMaxLength(180).IsRequired();
            entity.Property(x=>x.CostCenterCode).HasMaxLength(50); entity.Property(x=>x.DepartmentCode).HasMaxLength(50); entity.Property(x=>x.Notes).HasMaxLength(1000);
            entity.Property(x=>x.PlannedAmount).HasPrecision(19,4);
            entity.HasOne<Account>().WithMany().HasForeignKey(x=>x.AccountId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AccountingOutboxMessage>(entity =>
        {
            entity.ToTable("AccountingOutboxMessages"); entity.HasKey(x => x.Id);
            entity.Property(x => x.EventType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.PayloadJson).HasMaxLength(4000).IsRequired();
            entity.Property(x => x.LastError).HasMaxLength(1000);
            entity.Property(x => x.Provider).HasMaxLength(40);
            entity.Property(x => x.ProviderMessageId).HasMaxLength(200);
            entity.HasIndex(x => new { x.Status, x.OccurredAtUtc });
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BankAccountingJobAttempt>(entity =>
        {
            entity.ToTable("BankAccountingJobAttempts"); entity.HasKey(x => x.Id);
            entity.Property(x => x.WorkerId).HasMaxLength(160).IsRequired();
            entity.Property(x => x.ErrorMessage).HasMaxLength(1000);
            entity.HasIndex(x => new { x.CompanyId, x.JobId, x.AttemptNumber }).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.StartedAtUtc });
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BankAccountingAutomationJob>().WithMany().HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<AutomationWorkerHeartbeat>(entity =>
        {
            entity.ToTable("AutomationWorkerHeartbeats"); entity.HasKey(x => x.WorkerId);
            entity.Property(x => x.WorkerId).HasMaxLength(160);
            entity.Property(x => x.HostName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.LastError).HasMaxLength(1000);
            entity.Property(x => x.Provider).HasMaxLength(40);
            entity.Property(x => x.ProviderMessageId).HasMaxLength(200);
        });
        modelBuilder.Entity<BankAccountingAutomationJob>(entity =>
        {
            entity.ToTable("BankAccountingAutomationJobs"); entity.HasKey(x => x.Id);
            entity.Property(x => x.IdempotencyKey).HasMaxLength(120).IsRequired();
            entity.Property(x => x.SourceReference).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(x => x.ForeignAmount).HasPrecision(19,4); entity.Property(x => x.BaseAmount).HasPrecision(19,4);
            entity.Property(x => x.LastError).HasMaxLength(1000);
            entity.Property(x => x.Provider).HasMaxLength(40);
            entity.Property(x => x.ProviderMessageId).HasMaxLength(200); entity.Property(x => x.LeaseOwner).HasMaxLength(120);
            entity.HasIndex(x => new { x.CompanyId, x.IdempotencyKey }).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.Status, x.CreatedAtUtc });
            entity.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.BankAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<FiscalYear>().WithMany().HasForeignKey(x => x.FiscalYearId).OnDelete(DeleteBehavior.Restrict);
        });
    
        modelBuilder.Entity<WorkflowAutomationRule>(entity =>
        {
            entity.ToTable("WorkflowAutomationRules"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.TriggerEvent).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ConditionJson).HasMaxLength(4000).IsRequired();
            entity.Property(x => x.ActionType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ActionConfigJson).HasMaxLength(4000).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.IsEnabled, x.Priority });
        });
        modelBuilder.Entity<AccountingScheduledAutomation>(entity =>
        {
            entity.ToTable("AccountingScheduledAutomations"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.EventType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.PayloadJson).HasMaxLength(4000).IsRequired();
            entity.HasIndex(x => new { x.IsEnabled, x.NextRunAtUtc });
            entity.HasIndex(x => new { x.CompanyId, x.Name }).IsUnique();
        });
        modelBuilder.Entity<AccountingOutboxDeliveryAttempt>(entity =>
        {
            entity.ToTable("AccountingOutboxDeliveryAttempts"); entity.HasKey(x => x.Id);
            entity.Property(x => x.HandlerName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.ErrorMessage).HasMaxLength(1000);
            entity.HasIndex(x => new { x.OutboxMessageId, x.AttemptNumber }).IsUnique();
        });

        modelBuilder.Entity<NotificationPreference>(entity =>
        {
            entity.ToTable("NotificationPreferences"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Channel).HasMaxLength(30).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.UserId, x.Channel }).IsUnique();
        });
        modelBuilder.Entity<WebhookSubscription>(entity =>
        {
            entity.ToTable("WebhookSubscriptions"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.EndpointUrl).HasMaxLength(2048).IsRequired();
            entity.Property(x => x.EventTypesJson).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.SigningSecret).HasMaxLength(256).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.IsEnabled });
        });
        modelBuilder.Entity<WebhookDelivery>(entity =>
        {
            entity.ToTable("WebhookDeliveries"); entity.HasKey(x => x.Id);
            entity.Property(x => x.ResponseExcerpt).HasMaxLength(1000);
            entity.Property(x => x.ErrorMessage).HasMaxLength(1000);
            entity.HasIndex(x => new { x.CompanyId, x.OutboxMessageId, x.SubscriptionId, x.AttemptNumber }).IsUnique();
        });

        modelBuilder.Entity<EmailDelivery>(entity =>
        {
            entity.ToTable("EmailDeliveries"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Recipient).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Subject).HasMaxLength(250).IsRequired();
            entity.Property(x => x.Language).HasMaxLength(5).IsRequired();
            entity.Property(x => x.LastError).HasMaxLength(1000);
            entity.Property(x => x.Provider).HasMaxLength(40);
            entity.Property(x => x.ProviderMessageId).HasMaxLength(200);
            entity.HasIndex(x => new { x.CompanyId, x.CreatedAtUtc });
            entity.HasIndex(x => new { x.OutboxMessageId, x.Recipient }).IsUnique();
        });

        modelBuilder.Entity<ManagedEmailTemplate>(entity =>
        {
            entity.ToTable("ManagedEmailTemplates"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Key).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Language).HasMaxLength(5).IsRequired();
            entity.Property(x => x.SubjectTemplate).HasMaxLength(250).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.Key, x.Language }).IsUnique();
        });
        modelBuilder.Entity<EmailSuppression>(entity =>
        {
            entity.ToTable("EmailSuppressions"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.Email }).IsUnique();
        });

        modelBuilder.Entity<EmailAllowlist>(entity =>
        {
            entity.ToTable("EmailAllowlists"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Note).HasMaxLength(160);
            entity.HasIndex(x => new { x.CompanyId, x.Email }).IsUnique();
        });

        modelBuilder.Entity<EmailConsent>(entity =>
        {
            entity.ToTable("EmailConsents"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Purpose).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Source).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ConsentVersion).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EvidenceReference).HasMaxLength(1000);
            entity.HasIndex(x => new { x.CompanyId, x.Email, x.Purpose }).IsUnique();
        });
        modelBuilder.Entity<EmailConsentAudit>(entity =>
        {
            entity.ToTable("EmailConsentAudits"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Purpose).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Action).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Source).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ConsentVersion).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EvidenceReference).HasMaxLength(1000);
            entity.HasIndex(x => new { x.CompanyId, x.Email, x.OccurredAtUtc });
        });

        modelBuilder.Entity<EmailPrivacyRequest>(entity =>
        {
            entity.ToTable("EmailPrivacyRequests"); entity.HasKey(x => x.Id);
            entity.Property(x => x.RequesterEmail).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Details).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.ResolutionNote).HasMaxLength(2000);
            entity.HasIndex(x => new { x.CompanyId, x.RequesterUserId, x.SubmittedAtUtc });
            entity.HasIndex(x => new { x.CompanyId, x.Status, x.SubmittedAtUtc });
        });

        modelBuilder.Entity<DataRetentionPolicy>(entity =>
        {
            entity.ToTable("DataRetentionPolicies"); entity.HasKey(x => x.Id);
            entity.Property(x => x.DataCategory).HasMaxLength(60).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.DataCategory }).IsUnique();
        });
        modelBuilder.Entity<DataRetentionExecution>(entity =>
        {
            entity.ToTable("DataRetentionExecutions"); entity.HasKey(x => x.Id);
            entity.Property(x => x.DataCategory).HasMaxLength(60).IsRequired();
            entity.Property(x => x.Operation).HasMaxLength(80).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.ExecutedAtUtc });
        });
        modelBuilder.Entity<SensitiveOperationApproval>(entity =>
        {
            entity.ToTable("SensitiveOperationApprovals"); entity.HasKey(x => x.Id);
            entity.Property(x => x.OperationType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(24).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.DecisionNote).HasMaxLength(1000);
            entity.HasIndex(x => new { x.CompanyId, x.Status, x.RequestedAtUtc });
        });
        modelBuilder.Entity<SensitiveOperationAudit>(entity =>
        {
            entity.ToTable("SensitiveOperationAudits"); entity.HasKey(x => x.Id);
            entity.Property(x => x.EventType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Details).HasMaxLength(2000).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.OccurredAtUtc });
            entity.HasIndex(x => new { x.ApprovalId, x.OccurredAtUtc });
        });

        modelBuilder.Entity<EmailCampaign>(entity =>
        {
            entity.ToTable("EmailCampaigns"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Language).HasMaxLength(5).IsRequired();
            entity.Property(x => x.Subject).HasMaxLength(160).IsRequired();
            entity.Property(x => x.TemplateKey).HasMaxLength(100);
            entity.Property(x => x.LastError).HasMaxLength(1000);
            entity.Property(x => x.Provider).HasMaxLength(40);
            entity.Property(x => x.ProviderMessageId).HasMaxLength(200);
            entity.Property(x => x.LeaseOwner).HasMaxLength(120);
            entity.HasIndex(x => new { x.CompanyId, x.Status, x.ScheduledAtUtc });
            entity.HasIndex(x => new { x.Status, x.LeaseExpiresAtUtc });
        });
        modelBuilder.Entity<EmailCampaignRecipient>(entity =>
        {
            entity.ToTable("EmailCampaignRecipients"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(24).IsRequired();
            entity.Property(x => x.LastError).HasMaxLength(1000);
            entity.HasIndex(x => new { x.CampaignId, x.UserId }).IsUnique();
            entity.HasIndex(x => new { x.OutboxMessageId }).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.Status, x.QueuedAtUtc });
            entity.HasOne<EmailCampaign>().WithMany().HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<EmailRateLimitSlot>(entity =>
        {
            entity.ToTable("EmailRateLimitSlots"); entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.WindowStartUtc, x.SlotNumber }).IsUnique();
            entity.HasIndex(x => x.OutboxMessageId);
        });
        modelBuilder.Entity<SecurityOperationsEvent>(entity =>
        {
            entity.ToTable("SecurityOperationsEvents"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Category).HasMaxLength(40).IsRequired();
            entity.Property(x => x.EventType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Severity).HasMaxLength(16).IsRequired();
            entity.Property(x => x.Outcome).HasMaxLength(24).IsRequired();
            entity.Property(x => x.RemoteIp).HasMaxLength(64);
            entity.Property(x => x.RequestPath).HasMaxLength(500);
            entity.Property(x => x.Details).HasMaxLength(2000).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.OccurredAtUtc });
            entity.HasIndex(x => new { x.EventType, x.OccurredAtUtc });
        });
        modelBuilder.Entity<SecurityDetectionRule>(entity =>
        {
            entity.ToTable("SecurityDetectionRules"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.RuleType).HasMaxLength(60).IsRequired();
            entity.Property(x => x.Severity).HasMaxLength(16).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.IsEnabled, x.RuleType });
        });
        modelBuilder.Entity<SecurityIncidentSlaPolicy>(entity =>
        {
            entity.ToTable("SecurityIncidentSlaPolicies"); entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.CompanyId).IsUnique();
        });

        modelBuilder.Entity<SecurityIncidentActivity>(entity =>
        {
            entity.ToTable("SecurityIncidentActivities"); entity.HasKey(x => x.Id);
            entity.Property(x => x.ActivityType).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Content).HasMaxLength(4000).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.IncidentId, x.CreatedAtUtc });
        });

        modelBuilder.Entity<SecurityRiskPolicy>(entity =>
        {
            entity.ToTable("SecurityRiskPolicies"); entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.CompanyId).IsUnique();
        });
        modelBuilder.Entity<SecurityResponseAction>(entity =>
        {
            entity.ToTable("SecurityResponseActions"); entity.HasKey(x => x.Id);
            entity.Property(x => x.ActionType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(1200).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.IncidentId, x.PerformedAtUtc });
        });

        modelBuilder.Entity<SecurityComplianceEvaluation>(entity =>
        {
            entity.ToTable("SecurityComplianceEvaluations"); entity.HasKey(x => x.Id);
            entity.Property(x => x.OverallStatus).HasMaxLength(16).IsRequired();
            entity.Property(x => x.Summary).HasMaxLength(2000).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.EvaluatedAtUtc });
        });
        modelBuilder.Entity<SecurityComplianceCheckResult>(entity =>
        {
            entity.ToTable("SecurityComplianceCheckResults"); entity.HasKey(x => x.Id);
            entity.Property(x => x.CheckCode).HasMaxLength(60).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(16).IsRequired();
            entity.Property(x => x.Evidence).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.Recommendation).HasMaxLength(1000).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.EvaluationId });
        });

        modelBuilder.Entity<SecurityDetectionRun>(entity =>
        {
            entity.ToTable("SecurityDetectionRuns"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasMaxLength(24).IsRequired();
            entity.Property(x => x.Summary).HasMaxLength(2000).IsRequired();
            entity.HasIndex(x => new { x.CompanyId, x.StartedAtUtc });
            entity.HasIndex(x => x.RuleId);
        });

        modelBuilder.Entity<SecurityIncident>(entity =>
        {
            entity.ToTable("SecurityIncidents"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Severity).HasMaxLength(16).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(24).IsRequired();
            entity.Property(x => x.AssignedTo).HasMaxLength(160);
            entity.Property(x => x.ResolutionNote).HasMaxLength(2000);
            entity.HasIndex(x => new { x.CompanyId, x.Status, x.CreatedAtUtc });
            entity.HasIndex(x => x.SourceEventId).IsUnique().HasFilter("[SourceEventId] IS NOT NULL");
        });

        modelBuilder.Entity<EmailProviderEvent>(entity =>
        {
            entity.ToTable("EmailProviderEvents"); entity.HasKey(x => x.Id);
            entity.Property(x => x.ProviderEventId).HasMaxLength(160).IsRequired();
            entity.Property(x => x.EventType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Recipient).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Detail).HasMaxLength(1000);
            entity.HasIndex(x => x.ProviderEventId).IsUnique();
            entity.HasIndex(x => new { x.CompanyId, x.ReceivedAtUtc });
        });
}
}
