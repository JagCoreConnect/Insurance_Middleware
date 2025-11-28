using System.Xml.Serialization;
using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Domain.Models.Feeds;

/// <summary>
/// Strongly-typed model for Renewal feed XML
/// </summary>
[XmlRoot("RenewalFeed")]
public class RenewalFeedModel : IFeedModel
{
    [XmlIgnore]
    public FeedType FeedType => FeedType.Renewal;

    [XmlElement("PolicyNumber")]
    public string PolicyNumber { get; set; } = string.Empty;

    [XmlElement("RenewalPolicyNumber")]
    public string? RenewalPolicyNumber { get; set; }

    [XmlElement("CurrentTermEffectiveDate")]
    public DateTime? CurrentTermEffectiveDate { get; set; }

    [XmlElement("CurrentTermExpirationDate")]
    public DateTime? CurrentTermExpirationDate { get; set; }

    [XmlElement("RenewalEffectiveDate")]
    public DateTime RenewalEffectiveDate { get; set; }

    [XmlElement("RenewalExpirationDate")]
    public DateTime? RenewalExpirationDate { get; set; }

    [XmlElement("CurrentPremium")]
    public decimal? CurrentPremium { get; set; }

    [XmlElement("RenewalPremium")]
    public decimal? RenewalPremium { get; set; }

    [XmlElement("PremiumChange")]
    public decimal? PremiumChange { get; set; }

    [XmlElement("PremiumChangePercentage")]
    public decimal? PremiumChangePercentage { get; set; }

    [XmlElement("RenewalStatus")]
    public string? RenewalStatus { get; set; }

    [XmlElement("RenewalType")]
    public string? RenewalType { get; set; }

    [XmlElement("OfferDate")]
    public DateTime? OfferDate { get; set; }

    [XmlElement("AcceptanceDate")]
    public DateTime? AcceptanceDate { get; set; }

    [XmlElement("RenewalMethod")]
    public string? RenewalMethod { get; set; }

    [XmlArray("CoverageChanges")]
    [XmlArrayItem("CoverageChange")]
    public List<RenewalCoverageChange> CoverageChanges { get; set; } = new();

    [XmlArray("PolicyChanges")]
    [XmlArrayItem("Change")]
    public List<RenewalPolicyChange> PolicyChanges { get; set; } = new();

    [XmlElement("UnderwritingInfo")]
    public RenewalUnderwritingInfo? UnderwritingInfo { get; set; }

    [XmlElement("NonRenewalReason")]
    public string? NonRenewalReason { get; set; }

    [XmlElement("ProcessedBy")]
    public string? ProcessedBy { get; set; }

    [XmlElement("ProcessedDate")]
    public DateTime? ProcessedDate { get; set; }
}

public class RenewalCoverageChange
{
    [XmlElement("CoverageCode")]
    public string CoverageCode { get; set; } = string.Empty;

    [XmlElement("CoverageType")]
    public string? CoverageType { get; set; }

    [XmlElement("CurrentLimit")]
    public decimal? CurrentLimit { get; set; }

    [XmlElement("RenewalLimit")]
    public decimal? RenewalLimit { get; set; }

    [XmlElement("CurrentDeductible")]
    public decimal? CurrentDeductible { get; set; }

    [XmlElement("RenewalDeductible")]
    public decimal? RenewalDeductible { get; set; }

    [XmlElement("CurrentPremium")]
    public decimal? CurrentPremium { get; set; }

    [XmlElement("RenewalPremium")]
    public decimal? RenewalPremium { get; set; }

    [XmlElement("ChangeReason")]
    public string? ChangeReason { get; set; }
}

public class RenewalPolicyChange
{
    [XmlElement("FieldName")]
    public string FieldName { get; set; } = string.Empty;

    [XmlElement("CurrentValue")]
    public string? CurrentValue { get; set; }

    [XmlElement("RenewalValue")]
    public string? RenewalValue { get; set; }

    [XmlElement("ChangeReason")]
    public string? ChangeReason { get; set; }
}

public class RenewalUnderwritingInfo
{
    [XmlElement("RiskScoreChange")]
    public decimal? RiskScoreChange { get; set; }

    [XmlElement("CurrentRiskScore")]
    public decimal? CurrentRiskScore { get; set; }

    [XmlElement("RenewalRiskScore")]
    public decimal? RenewalRiskScore { get; set; }

    [XmlElement("UnderwriterComments")]
    public string? UnderwriterComments { get; set; }

    [XmlElement("ReviewDate")]
    public DateTime? ReviewDate { get; set; }

    [XmlElement("ReviewedBy")]
    public string? ReviewedBy { get; set; }
}
