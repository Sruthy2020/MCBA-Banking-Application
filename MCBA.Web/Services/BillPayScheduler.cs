using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MCBA.Infrastructure;
using MCBA.Infrastructure.Entities;

namespace MCBA.Web.Services
{
    /// <summary>
    /// Background worker that wakes up on a timer and processes due bill payments.
    /// - Prevents overlapping runs with a semaphore.
    /// - Uses EF execution strategy + short CTS to handle transient SQL timeouts.
    /// - Reads with AsNoTracking then Attach/Reload per entity before updating.
    /// </summary>
    public sealed class BillPayScheduler : BackgroundService
    {
        // DI
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BillPayScheduler> _logger;

        // Prevent overlapping passes.
        private readonly SemaphoreSlim _gate = new(1, 1);

        // Friendly comment length cap for transactions.
        private const int CommentMax = 30;

        // How often to check for due bills.
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

        public BillPayScheduler(IServiceScopeFactory scopeFactory, ILogger<BillPayScheduler> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("BillPay scheduler started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // Skip if the previous pass is still running.
                    if (await _gate.WaitAsync(0, stoppingToken))
                    {
                        try
                        {
                            await ProcessDueBillsAsync(stoppingToken);
                        }
                        finally
                        {
                            _gate.Release();
                        }
                    }
                    else
                    {
                        _logger.LogWarning("Previous BillPay pass still running; skipping this tick.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unhandled error while processing scheduled bills.");
                }

                try { await Task.Delay(Interval, stoppingToken); }
                catch (TaskCanceledException) { /* shutting down */ }
            }

            _logger.LogInformation("BillPay scheduler stopped.");
        }

        private static string Trunc(string? s, int max)
            => string.IsNullOrWhiteSpace(s) ? string.Empty
                                            : (s.Length <= max ? s : s[..max]);

        /// <summary>
        /// Finds all pending bills due now and attempts to process them.
        /// </summary>
        private async Task ProcessDueBillsAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<MCBADbContext>();

            var now = DateTime.UtcNow;

            // Short per operation timeout to avoid a stuck read blocking the whole pass.
            using var shortCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            shortCts.CancelAfter(TimeSpan.FromSeconds(10));

            // EF execution strategy cooperates with UseSqlServer(...EnableRetryOnFailure(...))
            var strategy = db.Database.CreateExecutionStrategy();

            // Fetch due items with a lightweight, no-tracking query.
            var due = await strategy.ExecuteAsync(async () =>
            {
                return await db.BillPays
                    .AsNoTracking()
                    .Include(b => b.Account)
                    .Include(b => b.Payee)
                    .Where(b => b.Status == 'P' && b.ScheduleTimeUtc <= now)
                    .OrderBy(b => b.ScheduleTimeUtc)
                    .ToListAsync(shortCts.Token);
            });

            _logger.LogInformation("Found {Count} due bill(s) at {Now:u}.", due.Count, now);

            foreach (var b in due)
            {
                ct.ThrowIfCancellationRequested();

                // Attach a tracked copy and refresh from DB to avoid acting on stale data.
                db.Attach(b);
                await db.Entry(b).ReloadAsync(ct);

                // If another process updated the row meanwhile, skip it.
                if (b.Status != 'P') continue;

                try
                {
                    var acct = b.Account!;
                    if (acct.Balance < b.Amount)
                    {
                        b.Status = 'F';
                        b.LastAttemptUtc = now;
                        b.Error = $"Insufficient funds. Balance {acct.Balance:C}, needs {b.Amount:C}.";
                        await db.SaveChangesAsync(ct);

                        _logger.LogWarning("BillPay {Id} failed due to insufficient funds.", b.BillPayID);
                        continue;
                    }

                    // Debit the account
                    acct.Balance -= b.Amount;

                    // Add a ledger transaction
                    var comment = Trunc($"BillPay to {b.Payee!.Name} (#{b.PayeeID})", CommentMax);
                    db.Transactions.Add(new Transaction
                    {
                        TransactionType = 'B', // bill payment
                        AccountNumber = b.AccountNumber,
                        DestinationAccountNumber = null,
                        Amount = b.Amount,
                        Comment = comment,
                        TransactionTimeUtc = now
                    });

                    // Mark attempt + clear error
                    b.LastAttemptUtc = now;
                    b.Error = null;

                    // Recurrence logic
                    if (b.Period == 'O')
                    {
                        b.Status = 'S'; // settled/completed
                    }
                    else
                    {
                        b.ScheduleTimeUtc = b.ScheduleTimeUtc.AddMonths(1);
                        b.Status = 'P'; // stays pending for next month
                    }

                    await db.SaveChangesAsync(ct);

                    _logger.LogInformation("Processed BillPay {Id} successfully.", b.BillPayID);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    // Flip to failed and log a generic error (details in logs)
                    b.Status = 'F';
                    b.LastAttemptUtc = DateTime.UtcNow;
                    b.Error = "Unexpected error processing payment.";
                    await db.SaveChangesAsync(ct);

                    _logger.LogError(ex, "BillPay {Id} failed with exception.", b.BillPayID);
                }
            }
        }
    }
}
