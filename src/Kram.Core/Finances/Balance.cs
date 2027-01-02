namespace Kram.Core.Finances;

// What an account held at the end of a year.
public sealed record Balance(int Year, Account Account, decimal Amount);
