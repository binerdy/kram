namespace Kram.App.Finances;

// Heights are in pixels. A year without numbers has none, so the distance between years stays true.
public sealed record YearBar(int Year, string Label, string Summary, double Bank, double Investments, double PensionFund, double Pillar3a);
