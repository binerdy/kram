using Kram.Core.Notes;

namespace Kram.Core.Tidying;

public interface INoteComparer
{
    // The closest notes first. The note itself is never among them.
    Task<IReadOnlyList<CloseNote>> FindCloseAsync(Note note, IReadOnlyCollection<Note> all, CancellationToken cancellation);
}
