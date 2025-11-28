using System.Xml.Serialization;
using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Domain.Models.Feeds;

/// <summary>
/// Strongly-typed model for Payment feed XML
/// </summary>
[XmlRoot("PaymentFeed")]
public class PaymentFeedModel : IFeedModel
{
    [XmlIgnore]
    public FeedType FeedType => FeedType.Payment;

    [XmlElement("PolicyNumber")]
    public string PolicyNumber { get; set; } = string.Empty;

    [XmlElement("PaymentAmount")]
    public decimal PaymentAmount { get; set; }

    [XmlElement("PaymentDate")]
    public DateTime PaymentDate { get; set; }

    [XmlElement("PaymentId")]
    public string? PaymentId { get; set; }

    [XmlElement("TransactionId")]
    public string? TransactionId { get; set; }

    [XmlElement("PaymentMethod")]
    public string? PaymentMethod { get; set; }

    [XmlElement("PaymentType")]
    public string? PaymentType { get; set; }

    [XmlElement("PaymentStatus")]
    public string? PaymentStatus { get; set; }

    [XmlElement("Currency")]
    public string Currency { get; set; } = "USD";

    [XmlElement("PaymentSource")]
    public string? PaymentSource { get; set; }

    [XmlElement("ReferenceNumber")]
    public string? ReferenceNumber { get; set; }

    [XmlElement("ConfirmationNumber")]
    public string? ConfirmationNumber { get; set; }

    [XmlElement("Payer")]
    public PayerInfo? Payer { get; set; }

    [XmlElement("BankAccount")]
    public BankAccountInfo? BankAccount { get; set; }

    [XmlElement("CreditCard")]
    public CreditCardInfo? CreditCard { get; set; }

    [XmlArray("Allocations")]
    [XmlArrayItem("PaymentAllocation")]
    public List<PaymentAllocation> Allocations { get; set; } = new();

    [XmlElement("ProcessedDate")]
    public DateTime? ProcessedDate { get; set; }

    [XmlElement("ProcessedBy")]
    public string? ProcessedBy { get; set; }

    [XmlElement("Notes")]
    public string? Notes { get; set; }
}

public class PayerInfo
{
    [XmlElement("PayerId")]
    public string? PayerId { get; set; }

    [XmlElement("PayerName")]
    public string PayerName { get; set; } = string.Empty;

    [XmlElement("Email")]
    public string? Email { get; set; }

    [XmlElement("Phone")]
    public string? Phone { get; set; }

    [XmlElement("Address")]
    public AddressInfo? Address { get; set; }
}

public class BankAccountInfo
{
    [XmlElement("BankName")]
    public string? BankName { get; set; }

    [XmlElement("AccountNumber")]
    public string AccountNumber { get; set; } = string.Empty;

    [XmlElement("RoutingNumber")]
    public string? RoutingNumber { get; set; }

    [XmlElement("AccountType")]
    public string? AccountType { get; set; }

    [XmlElement("AccountHolderName")]
    public string? AccountHolderName { get; set; }
}

public class CreditCardInfo
{
    [XmlElement("CardType")]
    public string? CardType { get; set; }

    [XmlElement("CardNumber")]
    public string CardNumber { get; set; } = string.Empty;

    [XmlElement("CardHolderName")]
    public string? CardHolderName { get; set; }

    [XmlElement("ExpirationMonth")]
    public int? ExpirationMonth { get; set; }

    [XmlElement("ExpirationYear")]
    public int? ExpirationYear { get; set; }

    [XmlElement("CVV")]
    public string? CVV { get; set; }

    [XmlElement("BillingZipCode")]
    public string? BillingZipCode { get; set; }
}

public class PaymentAllocation
{
    [XmlElement("AllocationId")]
    public string? AllocationId { get; set; }

    [XmlElement("AllocationType")]
    public string AllocationType { get; set; } = string.Empty;

    [XmlElement("Amount")]
    public decimal Amount { get; set; }

    [XmlElement("InvoiceNumber")]
    public string? InvoiceNumber { get; set; }

    [XmlElement("CoverageCode")]
    public string? CoverageCode { get; set; }

    [XmlElement("Description")]
    public string? Description { get; set; }
}
