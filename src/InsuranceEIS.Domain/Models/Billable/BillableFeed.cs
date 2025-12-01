// =============================================================================
// BillableFeed Domain Models
// =============================================================================
// Root model for the BillableFeed XML structure containing batch billing data.
// Contains CorrelationId for batch tracking and list of BillingDetailType items.
// =============================================================================

using System.Xml.Serialization;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Models.Feeds;

namespace InsuranceEIS.Domain.Models.Billable;

/// <summary>
/// Root element for BillableFeed XML - contains batch of billing items
/// </summary>
[XmlRoot("BillableFeed")]
public class BillableFeed : IFeedModel
{
    [XmlIgnore]
    public FeedType FeedType => FeedType.Billable;
    /// <summary>
    /// Unique identifier for the entire batch - used for tracking and correlation
    /// </summary>
    [XmlElement("CorrelationId")]
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// Source system identifier
    /// </summary>
    [XmlElement("SourceSystem")]
    public string? SourceSystem { get; set; }

    /// <summary>
    /// Timestamp when the feed was created
    /// </summary>
    [XmlElement("CreatedAt")]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// List of billing detail items to process
    /// </summary>
    [XmlArray("BillingDetails")]
    [XmlArrayItem("BillingDetailType")]
    public List<BillingDetailType> BillingDetails { get; set; } = new();

    /// <summary>
    /// Total count of items (for validation)
    /// </summary>
    [XmlAttribute("itemCount")]
    public int ItemCount { get; set; }
}

/// <summary>
/// Individual billing detail item within a BillableFeed batch
/// </summary>
public class BillingDetailType
{
    /// <summary>
    /// Unique identifier for this billing detail within the batch
    /// </summary>
    [XmlElement("ItemId")]
    public string? ItemId { get; set; }

    /// <summary>
    /// Organization/Company name or code
    /// </summary>
    [XmlElement("Organization")]
    public string Organization { get; set; } = string.Empty;

    /// <summary>
    /// Product line identifier (e.g., "Auto", "Home", "Commercial")
    /// </summary>
    [XmlElement("ProductLine")]
    public string ProductLine { get; set; } = string.Empty;

    /// <summary>
    /// Type of transaction (NEW, UPDATE, CANCEL, ADJUST, etc.)
    /// </summary>
    [XmlElement("TransactionType")]
    public string TransactionType { get; set; } = string.Empty;

    /// <summary>
    /// Audit attributes for tracking changes
    /// </summary>
    [XmlElement("AuditAttributes")]
    public AuditAttributes? AuditAttributes { get; set; }

    /// <summary>
    /// List of invoices associated with this billing detail
    /// </summary>
    [XmlArray("Invoices")]
    [XmlArrayItem("Invoice")]
    public List<Invoice> Invoices { get; set; } = new();

    /// <summary>
    /// List of net bill calculations
    /// </summary>
    [XmlArray("NetBills")]
    [XmlArrayItem("NetBill")]
    public List<NetBill> NetBills { get; set; } = new();

    /// <summary>
    /// Additional metadata as key-value pairs
    /// </summary>
    [XmlArray("Metadata")]
    [XmlArrayItem("Item")]
    public List<MetadataItem>? Metadata { get; set; }

    /// <summary>
    /// Gets a unique identifier for this item (uses ItemId or generates from data)
    /// </summary>
    public string GetUniqueIdentifier()
    {
        return ItemId ?? $"{Organization}-{ProductLine}-{TransactionType}";
    }
}

/// <summary>
/// Audit attributes for tracking changes and history
/// </summary>
public class AuditAttributes
{
    [XmlElement("CreatedBy")]
    public string? CreatedBy { get; set; }

    [XmlElement("CreatedAt")]
    public DateTime? CreatedAt { get; set; }

    [XmlElement("ModifiedBy")]
    public string? ModifiedBy { get; set; }

    [XmlElement("ModifiedAt")]
    public DateTime? ModifiedAt { get; set; }

    [XmlElement("Version")]
    public int Version { get; set; }

    [XmlElement("SourceReference")]
    public string? SourceReference { get; set; }
}

/// <summary>
/// Invoice details
/// </summary>
public class Invoice
{
    [XmlElement("InvoiceNumber")]
    public string InvoiceNumber { get; set; } = string.Empty;

    [XmlElement("InvoiceDate")]
    public DateTime InvoiceDate { get; set; }

    [XmlElement("DueDate")]
    public DateTime DueDate { get; set; }

    [XmlElement("Amount")]
    public decimal Amount { get; set; }

    [XmlElement("Currency")]
    public string Currency { get; set; } = "USD";

    [XmlElement("Status")]
    public string? Status { get; set; }

    [XmlElement("Description")]
    public string? Description { get; set; }

    [XmlArray("LineItems")]
    [XmlArrayItem("LineItem")]
    public List<InvoiceLineItem>? LineItems { get; set; }
}

/// <summary>
/// Invoice line item detail
/// </summary>
public class InvoiceLineItem
{
    [XmlElement("LineNumber")]
    public int LineNumber { get; set; }

    [XmlElement("Description")]
    public string Description { get; set; } = string.Empty;

    [XmlElement("Quantity")]
    public decimal Quantity { get; set; }

    [XmlElement("UnitPrice")]
    public decimal UnitPrice { get; set; }

    [XmlElement("Amount")]
    public decimal Amount { get; set; }

    [XmlElement("TaxAmount")]
    public decimal TaxAmount { get; set; }

    [XmlElement("Category")]
    public string? Category { get; set; }
}

/// <summary>
/// Net bill calculation
/// </summary>
public class NetBill
{
    [XmlElement("BillNumber")]
    public string BillNumber { get; set; } = string.Empty;

    [XmlElement("BillDate")]
    public DateTime BillDate { get; set; }

    [XmlElement("GrossAmount")]
    public decimal GrossAmount { get; set; }

    [XmlElement("Adjustments")]
    public decimal Adjustments { get; set; }

    [XmlElement("TaxAmount")]
    public decimal TaxAmount { get; set; }

    [XmlElement("NetAmount")]
    public decimal NetAmount { get; set; }

    [XmlElement("Currency")]
    public string Currency { get; set; } = "USD";

    [XmlElement("PaymentTerms")]
    public string? PaymentTerms { get; set; }

    [XmlArray("AdjustmentDetails")]
    [XmlArrayItem("Adjustment")]
    public List<BillAdjustment>? AdjustmentDetails { get; set; }
}

/// <summary>
/// Bill adjustment detail
/// </summary>
public class BillAdjustment
{
    [XmlElement("AdjustmentType")]
    public string AdjustmentType { get; set; } = string.Empty;

    [XmlElement("Amount")]
    public decimal Amount { get; set; }

    [XmlElement("Reason")]
    public string? Reason { get; set; }

    [XmlElement("ReferenceNumber")]
    public string? ReferenceNumber { get; set; }
}

/// <summary>
/// Generic metadata key-value pair
/// </summary>
public class MetadataItem
{
    [XmlAttribute("key")]
    public string Key { get; set; } = string.Empty;

    [XmlText]
    public string Value { get; set; } = string.Empty;
}
