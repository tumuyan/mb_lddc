using System;
using System.Collections.Generic;
using System.Text;

namespace MusicBeePlugin
{
    public static class JsonHelper
    {
        public static string Serialize(object obj)
        {
            if (obj == null) return "null";
            
            var type = obj.GetType();
            
            if (obj is string str)
            {
                return $"\"{EscapeString(str)}\"";
            }
            else if (obj is int || obj is long || obj is float || obj is double || obj is decimal)
            {
                return obj.ToString().Replace(',', '.');
            }
            else if (obj is bool b)
            {
                return b ? "true" : "false";
            }
            else if (obj is null)
            {
                return "null";
            }
            else if (obj is Dictionary<string, object> dict)
            {
                var sb = new StringBuilder();
                sb.Append("{");
                bool first = true;
                foreach (var kvp in dict)
                {
                    if (!first) sb.Append(",");
                    sb.Append($"\"{EscapeString(kvp.Key)}\":{Serialize(kvp.Value)}");
                    first = false;
                }
                sb.Append("}");
                return sb.ToString();
            }
            else if (obj is List<object> list)
            {
                var sb = new StringBuilder();
                sb.Append("[");
                bool first = true;
                foreach (var item in list)
                {
                    if (!first) sb.Append(",");
                    sb.Append(Serialize(item));
                    first = false;
                }
                sb.Append("]");
                return sb.ToString();
            }
            else if (obj is string[] arr)
            {
                var sb = new StringBuilder();
                sb.Append("[");
                bool first = true;
                foreach (var item in arr)
                {
                    if (!first) sb.Append(",");
                    sb.Append($"\"{EscapeString(item)}\"");
                    first = false;
                }
                sb.Append("]");
                return sb.ToString();
            }
            
            return "null";
        }
        
        public static Dictionary<string, object> Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            int index = 0;
            return ParseObject(json.Trim(), ref index);
        }
        
        private static Dictionary<string, object> ParseObject(string json, ref int index)
        {
            var result = new Dictionary<string, object>();
            SkipWhitespace(json, ref index);
            
            if (index >= json.Length || json[index] != '{') return null;
            index++;
            
            SkipWhitespace(json, ref index);
            if (index < json.Length && json[index] == '}')
            {
                index++;
                return result;
            }
            
            while (index < json.Length)
            {
                SkipWhitespace(json, ref index);
                if (json[index] == '}')
                {
                    index++;
                    break;
                }
                
                var key = ParseString(json, ref index);
                SkipWhitespace(json, ref index);
                
                if (index >= json.Length || json[index] != ':') break;
                index++;
                
                SkipWhitespace(json, ref index);
                var value = ParseValue(json, ref index);
                result[key] = value;
                
                SkipWhitespace(json, ref index);
                if (index < json.Length && json[index] == ',')
                {
                    index++;
                }
            }
            
            return result;
        }
        
        private static object ParseValue(string json, ref int index)
        {
            SkipWhitespace(json, ref index);
            
            if (index >= json.Length) return null;
            
            char c = json[index];
            
            if (c == '"')
            {
                return ParseString(json, ref index);
            }
            else if (c == '{')
            {
                return ParseObject(json, ref index);
            }
            else if (c == '[')
            {
                return ParseArray(json, ref index);
            }
            else if (c == 't' || c == 'f')
            {
                return ParseBoolean(json, ref index);
            }
            else if (c == 'n')
            {
                return ParseNull(json, ref index);
            }
            else
            {
                return ParseNumber(json, ref index);
            }
        }
        
        private static string ParseString(string json, ref int index)
        {
            SkipWhitespace(json, ref index);
            if (index >= json.Length || json[index] != '"') return null;
            index++;
            
            var sb = new StringBuilder();
            while (index < json.Length && json[index] != '"')
            {
                if (json[index] == '\\' && index + 1 < json.Length)
                {
                    index++;
                    switch (json[index])
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (index + 4 < json.Length)
                            {
                                var hex = json.Substring(index + 1, 4);
                                sb.Append((char)Convert.ToInt32(hex, 16));
                                index += 4;
                            }
                            break;
                    }
                }
                else
                {
                    sb.Append(json[index]);
                }
                index++;
            }
            
            if (index < json.Length) index++;
            return sb.ToString();
        }
        
        private static List<object> ParseArray(string json, ref int index)
        {
            var result = new List<object>();
            SkipWhitespace(json, ref index);
            
            if (index >= json.Length || json[index] != '[') return null;
            index++;
            
            SkipWhitespace(json, ref index);
            if (index < json.Length && json[index] == ']')
            {
                index++;
                return result;
            }
            
            while (index < json.Length)
            {
                SkipWhitespace(json, ref index);
                var value = ParseValue(json, ref index);
                result.Add(value);
                
                SkipWhitespace(json, ref index);
                if (index < json.Length && json[index] == ',')
                {
                    index++;
                }
                else if (json[index] == ']')
                {
                    index++;
                    break;
                }
            }
            
            return result;
        }
        
        private static object ParseNumber(string json, ref int index)
        {
            var sb = new StringBuilder();
            while (index < json.Length && (char.IsDigit(json[index]) || json[index] == '.' || json[index] == '-' || json[index] == '+' || json[index] == 'e' || json[index] == 'E'))
            {
                sb.Append(json[index]);
                index++;
            }
            
            var str = sb.ToString();
            if (str.Contains(".") || str.Contains("e") || str.Contains("E"))
            {
                if (double.TryParse(str, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double d))
                    return d;
            }
            else
            {
                if (int.TryParse(str, out int i))
                    return i;
                else if (long.TryParse(str, out long l))
                    return l;
            }
            
            return str;
        }
        
        private static object ParseBoolean(string json, ref int index)
        {
            if (json.Substring(index, 4) == "true")
            {
                index += 4;
                return true;
            }
            else if (json.Substring(index, 5) == "false")
            {
                index += 5;
                return false;
            }
            return null;
        }
        
        private static object ParseNull(string json, ref int index)
        {
            if (json.Substring(index, 4) == "null")
            {
                index += 4;
                return null;
            }
            return null;
        }
        
        private static void SkipWhitespace(string json, ref int index)
        {
            while (index < json.Length && char.IsWhiteSpace(json[index]))
            {
                index++;
            }
        }
        
        private static string EscapeString(string str)
        {
            var sb = new StringBuilder();
            foreach (char c in str)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }
    }
}
