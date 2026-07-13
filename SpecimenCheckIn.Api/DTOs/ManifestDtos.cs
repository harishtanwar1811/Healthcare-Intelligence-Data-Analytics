namespace SpecimenCheckIn.Api.DTOs;

public record ManifestSummaryDto(
    int Id,
    string Code,
    string ClinicName,
    string Bay,
    string Status,
    DateTime SentAt,
    int ExpectedCount,
    int ReceivedCount,
    int PendingCount,
    int FlaggedCount
);

public record ManifestDetailDto(
    int Id,
    string Code,
    string ClinicName,
    string Bay,
    string Status,
    DateTime SentAt,
    int ExpectedCount,
    int ReceivedCount,
    int PendingCount,
    int FlaggedCount,
    IReadOnlyList<SpecimenDto> Specimens
);

public record SpecimenDto(
    int Id,
    string Code,
    string Patient,
    string Site,
    string Provider,
    string Status,
    DateTime? ReceivedAt,
    string ReceivedBy
);

public record AuditEventDto(
    int Id,
    string Action,
    string ManifestCode,
    string? SpecimenCode,
    string PerformedBy,
    DateTime OccurredAt
);

public record ErrorResponse(string Error, string Code);
