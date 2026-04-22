using RPSSL.Infrastructure.Models.Hub;

namespace RPSSL.Infrastructure.Models.Hub;

public record GameSnapshotDto(
    Guid GameGuid,
    string Status,
    IReadOnlyList<ParticipantDto> Participants);

