using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Domain.Models.Feeds;

/// <summary>
/// Base interface for all strongly-typed feed models
/// </summary>
public interface IFeedModel
{
    /// <summary>
    /// The type of feed this model represents
    /// </summary>
    FeedType FeedType { get; }
}
