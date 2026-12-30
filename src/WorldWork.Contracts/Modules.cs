namespace WorldWork.Contracts;

// Public, reviewed records only. IDs survive renames and translations.
public sealed record Work(string Id, string Name, string Field, string Mode, string[] Keywords,
    string Summary, string Customer, string[] Tasks, string Skills, string Learning,
    string Income, string Capital, string Reward, string Risk, string Exercise, string Check,
    string Code, int Page, string SourceId);

public sealed record Source(string Id, string Title, string Url, DateOnly Checked, string Region);
public interface IWorkCatalog
{
    IReadOnlyList<Work> All { get; }
    Work? Find(string id);
    Source GetSource(string id);
}

// Extension contracts. No implementation is registered in 0.1.0.
public sealed record Node(string Kind, string Id, string Label);
public sealed record Link(Node From, Node To, string Relation, string EvidenceId);
public interface IWorldMap { IEnumerable<Link> Neighbours(Node node); }
public interface IDiscovery { Work? Pick(string? previousId); }
public sealed record Comparison(string Dimension, string[] Values, string? Limitation);
public interface IComparison { IEnumerable<Comparison> Compare(IReadOnlyList<Work> works); }
public interface IValueChain { IEnumerable<Link> Trace(string purchaseId, string region); }
public enum Goal { ReadyNow, Transition, LongTerm, Independent }
public sealed record PersonalContext(string[] Tasks, string[] Skills, string Region, decimal? Budget, string Currency);
public sealed record Suggestion(string WorkId, string[] Reasons, string[] Gaps, string[] EvidenceIds);
public interface IMatching { IEnumerable<Suggestion> Rank(PersonalContext person, Goal goal); }
public sealed record Trial(string ProblemId, string Method, string Limits, string? Outcome);
public interface ICollaboration { Task<string> ProposeAsync(Trial trial, CancellationToken ct); }
public sealed record Estimate(decimal? Amount, string Currency, string[] Assumptions, string[] Missing);
public interface IStartupCosts { Estimate EstimateFor(string workId, string mode, string region, DateOnly date); }
public sealed record Submission(string? WorkId, string Claim, Uri[] Sources);
public interface IIntake { Task<string> SavePendingAsync(Submission input, CancellationToken ct); }
public sealed record Review(string PendingId, string[] EvidenceIds, string[] Conflicts, bool NeedsHumanReview);
public interface IVerification { Task<Review> CheckAsync(string pendingId, CancellationToken ct); }
public interface IPublication { Task<string> PublishReviewedAsync(string approvedRevisionId, CancellationToken ct); }
public sealed record Observation(string Metric, DateOnly Date, string Region, string Unit, decimal? Value, string SourceId);
public interface IResearch { IAsyncEnumerable<Observation> ReadAsync(string dataset, CancellationToken ct); }
public interface ITrends { IEnumerable<Observation> Series(string workId, string region, string metric); }
public interface ILocalization { IWorkCatalog Catalog(string region, string language); }
public interface IOpportunities { IEnumerable<Trial> FindProblems(string field); }
public interface IGrowthPlanning { IEnumerable<Suggestion> Explore(string stage, string region, DateOnly asOf); }
