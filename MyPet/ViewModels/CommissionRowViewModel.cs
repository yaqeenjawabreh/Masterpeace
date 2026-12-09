using MyPet.Models;

namespace MyPet.ViewModels
{
    // One row of the admin's Commissions page: a provider and the totals of their completed bookings.
    public class CommissionRowViewModel
    {
        public Provider Provider { get; set; } = null!;
        public int Invoices { get; set; }            // completed bookings
        public decimal Total { get; set; }           // paid by the customers
        public decimal Commission { get; set; }      // mypet's 10 %
        public decimal Payout { get; set; }          // the provider's share
        public decimal Paid { get; set; }            // already sent to the provider
        public decimal Due { get; set; }             // still to send
    }
}
