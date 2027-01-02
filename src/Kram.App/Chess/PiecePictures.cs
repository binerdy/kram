using Avalonia.Media;
using Kram.Core.Chess;

namespace Kram.App.Chess;

// Every piece is drawn into a square of this size.
public static class PiecePictures
{
    public const double Size = 45;

    private const string Foot = " M10.5,35 H34.5 A1.5,1.5 0 0 1 36,36.5 V39.5 H9 V36.5 A1.5,1.5 0 0 1 10.5,35 Z";

    private static readonly Dictionary<PieceKind, Geometry> Pictures = new()
    {
        [PieceKind.Pawn] = Geometry.Parse("F1 M19.5,20 C19.5,27 16,31.5 13.5,35 H31.5 C29,31.5 25.5,27 25.5,20 Z M16.5,20 A1.5,1.5 0 0 1 18,18.5 H27 A1.5,1.5 0 0 1 27,21.5 H18 A1.5,1.5 0 0 1 16.5,20 Z M22.5,8 A5.5,5.5 0 1 1 22.5,19 A5.5,5.5 0 1 1 22.5,8 Z" + Foot),
        [PieceKind.Rook] = Geometry.Parse("F1 M15.5,18 H29.5 L31.5,35 H13.5 Z M12,8.5 H17 V12 H20 V8.5 H25 V12 H28 V8.5 H33 V18.5 H12 Z" + Foot),
        [PieceKind.Knight] = Geometry.Parse("F1 M32.5,35 C34.5,24 32,12.5 21,9.8 L18.3,6.2 L16.8,10.6 C13.2,13.2 12,17.4 9,20.6 C7.4,22.6 8.6,26 11.4,25.8 C13.6,25.6 15,23.6 17.4,23.4 C19.4,23.2 20.8,22.4 21.6,21 C22,26 15,28.5 14,35 Z" + Foot),
        [PieceKind.Bishop] = Geometry.Parse("F1 M22.5,9.5 C28,14 31.5,19 31.5,24 C31.5,27.6 29.5,30 27,31.5 H18 C15.5,30 13.5,27.6 13.5,24 C13.5,19 17,14 22.5,9.5 Z M22.5,5 A2.5,2.5 0 1 1 22.5,10 A2.5,2.5 0 1 1 22.5,5 Z M17,31.5 H28 L30,35 H15 Z" + Foot),
        [PieceKind.Queen] = Geometry.Parse("F1 M9,14 L14.5,30 H30.5 L36,14 L29,23 L27.5,10.5 L22.5,22 L17.5,10.5 L16,23 Z M14.5,30 H30.5 L32,35 H13 Z M9,10 A2.2,2.2 0 1 1 9,14.4 A2.2,2.2 0 1 1 9,10 Z M17.5,6.5 A2.2,2.2 0 1 1 17.5,10.9 A2.2,2.2 0 1 1 17.5,6.5 Z M27.5,6.5 A2.2,2.2 0 1 1 27.5,10.9 A2.2,2.2 0 1 1 27.5,6.5 Z M36,10 A2.2,2.2 0 1 1 36,14.4 A2.2,2.2 0 1 1 36,10 Z" + Foot),
        [PieceKind.King] = Geometry.Parse("F1 M15,30.5 C14,27.5 10,25.5 10,20.5 C10,15 18,13.5 22.5,19.5 C27,13.5 35,15 35,20.5 C35,25.5 31,27.5 30,30.5 Z M15,30.5 H30 L31.5,35 H13.5 Z M21.2,4.5 H23.8 V7.2 H26.5 V9.8 H23.8 V17 L22.5,19 L21.2,17 V9.8 H18.5 V7.2 H21.2 Z" + Foot),
    };

    private static readonly Dictionary<PieceKind, Geometry> Details = new()
    {
        [PieceKind.Knight] = Geometry.Parse("M17.2,15.6 A0.7,0.7 0 1 1 17.2,17 A0.7,0.7 0 1 1 17.2,15.6 Z M23.5,13 C28.5,16.5 29.5,24 28.5,31"),
        [PieceKind.Bishop] = Geometry.Parse("M22.5,16 V25 M18.5,20 H26.5"),
        [PieceKind.Queen] = Geometry.Parse("M15,30 H30"),
        [PieceKind.King] = Geometry.Parse("M15.5,30.5 H29.5 M22.5,20 V27"),
        [PieceKind.Rook] = Geometry.Parse("M15,18.5 H30"),
    };

    public static Geometry Of(PieceKind kind) => Pictures[kind];

    public static Geometry? DetailsOf(PieceKind kind) => Details.GetValueOrDefault(kind);
}
