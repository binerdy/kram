namespace Kram.Core.Models;

// Writes: answers questions in words. Compares: turns texts into numbers that are close when the meaning is.
public sealed record LocalModel(string Name, bool Writes, bool Compares);
