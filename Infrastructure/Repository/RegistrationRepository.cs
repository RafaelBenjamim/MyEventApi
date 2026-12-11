using Microsoft.EntityFrameworkCore;
using MyEventApi.Core.Dtos;
using MyEventApi.Core.Entities;
using MyEventApi.Core.Enums;
using MyEventApi.Core.Interfaces;
using MyEventApi.Infrastructure.Data;
using Npgsql;
using System.Text.RegularExpressions;

namespace MyEventApi.Infrastructure.Repository
{
    public class RegistrationRepository : IRegistrationRepository
    {
        private readonly AppDbContext _context;

        public RegistrationRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<int> CountActiveByEvent(Guid eventId)
        {
            return await _context.Registrations.Where(r => r.EventId == eventId && r.Status != ERegistrationStatus.Cancelled).CountAsync();
        }

        public async Task<bool> HasActiveRegistrationByEventAndPhone(Guid eventId, string phone)
        {
            var registeredPhones = await _context.Registrations
                .Where(r =>
                r.EventId == eventId &&
                r.Status != ERegistrationStatus.Cancelled)
                .Select(r => r.Phone)
                .ToListAsync();

            return registeredPhones.Any(registeredPhone =>
                Regex.Replace(registeredPhone, @"\D", string.Empty) == phone);
        }

        public async Task<bool> TryAddRegistration(RegistrationEntity registration)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            try
            {
                var eventEntity = await _context.Events.FirstOrDefaultAsync(item => item.Id == registration.EventId);
                if (eventEntity is null)
                    return false;

                var activeCount = await _context.Registrations.CountAsync(item =>
                    item.EventId == registration.EventId &&
                    item.Status != ERegistrationStatus.Cancelled);

                if (activeCount >= eventEntity.MaxAttendees)
                    return false;

                await _context.Registrations.AddAsync(registration);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is PostgresException postgresException &&
                (postgresException.SqlState == PostgresErrorCodes.UniqueViolation ||
                 postgresException.SqlState == PostgresErrorCodes.SerializationFailure))
            {
                await transaction.RollbackAsync();
                _context.Entry(registration).State = EntityState.Detached;
                return false;
            }
        }

        public async Task UpdateRegistration(RegistrationEntity registration)
        {
            _context.Registrations.Update(registration);
            await _context.SaveChangesAsync();
        }

        public async Task<RegistrationEntity?> GetById(Guid id)
        {
            return await _context.Registrations.FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<RegistrationEntity> GetbyIdWithEvent(Guid id)
        {
            return await _context.Registrations.Include(r => r.Event).FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<List<UserRegistrationDto>> GetRegistrationsByEvent(Guid eventId)
        {
            return await _context.Registrations.Include(r => r.Event)
                .Where(r => r.EventId == eventId)
                .Select(r => new UserRegistrationDto
                {
                    Name = r.Name,
                    Email = r.Email,
                    Phone = r.Phone,
                    status = r.Status
                })
                .ToListAsync();
        }

        public async Task<bool> IsMemberFiorellaByPhone(string phone)
        {
            return await _context.FiorellaMembers.AnyAsync(member => member.Phone == phone);
        }

        public async Task<bool> CancelRegistration(Guid registrationId)
        {
            var registration = await _context.Registrations.FirstOrDefaultAsync(item => item.Id == registrationId);
            if (registration is null || registration.Status == ERegistrationStatus.Cancelled)
                return false;

            registration.Status = ERegistrationStatus.Cancelled;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
