using System.Xml.Serialization;
using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Domain.Models.Feeds;

/// <summary>
/// Strongly-typed model for Cancellation feed XML
/// </summary>
[XmlRoot("CancellationFeed")]
public class CancellationFeedModel : IFeedModel
{
    [XmlIgnore]
    public FeedType FeedType => FeedType.Cancellation;

    [XmlElement("PolicyNumber")]
    public string PolicyNumber { get; set; } = string.Empty;

    [XmlElement("CancellationDate")]
    public DateTime CancellationDate { get; set; }

    [XmlElement("EffectiveDate")]
    public DateTime EffectiveDate { get; set; }

    [XmlElement("CancellationReason")]
    public string? CancellationReason { get; set; }

    [XmlElement("CancellationReasonCode")]
    public string? CancellationReasonCode { get; set; }

    [XmlElement("CancellationType")]
    public string? CancellationType { get; set; }

    [XmlElement("InitiatedBy")]
    public string? InitiatedBy { get; set; }

    [XmlElement("RefundAmount")]
    public decimal? RefundAmount { get; set; }

    [XmlElement("EarnedPremium")]
    public decimal? EarnedPremium { get; set; }

    [XmlElement("UnearnedPremium")]
    public decimal? UnearnedPremium { get; set; }

    [XmlElement("CancellationFee")]
    public decimal? CancellationFee { get; set; }

    [XmlElement("NetRefund")]
    public decimal? NetRefund { get; set; }

    [XmlElement("RefundMethod")]
    public string? RefundMethod { get; set; }

    [XmlElement("RequestDate")]
    public DateTime? RequestDate { get; set; }

    [XmlElement("ProcessedDate")]
    public DateTime? ProcessedDate { get; set; }

    [XmlElement("ProcessedBy")]
    public string? ProcessedBy { get; set; }

    [XmlElement("Status")]
    public string? Status { get; set; }

    [XmlElement("Notes")]
    public string? Notes { get; set; }

    [XmlElement("RewritePolicyNumber")]
    public string? RewritePolicyNumber { get; set; }
}
