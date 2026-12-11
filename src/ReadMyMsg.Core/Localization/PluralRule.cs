namespace ReadMyMsg.Core.Localization;

public sealed class PluralRule
{
    public static readonly PluralRule Germanic = Parse("nplurals=2; plural=(n != 1);");

    private readonly Func<long, long> _evaluate;

    private PluralRule(int count, Func<long, long> evaluate)
    {
        Count = count;
        _evaluate = evaluate;
    }

    public int Count { get; }

    public int IndexFor(long n)
    {
        var index = _evaluate(n);
        return index < 0 || index >= Count ? 0 : (int)index;
    }

    public static PluralRule Parse(string header)
    {
        int? count = null;
        string? expression = null;
        foreach (var part in header.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var eq = part.IndexOf('=');
            if (eq < 0) continue;
            var key = part[..eq].Trim();
            var value = part[(eq + 1)..].Trim();
            if (key == "nplurals" && int.TryParse(value, out var c)) count = c;
            else if (key == "plural") expression = value;
        }
        if (count is not > 0 || expression == null) throw new FormatException("Invalid Plural-Forms header: " + header);
        var parser = new Parser(expression);
        var node = parser.ParseExpression();
        parser.ExpectEnd();
        return new PluralRule(count.Value, node);
    }

    private sealed class Parser(string text)
    {
        private int _pos;

        public void ExpectEnd()
        {
            SkipSpaces();
            if (_pos != text.Length) throw Error("unexpected text");
        }

        public Func<long, long> ParseExpression()
        {
            var condition = ParseOr();
            if (!Accept("?")) return condition;
            var whenTrue = ParseExpression();
            Expect(":");
            var whenFalse = ParseExpression();
            return n => condition(n) != 0 ? whenTrue(n) : whenFalse(n);
        }

        private Func<long, long> ParseOr()
        {
            var left = ParseAnd();
            while (Accept("||"))
            {
                var l = left;
                var r = ParseAnd();
                left = n => l(n) != 0 || r(n) != 0 ? 1 : 0;
            }
            return left;
        }

        private Func<long, long> ParseAnd()
        {
            var left = ParseEquality();
            while (Accept("&&"))
            {
                var l = left;
                var r = ParseEquality();
                left = n => l(n) != 0 && r(n) != 0 ? 1 : 0;
            }
            return left;
        }

        private Func<long, long> ParseEquality()
        {
            var left = ParseRelational();
            while (true)
            {
                var l = left;
                if (Accept("==")) { var r = ParseRelational(); left = n => l(n) == r(n) ? 1 : 0; }
                else if (Accept("!=")) { var r = ParseRelational(); left = n => l(n) != r(n) ? 1 : 0; }
                else return left;
            }
        }

        private Func<long, long> ParseRelational()
        {
            var left = ParseAdditive();
            while (true)
            {
                var l = left;
                if (Accept("<=")) { var r = ParseAdditive(); left = n => l(n) <= r(n) ? 1 : 0; }
                else if (Accept(">=")) { var r = ParseAdditive(); left = n => l(n) >= r(n) ? 1 : 0; }
                else if (Accept("<")) { var r = ParseAdditive(); left = n => l(n) < r(n) ? 1 : 0; }
                else if (Accept(">")) { var r = ParseAdditive(); left = n => l(n) > r(n) ? 1 : 0; }
                else return left;
            }
        }

        private Func<long, long> ParseAdditive()
        {
            var left = ParseMultiplicative();
            while (true)
            {
                var l = left;
                if (Accept("+")) { var r = ParseMultiplicative(); left = n => l(n) + r(n); }
                else if (Accept("-")) { var r = ParseMultiplicative(); left = n => l(n) - r(n); }
                else return left;
            }
        }

        private Func<long, long> ParseMultiplicative()
        {
            var left = ParseUnary();
            while (true)
            {
                var l = left;
                if (Accept("*")) { var r = ParseUnary(); left = n => l(n) * r(n); }
                else if (Accept("/")) { var r = ParseUnary(); left = n => r(n) == 0 ? 0 : l(n) / r(n); }
                else if (Accept("%")) { var r = ParseUnary(); left = n => r(n) == 0 ? 0 : l(n) % r(n); }
                else return left;
            }
        }

        private Func<long, long> ParseUnary()
        {
            if (Accept("!"))
            {
                var operand = ParseUnary();
                return n => operand(n) == 0 ? 1 : 0;
            }
            return ParsePrimary();
        }

        private Func<long, long> ParsePrimary()
        {
            SkipSpaces();
            if (Accept("("))
            {
                var inner = ParseExpression();
                Expect(")");
                return inner;
            }
            if (Accept("n")) return n => n;
            var start = _pos;
            while (_pos < text.Length && char.IsAsciiDigit(text[_pos])) _pos++;
            if (_pos == start) throw Error("number, 'n' or '(' expected");
            var value = long.Parse(text.AsSpan(start, _pos - start), System.Globalization.CultureInfo.InvariantCulture);
            return _ => value;
        }

        private bool Accept(string token)
        {
            SkipSpaces();
            if (string.CompareOrdinal(text, _pos, token, 0, token.Length) != 0) return false;
            if (token is "<" or ">" or "!" && _pos + 1 < text.Length && text[_pos + 1] == '=') return false;
            _pos += token.Length;
            return true;
        }

        private void Expect(string token)
        {
            if (!Accept(token)) throw Error($"'{token}' expected");
        }

        private void SkipSpaces()
        {
            while (_pos < text.Length && char.IsWhiteSpace(text[_pos])) _pos++;
        }

        private FormatException Error(string message) =>
            new($"Invalid plural expression at position {_pos}: {message} in \"{text}\"");
    }
}
