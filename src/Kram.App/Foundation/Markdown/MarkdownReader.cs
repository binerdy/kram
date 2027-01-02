using System.Text.RegularExpressions;
using Kram.Core.Foundation.Texts;

namespace Kram.App.Foundation.Markdown;

// Understands the part of Markdown that people use in notes. Everything else stays visible as it was typed.
public static partial class MarkdownReader
{
    private const string Fence = "```";
    private const string Dot = "•";
    private const int SpacesPerLevel = 2;

    public static IReadOnlyList<Block> Read(string text)
    {
        var blocks = new List<Block>();
        var paragraph = new List<string>();
        var code = (List<string>?)null;

        void EndParagraph()
        {
            if (paragraph.Count > 0)
            {
                blocks.Add(new Block(BlockKind.Paragraph, ReadPieces(string.Join('\n', paragraph))));
                paragraph.Clear();
            }
        }

        foreach (var line in text.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.StartsWith(Fence, StringComparison.Ordinal))
            {
                EndParagraph();
                if (code is not null)
                {
                    blocks.Add(ToCode(code));
                }

                code = code is null ? [] : null;
            }
            else if (code is not null)
            {
                code.Add(line);
            }
            else if (string.IsNullOrWhiteSpace(line))
            {
                EndParagraph();
            }
            else if (ReadLine(line) is { } block)
            {
                EndParagraph();
                blocks.Add(block);
            }
            else
            {
                paragraph.Add(line);
            }
        }

        EndParagraph();
        return code is null ? blocks : [.. blocks, ToCode(code)];
    }

    public static string ReadPlain(string text) =>
        string.Join(' ', Read(text).Select(block => string.Concat(block.Pieces.Select(piece => piece.Text)))).ReplaceLineEndings(" ");

    internal static IReadOnlyList<Piece> ReadPieces(string text)
    {
        var pieces = new List<Piece>();
        var position = 0;
        foreach (Match match in PiecePattern().Matches(text))
        {
            if (match.Index > position)
            {
                pieces.Add(new Piece(text[position..match.Index]));
            }

            pieces.Add(ReadPiece(match));
            position = match.Index + match.Length;
        }

        return position < text.Length ? [.. pieces, new Piece(text[position..])] : pieces;
    }

    private static Block ToCode(List<string> lines) => new(BlockKind.Code, [new Piece(string.Join('\n', lines), IsCode: true)]);

    private static Block? ReadLine(string line)
    {
        if (HeadingPattern().Match(line) is { Success: true } heading)
        {
            return new Block(BlockKind.Heading, ReadPieces(heading.Groups["text"].Value), heading.Groups["level"].Length);
        }

        if (ItemPattern().Match(line) is { Success: true } item)
        {
            var mark = item.Groups["mark"].Value;
            return new Block(BlockKind.Item, ReadPieces(item.Groups["text"].Value), item.Groups["space"].Length / SpacesPerLevel, char.IsAsciiDigit(mark[0]) ? mark : Dot);
        }

        if (line[0] == '>')
        {
            return new Block(BlockKind.Quote, ReadPieces(line[1..].TrimStart()));
        }

        return line.Trim() is "---" or "***" ? new Block(BlockKind.Line, []) : null;
    }

    private static Piece ReadPiece(Match match)
    {
        if (match.Groups["bold"] is { Success: true } bold)
        {
            return new Piece(bold.Value, IsBold: true);
        }

        if (match.Groups["italic"] is { Success: true } italic)
        {
            return new Piece(italic.Value, IsItalic: true);
        }

        if (match.Groups["address"].Success || match.Groups["sign"].Success)
        {
            return new Piece(match.Value, Target: match.Value);
        }

        return match.Groups["code"] is { Success: true } code
            ? new Piece(code.Value, IsCode: true)
            : new Piece(EscapedPattern().Replace(match.Groups["link"].Value, "$1"), Target: match.Groups["target"].Value);
    }

    [GeneratedRegex(@"\*\*(?<bold>[^*\n]+)\*\*|(?<![\w*])\*(?<italic>[^*\s][^*\n]*)\*(?![\w*])|`(?<code>[^`\n]+)`|\[(?<link>(?:\\.|[^\]\\])*)\]\((?<target>[^)\s]+)\)|(?<address>" + WebAddress.Pattern + ")|(?<sign>" + HashTag.Pattern + ")")]
    private static partial Regex PiecePattern();

    [GeneratedRegex(@"\\([\[\]\\])")]
    private static partial Regex EscapedPattern();

    [GeneratedRegex(@"^(?<level>#{1,6}) (?<text>.+)$")]
    private static partial Regex HeadingPattern();

    [GeneratedRegex(@"^(?<space> *)(?<mark>[-*+]|\d+[.)]) (?<text>.+)$")]
    private static partial Regex ItemPattern();
}
