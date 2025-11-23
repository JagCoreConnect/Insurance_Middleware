namespace InsuranceEIS.Domain.Enums;

public enum FeedType
{
    Unknown = 0,
    Policy = 1,
    Billing = 2,
    Claims = 3,
    Payment = 4,
    Endorsement = 5,
    Cancellation = 6,
    Renewal = 7,
    Billable = 8  // BillableFeed - contains batch of BillingDetailType items
}
