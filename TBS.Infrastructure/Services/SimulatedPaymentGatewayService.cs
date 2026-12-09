using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TBS.Application.DTOs.Payment;
using TBS.Application.Interfaces;
using TBS.Domain.Enums;

namespace TBS.Infrastructure.Services
{
    public class SimulatedPaymentGatewayService : IPaymentGatewayService
    {
        public async Task<PaymentGatewayResult> CreatePaymentAsync(PaymentGatewayRequest request, CancellationToken cancellationToken = default)
        {
            Guid providerTransactionId = Guid.NewGuid();
            cancellationToken.ThrowIfCancellationRequested();
            var providerName = "SimulatedPaymentGateway";
            var paymentStatus = PaymentStatus.Pending;
            var paymentResult = new PaymentGatewayResult
            (
                true,
                providerName,
                providerTransactionId.ToString(),
                paymentStatus,
                null
            );
            return paymentResult;
        }
    }
}
