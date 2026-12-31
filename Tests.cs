using static Words;

static class Tests
{
    // Exercise the same bounded suffix and edit application as the live space hook.
    static string Type(string text,int lang)
    {
        string result="";
        foreach (var c in text)
        {
            result+=c;
            if (c!=' ') continue;
            var tail=result.Length>26 ? result[^26..] : result;
            if (SpaceEdit(tail,lang,lang,true) is not { } edit) continue;
            result=result[..^edit.Remove]+edit.Text;
            lang=edit.Language;
        }
        return result;
    }

    public static int Run()
    {
        int manual=ManualTests();
        if (manual!=0) return manual;
        var cases=new (string input,int lang,string? expected,int target)[]
        {
            ("Ghbdtn",En,"Привет",Ru), ("руддщ",Ru,"hello",En),
            ("hello",En,null,0), ("код ghbdtn",En,"привет",Ru),
            ("http://ghbdtn",En,null,0), ("Ghbdsn",En,"Привіт",Uk),
            ("руддщ",Uk,"hello",En), ("привыт",Ru,"привіт",Uk),
            ("привіт",Uk,null,0), ("lzre.",En,"дякую",Uk),
            ("erhf]yf",En,"україна",Uk), ("gfv`znm",En,"пам'ять",Uk),
            ("gthtrk.xfntkz",En,"переключателя",Ru),
            ("yfkfinedfyyz",En,"налаштування",Uk),
            ("ініеуь",Uk,"system",En),
            ("раскладка",Ru,null,0), ("привет",Ru,null,0),
            ("раскладка",Uk,null,0), ("прывіт",Uk,null,0),
            ("ы",Ru,"і",Uk), ("слово Ы",Ru,"І",Uk), ("я ы",Ru,"і",Uk),
            ("мы",Ru,null,0), ("ыы",Ru,null,0), ("і",Uk,null,0),
            ("ы",En,null,0), ("сын",Ru,null,0),
            ("Э",Ru,"Є",Uk), ("ны",Ru,"ні",Uk), ("ЪХ",Ru,"ЇХ",Uk),
            ("ъъ",Ru,"її",Uk), ("ъй",Ru,"їй",Uk), ("ым",Ru,null,0),
            ("ты",Ru,null,0), ("ті",Uk,null,0), ("Мый",Ru,"Мій",Uk),
            ("мены",Ru,"мені",Uk), ("маэ",Ru,"має",Uk),
            ("ъ",Ru,null,0), ("вы",Ru,null,0), ("Моъ",Ru,"Мої",Uk),
            ("hec",En,"рус",Ru), ("ERH",En,"УКР",Uk), ("Erh/",En,"Укр.",Uk),
            ("hec.",En,"рус.",Ru), ("fyuk",En,"англ",Ru), ("nl",En,"тд",Ru),
            ("bnl",En,"итд",Ru), ("snl",En,"ітд",Uk), ("g;",En,"пж",Ru),
            ("рус",Ru,null,0), ("укр",Uk,null,0), ("en",En,null,0),
            ("http://erh",En,null,0), ("hec,",En,"рус,",Ru),
            ("n/l/",En,"т.д.",Ru), ("n.g.",En,"т.п.",Ru), ("v,",En,"мб",Ru),
            ("gg",En,"пп",Ru), ("GG!",En,"ПП!",Ru), ("пп",Ru,"gg",En),
            ("ПП",Uk,"GG",En), ("ппцз",Ru,"ggwp",En), ("пдра",Uk,"glhf",En),
            ("цз",Ru,"wp",En), ("дщд",Uk,"lol",En), ("kc",En,"лс",Ru),
            ("ggwp",En,null,0), ("слово пп.",Ru,"gg.",En), ("ggg",En,null,0),
            ("sv,f",En,"імба",Uk), ("bv,f",En,"имба",Ru),
            ("Sv,f",En,"Імба",Uk), ("ымба",Ru,"імба",Uk),
            ("імба",Uk,null,0), ("имба",Ru,null,0),
            ("rhby;",En,"кринж",Ru), ("rhsy;",En,"крінж",Uk),
            ("dfq,",En,"вайб",Ru), ("agc",En,"фпс",Ru), ("ajnjxrf",En,"фоточка",Ru),
            ("уфын",Ru,"easy",En), ("уфін",Uk,"easy",En), ("Уфын",Ru,"Easy",En),
            ("d",En,"в",Ru), ("D",En,"В",Ru), ("b",En,"и",Ru), ("B",En,"И",Ru), ("в",Ru,null,0), ("easy",En,null,0),
            ("lkz",En,"для",Ru), ("jn",En,"от",Ru), ("z",En,"я",Ru),
            ("njkmrj",En,"только",Ru), ("xfn",En,"чат",Ru),
            ("ljhfvb",En,"дорами",Uk), ("Ljhfvb",En,"Дорами",Uk),
            ("ljhfvs",En,"дорамы",Ru), ("дорами",Uk,null,0),
            ("тмшвшф",Ru,"nvidia",En), ("тмшвшф",Uk,"nvidia",En),
            ("ТМШВШФ",Ru,"NVIDIA",En), ("nvidia",En,null,0),
            ("КЕЧ4090",Ru,"RTX4090",En), ("КЕЧ5090",Uk,"RTX5090",En),
            ("кеч4070еш",Ru,"rtx4070ti",En), ("12345",Ru,null,0),
            ("фігі",Uk,"asus",En), ("фыгы",Ru,"asus",En),
            ("дщпшеуср",Ru,"logitech",En), ("ввк5",Uk,"ddr5",En),
            ("ке87765",Ru,null,0), ("RTX4090",En,null,0),
            ("кеч",Ru,"rtx",En), ("кч",Uk,"rx",En), ("кч7800че",Ru,"rx7800xt",En),
            ("азы",Ru,null,0), ("мгу",Ru,null,0),
            ("фш",Ru,"ai",En), ("ФШ",Uk,"AI",En), ("Фш,",Ru,"Ai,",En),
            ("фзш",Uk,"api",En), ("ддь",Ru,"llm",En), ("пзе",Uk,"gpt",En),
            ("гш",Ru,"ui",En), ("гч",Uk,"ux",En), ("швл",Ru,"idk",En),
            ("bb",En,"ии",Ru), ("не",Ru,null,0), ("тз",Ru,null,0),
            ("зі",Uk,null,0), ("ai",En,null,0),
            ("покачто",Ru,"пока-что",Ru), ("Покачто",Ru,"Пока-что",Ru),
            ("фш-фш",Ru,"ai-ai",En), ("ФШ-ФШ",Ru,"AI-AI",En),
            ("фш-фш",En,null,0),
            ("пока-что",Ru,null,0),
            ("до-ре-ми",Ru,null,0)
        };
        int i=0;
        foreach (var (input,lang,expected,target) in cases)
        {
            i++;
            var result=Convert(input+" ",lang);
            if (result?.Text.TrimEnd()!=expected || (result?.Language??0)!=target) return 1000+i;
        }
        foreach (int layout in new[]{Uk,Ru})
        {
            if (SpaceEdit("ссд ",layout,layout,true)!=null || Type("ССД ",layout)!="ССД ") return 213;
            if (SpaceEdit("размери ",layout,layout,true)!=new Edit(2,"ы ",Ru) ||
                Type("РАЗМЕРИ, ",layout)!="РАЗМЕРЫ, ") return 214;
        }
        if (Type("Hfpvthb ",En)!="Размеры " || Type("розміри ",Uk)!="розміри " ||
            Type("ыыв ",Ru)!="ssd " || Type("ssd ",En)!="ssd ") return 215;
        foreach (var word in new[]{"I've","I'm","it.","me,","at.","fps.","FHD","VRR","KBM","Gbps","...","\"It"})
            if (Convert(word+" ",En)!=null) return 216;
        foreach (int layout in new[]{Ru,Uk})
        {
            foreach (var word in new[]{"мы","ми","шт","ру","ин","ше","ш","Ш","это","її","не","я","ссд","шт.","язык","клуб","друг"})
                if (Convert(word+" ",layout)!=null) return 217;
            foreach (var (wrong,right) in new[]{("Руддщб","Hello,"),("Рш","Hi"),("Ьн","My"),
                ("РУДДЩЮ","HELLO."),("Ещ","To"),("Руддщ","Hello")})
                if (Convert(wrong+" ",layout)!=new Correction(right+" ",En)) return 218;
            if (Convert("ща ",layout)!=null || Convert("эпоха рун ",layout)!=null ||
                Convert("one ща ",layout)!=new Correction("of ",En) ||
                Convert("in еру ",layout)!=new Correction("the ",En)) return 221;
            if (SpaceEdit("Ш рфму ",layout,layout,true)!=new Edit(7,"I have ",En)) return 219;
        }
        if (Manual("Руддщ Цщкдв?",Ru)!=new Correction("Hello World?",En) ||
            Manual("Руддщ Ж 3.14",Ru)!=new Correction("Hello : 3.14",En) ||
            Manual("реезыЖ..учфьздующкп.ф",Ru)!=new Correction("https://example.org/a",En) ||
            Manual("Руддщб цщкдв!",Ru)!=new Correction("Hello, world!",En)) return 220;
        if (Manual("Рщц ьгср, ;250",Ru)!=new Correction("How much? $250",En) ||
            Manual("Руддщ, цщкдв.",Ru)!=new Correction("Hello, world.",En) ||
            Manual("Руддщ 3.14 12,75 21:30",Ru)!=new Correction("Hello 3.14 12,75 21:30",En) ||
            Manual("Руддщ https://example.org",Ru)!=new Correction("Hello https://example.org",En)) return 222;
        foreach (int layout in new[]{Ru,Uk})
            if(Convert("Рш! ",layout)!=new Correction("Hi! ",En) ||
               Convert("Ш’ь ",layout)!=new Correction("I’m ",En) ||
               Convert("Рун ",layout)!=new Correction("Hey ",En) ||
               Convert("это Рун ",layout)!=null || Convert("шт. ",layout)!=null) return 223;
        if (Manual("реезыЖ..учфьздующкп.ф,ч=1?и=2",Ru)!=new Correction("https://example.org/a?x=1&b=2",En) ||
            Manual("Руддщ, цщкдв?  Рщц фку нщг,",Ru)!=new Correction("Hello, world?  How are you?",En) ||
            Manual("Руддщ 3.14 https://example.org/?q=3&v=4",Ru)!=new Correction("Hello 3.14 https://example.org/?q=3&v=4",En))
            return 224;
        if (Type("однако привет",Ru)!="однако привет" || Type("ТОМУ так",Uk)!="ТОМУ так") return 100;
        if (Type("Кстати привет",Ru)!="Кстати, привет") return 101;
        if (Type("До речі привіт",Uk)!="До речі, привіт") return 103;
        if (Convert("ghbdtn ",En,Uk)?.Language!=Ru) return 30;
        if (Convert("vfvf ",En,Uk)?.Language!=Uk) return 31;
        if (Convert("vfvf ",En,Ru)?.Language!=Ru) return 32;
        if (Convert("ы ",Ru,hints:false)!=null || Convert("ы",Ru)!=null) return 43;
        if (Convert("nl ",En,Uk)?.Language!=Uk || Convert("hec ",En,Uk)?.Language!=Ru) return 60;
        if (Convert("gg ",En,Uk)?.Language!=Uk) return 80;
        if (Convert("d ",En,Uk)!=new Correction("в ",Uk)) return 81;
        if (Convert("b ",En,Uk)!=new Correction("и ",Uk)) return 82;
        if (!Program.IsMusicSearch("Chrome","input","style-scope ytmusic-search-box") ||
            Program.IsMusicSearch("Chrome","input","style-scope other-combo") ||
            Program.IsMusicSearch("Chrome","other","ytmusic-search-box") ||
            Exclusions.Matches(@"C:\Apps\YouTube Music.exe","Chrome_WidgetWin_1",true)) return 93;
        if (!Exclusions.Matches(@"C:\Tools\Code.exe","Chrome_WidgetWin_1") ||
            !Exclusions.Matches(@"D:\SteamLibrary\steamapps\common\Example\play.exe","Game") ||
            !Exclusions.Matches(@"C:\Tools\PyCharm64.exe","SunAwtFrame") ||
            !Exclusions.Matches(@"D:\Example\play.exe","UnityWndClass") ||
            !Exclusions.Matches(@"D:\Example\Example-Win64-Shipping.exe","Game") ||
            !Exclusions.Matches(@"D:\Anomaly\bin\AnomalyDX11AVX.exe","Game") ||
            !Exclusions.Matches(@"D:\G.A.M.M.A\ModOrganizer.exe","QtWindow") ||
            !Exclusions.Matches(@"C:\Java\bin\javaw.exe","GLFW30") ||
            !Exclusions.Matches(@"D:\Programs\Epic Games\DyingLight\DyingLightGame.exe","Game") ||
            !Exclusions.Matches(@"D:\Games\ELDEN RING\Game\eldenring.exe","Game") ||
            Exclusions.Matches(@"C:\Apps\opencode-desktop.exe","Chrome_WidgetWin_1") ||
            Exclusions.Matches(@"C:\Apps\opencode-desktop.exe","Chrome_WidgetWin_1",true) ||
            !Exclusions.Matches(@"C:\Apps\game.exe","Game",true) ||
            Exclusions.Matches(@"C:\Windows\Notepad.exe","Notepad") ||
            Exclusions.Matches(@"C:\Apps\Telegram.exe","QtWindow")) return 44;
        if (Manual("Ghbdtn? rfr ltkf",Ru)!=new Correction("Привет? как дела",Ru) ||
            Manual("Ghbdsn!  \r\nLzre.",En)!=new Correction("Привіт!  \r\nДякую",Uk) ||
            Manual("qzxq",En)!=new Correction("йячй",Uk) ||
            Manual("руддщ цщкдв ",Uk)!=new Correction("hello world ",En) ||
            Manual("  ",Ru)!=null || Manual(new string('x',4097),En)!=null) return 90;
        if (Search("агт ьщву",Ru)!=new Correction("fun mode",En) ||
            Search("агт ьщву ",Uk)!=new Correction("fun mode ",En) ||
            Search("Агт  Ьщву",Uk)!=new Correction("Fun  Mode",En) ||
            Search("fun ьщву",Ru)!=new Correction("fun mode",En) ||
            Search("агт ",Ru)!=new Correction("fun ",En) ||
            Search("fun mode",En)!=null) return 94;
        if (AfterSpace("@ yt ",En,Ru,true)!=new Correction("не ",Ru) ||
            AfterSpace("@ yt ",Uk,Uk,true)!=new Correction("не ",Uk) ||
            AfterSpace("@ yt работает ",Ru,Ru,true)!=new Correction("не работает ",Ru) ||
            AfterSpace("@ yt hf,jnftn ",En,Ru,true)!=new Correction("не работает ",Ru) ||
            AfterSpace(" ",En,Ru,true)!=null ||
            AfterSpace("yt@example.com ",En,Ru,true)!=null) return 95;
        if (AfterShiftTwo("user.name42\"")!=new Correction("@",En) ||
            AfterShiftTwo("текст \"")!=null || AfterShiftTwo("15\"")!=null) return 96;
        if (SpaceEdit("yt\nработает ",Ru,Ru,true)!=null ||
            SpaceEdit("yt\tработает ",Ru,Ru,true)!=null) return 210;
        if (SpaceEdit("фш-😀 ",Ru,Ru,true)!=null ||
            SpaceEdit("фш-е\u0301 ",Ru,Ru,true)!=null) return 211;
        if (Manual("ghbdtn user@example.org",En)!=new Correction("привет user@example.org",Ru) ||
            Manual("https://example.org",En)!=null ||
            Manual("ghbdtn Ⱥ 😀",En)!=new Correction("привет Ⱥ 😀",Ru) ||
            Manual("ghbdtn 3.14",En)!=new Correction("привет 3.14",Ru)) return 212;
        foreach (var word in new[]{"и","привет","і","hello","Кстати,","это кстати"})
        {
            var input=word;
            for (int n=0;n<100;n++)
            {
                input+=" ";
                var tail=input.Length>26 ? input[^26..] : input;
                if (SpaceEdit(tail,word=="і" ? Uk : word=="hello" ? En : Ru,Ru,true)!=null) return 108;
            }
        }
        if (SpaceEdit("Кстати ",Ru,Ru,true)!=new Edit(1,", ",Ru) ||
            SpaceEdit("Да! Например ",Ru,Ru,true)!=new Edit(1,", ",Ru) ||
            SpaceEdit("До речі ",Uk,Uk,true)!=new Edit(1,", ",Uk) ||
            SpaceEdit("тест покачто ",Ru,Ru,true)!=new Edit(4,"-что ",Ru) ||
            SpaceEdit("тест ghbdtn ",En,Ru,true)!=new Edit(7,"привет ",Ru)) return 109;
        foreach (var s in new[]{"и  ","привет и пока","это или то","если хочешь","хоть бы это",
            "всё равно это","между тем это","Кстати,  привет!  ","однако привет"})
            if (Type(s,Ru)!=s) return 110;
        if (Type("  Кстати  да.\r\nМежду прочим это  ",Ru)!=
            "  Кстати,  да.\r\nМежду прочим, это  ") return 111;
        foreach (var (input,lang,expected) in new[]{
            ("хотел но ",Ru,"хотел, но "), ("хотел но забыл ",Ru,"хотел, но забыл "),
            ("Кстати привет ",Ru,"Кстати, привет "), ("Я ушёл потому что ",Ru,"Я ушёл, потому что "),
            ("хотів але ",Uk,"хотів, але "), ("я пішов тому що ",Uk,"я пішов, тому що "),
            ("Да. Кстати  ",Ru,"Да. Кстати  "), ("Но я ",Ru,"Но я "),
            ("да и нет ",Ru,"да и нет "), ("так або ні ",Uk,"так або ні "),
            ("он а ",Ru,"он, а "), ("есть одно но ",Ru,"есть одно но "),
            ("не потому что ",Ru,"не потому что "),
            ("я пришёл но ",Ru,"я пришёл, но "), ("я ушёл потому что ",Ru,"я ушёл, потому что "),
            ("я пішов тому що ",Uk,"я пішов, тому що ")})
        {
            var edit=SpaceEdit(input,lang,lang,true);
            if ((edit==null ? input : input[..^edit.Remove]+edit.Text)!=expected) return 112;
            if (SpaceEdit(expected,lang,lang,true)!=null) return 113;
        }
        if (Type("Хотел но забыл. Кстати я дома.",Ru)!="Хотел, но забыл. Кстати, я дома.") return 114;
        return 0;
    }

    static int ManualTests()
    {
        foreach (var (english,cyrillic,language) in new[]{
            ("qzxqs","йячйі",Uk), ("ghbdtn","привет",Ru),
            ("Ghbdsn!  \r\nLzre.","Привіт!  \r\nДякую",Uk),
            ("Ghbdtn,  vbh!\r\n","Привет,  мир!\r\n",Ru),
            ("S]'", "Іїє",Uk), ("vs","мы",Ru), ("VS!","МЫ!",Ru),
            ("s","і",Uk), ("vfvf","мама",Uk), ("csy","сын",Ru),
            ("vs qzxqs","мы йячйы",Ru), ("ghbdsn qzxqs","привіт йячйі",Uk)})
        {
            var state=new Correction(english,En);
            for (int pass=0;pass<3;pass++)
            {
                foreach (var expected in new[]{new Correction(cyrillic,language),new Correction(english,En)})
                {
                    var next=Manual(state.Text,state.Language);
                    if (next!=expected) return 201;
                    state=next;
                }
            }
        }
        if (Manual("привіт",Uk)!=new Correction("ghbdsn",En) ||
            Manual("привет",Ru)!=new Correction("ghbdtn",En) ||
            Manual("мы",Uk)!=new Correction("vs",En) ||
            Manual("йячйы",Ru)!=new Correction("qzxqs",En) ||
            Manual("qzxqs",Ru)!=new Correction("йячйі",Uk) ||
            Manual("ыі",En)!=new Correction("ss",En) ||
            Manual("ghbdtn.",En)!=new Correction("привет.",Ru) ||
            Manual("example@example.com",En)!=null) return 203;
        var chord=new ManualShortcut();
        if (chord.Update(162,true,1)) return 204;
        for (int i=0;i<30;i++)
        {
            int shift=i%2==0 ? 160 : 161;
            if (chord.Update(shift,true,1) || chord.Update(shift,true,1) ||
                !chord.Update(shift,false,1) || chord.Update(shift,false,1)) return 205;
        }
        if (chord.Update(162,false,1)) return 206;
        if (!Program.TestManualQueue()) return 209;
        if (!Program.ModifiersAllowed(true,0,true,false,false,false) ||
            !Program.ModifiersAllowed(true,0,true,true,false,false) ||
            Program.ModifiersAllowed(false,0,true,false,false,false) ||
            Program.ModifiersAllowed(true,1,true,false,false,false) ||
            Program.ModifiersAllowed(true,0,true,false,true,false) ||
            Program.ModifiersAllowed(true,0,true,false,false,true)) return 208;
        chord.Update(163,true,1);
        chord.Update(81,false,1);
        chord.Update(161,true,1);
        if (!chord.Update(161,false,1) || chord.Update(163,false,1)) return 202;
        if (chord.Update(162,true,1) || chord.Update(160,true,1) ||
            chord.Update(162,false,1) || !chord.Update(160,false,1)) return 91;
        chord.Update(160,true,1);
        chord.Update(162,true,1);
        chord.Update(84,true,1);
        chord.Update(84,false,1);
        if (chord.Update(160,false,1) || chord.Update(162,false,1)) return 92;
        chord.Update(162,true,1);
        chord.Update(160,true,1);
        if (chord.Update(160,false,2) || chord.Update(162,false,2)) return 207;
        return 0;
    }
}
