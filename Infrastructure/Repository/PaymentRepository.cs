using Microsoft.EntityFrameworkCore;
using MyEventApi.Core.Entities;
using MyEventApi.Core.Enums;
using MyEventApi.Core.Interfaces;
using MyEventApi.Infrastructure.Data;
using Npgsql;

namespace MyEventApi.Infrastructure.Repository
{
    public class PaymentRepository : IPaymentRepository
    {
        private readonly AppDbContext _appDbContext;

        public PaymentRepository(AppDbContext appDbContext)
        {
            _appDbContext = appDbContext;
        }

        public async Task<bool> TryConfirmRegistrationPayment(Guid registrationId, string memberPhone, PaymentEntity payment)
        {
            await using var transaction = await _appDbContext.Database.BeginTransactionAsync();
            var registration = await _appDbContext.Registrations.FirstOrDefaultAsync(item =>
                item.Id == registrationId &&
                item.Status == ERegistrationStatus.Pending);

            if (registration is null)
                return false;

            registration.Status = ERegistrationStatus.Confirmed;
            await _appDbContext.Payments.AddAsync(payment);

            await _appDbContext.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO ""FiorellaMembers"" (""Phone"", ""CreatedAt"")
                VALUES ({memberPhone}, {DateTime.UtcNow})
                ON CONFLICT (""Phone"") DO NOTHING");

            try
            {
                await _appDbContext.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is PostgresException postgresException &&
                postgresException.SqlState == PostgresErrorCodes.UniqueViolation &&
                postgresException.ConstraintName == "IX_Payments_RegistrationId")
            {
                await transaction.RollbackAsync();
                _appDbContext.Entry(payment).State = EntityState.Detached;
                return false;
            }
        }
    }
}
