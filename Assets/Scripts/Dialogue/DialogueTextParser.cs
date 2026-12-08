using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

/// <summary>
/// Parsed custom dialogue markup and the character ranges that require animated effects.
/// </summary>
[Serializable]
public sealed class ParsedDialogueText
{
    /// <summary>
    /// This is text that contains NO tags, and contains all literals that are
    /// to be appended by <see cref="AppendLiteral(string)"/> 
    /// </summary>
    public string PlainText;

    /// <summary>
    /// This is text that contains rich text tags that are to be appended by 
    /// <see cref="AppendOpeningRichText(string, string)"/> and <see cref="AppendClosingRichText(string)"/>.
    /// </summary>
    public string RichText;
    /// <summary>
    /// This is a list of all the ranges of text that will be animated. 
    /// </summary>
    public List<DialogueWavyText> WavyRanges = new List<DialogueWavyText>();
}

/// <summary>
/// Represents a wavy text effect in the dialogue.
/// </summary>
[Serializable]
public sealed class DialogueWavyText
{
    public int CharacterIndex;
    public int Length;
    public float Strength;

    public bool Contains(int characterIndex)
    {
        return characterIndex >= CharacterIndex &&
               characterIndex < CharacterIndex + Length;
    }
}

/// <summary>
/// Converts project dialogue tags into TMP rich text and effect metadata.
/// </summary>
public static class DialogueTextParser
{
    /// <summary>
    /// Parses custom dialogue markup into TMP markup and wavy character ranges.
    /// </summary>
    public static ParsedDialogueText Parse(string input)
    {
        var result = new ParsedDialogueText();
        if (string.IsNullOrEmpty(input))
        {
            return result;
        }

        var state = new DialogueParserContext(input);
        state.ParseNode(result, null);
        result.PlainText = state.PlainText.ToString();
        result.RichText = state.RichText.ToString();
        return result;
    }

    private sealed class DialogueParserContext
    {
        private readonly string _input;
        private int _position;

        public StringBuilder PlainText { get; } = new StringBuilder();
        public StringBuilder RichText { get; } = new StringBuilder();
        public IReadOnlyList<ParsedDialogueText> NoChildren => Array.Empty<ParsedDialogueText>();

        /// <summary>
        /// Initializes a new instance of the <see cref="DialogueParserContext"/> class.
        /// </summary>
        /// <param name="input"> The input string to parse.</param>
        public DialogueParserContext(string input)
        {
            _input = input;
        }

        /// <summary>
        /// Parses text coming in from nodes or choice buttons. Tags are expected to be closed properly
        /// , if not, then it is percieved as literals and are then kept in.
        /// </summary>
        /// <param name="parsedText">The result of the parsing operation.</param>
        /// <param name="expectedClosingTag">The expected closing tag for the current node. This can be null if no closing tag is expected</param>
        public void ParseNode(ParsedDialogueText parsedText, string expectedClosingTag)
        {
            while (_position < _input.Length)
            {
                //find start of tag
                int tagStart = _input.IndexOf('[', _position);
                if (tagStart < 0) // break out if no start is found
                {
                    AppendLiteral(_input.Substring(_position));
                    _position = _input.Length;
                    break;
                }

                if (tagStart > _position) // append any literal text before the tag
                {
                    AppendLiteral(_input.Substring(_position, tagStart - _position));
                }

                // find end of tag
                int tagEnd = _input.IndexOf(']', tagStart);
                // break out if no ending tag is found
                // this means the rest of the text is literal and no tags will be applied
                if (tagEnd < 0)
                {
                    AppendLiteral(_input.Substring(tagStart));
                    _position = _input.Length;
                    break;
                }

                // get tagged text
                string tag = _input.Substring(tagStart + 1, tagEnd - tagStart - 1).Trim();
                _position = tagEnd + 1;

                // check if the tag is a closing tag or opening tag
                if (TryGetClosingTag(tag, out string closingTag))
                {
                    if (expectedClosingTag != null &&
                        closingTag.Equals(expectedClosingTag, StringComparison.OrdinalIgnoreCase))
                    {
                        break;
                    }

                    AppendLiteral($"[{tag}]");
                    continue;
                }

                if (!TryParseOpeningTag(tag, out string tagName, out string argument))
                {
                    AppendLiteral($"[{tag}]");
                    continue;
                }

                // nested tags are parsed recursively given that
                // we already handled every possibility for if tag
                // exists and is valid
                string matchingClose = GetClosingTag(tagName);
                var nested = new ParsedDialogueText();
                var nestedPlainLengthStart = PlainText.Length;
                var nestedRichLengthStart = RichText.Length;

                if (tagName == "wvy")
                {
                    float strength = 0f;
                    if (!string.IsNullOrEmpty(argument))
                    {
                        float.TryParse(argument, NumberStyles.Float, CultureInfo.InvariantCulture, out strength);
                        strength = Mathf.Clamp01(strength);
                    }

                    ParseNode(nested, matchingClose);
                    string nestedRichText = GetNestedRichText(nestedRichLengthStart);
                    MergeWavyRanges(parsedText, nested.WavyRanges);
                    RichText.Append(nestedRichText);

                    int length = PlainText.Length - nestedPlainLengthStart;
                    if (length > 0)
                    {
                        parsedText.WavyRanges.Add(new DialogueWavyText
                        {
                            CharacterIndex = nestedPlainLengthStart,
                            Length = length,
                            Strength = strength
                        });
                    }
                }
                else
                {
                    ParseNode(nested, matchingClose);

                    string nestedRichText = GetNestedRichText(nestedRichLengthStart);
                    MergeWavyRanges(parsedText, nested.WavyRanges);

                    AppendOpeningRichText(tagName, argument);
                    RichText.Append(nestedRichText);

                    AppendClosingRichText(tagName);
                }
            }

            parsedText.PlainText = PlainText.ToString();
            parsedText.RichText = RichText.ToString();
        }

        private void AppendLiteral(string text)
        {
            PlainText.Append(text);
            RichText.Append(EscapeTmpText(text));
        }

        /// <summary>
        /// Takes the nested rich text from the specified start index.
        /// </summary>
        /// <param name="nestedRichLengthStart">The start index of the nested rich text.</param>
        /// <returns>The nested rich text.</returns>
        private string GetNestedRichText(int nestedRichLengthStart)
        {
            int nestedLength = RichText.Length - nestedRichLengthStart;
            string nestedRichText = RichText.ToString(nestedRichLengthStart, nestedLength);
            RichText.Length = nestedRichLengthStart;
            return nestedRichText;
        }

        private static void MergeWavyRanges(ParsedDialogueText parsedText, IEnumerable<DialogueWavyText> ranges)
        {
            foreach (var range in ranges)
            {
                parsedText.WavyRanges.Add(range);
            }
        }

        private void AppendOpeningRichText(string tagName, string argument)
        {
            switch (tagName)
            {
                case "b":
                    RichText.Append("<b>");
                    break;
                case "i":
                    RichText.Append("<i>");
                    break;
                case "ul":
                    RichText.Append("<u>");
                    break;
                case "st":
                    RichText.Append("<s>");
                    break;
                case "clr":
                    RichText.Append($"<color={ResolveColor(argument)}>");
                    break;
            }
        }

        private void AppendClosingRichText(string tagName)
               {
            switch (tagName)
            {
                case "b":
                    RichText.Append("</b>");
                    break;
                case "i":
                    RichText.Append("</i>");
                    break;
                case "ul":
                    RichText.Append("</u>");
                    break;
                case "st":
                    RichText.Append("</s>");
                    break;
                case "clr":
                    RichText.Append("</color>");
                    break;
            }
        }


        private static string EscapeTmpText(string text)
        {
            return text
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;");
        }

        private static bool TryGetClosingTag(string tag, out string closingTag)
        {
            string normalized = tag.TrimStart('\\', '/').Trim();
            closingTag = normalized;
            return tag.StartsWith("\\", StringComparison.Ordinal) ||
                   tag.StartsWith("/", StringComparison.Ordinal);
        }

        private static bool TryParseOpeningTag(string tag, out string tagName, out string argument)
        {
            tagName = string.Empty;
            argument = string.Empty;

            int separator = tag.IndexOf(',');
            if (separator >= 0)
            {
                tagName = tag.Substring(0, separator).Trim().ToLowerInvariant();
                argument = tag.Substring(separator + 1).Trim();
            }
            else
            {
                tagName = tag.Trim().ToLowerInvariant();
            }

            return tagName == "b" ||
                   tagName == "i" ||
                   tagName == "ul" ||
                   tagName == "st" ||
                   tagName == "wvy" ||
                   tagName == "clr";
        }

        private static string GetClosingTag(string tagName)
        {
            return tagName;
        }

        private static string ResolveColor(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "#FFFFFFFF";
            }

            if (value.StartsWith("#", StringComparison.Ordinal))
            {
                string hex = value.Substring(1);
                if (hex.Length == 6)
                {
                    return "#" + hex;
                }
                if (hex.Length == 8)
                {
                    return "#" + hex;
                }
                return "#FFFFFFFF";
            }

            switch (value.Trim().ToLowerInvariant())
            {
                case "black": return "#000000";
                case "blue": return "#0000FF";
                case "cyan": return "#00FFFF";
                case "green": return "#008000";
                case "grey":
                case "gray": return "#808080";
                case "magenta": return "#FF00FF";
                case "orange": return "#FFA500";
                case "purple": return "#800080";
                case "red": return "#FF0000";
                case "white": return "#FFFFFF";
                case "yellow": return "#FFFF00";
                default: return "#FFFFFFFF";
            }
        }
    }
}
