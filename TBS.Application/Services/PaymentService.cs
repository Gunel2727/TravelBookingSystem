using AutoMapper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TBS.Application.Common;
using TBS.Application.DTOs.Payment;
using TBS.Application.Interfaces;
using TBS.Domain.Entitites;
using TBS.Domain.Enums;
using TBS.Domain.Interfaces;

namespace TBS.Application.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUserService;
        private readonly IPaymentGatewayService _paymentGatewayService;
        public PaymentService(IUnitOfWork unitOfWork, IMapper mapper, ICurrentUserService currentUserService, IPaymentGatewayService paymentGatewayService)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _currentUserService = currentUserService;
            _paymentGatewayService = paymentGatewayService;
        }

        public async Task<PaymentDto> CreateHotelBookingPaymentAsync(CreateHotelBookingPaymentDto dto, CancellationToken cancellationToken = default)
        {
            var userId = _currentUserService.UserId;
            if (userId == Guid.Empty)
                throw new BadRequestException("İstifadəçi ID-si tapılmadı.");

            var hotelBooking = await _unitOfWork.HotelBookingRepository.GetByIdAsync(dto.HotelBookingId, cancellationToken);
            if (hotelBooking == null)
                throw new NotFoundException("Otel rezervasiya tapılmadı.");

            if (hotelBooking.ApplicationUserId != userId)
                throw new ForbiddenException("Bu rezervasiya üçün ödəniş etmək icazəniz yoxdur.");

            if (hotelBooking.Status != BookingStatus.Pending)
                throw new BadRequestException("Yalnız gözləmədə olan (Pending) rezervasiyalar üçün ödəniş edilə bilər");

            if (hotelBooking.TotalPrice != dto.Amount)
                throw new BadRequestException("Ödənilən məbləğ bronun ümumi qiyməti ilə üst-üstə düşmür.");

            if (!Enum.TryParse<PaymentMethod>(dto.PaymentMethod, ignoreCase: true, out var paymentMethod))
                throw new BadRequestException("Yanlış ödəniş metodu göndərilib.");

            if (!Enum.TryParse<Currency>(dto.Currency, ignoreCase: true, out var currency))
                throw new BadRequestException("Yanlış valyuta göndərilib.");

            var payment = _mapper.Map<Payment>(dto);
            payment.HotelBookingId = dto.HotelBookingId;
            payment.PaymentMethod = paymentMethod;
            payment.Currency = currency;
            payment.PaymentDate = DateTime.UtcNow;

            var paymentRequest = new PaymentGatewayRequest(
                payment.PaymentMethod,
                payment.Currency,
                dto.Amount,
                hotelBooking.Id.ToString()
            );

            var paymentResult = await _paymentGatewayService.CreatePaymentAsync(paymentRequest, cancellationToken);
            if (!paymentResult.IsSuccess)
                throw new BadRequestException($"Ödəniş uğursuz oldu. Səbəb: {paymentResult.ErrorMessage}");

            payment.Status = paymentResult.InitialStatus;
            payment.Provider = paymentResult.Provider;
            payment.ProviderTransactionId = paymentResult.ProviderTransactionId;

            await _unitOfWork.PaymentRepository.AddAsync(payment);

            if (payment.Status == PaymentStatus.Paid)
            {
                hotelBooking.Status = BookingStatus.Confirmed;
                _unitOfWork.HotelBookingRepository.Update(hotelBooking);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return _mapper.Map<PaymentDto>(payment);
        }
        public async Task<PaymentDto> CreateFlightBookingPaymentAsync(CreateFlightBookingPaymentDto dto, CancellationToken cancellationToken = default)
        {
           
            var userId = _currentUserService.UserId;
            if (userId == Guid.Empty)
                throw new BadRequestException("İstifadəçi ID-si tapılmadı.");
            var flightBooking = await _unitOfWork.FlightBookingRepository.GetByIdAsync(dto.FlightBookingId, cancellationToken);
           
            if (flightBooking == null)
                throw new NotFoundException("Uçuş rezervasiya tapılmadı.");
           
            if (flightBooking.ApplicationUserId != userId)
                throw new ForbiddenException("Bu rezervasiya üçün ödəniş etmək icazəniz yoxdur.");

            if (flightBooking.Status != BookingStatus.Pending)
                throw new BadRequestException("Yalnız gözləmədə olan (Pending) rezervasiyalar üçün ödəniş edilə bilər");

            if (flightBooking.TotalPrice != dto.Amount)
                throw new BadRequestException("Ödənilən məbləğ bronun ümumi qiyməti ilə üst-üstə düşmür.");

            if(!Enum.TryParse<PaymentMethod>(dto.PaymentMethod,ignoreCase:true,out var paymentMethod))
                throw new BadRequestException("Yanlış ödəniş metodu göndərilib.");

            if(!Enum.TryParse<Currency>(dto.Currency,ignoreCase:true,out var currency))
                throw new BadRequestException("Yanlış valyuta göndərilib.");

            var payment = _mapper.Map<Payment>(dto);
            payment.FlightBookingId = dto.FlightBookingId;
            payment.PaymentDate = DateTime.UtcNow;
            payment.Currency = currency;
            payment.PaymentMethod = paymentMethod;

            var paymentRequest=new PaymentGatewayRequest(
                payment.PaymentMethod,
                payment.Currency,
                dto.Amount,
                flightBooking.Id.ToString()
            );

            var paymentResult=await _paymentGatewayService.CreatePaymentAsync(paymentRequest, cancellationToken);
            if(!paymentResult.IsSuccess)
                throw new BadRequestException($"Ödəniş uğursuz oldu. Səbəb: {paymentResult.ErrorMessage}");

            payment.Provider = paymentResult.Provider;
            payment.ProviderTransactionId = paymentResult.ProviderTransactionId;
            payment.Status = paymentResult.InitialStatus;

            await _unitOfWork.PaymentRepository.AddAsync(payment);

            if(payment.Status == PaymentStatus.Paid)
            {
                flightBooking.Status = BookingStatus.Confirmed;
                _unitOfWork.FlightBookingRepository.Update(flightBooking);
            }
           
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return _mapper.Map<PaymentDto>(payment);
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var payment = await _unitOfWork.PaymentRepository.GetByIdAsync(id,cancellationToken);
            if(payment == null)
                throw new NotFoundException(ErrorMessages.PaymentNotFound);
            _unitOfWork.PaymentRepository.Delete(payment);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        public async Task<IList<PaymentDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var payments= await _unitOfWork.PaymentRepository.GetAllAsync(cancellationToken);
            return _mapper.Map<IList<PaymentDto>>(payments);
        }

        public async Task<PaymentDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var payment =await _unitOfWork.PaymentRepository.GetByIdAsync(id,cancellationToken);
            if (payment == null)
                throw new NotFoundException(ErrorMessages.PaymentNotFound);
            return _mapper.Map<PaymentDto>(payment);
        }

        public async Task<PaymentDto> UpdateAsync(Guid id, UpdatePaymentDto dto, CancellationToken cancellationToken = default)
        {
            var payment=await _unitOfWork.PaymentRepository.GetByIdAsync(id,cancellationToken);
            if (payment == null)
                throw new NotFoundException(ErrorMessages.PaymentNotFound);
            _mapper.Map(dto, payment);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
           
            return _mapper.Map<PaymentDto>(payment);

        }

        public async Task<PaymentDto?> HandleWebhookAsync(PaymentWebhookDto dto, CancellationToken cancellationToken = default)
        {
            var payment=await _unitOfWork.PaymentRepository.GetByProviderTransactionIdAsync(dto.ProviderTransactionId, cancellationToken);
            if (payment == null)
                throw new NotFoundException(ErrorMessages.PaymentNotFound);
            
            if (payment.Status== PaymentStatus.Paid)
                return _mapper.Map<PaymentDto>(payment);


            if (dto.Status.Equals("Paid", StringComparison.OrdinalIgnoreCase))
            {
                payment.Status = PaymentStatus.Paid;
                if (payment.FlightBooking != null)
                {
                    payment.FlightBooking.Status = BookingStatus.Confirmed;
                    _unitOfWork.FlightBookingRepository.Update(payment.FlightBooking);
                }
                if (payment.HotelBooking != null)
                {
                    payment.HotelBooking.Status = BookingStatus.Confirmed;
                    _unitOfWork.HotelBookingRepository.Update(payment.HotelBooking);
                }
            }
            else if (dto.Status.Equals("Failed", StringComparison.OrdinalIgnoreCase))
            {
                payment.Status = PaymentStatus.Failed;
            }
            else
            {
                throw new BadRequestException("Yanlış status göndərilib.");
            }
            
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return _mapper.Map<PaymentDto>(payment);
        }
    }
}
