using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Puthukkon.Core;

/// <summary>
/// A small JSON reader for <c>rules.json</c> and <c>puthukkon.json</c>. Analyzers cannot depend on System.Text.Json
/// inside Visual Studio, so this one has no dependencies. Like the CLI it accepts <c>//</c> and <c>/* */</c> comments and
/// trailing commas.
/// </summary>
/// <remarks>
/// Objects become <see cref="Dictionary{TKey, TValue}"/> (keys compared ordinally), arrays <see cref="List{T}"/>,
/// numbers <see cref="double"/>, and <c>true</c>/<c>false</c>/<c>null</c> their .NET values.
/// </remarks>
internal sealed class MiniJson
{
    private readonly string _text;
    private int _position;

    private MiniJson(string text) => _text = text;

    /// <summary>Parses a whole document.</summary>
    /// <exception cref="FormatException">The text is not valid JSON.</exception>
    public static object? Parse(string text)
    {
        var reader = new MiniJson(text);
        var value = reader.ReadValue();
        reader.SkipSpace();
        if (reader._position < text.Length)
            throw reader.Error("Unexpected text after the end of the document");

        return value;
    }

    private object? ReadValue()
    {
        SkipSpace();
        if (_position >= _text.Length)
            throw Error("Unexpected end of the document");

        switch (_text[_position])
        {
            case '{':
                return ReadObject();
            case '[':
                return ReadArray();
            case '"':
                return ReadString();
            case 't':
                return ReadWord("true", true);
            case 'f':
                return ReadWord("false", false);
            case 'n':
                return ReadWord("null", null);
            default:
                return ReadNumber();
        }
    }

    private Dictionary<string, object?> ReadObject()
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        _position++;
        while (true)
        {
            SkipSpace();
            if (Take('}'))
                return result;

            if (Peek() != '"')
                throw Error("Expected a property name in quotes");

            var key = ReadString();
            if (result.ContainsKey(key))
                throw Error($"Property \"{key}\" appears twice");

            SkipSpace();
            if (!Take(':'))
                throw Error("Expected ':' after the property name");

            result[key] = ReadValue();
            SkipSpace();
            if (!Take(',') && Peek() != '}')
                throw Error("Expected ',' or '}'");
        }
    }

    private List<object?> ReadArray()
    {
        var result = new List<object?>();
        _position++;
        while (true)
        {
            SkipSpace();
            if (Take(']'))
                return result;

            result.Add(ReadValue());
            SkipSpace();
            if (!Take(',') && Peek() != ']')
                throw Error("Expected ',' or ']'");
        }
    }

    private string ReadString()
    {
        var builder = new StringBuilder();
        _position++;
        while (_position < _text.Length)
        {
            var c = _text[_position++];
            if (c == '"')
                return builder.ToString();

            if (c != '\\')
            {
                builder.Append(c);
                continue;
            }

            if (_position >= _text.Length)
                break;

            var escaped = _text[_position++];
            switch (escaped)
            {
                case '"':
                case '\\':
                case '/':
                    builder.Append(escaped);
                    break;
                case 'b':
                    builder.Append('\b');
                    break;
                case 'f':
                    builder.Append('\f');
                    break;
                case 'n':
                    builder.Append('\n');
                    break;
                case 'r':
                    builder.Append('\r');
                    break;
                case 't':
                    builder.Append('\t');
                    break;
                case 'u' when _position + 4 <= _text.Length
                    && int.TryParse(_text.Substring(_position, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code):
                    builder.Append((char)code);
                    _position += 4;
                    break;
                default:
                    throw Error($"Unknown escape '\\{escaped}'");
            }
        }

        throw Error("A string is not closed");
    }

    private object? ReadWord(string word, object? value)
    {
        if (string.CompareOrdinal(_text, _position, word, 0, word.Length) != 0)
            throw Error("Unexpected text");

        _position += word.Length;
        return value;
    }

    private double ReadNumber()
    {
        var start = _position;
        while (_position < _text.Length && "+-0123456789.eE".IndexOf(_text[_position]) >= 0)
            _position++;

        if (_position == start
            || !double.TryParse(_text.Substring(start, _position - start), NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            _position = start;
            throw Error("Unexpected text");
        }

        return number;
    }

    private void SkipSpace()
    {
        while (_position < _text.Length)
        {
            var c = _text[_position];
            if (char.IsWhiteSpace(c) || c == '\uFEFF')
            {
                _position++;
            }
            else if (c == '/' && _position + 1 < _text.Length && _text[_position + 1] == '/')
            {
                while (_position < _text.Length && _text[_position] != '\n')
                    _position++;
            }
            else if (c == '/' && _position + 1 < _text.Length && _text[_position + 1] == '*')
            {
                var end = _text.IndexOf("*/", _position + 2, StringComparison.Ordinal);
                if (end < 0)
                    throw Error("A comment is not closed");

                _position = end + 2;
            }
            else
            {
                return;
            }
        }
    }

    private char Peek() => _position < _text.Length ? _text[_position] : '\0';

    private bool Take(char c)
    {
        if (Peek() != c)
            return false;

        _position++;
        return true;
    }

    private FormatException Error(string message)
    {
        var line = 1;
        var column = 1;
        for (var i = 0; i < _position && i < _text.Length; i++)
        {
            if (_text[i] == '\n')
            {
                line++;
                column = 1;
            }
            else
            {
                column++;
            }
        }

        return new FormatException($"{message} (line {line}, column {column}).");
    }
}
