namespace Kram.Core.Foundation.Texts;

public static class WebAddress
{
    // The full stop after an address ends the sentence, and a bracket belongs to it only as a pair.
    public const string Pattern = @"https?://(?:\([^\s()<>]*\)|[^\s()<>])*(?:\([^\s()<>]*\)|[^\s()<>.,;:!?'""*])";
}
