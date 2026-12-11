using MyEventApi.Core.Dtos;
using MyEventApi.Core.Entities;
using MyEventApi.Core.Enums;
using MyEventApi.Core.Interfaces;

namespace MyEventApi.Application.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly IRegistrationRepository _registrationRepository;
        private readonly IPaymentRepository _paymentRepository;
        private readonly IEmailService _emailService;
        private readonly IEventRepository _eventRepository;
        private readonly IStoreRepository _storeRepository;
        private readonly IPaymentGatewayFactory _gatewayFactory;

        public PaymentService(
            IRegistrationRepository registrationRepository,
            IPaymentRepository paymentRepository,
            IEmailService emailService,
            IEventRepository eventRepository,
            IStoreRepository storeRepository,
            IPaymentGatewayFactory gatewayFactory)
        {
            _registrationRepository = registrationRepository;
            _paymentRepository = paymentRepository;
            _emailService = emailService;
            _eventRepository = eventRepository;
            _storeRepository = storeRepository;
            _gatewayFactory = gatewayFactory;
        }

        public async Task HandleWebhook(PaymentWebhookRequestDto request)
        {
            if (!Guid.TryParse(request.OrderNsu, out var registrationId))
                throw new InvalidOperationException("OrderNsu inválido.");

            var registration = await _registrationRepository.GetById(registrationId);

            if (registration is null)
                throw new InvalidOperationException("Nenhuma inscrição encontrada.");

            if (registration.Status != ERegistrationStatus.Pending)
                return;

            var eventDetails = await _eventRepository.GetById(registration.EventId);
            if (eventDetails is null)
                throw new InvalidOperationException("Evento da inscrição não encontrado.");

            var store = await _storeRepository.GetByIdStore(eventDetails.StoreId);
            if (store?.PaymentProvider is null)
                throw new InvalidOperationException("A loja não possui provedor de pagamento configurado.");

            var gateway = _gatewayFactory.GetGateway(store.PaymentProvider.Value);
            var verification = await gateway.VerifyPayment(store, request);
            var expectedAmountCents = decimal.ToInt32(decimal.Round(
                registration.FinalPrice * 100m,
                0,
                MidpointRounding.AwayFromZero));

            if (!verification.IsPaid || verification.PaidAmountCents != expectedAmountCents)
                throw new InvalidOperationException("O pagamento não foi confirmado pela InfinitePay ou o valor não corresponde à inscrição.");

            var payment = new PaymentEntity
            {
                Id = Guid.NewGuid(),
                RegistrationId = registration.Id,
                AmountPaid = verification.PaidAmountCents / 100m,
                GatewayStatus = "Verified",
                TransactionId = request.TransactionNsu,
                ConfirmedAt = DateTime.UtcNow
            };

            var confirmed = await _paymentRepository.TryConfirmRegistrationPayment(registration.Id, registration.Phone, payment);
            if (!confirmed)
                return;

            if(eventDetails is not null)
            {
                var FormatedDate = eventDetails.Date.ToString("dd/MM/yyyy", new System.Globalization.CultureInfo("pt-BR"));

                try
                {
                    await _emailService.SendPaymentConfirmation(
                    email: registration.Email,
                name: registration.Name,
                eventTitle: eventDetails.Title,
                eventDate: FormatedDate,
                eventLocation: eventDetails.Location ?? "A confirmar",
                registrationId: registration.Id.ToString(),
                    eventPrice: registration.FinalPrice
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Falha no envio do e-mail de confirmação da inscrição {registration.Id}: {ex.Message}");
                }
            }

        }
    }
}