# region usings
using Lucene.Net.Analysis.Ja;
using Lucene.Net.Analysis.Ja.TokenAttributes;
using Lucene.Net.Analysis.TokenAttributes;
using Lucene.Net.Analysis.Util;
using Lucene.Net.Analysis.Ja.Dict;
using System.Text.RegularExpressions;
# endregion

public class CleansingUserInquery
{
    UserDictionary? userDictionary {get;set;}
    public List<string> GenerateKeywords(string inquery)
    {
        var inqueryText = inquery.Trim();
        var userKeywords = GetDicList().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(',').FirstOrDefault()?.Trim())
            .Where(term => !string.IsNullOrWhiteSpace(term)).ToList();
        var pattern = $"({string.Join("|", userKeywords.Select(Regex.Escape!))})";
        var matches = Regex.Matches(inqueryText, pattern);
        List<string> keywords = new ();
        foreach( var v in matches.Cast<Match>().Select(m => m.Value).ToList())
        {
            var line = GetDicList().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Where(line => line.Trim().StartsWith(v)).FirstOrDefault();
            keywords.Add(createKeywords(v,line!.Split(",")[2]));
        }
        using var reader = new StringReader(GetDicList());
        userDictionary = new UserDictionary(reader);
        using var analyzer = new JapaneseAnalyzer(Lucene.Net.Util.LuceneVersion.LUCENE_48, userDictionary, JapaneseTokenizerMode.NORMAL, CharArraySet.Empty, JapaneseAnalyzer.DefaultStopTags);
        using var tokenStream = analyzer.GetTokenStream("field", new StringReader(inqueryText));
        var termAttr = tokenStream.GetAttribute<ICharTermAttribute>();
        var posAttr = tokenStream.GetAttribute<IPartOfSpeechAttribute>();
        var readingAttr = tokenStream.GetAttribute<IReadingAttribute>();
        var inflectionAttr = tokenStream.GetAttribute<IInflectionAttribute>();
        var baseFormAttr = tokenStream.GetAttribute<IBaseFormAttribute>();
        var offsetAttr = tokenStream.GetAttribute<IOffsetAttribute>();
        tokenStream.Reset();

        var preword = new List<string>();
        var preType = string.Empty;
        var keyword = string.Empty;

        while (tokenStream.IncrementToken())
        {
            var position = offsetAttr.StartOffset;
            var origin = inqueryText.Substring(position, termAttr.Length);
            var b = baseFormAttr.GetBaseForm();
            if(inflectionAttr.GetInflectionForm()=="未然形")
            {
                preword = new List<string> { origin };
                preType = posAttr.GetPartOfSpeech();
                continue;
            }
            else
            {
                if(posAttr.GetPartOfSpeech().StartsWith("動詞-非自立"))
                {
                    if(preword.Count > 0)
                    {
                        preword.Add(origin);
                        keyword = inqueryText.Substring(inqueryText.IndexOf(preword.First()), inqueryText.IndexOf(origin) - inqueryText.IndexOf(preword.First()) + origin.Length);
                        keyword = createKeywords(keyword, readingAttr.GetReading());
                        preword = new();
                    }
                }
                if(posAttr.GetPartOfSpeech().StartsWith("動詞-自立"))
                {
                    if(preword.Count > 0)
                    {
                        preword.Add(termAttr.ToString().Trim());
                        preType = posAttr.GetPartOfSpeech();
                        continue;
                    }
                }
                if(posAttr.GetPartOfSpeech().StartsWith("名詞-サ変接続"))
                {
                    preword.Add(termAttr.ToString().Trim());
                    preType = posAttr.GetPartOfSpeech();
                    continue;
                }
                if(string.IsNullOrEmpty(keyword))
                {
                    if(preword.Count > 0)
                    {
                        var offset = string.Join("",preword).Length;
                        var target = inqueryText.Substring(position - offset, termAttr.Length + offset);
                        preword.Add(termAttr.ToString().Trim());
                        continue;
                    }
                    else
                    {
                        keyword = termAttr.ToString();
                    }
                    keyword = createKeywords(keyword, readingAttr.GetReading());
                }
            }
            if (string.IsNullOrEmpty(keyword)) continue;
            keywords.Add(keyword);
            keyword=string.Empty;
        }
        tokenStream.End();
        return keywords;
    }

    Func<string, string, string> createKeywords = (key, reading) => 
    {
        return $"{key},{key},{reading},カスタム名詞";
    };
    static string GetDicList()
    {
        return @"
            .NET,.NET,ドットネット,カスタム名詞
            機械学習,機械学習,キカイガクシュウ,カスタム名詞
            AIエージェント,AIエージェント,エーアイエージェント,カスタム名詞
            ビジネスパートナー,ビジネス・パートナー,ビジネスパートナー,カスタム名詞
            生成AI,生成AI,セイセイエーアイ,カスタム名詞
            チームプレー,チームプレー,チームプレー,カスタム名詞
            実用化,実用化,ジツヨウカ,カスタム名詞
            私たち,私たち,ワタシタチ,カスタム名詞
            数年,数年,スウネン,カスタム名詞
            バズる,バズる,バズル,カスタム名詞
            最新動向,最新動向,サイシンドウコウ,カスタム名詞
            開発環境,開発環境,カイハツカンキョウ,カスタム名詞
            開発者,開発者,カイハツシャ,カスタム名詞
            アップデート情報,アップデート情報,アップデートジョウホウ,カスタム名詞
            Wi-Fi 7,Wi-Fi　7,ワイファイセブン,カスタム名詞
            次世代ネットワーク,次世代ネットワーク,ジセダイネットワーク,カスタム名詞
            開発環境構築,開発環境構築,カイハツカンキョウコウチク,カスタム名詞
            新入社員,新入社員,シンニュウシャイン,カスタム名詞
            ";
    }
}
