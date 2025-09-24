using System.ComponentModel.DataAnnotations;
using ITMCollegeWebsite.Models;

namespace ITMCollegeWebsite.ViewModels
{
    public class PaymentCheckoutViewModel
    {
        public int AdmissionId { get; set; }
        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal TuitionFee { get; set; }
        public decimal LibraryFee { get; set; }
        public decimal LabFee { get; set; }
        public decimal SportsFee { get; set; }
        public decimal OtherFees { get; set; }
        public string Description { get; set; } = string.Empty;
        public List<PaymentMethodViewModel> PaymentMethods { get; set; } = new();
        public string SelectedPaymentMethod { get; set; } = string.Empty;

        // Card payment details
        [CreditCard(ErrorMessage = "Please enter a valid card number")]
        public string? CardNumber { get; set; }

        [Required(ErrorMessage = "Card holder name is required")]
        public string? CardHolderName { get; set; }

        [Required(ErrorMessage = "Expiry date is required")]
        public string? ExpiryDate { get; set; }

        [Required(ErrorMessage = "CVV is required")]
        [StringLength(4, MinimumLength = 3, ErrorMessage = "CVV must be 3-4 digits")]
        public string? CVV { get; set; }

        // UPI details
        public string? UPIId { get; set; }

        // Net banking details
        public string? BankName { get; set; }
    }

    public class PaymentMethodViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public bool IsEnabled { get; set; }
    }

    public class PaymentConfirmationViewModel
    {
        public string TransactionId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string ReceiptUrl { get; set; } = string.Empty;
    }
}
