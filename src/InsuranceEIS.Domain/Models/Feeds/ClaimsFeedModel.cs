using System.Xml.Serialization;
using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Domain.Models.Feeds;

/// <summary>
/// Strongly-typed model for Claims feed XML
/// </summary>
[XmlRoot("ClaimsFeed")]
public class ClaimsFeedModel : IFeedModel
{
    [XmlIgnore]
    public FeedType FeedType => FeedType.Claims;

    [XmlElement("ClaimNumber")]
    public string ClaimNumber { get; set; } = string.Empty;

    [XmlElement("PolicyNumber")]
    public string PolicyNumber { get; set; } = string.Empty;

    [XmlElement("LossDate")]
    public DateTime LossDate { get; set; }

    [XmlElement("ReportedDate")]
    public DateTime? ReportedDate { get; set; }

    [XmlElement("ClaimStatus")]
    public string? ClaimStatus { get; set; }

    [XmlElement("ClaimType")]
    public string? ClaimType { get; set; }

    [XmlElement("LossType")]
    public string? LossType { get; set; }

    [XmlElement("LossDescription")]
    public string? LossDescription { get; set; }

    [XmlElement("LossLocation")]
    public AddressInfo? LossLocation { get; set; }

    [XmlElement("EstimatedLossAmount")]
    public decimal? EstimatedLossAmount { get; set; }

    [XmlElement("ReserveAmount")]
    public decimal? ReserveAmount { get; set; }

    [XmlElement("PaidAmount")]
    public decimal? PaidAmount { get; set; }

    [XmlElement("Claimant")]
    public ClaimantInfo? Claimant { get; set; }

    [XmlElement("Adjuster")]
    public AdjusterInfo? Adjuster { get; set; }

    [XmlArray("Coverages")]
    [XmlArrayItem("ClaimCoverage")]
    public List<ClaimCoverage> Coverages { get; set; } = new();

    [XmlArray("Payments")]
    [XmlArrayItem("ClaimPayment")]
    public List<ClaimPayment> Payments { get; set; } = new();

    [XmlArray("Documents")]
    [XmlArrayItem("Document")]
    public List<ClaimDocument> Documents { get; set; } = new();

    [XmlArray("Parties")]
    [XmlArrayItem("Party")]
    public List<PartyInfo> Parties { get; set; } = new();
}

public class ClaimantInfo
{
    [XmlElement("ClaimantId")]
    public string? ClaimantId { get; set; }

    [XmlElement("FirstName")]
    public string FirstName { get; set; } = string.Empty;

    [XmlElement("LastName")]
    public string LastName { get; set; } = string.Empty;

    [XmlElement("Email")]
    public string? Email { get; set; }

    [XmlElement("Phone")]
    public string? Phone { get; set; }

    [XmlElement("Address")]
    public AddressInfo? Address { get; set; }

    [XmlElement("Relationship")]
    public string? Relationship { get; set; }
}

public class AdjusterInfo
{
    [XmlElement("AdjusterId")]
    public string? AdjusterId { get; set; }

    [XmlElement("AdjusterName")]
    public string? AdjusterName { get; set; }

    [XmlElement("AdjusterType")]
    public string? AdjusterType { get; set; }

    [XmlElement("Email")]
    public string? Email { get; set; }

    [XmlElement("Phone")]
    public string? Phone { get; set; }

    [XmlElement("AssignedDate")]
    public DateTime? AssignedDate { get; set; }
}

public class ClaimCoverage
{
    [XmlElement("CoverageCode")]
    public string CoverageCode { get; set; } = string.Empty;

    [XmlElement("CoverageType")]
    public string? CoverageType { get; set; }

    [XmlElement("CoverageLimit")]
    public decimal? CoverageLimit { get; set; }

    [XmlElement("Deductible")]
    public decimal? Deductible { get; set; }

    [XmlElement("EstimatedAmount")]
    public decimal? EstimatedAmount { get; set; }

    [XmlElement("ReserveAmount")]
    public decimal? ReserveAmount { get; set; }

    [XmlElement("PaidAmount")]
    public decimal? PaidAmount { get; set; }

    [XmlElement("Status")]
    public string? Status { get; set; }
}

public class ClaimPayment
{
    [XmlElement("PaymentId")]
    public string? PaymentId { get; set; }

    [XmlElement("PaymentDate")]
    public DateTime PaymentDate { get; set; }

    [XmlElement("PaymentAmount")]
    public decimal PaymentAmount { get; set; }

    [XmlElement("PaymentType")]
    public string? PaymentType { get; set; }

    [XmlElement("PaymentMethod")]
    public string? PaymentMethod { get; set; }

    [XmlElement("PayeeName")]
    public string? PayeeName { get; set; }

    [XmlElement("CheckNumber")]
    public string? CheckNumber { get; set; }

    [XmlElement("Description")]
    public string? Description { get; set; }
}

public class ClaimDocument
{
    [XmlElement("DocumentId")]
    public string? DocumentId { get; set; }

    [XmlElement("DocumentType")]
    public string DocumentType { get; set; } = string.Empty;

    [XmlElement("DocumentName")]
    public string? DocumentName { get; set; }

    [XmlElement("DocumentUrl")]
    public string? DocumentUrl { get; set; }

    [XmlElement("UploadedDate")]
    public DateTime? UploadedDate { get; set; }

    [XmlElement("UploadedBy")]
    public string? UploadedBy { get; set; }
}

public class PartyInfo
{
    [XmlElement("PartyId")]
    public string? PartyId { get; set; }

    [XmlElement("PartyType")]
    public string PartyType { get; set; } = string.Empty;

    [XmlElement("PartyRole")]
    public string? PartyRole { get; set; }

    [XmlElement("Name")]
    public string Name { get; set; } = string.Empty;

    [XmlElement("Email")]
    public string? Email { get; set; }

    [XmlElement("Phone")]
    public string? Phone { get; set; }

    [XmlElement("Address")]
    public AddressInfo? Address { get; set; }
}
