using System.ComponentModel.DataAnnotations;

namespace ABCRetailers.Models
{
    public class FileUploadModel
    {
        [Required(ErrorMessage = "Please select a file.")]

        [DataType(DataType.Upload)]

        [FileExtensions(Extensions = "jpg,jpeg,png,pdf", ErrorMessage = "Only JPG, PNG, or PDF files are allowed.")]

        [Display(Name = "Proof of Payment")]
        public IFormFile ProofOfPayment { get; set; }

        [Display(Name = "Order ID (optional)")]
        public string? OrderId { get; set; }

        [Display(Name = "Customer Name (optional)")]
        public string? CustomerName { get; set; }
    }
}