using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TBS.Application.DTOs.Payment
{
    public class PaymentWebhookDto
    {
        public string ProviderTransactionId { get; set; } = null!;
        public string Status { get; set; } = null!;
    }
}
