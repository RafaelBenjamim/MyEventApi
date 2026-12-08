namespace MyEventApi.Core.Results
{
    public class PaymentVerificationResult
    {
        public bool IsPaid { get; set; }
        public int PaidAmountCents { get; set; }
    }
}