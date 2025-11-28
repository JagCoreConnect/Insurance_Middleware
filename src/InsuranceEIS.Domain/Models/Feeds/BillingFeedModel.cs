using System.Xml.Serialization;
using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Domain.Models.Feeds;

/// <summary>
/// Strongly-typed model for Billing feed XML
/// </summary>
[XmlRoot("BillingFeed")]
public class BillingFeedModel : IFeedModel
{
    [XmlIgnore]
    public FeedType FeedType => FeedType.Billing;

    [XmlElement("PolicyNumber")]
    public string PolicyNumber { get; set; } = string.Empty;

    [XmlElement("BillingDate")]
    public DateTime BillingDate { get; set; }

    [XmlElement("Amount")]
    public decimal Amount { get; set; }

    [XmlElement("InvoiceNumber")]
    public string? InvoiceNumber { get; set; }

    [XmlElement("DueDate")]
    public DateTime? DueDate { get; set; }

    [XmlElement("BillingPeriodStart")]
    public DateTime? BillingPeriodStart { get; set; }

    [XmlElement("BillingPeriodEnd")]
    public DateTime? BillingPeriodEnd { get; set; }

    [XmlElement("BillingType")]
    public string? BillingType { get; set; }

    [XmlElement("PaymentPlan")]
    public string? PaymentPlan { get; set; }

    [XmlElement("InstallmentNumber")]
    public int? InstallmentNumber { get; set; }

    [XmlElement("TotalInstallments")]
    public int? TotalInstallments { get; set; }

    [XmlElement("PremiumAmount")]
    public decimal? PremiumAmount { get; set; }

    [XmlElement("FeesAmount")]
    public decimal? FeesAmount { get; set; }

    [XmlElement("TaxAmount")]
    public decimal? TaxAmount { get; set; }

    [XmlElement("TotalAmount")]
    public decimal? TotalAmount { get; set; }

    [XmlElement("OutstandingBalance")]
    public decimal? OutstandingBalance { get; set; }

    [XmlElement("Currency")]
    public string Currency { get; set; } = "USD";

    [XmlElement("BillingAccount")]
    public BillingAccountInfo? BillingAccount { get; set; }

    [XmlArray("BillingItems")]
    [XmlArrayItem("BillingItem")]
    public List<BillingItem> BillingItems { get; set; } = new();

    [XmlArray("Fees")]
    [XmlArrayItem("Fee")]
    public List<FeeInfo> Fees { get; set; } = new();

    [XmlArray("Taxes")]
    [XmlArrayItem("Tax")]
    public List<TaxInfo> Taxes { get; set; } = new();
}

public class BillingAccountInfo
{
    [XmlElement("AccountNumber")]
    public string AccountNumber { get; set; } = string.Empty;

    [XmlElement("AccountHolderName")]
    public string? AccountHolderName { get; set; }

    [XmlElement("AccountType")]
    public string? AccountType { get; set; }

    [XmlElement("BillingAddress")]
    public AddressInfo? BillingAddress { get; set; }
}

public class BillingItem
{
    [XmlElement("ItemId")]
    public string? ItemId { get; set; }

    [XmlElement("Description")]
    public string Description { get; set; } = string.Empty;

    [XmlElement("CoverageCode")]
    public string? CoverageCode { get; set; }

    [XmlElement("Amount")]
    public decimal Amount { get; set; }

    [XmlElement("Quantity")]
    public decimal? Quantity { get; set; }

    [XmlElement("UnitPrice")]
    public decimal? UnitPrice { get; set; }

    [XmlElement("StartDate")]
    public DateTime? StartDate { get; set; }

    [XmlElement("EndDate")]
    public DateTime? EndDate { get; set; }
}

public class FeeInfo
{
    [XmlElement("FeeType")]
    public string FeeType { get; set; } = string.Empty;

    [XmlElement("FeeDescription")]
    public string? FeeDescription { get; set; }

    [XmlElement("Amount")]
    public decimal Amount { get; set; }
}

public class TaxInfo
{
    [XmlElement("TaxType")]
    public string TaxType { get; set; } = string.Empty;

    [XmlElement("TaxRate")]
    public decimal? TaxRate { get; set; }

    [XmlElement("TaxableAmount")]
    public decimal? TaxableAmount { get; set; }

    [XmlElement("TaxAmount")]
    public decimal TaxAmount { get; set; }

    [XmlElement("Jurisdiction")]
    public string? Jurisdiction { get; set; }
}
