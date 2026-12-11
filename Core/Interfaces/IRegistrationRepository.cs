using MyEventApi.Core.Dtos;
using MyEventApi.Core.Entities;

namespace MyEventApi.Core.Interfaces
{
    public interface IRegistrationRepository
    {
        Task<int> CountActiveByEvent(Guid eventId);
        Task<bool> HasActiveRegistrationByEventAndPhone(Guid eventId, string phone);
        Task<bool> TryAddRegistration(RegistrationEntity registration);
        Task UpdateRegistration(RegistrationEntity registration);
        Task<RegistrationEntity?> GetById(Guid id);
        Task<RegistrationEntity> GetbyIdWithEvent(Guid id);
        Task<List<UserRegistrationDto>> GetRegistrationsByEvent(Guid Id);
        Task<bool> IsMemberFiorellaByPhone(string phone);
        Task<bool> CancelRegistration(Guid registrationId);
    }
}
