using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

sealed class ReadingIndex
{
    const string Han = @"[㐀-䶿一-鿿々〆〇ヶヵ豈-﫿]{1,12}";
    const string Base = @"(?:[０-９0-9]{0,4}" + Han + @"|[ａ-ｚＡ-Ｚ]{1,10})";
    const string Kana = @"[ぁ-ゖァ-ヺーゝゞヽヾ゙゚・]{1,30}";
    static readonly Regex Word = new Regex("^" + Base + "$");
    static readonly Regex Sound = new Regex("^" + Kana + "$");

    static bool EmptyAnchor(XNode node)
    {
        var e = node as XElement;
        return e != null && e.Name == e.Parent.Name.Namespace + "a" && !e.HasAttributes && e.FirstNode == null;
    }

    static bool CompleteMarkers(XElement middle)
    {
        var word = middle.PreviousNode as XText;
        var kana = middle.NextNode as XText;
        return word != null && kana != null && !(word is XCData) && !(kana is XCData)
            && EmptyAnchor(word.PreviousNode) && EmptyAnchor(middle) && EmptyAnchor(kana.NextNode)
            && Sound.IsMatch(kana.Value.Trim());
    }

    public void Restore(XElement parent, Result result)
    {
        XNamespace ns = parent.Name.Namespace;
        if (parent.Element(ns + "a") == null) return;
        // Adjacent readings can share an anchor. Check both boundaries before removing either.
        var markers = parent.Elements(ns + "a").Where(CompleteMarkers).ToArray();
        bool allowGloss = markers.Count(m => Word.IsMatch(((XText)m.PreviousNode).Value.Trim())) >= 10;
        foreach (var marker in markers)
        {
            if (marker.Parent == null) continue;
            var word = (XText)marker.PreviousNode;
            var kana = (XText)marker.NextNode;
            string key = word.Value.Trim(), reading = kana.Value.Trim();
            bool kanaGloss = allowGloss
                && Regex.IsMatch(key, "^[ぁ-ん]{1,6}$") && Regex.IsMatch(reading, "^[ァ-ンー]{1,6}$");
            if (!Word.IsMatch(key) && !kanaGloss) continue;
            if (EmptyAnchor(word.PreviousNode)) word.PreviousNode.Remove();
            kana.NextNode.Remove();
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
