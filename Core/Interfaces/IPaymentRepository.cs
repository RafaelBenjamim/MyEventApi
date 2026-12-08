using MyEventApi.Core.Entities;

namespace MyEventApi.Core.Interfaces
{
    public interface IPaymentRepository
    {
        Task<bool> TryConfirmRegistrationPayment(Guid registrationId, PaymentEntity payment);
    }
}
