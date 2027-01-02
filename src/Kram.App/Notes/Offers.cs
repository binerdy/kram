namespace Kram.App.Notes;

// What fits to the characters from Start to the caret. Without a favourite, Enter stays an ordinary Enter.
public sealed record Offers(int Start, IReadOnlyList<Offer> Choices, bool HasFavourite);
