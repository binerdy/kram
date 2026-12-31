using Kram.Core.Notes;

namespace Kram.Core.Tidying;

public sealed record LinkIdea(Note Note, LinkKind Kind, string Reason);
