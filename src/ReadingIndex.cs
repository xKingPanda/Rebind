using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

sealed class ReadingIndex
{
    const string Han = @"[㐀-䶿一-鿿々〆〇ヶヵ豈-﫿]{1,12}";
    const string Base = @"(?:[０-９0-9]{0,4}" + Han + @"|[ａ-ｚＡ-Ｚ]{1,10})";
    const string Kana = @"[ぁ-ゖァ-ヺーゝゞヽヾ゙゚・]{1,30}";
    const string Marker = @"<a\s*(?:/>|></a>)";
    static readonly Regex Pair = new Regex(Base + Marker + Kana + @"\s*" + Marker);
    static readonly Regex Word = new Regex("^" + Base + "$");
    static readonly Regex Sound = new Regex("^" + Kana + "$");
    int count;

    public void Learn(byte[] data)
    {
        string html = Encoding.UTF8.GetString(data);
        if (html.Contains("<a")) count += Pair.Matches(html).Count;
    }

    static bool EmptyAnchor(XNode node)
    {
        var e = node as XElement;
        return e != null && e.Name == e.Parent.Name.Namespace + "a" && !e.HasAttributes && e.FirstNode == null;
    }

    public void Restore(XElement parent, Result result)
    {
        if (count == 0) return;
        XNamespace ns = parent.Name.Namespace;
        foreach (var marker in parent.Elements(ns + "a").Where(EmptyAnchor).ToArray())
        {
            if (marker.Parent == null) continue;
            var word = marker.PreviousNode as XText;
            var kana = marker.NextNode as XText;
            if (word == null || kana == null || word is XCData || kana is XCData) continue;
            var end = kana.NextNode;
            if (!EmptyAnchor(end)) continue;
            string key = word.Value.Trim(), reading = kana.Value.Trim();
            if (!Sound.IsMatch(reading)) continue;
            bool kanaGloss = count >= 10 && EmptyAnchor(word.PreviousNode)
                && Regex.IsMatch(key, "^[ぁ-ん]{1,6}$") && Regex.IsMatch(reading, "^[ァ-ンー]{1,6}$");
            if (!Word.IsMatch(key) && !kanaGloss) continue;
            if (count < 3 && !EmptyAnchor(word.PreviousNode)) continue;
            if (EmptyAnchor(word.PreviousNode)) word.PreviousNode.Remove();
            end.Remove();
            string indent = word.Value.Substring(0, word.Value.Length - word.Value.TrimStart().Length);
            if (indent.Contains("　")) word.AddBeforeSelf(new XText(indent));
            if (result.HasRoom && word.Value.Length + kana.Value.Length <= RepairExample.Limit)
                result.Remember(word.Value + kana.Value, key, reading);
            word.ReplaceWith(Ruby(ns, key, reading));
            marker.Remove();
            kana.Remove();
            result.Readings++;
        }
    }

    static XElement Ruby(XNamespace ns, string word, string reading)
    {
        return new XElement(ns + "ruby", word, new XElement(ns + "rt", reading));
    }
}
