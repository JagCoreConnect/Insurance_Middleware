namespace InsuranceEIS.Domain.Enums;

public enum ErrorClassification
{
    Unknown = 0,
    Transient = 1,
    Permanent = 2,
    Configuration = 3,
    Validation = 4,
    Business = 5,
    External = 6
}
