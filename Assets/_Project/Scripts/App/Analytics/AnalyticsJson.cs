using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Bingo.App
{
    /// <summary>Turns an event into one line of JSON. Small and dependency-free: strings, numbers and booleans only.</summary>
    public static class AnalyticsJson
    {
        public static string Serialize(string name, IReadOnlyDictionary<string, object> values)
        {
            var sb = new StringBuilder("{");
            AppendPair(sb, "event", name, first: true);
            foreach (var pair in values) AppendPair(sb, pair.Key, pair.Value, first: false);
            return sb.Append('}').ToString();
        }

        static void AppendPair(StringBuilder sb, string key, object value, bool first)
        {
            if (!first) sb.Append(',');
            AppendString(sb, key);
            sb.Append(':');
            AppendValue(sb, value);
        }

        static void AppendValue(StringBuilder sb, object value)
        {
            switch (value)
            {
                case null: sb.Append("null"); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); break;
                case long l: sb.Append(l.ToString(CultureInfo.InvariantCulture)); break;
                case float f: sb.Append(Finite(f) ? f.ToString("R", CultureInfo.InvariantCulture) : "null"); break;
                case double d: sb.Append(Finite(d) ? d.ToString("R", CultureInfo.InvariantCulture) : "null"); break;
                case Enum e: AppendString(sb, e.ToString()); break;
                default: AppendString(sb, Convert.ToString(value, CultureInfo.InvariantCulture)); break;
            }
        }

        static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        static void AppendString(StringBuilder sb, string text)
        {
            sb.Append('"');
            foreach (char c in text ?? "")
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
