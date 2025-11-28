using System.Xml.Serialization;
using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Domain.Models.Feeds;

/// <summary>
/// Strongly-typed model for Endorsement feed XML
/// </summary>
[XmlRoot("EndorsementFeed")]
public class EndorsementFeedModel : IFeedModel
{
    [XmlIgnore]
    public FeedType FeedType => FeedType.Endorsement;

    [XmlElement("PolicyNumber")]
    public string PolicyNumber { get; set; } = string.Empty;

    [XmlElement("EndorsementNumber")]
    public string? EndorsementNumber { get; set; }

    [XmlElement("EndorsementType")]
    public string? EndorsementType { get; set; }

    [XmlElement("EffectiveDate")]
    public DateTime EffectiveDate { get; set; }

    [XmlElement("EndorsementDate")]
    public DateTime? EndorsementDate { get; set; }

    [XmlElement("ReasonCode")]
    public string? ReasonCode { get; set; }

    [XmlElement("ReasonDescription")]
    public string? ReasonDescription { get; set; }

    [XmlElement("PremiumChange")]
    public decimal? PremiumChange { get; set; }

    [XmlElement("NewPremiumAmount")]
    public decimal? NewPremiumAmount { get; set; }

    [XmlElement("Status")]
    public string? Status { get; set; }

    [XmlArray("Changes")]
    [XmlArrayItem("PolicyChange")]
    public List<PolicyChange> Changes { get; set; } = new();

    [XmlArray("CoverageChanges")]
    [XmlArrayItem("CoverageChange")]
    public List<CoverageChange> CoverageChanges { get; set; } = new();

    [XmlElement("RequestedBy")]
    public string? RequestedBy { get; set; }

    [XmlElement("ApprovedBy")]
    public string? ApprovedBy { get; set; }

    [XmlElement("ApprovedDate")]
    public DateTime? ApprovedDate { get; set; }
}

public class PolicyChange
{
    [XmlElement("FieldName")]
    public string FieldName { get; set; } = string.Empty;

    [XmlElement("OldValue")]
    public string? OldValue { get; set; }

    [XmlElement("NewValue")]
    public string? NewValue { get; set; }

    [XmlElement("ChangeType")]
    public string? ChangeType { get; set; }
}

public class CoverageChange
{
    [XmlElement("CoverageCode")]
    public string CoverageCode { get; set; } = string.Empty;

    [XmlElement("ChangeType")]
    public string ChangeType { get; set; } = string.Empty;

    [XmlElement("OldLimit")]
    public decimal? OldLimit { get; set; }

    [XmlElement("NewLimit")]
    public decimal? NewLimit { get; set; }

    [XmlElement("OldDeductible")]
    public decimal? OldDeductible { get; set; }

    [XmlElement("NewDeductible")]
    public decimal? NewDeductible { get; set; }

    [XmlElement("OldPremium")]
    public decimal? OldPremium { get; set; }

    [XmlElement("NewPremium")]
    public decimal? NewPremium { get; set; }
}
