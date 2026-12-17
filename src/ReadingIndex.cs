using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

sealed class ReadingIndex
{
    const string Han = @"[㐀-䶿一-鿿々〆〇ヶヵ豈-﫿]{1,12}";
    const string Base = @"(?:[０-９0-9]{0,4}" + Han + @"|[ａ-ｚＡ-Ｚ]{1,10})";
    const string Kana = @"[ぁ-ゖァ-ヺーゝゞヽヾ゙゚・]{1,30}";
    const string Marker = @"<a\s*(?:/>|>\s*</a>)";
    static readonly Regex Pair = new Regex("(" + Base + ")" + Marker + "(" + Kana + @")\s*(?:" + Marker + "|</p>)");
    static readonly Regex Word = new Regex("^" + Base + "$");
    static readonly Regex Sound = new Regex("^" + Kana + "$");
    static readonly Regex Candidate = new Regex("(" + Han + @"|[ａ-ｚＡ-Ｚ]{1,10})(" + Kana + ")");
    readonly Dictionary<string, HashSet<string>> known = new Dictionary<string, HashSet<string>>();
    int count, parentheses, existingRuby;
    static readonly Regex Bracketed = new Regex(Han + "[（(]" + Kana + "[）)]");

    public bool IsReading(string kana)
    {
        if (parentheses >= 6 && parentheses > existingRuby) return true;
        return existingRuby == 0 && kana.Length <= 6 && Regex.IsMatch(kana, "^[ぁ-ゖー]+$")
            && !Regex.IsMatch(kana, "^(の|は|を|が|について)|です$|ます$|など$");
    }

    public ReadingIndex()
    {
        const string supplemental =
            "日ひ 日にち 日じつ 月つき 月げつ 火ひ 水みず 木き 金かね 土つち 年ねん 時じ 分ふん " +
            "春はる 夏なつ 秋あき 冬ふゆ 休やす 常じょう 本ほん 原げん 作さく 絵え 著ちょ 編へん 訳やく " +
            "文ぶん 章しょう 話はなし 話わ 語ご 字じ 読よ 書か 書しょ 物もの 名な 前まえ 後あと " +
            "伊い 豆ず 豆まめ 平ひら 平へい 成なり 成せい 神じん 神かみ 社しゃ 社じゃ 応おう 援えん " +
            "西にし 東ひがし 南みなみ 北きた 武ぶ 道みち 道どう 車くるま 駅えき 安やす 安やし " +
            "銅どう 像ぞう 入い 歯は 歯ば 食た 食しょく 辛から 料りょう 理り 憐れん 倒どう " +
            "霧きり 雨あめ 雪ゆき 空そら 風かぜ 花はな 山やま 川かわ 海うみ 鶏とり 肉にく 猿さる";
        foreach (var entry in supplemental.Split(' ')) Add(entry.Substring(0, 1), entry.Substring(1));
    }

    void Add(string word, string reading)
    {
        HashSet<string> forms;
        if (!known.TryGetValue(word, out forms)) known[word] = forms = new HashSet<string>();
        forms.Add(reading);
    }

    public void Learn(byte[] data)
    {
        string html = Encoding.UTF8.GetString(data);
        parentheses += Bracketed.Matches(html).Count;
        existingRuby += Regex.Matches(html, @"<ruby\b").Count;
        if (!html.Contains("<a>") && !html.Contains("<a/") && !html.Contains("<a ")) return;
        foreach (Match pair in Pair.Matches(html))
        {
            Add(pair.Groups[1].Value, pair.Groups[2].Value);
            count++;
        }
    }

    static bool EmptyAnchor(XNode node)
    {
        var e = node as XElement;
        return e != null && e.Name.LocalName == "a" && !e.HasAttributes && !e.HasElements && String.IsNullOrWhiteSpace(e.Value);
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
            if (!EmptyAnchor(end) && !(end == null && parent.Name.LocalName == "p" && count >= 3)) continue;
            string key = word.Value.Trim(), reading = kana.Value.Trim();
            if (!Sound.IsMatch(reading)) continue;
            bool kanaGloss = count >= 10 && EmptyAnchor(word.PreviousNode) && EmptyAnchor(end)
                && Regex.IsMatch(key, "^[ぁ-ん]{1,6}$") && Regex.IsMatch(reading, "^[ァ-ンー]{1,6}$");
            if (!Word.IsMatch(key) && !kanaGloss) continue;
            if (count < 3 && !EmptyAnchor(word.PreviousNode)) continue;
            if (EmptyAnchor(word.PreviousNode)) word.PreviousNode.Remove();
            if (end != null) end.Remove();
            string indent = word.Value.Substring(0, word.Value.Length - word.Value.TrimStart().Length);
            if (indent.Contains("　")) word.AddBeforeSelf(new XText(indent));
            word.ReplaceWith(Ruby(ns, key, reading));
            marker.Remove();
            kana.Remove();
            result.Readings++;
        }
        if (count < 10 || parent.HasElements) return;
        string tag = parent.Name.LocalName;
        if (tag != "b" && tag != "strong" && !Regex.IsMatch(tag, "^h[1-6]$") &&
            !(tag == "span" && ((string)parent.Attribute("class") == "bold" || EmptyAnchor(parent.NextNode)))) return;
        var text = parent.FirstNode as XText;
        if (text == null || text is XCData || text.NextNode != null) return;
        string value = text.Value;
        var nodes = new List<XNode>();
        int at = 0;
        foreach (Match item in Candidate.Matches(value))
        {
            string key = item.Groups[1].Value;
            string syllables = item.Groups[2].Value;
            HashSet<string> forms;
            if (!known.TryGetValue(key, out forms)) continue;
            string reading = forms.Where(r => syllables.StartsWith(r, StringComparison.Ordinal))
                .OrderByDescending(r => r.Length).FirstOrDefault();
            if (reading == null) continue;
            if (reading.Length == 1 && syllables.Length > 1 && syllables.StartsWith("する", StringComparison.Ordinal)) continue;
            if (at < item.Index) nodes.Add(new XText(value.Substring(at, item.Index - at)));
            nodes.Add(Ruby(ns, key, reading));
            at = item.Index + key.Length + reading.Length;
            result.Readings++;
        }
        if (at == 0) return;
        if (at < value.Length) nodes.Add(new XText(value.Substring(at)));
        text.ReplaceWith(nodes);
    }

    static XElement Ruby(XNamespace ns, string word, string reading)
    {
        return new XElement(ns + "ruby", word, new XElement(ns + "rt", reading));
    }
}
