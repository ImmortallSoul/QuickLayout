using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

static class Words
{
    public const int En=0x409, Ru=0x419, Uk=0x422;
    public sealed record Correction(string Text, int Language);
    static readonly Dictionary<int,string> Keys = new()
    {
        [En]="qwertyuiop[]asdfghjkl;'zxcvbnm,.`\\",
        [Ru]="йцукенгшщзхъфывапролджэячсмитьбюё\\",
        [Uk]="йцукенгшщзхїфівапролджєячсмитьбю'ґ"
    };
    // All three keyboard maps fit in the Latin/Cyrillic part of Unicode.
    const int KeyRange=0x500;
    static readonly sbyte[] KeyPos = new sbyte[3 * KeyRange];
    static readonly Dictionary<int,Dictionary<string,int>> Ranks = new();
    static readonly HashSet<string> Tech=new(StringComparer.OrdinalIgnoreCase);

    static Words()
    {
        int[] langs = { En, Ru, Uk };
        Array.Fill(KeyPos,(sbyte)-1);
        for (int li = 0; li < 3; li++)
        {
            int lang = langs[li];
            string ks = Keys[lang];
            for (int i = 0; i < ks.Length; i++)
                KeyPos[li * KeyRange + char.ToLowerInvariant(ks[i])] = checked((sbyte)i);
        }
    }

    public static void Load()
    {
        string data=Path.Combine(AppContext.BaseDirectory,"Data");
        var ids=new Dictionary<string,int>{{"en",En},{"ru",Ru},{"uk",Uk}};
        foreach (var (name,id) in ids)
        {
            var ranks=Ranks[id]=new(StringComparer.OrdinalIgnoreCase);
            foreach (string line in File.ReadLines(Path.Combine(data,name+".txt")))
                ranks.TryAdd(line[..line.IndexOf(' ')],ranks.Count+1);
        }
        foreach (string line in File.ReadLines(Path.Combine(data,"tech.txt")))
            foreach (string word in line.Split(' ',StringSplitOptions.RemoveEmptyEntries))
            {
                Tech.Add(word);
                Ranks[En][word]=1;
            }
        foreach (string line in File.ReadLines(Path.Combine(data,"extra.txt")))
        {
            var parts=line.Split(' ',StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length<2) continue;
            foreach (string word in parts[1..]) Ranks[ids[parts[0]]][word]=1;
        }
        if (File.Exists(Path.Combine(data,"custom.txt")))
        {
            var personal=new Dictionary<int,HashSet<string>>();
            foreach (int id in ids.Values) personal[id]=new(StringComparer.OrdinalIgnoreCase);
            foreach (string line in File.ReadLines(Path.Combine(data,"custom.txt")))
            {
                var parts=line.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length<2 || !ids.TryGetValue(parts[0],out int id)) continue;
                foreach (string word in parts[1..]) personal[id].Add(word);
            }
            foreach (var (id,entries) in personal)
            foreach (string word in entries)
            {
                // Listing a word in both languages allows it in both without overriding
                // a language-specific built-in entry. New shared words stay tied.
                if (id!=En && personal[Ru].Contains(word) && personal[Uk].Contains(word))
                    Ranks[id].TryAdd(word,int.MaxValue/2);
                else Ranks[id][word]=1;
            }
        }
    }

    static char? MapKey(char c,int from,int to)
    {
        if (to==En && (char.IsAsciiDigit(c) || c=='-')) return c;
        char lower=char.ToLowerInvariant(c);
        if (c>=KeyRange || lower>=KeyRange) return null;
        int fromBase=(from==En ? 0 : from==Ru ? 1 : 2)*KeyRange;
        int pos=KeyPos[fromBase+lower];
        int shifted=pos<0 && from==En ? "{}:\"<>~|".IndexOf(c) : -1;
        if (shifted>=0) pos=KeyPos[fromBase+"[];',.`\\"[shifted]];
        if (pos<0) return null;
        char mapped=Keys[to][pos];
        return char.IsUpper(c) || shifted>=0 ? char.ToUpperInvariant(mapped) : mapped;
    }

    static string? Map(string word,int from,int to)
    {
        Span<char> result=stackalloc char[word.Length];
        for (int i=0;i<word.Length;i++)
        {
            if (MapKey(word[i],from,to) is not char mapped) return null;
            result[i]=mapped;
        }
        return new string(result);
    }

    // Explicit pairs only: don't guess between valid words like ты / ті.
    static readonly HashSet<string> UkrainianHints=new(StringComparer.OrdinalIgnoreCase)
    {
        "ы","э","ны","цы","ыз","ъх","ъъ","ъм","ъй","ъж","мый",
        "мены","собы","вын","всы","всым","всых","выд","двы","якы",
        "ъжа","ъду","ъде","ъхати","ъсти","моъ","твоъ","своъ","маэ","моэ","твоэ","своэ"
    };

    // These physical key sequences can also occur in the English frequency list.
    // A shared abbreviation keeps the last Cyrillic layout.
    static readonly Dictionary<string,int> Abbreviations=new(StringComparer.OrdinalIgnoreCase)
    {
        ["рус"]=Ru, ["рос"]=Uk, ["укр"]=Uk, ["англ"]=0, ["анг"]=0,
        ["нем"]=Ru, ["нім"]=Uk, ["франц"]=0, ["исп"]=Ru, ["ісп"]=Uk,
        ["тд"]=0, ["тп"]=0, ["итд"]=Ru, ["итп"]=Ru, ["ітд"]=Uk, ["ітп"]=Uk,
        ["пж"]=0, ["пжл"]=Ru, ["спс"]=Ru, ["дякс"]=Uk, ["кст"]=Ru,
        ["мб"]=0, ["хз"]=0, ["имхо"]=Ru, ["імхо"]=Uk, ["збс"]=0,
        ["пк"]=0, ["ноут"]=0, ["тел"]=0, ["инет"]=Ru, ["інет"]=Uk,
        ["пп"]=0, ["гг"]=0, ["лс"]=0, ["кд"]=0, ["хп"]=0,
        ["ага"]=0, ["мем"]=0, ["фпс"]=0, ["мда"]=Ru, ["ізі"]=Uk, ["гоу"]=Ru,
        ["от"]=Ru, ["до"]=0, ["на"]=0, ["не"]=0, ["по"]=0,
        ["ии"]=Ru, ["гпт"]=0, ["озу"]=Ru, ["впн"]=0
    };

    // Опечатки без дефиза, которые хочется исправлять в одну сторону.
    static readonly Dictionary<string,string> RussianCorrections = new(StringComparer.OrdinalIgnoreCase)
    {
        ["покачто"] = "пока-что"
    };

    static readonly HashSet<string> EnglishAbbreviations=new(StringComparer.OrdinalIgnoreCase)
    {
        "gg","wp","ggwp","glhf","lol","brb","omg","wtf",
        "rtx","gtx","rx","cpu","rgb","hdr","vlc","git",
        "ai","ml","llm","gpt","nlp","tts","stt","ocr","rag","agi",
        "api","sdk","ui","ux","cli","gui","css","html","js","ts","sql","json","xml","yaml",
        "gpu","npu","tpu","ram","vram","ssd","hdd","usb","pc","hd","uhd",
        "vpn","vps","dns","ip","url","http","https","ftp","tcp","udp","ssh","rdp","wifi","lan","wan",
        "png","jpg","jpeg","pdf","gif","mp3","mp4","apk","zip",
        "faq","btw","idk","imo","imho","asap","dm","pm","pls","thx","irl","lmao","pov","tbh","lmk","ikr","smh","ngl"
    };

    static readonly HashSet<string> ShortEnglish=new(StringComparer.OrdinalIgnoreCase)
    {
        "a","i","am","an","as","at","be","by","do","go","he","hi","if","in","is","it","me","my","no",
        "of","on","or","so","to","up","us","we","ok","im","id","tv","os","hz","gb","tb","mb",
        "fhd","vrr","kbm","gbps","mbps","fps","gsync"
    };
    static readonly HashSet<string> DistinctShortKeys=new(StringComparer.OrdinalIgnoreCase)
        {"my","to","hi","so","be","or","on","as"};
    static readonly HashSet<string> Contractions=new(StringComparer.OrdinalIgnoreCase)
    {
        "i'm","i've","i'll","i'd","don't","didn't","doesn't","can't","won't","isn't","aren't","it's",
        "that's","what's","there's","you're","you've","we're","we've","they're","they've","let's",
        "i’m","i’ve","i’ll","i’d","what’s","it’s"
    };
    static bool EnglishWord(string word)=>ShortEnglish.Contains(word) || EnglishAbbreviations.Contains(word)
        || Ranks[En].ContainsKey(word) || Contractions.Contains(word);
    static bool EnglishBefore(string suffix,int start)
    {
        if(start<2 || suffix[start-1]!=' ') return false;
        int i=start-1;
        while(i>0 && char.IsAsciiLetter(suffix[i-1])) i--;
        return i<start-1 && (i==0 || char.IsWhiteSpace(suffix[i-1])) && EnglishWord(suffix[i..(start-1)]);
    }

    static Correction? EnglishTyping(string word,int lang,string suffix,int start)
    {
        if(word.Length is <2 or >24 || !char.IsLetter(word[0])) return null;
        if(word.Length>3 && word[^1] is not ('б' or 'ю' or 'Ж' or '!' or 'Б' or 'Ю') &&
            word.AsSpan().IndexOfAny("эє’ЭЄ")<0) return null;
        bool known=Ranks[Ru].ContainsKey(word) || Ranks[Uk].ContainsKey(word);
        if(word[^1]=='!' && !Ranks[lang].ContainsKey(word[..^1]) &&
            Map(word[..^1],lang,En) is string greeting && EnglishWord(greeting))
            return new(greeting+"! ",En);
        if(word.Contains('’') && Map(word.Replace('’',lang==Ru?'э':'є'),lang,En) is string contraction &&
            Contractions.Contains(contraction)) return new(contraction.Replace('\'','’')+" ",En);
        string? mapped=Map(word,lang,En);
        if(mapped==null) return null;
        if(Contractions.Contains(mapped) && (!known || mapped.StartsWith("I'",StringComparison.Ordinal)))
            return new(mapped+" ",En);
        // Some sequences also have a valid Cyrillic reading: шт, ща, рун, еру.
        if (mapped.Length==2 || mapped.Equals("the",StringComparison.OrdinalIgnoreCase) ||
            mapped.Equals("hey",StringComparison.OrdinalIgnoreCase))
        {
            if(mapped.Length==2 && !ShortEnglish.Contains(mapped)) return null;
            if ((!known && DistinctShortKeys.Contains(mapped)) || (start==0 && mapped is "Hey" or "The"))
                return new(mapped+" ",En);
            if(EnglishBefore(suffix,start)) return new(mapped+" ",En);
        }
        if(known || mapped.Length<3 || mapped[^1] is not (',' or '.') && word[^1]!='Ж') return null;
        string stem=mapped[..^1];
        if(!EnglishWord(stem) || EnglishWord(mapped)) return null;
        return new(stem+(word[^1]=='Ж' ? ":" : mapped[^1].ToString())+" ",En);
    }

    static readonly string[] IntroRu = ["кстати","например","наверное","разумеется",
        "между прочим","короче говоря","собственно говоря","к сожалению","по-моему"];
    static readonly string[] IntroUk = ["до речі","наприклад","мабуть","звісно",
        "на жаль","на мою думку","коротко кажучи"];
    static Correction? EnglishAbbreviation(string word,int lang)
    {
        if (word.Length is <2 or >6) return null;
        string mark=word[^1] is '.' or ',' or '!' or '?' or ':' or ';' ? word[^1..] : "";
        string? mapped=Map(word[..(word.Length-mark.Length)],lang,En);
        return mapped!=null && EnglishAbbreviations.Contains(mapped) ? new(mapped+mark+" ",En) : null;
    }

    static readonly int[] Cyrillic={Ru,Uk};
    static Correction? Abbreviation(string word,int preferred)
    {
        if (word.Length is <2 or >6) return null;
        // On both Cyrillic layouts the English slash key types a period.
        string mark=word[^1] switch { '/' or '.' => ".", ',' or '!' or '?' => word[^1..], _ => "" };
        // A final comma can itself be the key for б in мб.
        if (word.Equals("v,",StringComparison.OrdinalIgnoreCase)) mark="";
        var input=mark.Length==0 ? word : word[..^1];
        bool dotted=input.Length==3 && input[1] is '/' or '.' &&
            char.ToLowerInvariant(input[0])=='n' && char.ToLowerInvariant(input[2]) is 'l' or 'g';
        if (dotted) input=input.Remove(1,1);
        foreach (int layout in Cyrillic)
        {
            var mapped=Map(input,En,layout);
            if (mapped!=null && Abbreviations.TryGetValue(mapped,out int target))
                return new((dotted ? mapped.Insert(1,".") : mapped)+mark+" ",target==0 ? preferred : target);
        }
        return null;
    }

    static bool MailChar(char c)=>char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' or '+';

    static string? Mail(string token,int lang,bool partial)
    {
        int split=token.IndexOf('"');
        if (split<=0 || split>64 || token.Length>254 || token.LastIndexOf('"')!=split) return null;
        var result=token.ToCharArray();
        int source=token.AsSpan().IndexOfAny("іїєґІЇЄҐ")>=0 ? Uk :
            token.AsSpan().IndexOfAny("ыъэёЫЪЭЁ")>=0 ? Ru : lang==Uk ? Uk : Ru;
        for (int i=0;i<result.Length;i++)
        {
            if (i==split) { result[i]='@'; continue; }
            if (!MailChar(result[i]))
            {
                if (result[i] is <'\u0400' or >'\u04ff') return null;
                if (MapKey(result[i],source,En) is not char mapped || !MailChar(mapped)) return null;
                result[i]=mapped;
            }
        }
        string address=new(result);
        if (!char.IsAsciiLetterOrDigit(address[0]) || address[split-1]=='.' ||
            address.Contains("..")) return null;
        int dot=address.LastIndexOf('.');
        if (!partial && (dot<=split+1 || dot>address.Length-3)) return null;
        return address;
    }

    public static Correction? AfterShiftTwo(string suffix)
    {
        if (!suffix.EndsWith('"')) return null;
        int start=suffix.Length-1;
        while (start>0 && !char.IsWhiteSpace(suffix[start-1])) start--;
        string token=suffix[start..];
        // Only infer an address immediately after an ASCII username.
        if (token.Length<2 || !char.IsAsciiLetter(token[0]) || !token[..^1].All(MailChar)) return null;
        return Mail(token,Ru,true)!=null ? new("@",En) : null;
    }

    // Two-letter words are absent from the frequency lists, and the Ukrainian
    // subtitle corpus also contains common Russian expressions.
    static readonly HashSet<string> ManualRussian=new(StringComparer.OrdinalIgnoreCase)
        { "мы","вы","привет","спасибо","хорошо","как","что","это","пожалуйста","сегодня" };
    static readonly HashSet<string> ManualUkrainian=new(StringComparer.OrdinalIgnoreCase)
        { "ми","ви","як","що","це","привіт","дякую","сьогодні" };

    static int ManualCyrillic(string text)
    {
        int score=0;
        foreach (string part in text.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries))
        {
            string token=part.Trim('!','?','(',')','/');
            if (token.Length is <2 or >25) continue;
            while (token.Length>=2)
            {
                string? ru=Map(token,En,Ru), uk=Map(token,En,Uk);
                if (ru==null || uk==null) break;
                if (ManualRussian.Contains(ru)) { score++; break; }
                if (ManualUkrainian.Contains(uk)) { score--; break; }
                bool inRu=Ranks[Ru].TryGetValue(ru,out int ruRank);
                bool inUk=Ranks[Uk].TryGetValue(uk,out int ukRank);
                if (inRu || inUk)
                {
                    if (inRu!=inUk) score+=inRu ? 1 : -1;
                    else if (ru!=uk)
                    {
                        if (ruRank*2L<ukRank) score++;
                        if (ukRank*2L<ruRank) score--;
                    }
                    break;
                }
                if (token[^1] is not ('.' or ',')) break;
                token=token.TrimEnd('.',',');
            }
        }
        return score>0 ? Ru : Uk;
    }

    static bool TypedUrl(ReadOnlySpan<char> token)=>
        token.StartsWith("реезЖ..",StringComparison.OrdinalIgnoreCase) ||
        token.StartsWith("реезыЖ..",StringComparison.OrdinalIgnoreCase) ||
        token.StartsWith("реезіЖ..",StringComparison.OrdinalIgnoreCase);

    static bool LooksLikeEnglishKeys(string text,int source)
    {
        int hits=0;
        foreach(var token in text.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries))
        {
            if(TypedUrl(token)) return true;
            if(token.Length is <2 or >26) continue;
            var stem=token.Trim('!','?',',','.','(',')','Ж');
            if(stem.Length<2 || Ranks[source].ContainsKey(stem)) continue;
            if(Map(stem,source,En)?.TrimEnd('.',',') is string word && EnglishWord(word))
            {
                if(word.Length>=5 || ++hits>=2) return true;
            }
        }
        return false;
    }

    static readonly HashSet<string> Questions=new(StringComparer.OrdinalIgnoreCase)
        {"how","why","what","where","which","who","when","can","could","do","does","did","is","are",
         "has","have","should","would","will","any","anyone","anybody","thoughts","worth"};
    static bool QuestionStart(char[] output,int end)
    {
        int i=end-1;
        while(i>=0 && output[i] is not ('.' or '?' or '!' or '\r' or '\n')) i--;
        i++;
        while(i<end && char.IsWhiteSpace(output[i])) i++;
        int start=i;
        while(i<end && char.IsAsciiLetter(output[i])) i++;
        return i>start && Questions.Contains(new string(output,start,i-start));
    }

    public static Correction? Manual(string text,int lang)
    {
        if (text.Length is 0 or >4096) return null;
        // Keep addresses in the output but exclude them from detection and mapping.
        var output=text.ToCharArray();
        if (text.Contains('@') || text.Contains("://") || text.Contains("www.",StringComparison.OrdinalIgnoreCase))
        {
            var masked=text.ToCharArray();
            for (int first=0;first<text.Length;)
            {
                int end=first;
                while (end<text.Length && !char.IsWhiteSpace(text[end])) end++;
                var token=text.AsSpan(first,end-first);
                if (token.Contains('@') || token.Contains("://",StringComparison.Ordinal) ||
                    token.StartsWith("www.",StringComparison.OrdinalIgnoreCase))
                    masked.AsSpan(first,end-first).Fill(' ');
                first=end+1;
            }
            text=new string(masked);
        }
        int latin=0,cyrillic=0;
        foreach (char c in text)
        {
            if (c is >= 'a' and <= 'z' or >= 'A' and <= 'Z') latin++;
            if (c is >= '\u0400' and <= '\u04ff') cyrillic++;
        }
        if (latin+cyrillic==0) return null;
        int source=latin>cyrillic ? En : text.AsSpan().IndexOfAny("іїєґІЇЄҐ")>=0 ? Uk :
            text.AsSpan().IndexOfAny("ыъэёЫЪЭЁ")>=0 ? Ru : lang==Uk ? Uk : Ru;
        int target=source==En ? ManualCyrillic(text) : En;
        bool englishKeys=target==En && latin==0 && LooksLikeEnglishKeys(text,source);
        bool inTypedUrl=false;
        // Use one direction for the entire field, including unknown words.
        for (int i=0;i<text.Length;i++)
        {
            char c=text[i];
            if (char.IsWhiteSpace(c)) { inTypedUrl=false; continue; }
            if (char.IsDigit(c)) continue;
            // Markdown links may start immediately after a parenthesis.
            if(englishKeys && c is 'р' or 'Р' && TypedUrl(text.AsSpan(i))) inTypedUrl=true;
            if(c==')') inTypedUrl=false;
            if(inTypedUrl && c is '.' or ',' or '?' or '№')
            {
                output[i]=c switch { '.'=>'/', ','=>'?', '?'=>'&', _=>'#' };
                continue;
            }
            if (c is '.' or ',' or ':' && i>0 && i+1<text.Length &&
                char.IsDigit(text[i-1]) && char.IsDigit(text[i+1])) continue;
            if (latin>0 && cyrillic>0 && !char.IsLetter(c)) continue;
            if(englishKeys)
            {
                if(c=='№' && i+1<text.Length && char.IsAsciiDigit(text[i+1]))
                {
                    output[i]='#';
                    continue;
                }
                if(c==',' && i>0 && !char.IsWhiteSpace(text[i-1]) &&
                    (i+1==text.Length || char.IsWhiteSpace(text[i+1])) && QuestionStart(output,i))
                {
                    output[i]='?';
                    continue;
                }
                if(c==';' && i+1<text.Length && char.IsAsciiDigit(text[i+1]) &&
                    (i==0 || char.IsWhiteSpace(text[i-1]) || text[i-1] is '(' or '-'))
                {
                    output[i]='$';
                    continue;
                }
                // Uppercase Cyrillic on punctuation keys retains the Shift state.
                int shifted="ХЪЇЖЭЄБЮЁҐ".IndexOf(c);
                if(shifted>=0)
                {
                    output[i]="{}}:\"\"<>~|"[shifted];
                    continue;
                }
                // A literal dot is also the slash key on Cyrillic keyboards.
                // Keep sentence endings and decimals, restore paths and URLs.
                if(c=='.' && i>0 && i+1<text.Length &&
                    char.IsLetterOrDigit(text[i-1]) && char.IsLetterOrDigit(text[i+1]))
                {
                    output[i]='/';
                    continue;
                }
            }
            // A final '.' or ',' can be punctuation or a physical key for ю/б.
            if (source==En && c is '.' or ',' && (i+1==text.Length || char.IsWhiteSpace(text[i+1])))
            {
                int first=i;
                while (first>0 && !char.IsWhiteSpace(text[first-1])) first--;
                if (i==first || i-first>24) continue;
                var token=text[first..(i+1)];
                if (!Cyrillic.Any(language=>Map(token,En,language) is { } full &&
                    Ranks[language].ContainsKey(full))) continue;
            }
            var mapped=MapKey(c,source,target);
            if (mapped==null && target==En && char.IsLetter(c))
                mapped=MapKey(c,source==Ru ? Uk : Ru,En);
            output[i]=mapped ?? c;
        }
        return output.AsSpan().SequenceEqual(text.AsSpan()) ? null : new(new string(output),target);
    }

    // Search can have several uncorrected words when a new key cancels the space check.
    public static Correction? Search(string text,int lang,int preferred=Ru,bool hints=true)
    {
        if (text.Length is 0 or >256) return null;
        var words=text.Replace('\u00a0',' ').Split(' ');
        int target=0;
        for (int i=0;i<words.Length;i++)
        {
            if (words[i].Length==0) continue;
            var match=Convert(words[i]+" ",lang,preferred,hints);
            if (match==null) continue;
            if (target!=0 && target!=match.Language) return null;
            target=match.Language;
            words[i]=match.Text[..^1];
        }
        return target==0 ? null : new(string.Join(" ",words),target);
    }

    static bool IsModel(string candidate)
    {
        int first=candidate.AsSpan().IndexOfAnyInRange('0','9');
        if (first<=0) return false;
        string series=candidate[..first].TrimEnd('-');
        if (!Tech.Contains(series)) return false;
        int end=first;
        while (end<candidate.Length && char.IsAsciiDigit(candidate[end])) end++;
        return candidate[end..].ToLowerInvariant() is "" or "ti" or "super" or "xt" or "xtx"
            or "x" or "g" or "f" or "k" or "kf" or "s" or "pro" or "max";
    }

    public static Correction? AfterSpace(string suffix,int lang,int preferred,bool hints)
        =>AfterSpace(suffix,lang,preferred,hints,out _);

    static Correction? AfterSpace(string suffix,int lang,int preferred,bool hints,out int start)
    {
        start=Math.Max(0,suffix.Length-1);
        while (start>0 && !char.IsWhiteSpace(suffix[start-1])) start--;
        var last=Convert(suffix,lang,preferred,hints);
        // Defer the ambiguous single key until the following word confirms English.
        if (last?.Language==En && start>=2 && suffix[start-1]==' ' && suffix[start-2]=='Ш' &&
            (start==2 || char.IsWhiteSpace(suffix[start-3])) && last.Text.Length>=4)
        {
            start-=2;
            return new("I "+last.Text,En);
        }
        if (suffix.Length<4 || !suffix.EndsWith(' ')) return last;
        if (start<3 || suffix[start-1]!=' ' || (start>3 && !char.IsWhiteSpace(suffix[start-4]))) return last;
        string previous=suffix[(start-3)..(start-1)];
        if (!previous.Equals("yt",StringComparison.OrdinalIgnoreCase)) return last;
        if (last?.Language==En) return last;
        int target=last?.Language ?? (lang==En ? preferred : lang);
        string tail=suffix[start..];
        if (last==null && tail[..^1].Any(c=>c is <'\u0400' or >'\u04ff')) return null;
        start-=3;
        return new(Map(previous,En,target)+" "+(last?.Text ?? tail),target);
    }

    public static Correction? Convert(string suffix,int lang,int preferred=Ru,bool hints=true)
    {
        if (!Keys.ContainsKey(lang) || !suffix.EndsWith(' ')) return null;
        int start=suffix.Length-1;
        while (start>0 && !char.IsWhiteSpace(suffix[start-1])) start--;
        string word=suffix[start..^1];
        if (word.Contains('@')) return null;
        // The Ukrainian corpus lacks the Cyrillic abbreviation, but EN contains ccl.
        if (word.Equals("ссд",StringComparison.OrdinalIgnoreCase)) return null;
        if (word.Length is 7 or 8)
        {
            var stem=word.AsSpan(0,7);
            bool latin=lang==En && stem.Equals("hfpvthb",StringComparison.OrdinalIgnoreCase);
            if ((word.Length==7 || ".,!?;:".Contains(word[7])) &&
                (latin || stem.Equals("размери",StringComparison.OrdinalIgnoreCase)))
            {
                var prefix=latin ? Map(word[..6],En,Ru) : word[..6];
                return new(prefix+(char.IsUpper(word[6]) ? "Ы" : "ы")+word[7..]+" ",Ru);
            }
        }
        if (word.Contains('"') && Mail(word,lang,false) is { } address) return new(address+" ",En);
        if (word.Equals("yt",StringComparison.OrdinalIgnoreCase))
            return new(Map(word,En,preferred)+" ",preferred);
        if (lang==En && word is "d" or "D")
            return new(word=="d" ? "в " : "В ",preferred);
        if (lang==En && word is "z" or "Z")
            return new(word=="z" ? "я " : "Я ",preferred);
        if (lang==En && word is "b" or "B")
            return new(word=="b" ? "и " : "И ",preferred);
        if (lang==En && Abbreviation(word,preferred) is { } abbreviation) return abbreviation;
        if (lang==En && word.Length is >0 and <=24)
        {
            string plain=word.Trim('\'','"',',','.','!','?',':',';','(',')');
            if (plain.Length==0 || EnglishWord(plain)) return null;
        }
        if (lang!=En && EnglishAbbreviation(word,lang) is { } english) return english;
        if (hints && lang==Ru && UkrainianHints.Contains(word))
            return new(Map(word,Ru,Uk)+" ",Uk);
        if(lang!=En && EnglishTyping(word,lang,suffix,start) is { } typed) return typed;
        if(lang!=En && word.Equals("рун",StringComparison.OrdinalIgnoreCase)) return null;
        if (lang==Ru && RussianCorrections.TryGetValue(word, out var fixedWord))
        {
            var first = char.IsUpper(word[0]) ? char.ToUpperInvariant(fixedWord[0]) : fixedWord[0];
            return new(first + fixedWord[1..] + " ", Ru);
        }
        if (word.Contains('-') && word.Length is >3 and <=48)
        {
            var hyp = Hyphenated(word, lang, preferred, hints);
            if (hyp != null) return hyp;
        }
        if (word.Length is <3 or >24 || Ranks[lang].ContainsKey(word)) return null;
        Correction? best=null;
        int bestRank=int.MaxValue;
        foreach (int target in Keys.Keys)
        {
            if (target==lang) continue;
            string? candidate=Map(word,lang,target);
            if (candidate==null || candidate==word) continue;
            if (target==En && IsModel(candidate)) return new(candidate+" ",En);
            if (!Ranks[target].TryGetValue(candidate,out int rank)) continue;
            // The Ukrainian corpus includes Russian subtitles. Prefer a clear
            // frequency advantage; use the last Cyrillic layout for close calls.
            if (candidate+" "==best?.Text)
            {
                if (rank*1.6<bestRank || (target==preferred && rank<=bestRank*1.6))
                    best=new(candidate+" ",target);
            }
            else if (rank<bestRank)
            {
                bestRank=rank;
                best=new(candidate+" ",target);
            }
        }
        return best;
    }

    // Слова с дефизом посередине: перекладывает каждую часть отдельно и склеивает обратно.
    static Correction? Hyphenated(string word,int lang,int preferred,bool hints)
    {
        var parts = word.Split('-');
        if (parts.Length < 2) return null;
        var corrected = new string[parts.Length];
        int target = lang;
        bool changed = false;
        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            if (part.Length < 2 || part.Length > 24) { corrected[i] = part; continue; }
            var match = Convert(part + " ", lang, preferred, hints);
            if (match == null) corrected[i] = part;
            else
            {
                corrected[i] = match.Text.TrimEnd(' ');
                target = match.Language;
                changed = true;
            }
        }
        return changed ? new(string.Join("-", corrected) + " ", target) : null;
    }
    static bool IsIntro(ReadOnlySpan<char> phrase,int lang)
    {
        if (lang is not (Ru or Uk)) return false;
        foreach (var entry in lang==Ru ? IntroRu : IntroUk)
            if (phrase.Equals(entry,StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    static int CommaPosition(ReadOnlySpan<char> phrase,int lang,bool truncated)
    {
        if (lang is not (Ru or Uk) || phrase.IsEmpty || !char.IsLetter(phrase[^1])) return -1;
        if (!truncated && IsIntro(phrase.TrimStart(),lang)) return phrase.Length;
        const StringComparison ci=StringComparison.OrdinalIgnoreCase;
        int length=0;
        foreach (var conjunction in lang==Ru ? CommaBeforeRu : CommaBeforeUk)
            if (phrase.EndsWith(conjunction,ci)) { length=conjunction.Length; break; }
        if (length==0) return -1;
        var left=phrase[..^length].TrimEnd(' ');
        if (left.IsEmpty || !char.IsLetterOrDigit(left[^1])) return -1;
        var previous=left[(left.LastIndexOf(' ')+1)..];
        if (previous.Equals("не",ci) || previous.Equals("одно",ci) || previous.Equals("одне",ci)
            || previous.Equals("только",ci) || previous.Equals("лишь",ci) || previous.Equals("лише",ci)
            || previous.Equals("и",ci) || previous.Equals("і",ci) || previous.Equals("а",ci)
            || previous.Equals("но",ci) || previous.Equals("але",ci)) return -1;
        return left.Length;
    }

    static string LiveCommas(string text,int lang,bool truncated)
    {
        if (lang is not (Ru or Uk)) return text;
        int start=text.AsSpan().LastIndexOfAny(".!?\r\n")+1;
        // A fast keystroke can cancel the previous space check.
        int end=text.Length-1;
        for (int pass=0;pass<2 && end>start;pass++)
        {
            int pos=CommaPosition(text.AsSpan(start,end-start),lang,truncated && start==0);
            if (pos>=0)
            {
                // Never replay line breaks, emoji or editor commands via Backspace.
                foreach (char c in text.AsSpan(start+pos))
                    if (c!=' ' && c!='-' && !char.IsLetterOrDigit(c)) return text;
                return text.Insert(start+pos,",");
            }
            end=text.LastIndexOf(' ',end-1);
        }
        return text;
    }

    internal sealed record Edit(int Remove,string Text,int Language);
    internal static Edit? SpaceEdit(string suffix,int lang,int preferred,bool hints)
    {
        if (suffix.Length<2 || suffix[^1]!=' ' || char.IsWhiteSpace(suffix[^2])) return null;
        var change=AfterSpace(suffix,lang,preferred,hints,out int start);
        int target=change?.Language ?? lang;
        if (start==0 && suffix.Length>=26) return null;
        string updated=change==null ? suffix : suffix[..start]+change.Text;
        updated=LiveCommas(updated,target,suffix.Length>=26);
        if (updated==suffix) return null;
        int common=suffix.AsSpan().CommonPrefixLength(updated.AsSpan());
        // One Backspace is not necessarily one UTF-16 unit. Refuse to replay a
        // modified tail containing emoji, combining marks or editor commands.
        foreach (char c in suffix.AsSpan(common))
            if (char.IsSurrogate(c) || char.IsControl(c) ||
                char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.NonSpacingMark
                    or System.Globalization.UnicodeCategory.SpacingCombiningMark
                    or System.Globalization.UnicodeCategory.EnclosingMark
                    or System.Globalization.UnicodeCategory.Format) return null;
        return new(suffix.Length-common,updated[common..],target);
    }

    static readonly string[] CommaBeforeRu = [" а"," но"," однако"," зато"," потому что"];
    static readonly string[] CommaBeforeUk = [" а"," але"," однак"," зате"," тому що"];

}
