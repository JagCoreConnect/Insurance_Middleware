using System.Xml.Serialization;
using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Domain.Models.Feeds;

/// <summary>
/// Strongly-typed model for Policy feed XML
/// </summary>
[XmlRoot("PolicyFeed")]
public class PolicyFeedModel : IFeedModel
{
    [XmlIgnore]
    public FeedType FeedType => FeedType.Policy;

    [XmlElement("PolicyNumber")]
    public string PolicyNumber { get; set; } = string.Empty;

    [XmlElement("EffectiveDate")]
    public DateTime EffectiveDate { get; set; }

    [XmlElement("ExpirationDate")]
    public DateTime? ExpirationDate { get; set; }

    [XmlElement("PolicyStatus")]
    public string? PolicyStatus { get; set; }

    [XmlElement("ProductCode")]
    public string? ProductCode { get; set; }

    [XmlElement("ProductLine")]
    public string? ProductLine { get; set; }

    [XmlElement("Premium")]
    public decimal? Premium { get; set; }

    [XmlElement("PolicyHolder")]
    public PolicyHolderInfo? PolicyHolder { get; set; }

    [XmlArray("Coverages")]
    [XmlArrayItem("Coverage")]
    public List<CoverageInfo> Coverages { get; set; } = new();

    [XmlArray("Insured")]
    [XmlArrayItem("InsuredPerson")]
    public List<InsuredPerson> InsuredPersons { get; set; } = new();

    [XmlElement("Agency")]
    public AgencyInfo? Agency { get; set; }

    [XmlArray("Addresses")]
    [XmlArrayItem("Address")]
    public List<AddressInfo> Addresses { get; set; } = new();

    [XmlElement("BillingAccount")]
    public string? BillingAccount { get; set; }

    [XmlElement("UnderwritingInfo")]
    public UnderwritingInfo? UnderwritingInfo { get; set; }
}

public class PolicyHolderInfo
{
    [XmlElement("CustomerId")]
    public string? CustomerId { get; set; }

    [XmlElement("FirstName")]
    public string FirstName { get; set; } = string.Empty;

    [XmlElement("LastName")]
    public string LastName { get; set; } = string.Empty;

    [XmlElement("MiddleName")]
    public string? MiddleName { get; set; }

    [XmlElement("DateOfBirth")]
    public DateTime? DateOfBirth { get; set; }

    [XmlElement("Gender")]
    public string? Gender { get; set; }

    [XmlElement("Email")]
    public string? Email { get; set; }

    [XmlElement("Phone")]
    public string? Phone { get; set; }

    [XmlElement("SSN")]
    public string? SSN { get; set; }

    [XmlElement("DriversLicense")]
    public DriversLicenseInfo? DriversLicense { get; set; }
}

public class CoverageInfo
{
    [XmlElement("CoverageCode")]
    public string CoverageCode { get; set; } = string.Empty;

    [XmlElement("CoverageType")]
    public string CoverageType { get; set; } = string.Empty;

    [XmlElement("CoverageDescription")]
    public string? CoverageDescription { get; set; }

    [XmlElement("Limit")]
    public decimal? Limit { get; set; }

    [XmlElement("Deductible")]
    public decimal? Deductible { get; set; }

    [XmlElement("Premium")]
    public decimal? Premium { get; set; }

    [XmlElement("EffectiveDate")]
    public DateTime? EffectiveDate { get; set; }

    [XmlElement("ExpirationDate")]
    public DateTime? ExpirationDate { get; set; }
}

public class InsuredPerson
{
    [XmlElement("FirstName")]
    public string FirstName { get; set; } = string.Empty;

    [XmlElement("LastName")]
    public string LastName { get; set; } = string.Empty;

    [XmlElement("DateOfBirth")]
    public DateTime? DateOfBirth { get; set; }

    [XmlElement("Relationship")]
    public string? Relationship { get; set; }

    [XmlElement("DriversLicense")]
    public DriversLicenseInfo? DriversLicense { get; set; }
}

public class DriversLicenseInfo
{
    [XmlElement("LicenseNumber")]
    public string LicenseNumber { get; set; } = string.Empty;

    [XmlElement("State")]
    public string State { get; set; } = string.Empty;

    [XmlElement("IssueDate")]
    public DateTime? IssueDate { get; set; }

    [XmlElement("ExpirationDate")]
    public DateTime? ExpirationDate { get; set; }
}

public class AgencyInfo
{
    [XmlElement("AgencyCode")]
    public string? AgencyCode { get; set; }

    [XmlElement("AgencyName")]
    public string? AgencyName { get; set; }

    [XmlElement("AgentCode")]
    public string? AgentCode { get; set; }

    [XmlElement("AgentName")]
    public string? AgentName { get; set; }
}

public class AddressInfo
{
    [XmlElement("AddressType")]
    public string? AddressType { get; set; }

    [XmlElement("AddressLine1")]
    public string AddressLine1 { get; set; } = string.Empty;

    [XmlElement("AddressLine2")]
    public string? AddressLine2 { get; set; }

    [XmlElement("City")]
    public string City { get; set; } = string.Empty;

    [XmlElement("State")]
    public string State { get; set; } = string.Empty;

    [XmlElement("ZipCode")]
    public string ZipCode { get; set; } = string.Empty;

    [XmlElement("Country")]
    public string? Country { get; set; }
}

public class UnderwritingInfo
{
    [XmlElement("UnderwriterId")]
    public string? UnderwriterId { get; set; }

    [XmlElement("UnderwriterName")]
    public string? UnderwriterName { get; set; }

    [XmlElement("RiskScore")]
    public decimal? RiskScore { get; set; }

    [XmlElement("UnderwritingDate")]
    public DateTime? UnderwritingDate { get; set; }
}
