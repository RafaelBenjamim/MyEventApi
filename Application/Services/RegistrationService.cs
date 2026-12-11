using MyEventApi.Core.Dtos;
using MyEventApi.Core.Entities;
using MyEventApi.Core.Enums;
using MyEventApi.Core.Interfaces;
using System.Text.RegularExpressions;

namespace MyEventApi.Application.Services
{
    public class RegistrationService : IRegistrationService
    {
        private readonly IRegistrationRepository _registrationRepository;
        private readonly IEventRepository _eventRepository;
        private readonly IPaymentGatewayFactory _gatewayFactory;
        private readonly IStoreRepository _storeRepository;
        private readonly ICurrentUserService _currentUserService;


        public RegistrationService (
            IRegistrationRepository registrationRepository,
            IEventRepository eventRepository,
            IPaymentGatewayFactory gatewayFactory,
            IStoreRepository storeRepository,
            ICurrentUserService currentUserService)
        {
            _registrationRepository = registrationRepository;
            _eventRepository = eventRepository;
            _gatewayFactory = gatewayFactory;
            _storeRepository = storeRepository;
            _currentUserService = currentUserService;
        }


        public async Task<RegistrationResponseDto> CreateRegistration(CreateRegistrationRequest request)
        {
            var eventEntity = await _eventRepository.GetById(request.EventId);

            if (eventEntity == null)
                throw new InvalidOperationException("Evento não encontrado!");

            if (!request.AgreedToTerms)
                throw new InvalidOperationException("É necessário aceitar os termos para realizar a inscrição.");

            if (eventEntity.Date <= DateTime.UtcNow)
                throw new InvalidOperationException("Este evento não aceita novas inscrições.");

            var phone = Regex.Replace(request.Phone ?? string.Empty, @"\D", string.Empty);
            if (phone.Length is < 10 or > 15)
                throw new InvalidOperationException("Informe um telefone válido com DDI e DDD, se aplicável.");

            if (await _registrationRepository.HasActiveRegistrationByEventAndPhone(request.EventId, phone))
                throw new InvalidOperationException("Este telefone já possui uma inscrição ativa para este evento.");

            var activeCount = await _registrationRepository.CountActiveByEvent(request.EventId);

            if(activeCount >= eventEntity.MaxAttendees)
                throw new InvalidOperationException("Vagas esgotadas para este evento!");

            var store = await _storeRepository.GetByIdStore(eventEntity.StoreId);
            if (store is null)
                throw new InvalidOperationException("Loja não encontrada!");

            if (store.PaymentProvider is null)
                throw new InvalidOperationException("Esta loja ainda não configurou um método de pagamento.");

            if (store.PaymentProvider == EPaymentProvider.pagBank)
                throw new InvalidOperationException("PagBank ainda não está disponível.");


            var hasDiscount = false;
            var finalPrice = eventEntity.Price;

            if (eventEntity.DiscountPercentage > 0 && await _registrationRepository.IsMemberFiorellaByPhone(phone))
            {
                hasDiscount = true;
                var discount = eventEntity.Price * (eventEntity.DiscountPercentage / 100);
                finalPrice = eventEntity.Price - discount;
            }

            var registration = new RegistrationEntity
            {
                Id = Guid.NewGuid(),
                EventId = request.EventId,
                Name = request.Name,
                Email = request.Email,
                Phone = phone,
                Status = ERegistrationStatus.Pending,
                HasDiscount = hasDiscount,
                DiscountPercentage = hasDiscount ? eventEntity.DiscountPercentage : 0,
                FinalPrice = finalPrice,
                AgreedToTerms = request.AgreedToTerms,
                BirthDate = request.BirthDate,
                InstagramUser = request.InstagramUser,
                FoodAllergies = request.FoodAllergies
            };
            if (!await _registrationRepository.TryAddRegistration(registration))
                throw new InvalidOperationException("Este telefone já possui uma inscrição ativa para este evento.");

            var gateway = _gatewayFactory.GetGateway(store.PaymentProvider.Value);

            try
            {
                var charge = await gateway.CreateCharge(
                    store,
                    finalPrice,
                    eventEntity.Title,
                    registration.Id,
                    request.Name.Trim(),
                    request.Email.Trim(),
                    phone);

                return new RegistrationResponseDto
                {
                    Id = registration.Id,
                    EventId = registration.EventId,
                    Name = registration.Name,
                    Status = registration.Status,
                    PaymentUrl = charge.PaymentUrl
                };
            }
            catch
            {
                await _registrationRepository.CancelRegistration(registration.Id);
                throw;
            }

        }
        public async Task<ReturnRegistrationWithEventDto> GetConfirmationEvent(Guid id)
        {
            var registration = await _registrationRepository.GetbyIdWithEvent(id);

            if (registration == null)
                throw new InvalidOperationException("Inscrição não encontrada!");

            return new ReturnRegistrationWithEventDto
            {
                Id = registration.Id,
                Name = registration.Name,
                Title = registration.Event.Title,
                Date = registration.Event.Date,
                Location = registration.Event.Location,
                Status = registration.Status
            };
        }

        public async Task<List<UserRegistrationDto>> GetRegistrationsByEvent(Guid eventId)
        {
            var eventEntity = await _eventRepository.GetById(eventId);
            if (eventEntity is null)
                throw new InvalidOperationException("Evento não encontrado.");

            if (eventEntity.StoreId != _currentUserService.GetStoreId())
                throw new UnauthorizedAccessException("Você não tem acesso às inscrições deste evento.");

            return await _registrationRepository.GetRegistrationsByEvent(eventId);
        }
    }
}
