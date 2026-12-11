using MyEventApi.Core.Entities;

namespace MyEventApi.Core.Interfaces
{
    public interface IPaymentRepository
    {
        Task<bool> TryConfirmRegistrationPayment(Guid registrationId, string memberPhone, PaymentEntity payment);
    }
}
