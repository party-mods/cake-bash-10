using System.Collections.Generic;

// tabela gerada: texto em ingles -> ja, fr, it, de, es, ko, zh_cn, ru, zh_tw
public static class CB10Idiomas
{
    public static readonly string[] Codigos = { "ja", "fr", "it", "de", "es", "ko", "zh_cn", "ru", "zh_tw" };
    static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
    {
        { "Brigadeiro", new[] { "ブリガデイロ", "Brigadeiro", "Brigadeiro", "Brigadeiro", "Brigadeiro", "브리가데이로", "巧克力球", "Бригадейро", "巧克力球" } },
        { "Sprinkles", new[] { "カラフルブリガデイロ", "Vermicelles", "Codette", "Streusel", "Fideos de colores", "스프링클", "彩糖球", "Конфетти", "彩糖球" } },
        { "Coconut Kiss", new[] { "ココナッツ・キス", "Baiser coco", "Bacio al cocco", "Kokoskuss", "Beso de coco", "코코넛 키스", "椰子之吻", "Кокосовый поцелуй", "椰子之吻" } },
        { "Pink Brigadeiro", new[] { "ピンク・ブリガデイロ", "Brigadeiro rose", "Brigadeiro rosa", "Rosa Brigadeiro", "Brigadeiro rosa", "핑크 브리가데이로", "粉红球", "Розовый бригадейро", "粉紅球" } },
        { "Royal Brigadeiro", new[] { "ロイヤル・ブリガデイロ", "Brigadeiro royal", "Brigadeiro reale", "Königlicher Brigadeiro", "Brigadeiro real", "로열 브리가데이로", "皇家巧克力球", "Королевский бригадейро", "皇家巧克力球" } },
        { "Ladybug", new[] { "テントウムシ", "Coccinelle", "Coccinella", "Marienkäfer", "Mariquita", "무당벌레", "小瓢虫", "Божья коровка", "小瓢蟲" } },
        { "Batgadeiro", new[] { "コウモリデイロ", "Chauve-sourideiro", "Pipistrelleiro", "Fledermausdeiro", "Murciégadeiro", "박쥐가데이로", "蝙蝠球", "Мышгадейро", "蝙蝠球" } },
        { "Flan", new[] { "プリン", "Flan", "Budino", "Pudding", "Flan", "푸딩", "布丁", "Флан", "布丁" } },
        { "Chocolate", new[] { "チョコレート", "Chocolat", "Cioccolato", "Schokolade", "Chocolate", "초콜릿", "巧克力", "Шоколад", "巧克力" } },
        { "Coconut & Açaí", new[] { "ココナッツ&アサイー", "Coco et açaï", "Cocco e açaí", "Kokos & Açaí", "Coco y açaí", "코코넛 & 아사이", "椰子与莓果", "Кокос и асаи", "椰子與莓果" } },
        { "Strawberry", new[] { "イチゴ", "Fraise", "Fragola", "Erdbeere", "Fresa", "딸기", "草莓", "Клубника", "草莓" } },
        { "Sundae Flan", new[] { "サンデープリン", "Flan sundae", "Budino sundae", "Sonntagspudding", "Flan dominguero", "선데이 푸딩", "圣代布丁", "Воскресный флан", "聖代布丁" } },
        { "Meow Flan", new[] { "ネコプリン", "Flan miaou", "Budino miao", "Miau-Pudding", "Flan miau", "야옹 푸딩", "猫咪布丁", "Флан-мяу", "貓咪布丁" } },
        { "Frankenflan", new[] { "フランケンプリン", "Frankenflan", "Frankenbudino", "Frankenpudding", "Frankenflan", "프랑켄푸딩", "科学怪丁", "Франкенфлан", "科學怪丁" } },
        { "Swiss Roll", new[] { "ロールケーキ", "Gâteau roulé", "Rotolo dolce", "Biskuitrolle", "Brazo de gitano", "롤케이크", "蛋糕卷", "Рулет", "蛋糕捲" } },
        { "Matcha", new[] { "抹茶", "Matcha", "Matcha", "Matcha", "Matcha", "말차", "抹茶", "Матча", "抹茶" } },
        { "Red Velvet", new[] { "レッドベルベット", "Red velvet", "Red velvet", "Red Velvet", "Red velvet", "레드벨벳", "红丝绒", "Красный бархат", "紅絲絨" } },
        { "Yule Roll", new[] { "クリスマスロール", "Bûche de Noël", "Tronchetto di Natale", "Weihnachtsrolle", "Tronco de Navidad", "크리스마스 롤", "圣诞卷", "Рождественский рулет", "聖誕捲" } },
        { "Snail Roll", new[] { "カタツムリロール", "Roulé escargot", "Rotolo chiocciola", "Schneckenrolle", "Brazo caracol", "달팽이 롤", "蜗牛卷", "Рулет-улитка", "蝸牛捲" } },
        { "Pumpkin Roll", new[] { "パンプキンロール", "Roulé citrouille", "Rotolo zucca", "Kürbisrolle", "Brazo calabaza", "호박 롤", "南瓜卷", "Тыквенный рулет", "南瓜捲" } },
        { "Paint It All", new[] { "ぜんぶぬっちゃえ！", "Peins tout", "Dipingi Tutto", "Alles bunt", "Píntalo todo", "몽땅 칠하기", "全部涂满", "Закрась всё", "全部塗滿" } },
        { "Paint more floor than everyone else!", new[] { "だれよりもたくさん床をぬろう！", "Peins plus de sol que les autres !", "Dipingi più pavimento degli altri!", "Male mehr Boden an als alle anderen!", "¡Pinta más suelo que los demás!", "누구보다 바닥을 많이 칠하세요!", "比谁涂的地板最多！", "Закрась больше пола, чем другие!", "比誰塗的地板最多！" } },
        { "Paint it all!", new[] { "ぬりまくれ！", "Peins tout !", "Dipingi tutto!", "Male alles an!", "¡Píntalo todo!", "몽땅 칠하세요!", "全部涂满！", "Крась всё!", "全部塗滿！" } },
        { "Hot Potato", new[] { "アツアツ・パニック", "Patate chaude", "Patata Bollente", "Heiße Kartoffel", "Patata caliente", "뜨거운 감자", "烫手山芋", "Горячая картошка", "燙手山芋" } },
        { "Pass on the sticky coals before you burn!", new[] { "こげる前に、くっつく炭をわたそう！", "Refile le charbon collant avant de brûler !", "Passa i carboni appiccicosi prima di bruciarti!", "Gib die klebrige Kohle weiter, bevor du verbrennst!", "¡Pasa el carbón pegajoso antes de quemarte!", "타기 전에 끈적한 숯을 넘기세요!", "在烤焦之前把粘人的炭传出去！", "Передай липкий уголёк, пока не сгорел!", "在烤焦之前把黏人的炭傳出去！" } },
        { "Don't burn!", new[] { "こげるな！", "Ne brûle pas !", "Non bruciarti!", "Nicht verbrennen!", "¡No te quemes!", "타지 마세요!", "别烤焦！", "Не сгори!", "別烤焦！" } },
        { "Wasp Queen", new[] { "女王バチ", "Reine des guêpes", "Regina delle Vespe", "Wespenkönigin", "Reina avispa", "여왕 말벌", "黄蜂女王", "Королева ос", "黃蜂女王" } },
        { "Bash the wasps and take down the queen!", new[] { "ハチをたたいて、女王をたおそう！", "Frappe les guêpes et abats la reine !", "Colpisci le vespe e abbatti la regina!", "Klatsche die Wespen und besiege die Königin!", "¡Dale a las avispas y derrota a la reina!", "말벌을 때려잡고 여왕을 쓰러뜨리세요!", "击掉黄蜂，打败女王！", "Бей ос и одолей королеву!", "擊倒黃蜂，打敗女王！" } },
        { "Bash!", new[] { "たたけ！", "Frappe !", "Colpisci!", "Klatschen!", "¡Dales!", "때리세요!", "开打！", "Бей!", "開打！" } },
        { "Pigeon Boss", new[] { "ハトのボス", "Pigeon en chef", "Piccione Boss", "Taubenboss", "Jefe Paloma", "비둘기 대장", "鸽子大王", "Босс-голубь", "鴿子大王" } },
        { "Team up to beat the Pigeon Boss!", new[] { "力を合わせてハトのボスをたおそう！", "Unissez-vous contre le Pigeon en chef !", "Unitevi per battere il Piccione Boss!", "Besiegt gemeinsam den Taubenboss!", "¡Uníos para derrotar al Jefe Paloma!", "힘을 합쳐 비둘기 대장을 쓰러뜨리세요!", "齐心协力打败鸽子大王！", "Вместе одолейте Босса-голубя!", "合力打敗鴿子大王！" } },
        { "Team up!", new[] { "力を合わせろ！", "Unissez-vous !", "Unitevi!", "Zusammen!", "¡Uníos!", "힘을 합치세요!", "一起上！", "Все вместе!", "一起上！" } },
        { "Chef Chase", new[] { "シェフから逃げろ！", "Fuis le chef", "Fuga dallo Chef", "Kochjagd", "Huye del chef", "요리사 탈출", "厨师来了", "Побег от повара", "廚師來了" } },
        { "Run away from the hungry chef!", new[] { "はらぺこシェフから逃げよう！", "Échappe au chef affamé !", "Scappa dallo chef affamato!", "Lauf vor dem hungrigen Koch weg!", "¡Escapa del chef hambriento!", "배고픈 요리사에게서 도망치세요!", "快逃离饥饿的厨师！", "Убегай от голодного повара!", "快逃離飢餓的廚師！" } },
        { "Run!", new[] { "走れ！", "Cours !", "Corri!", "Lauf!", "¡Corre!", "뛰세요!", "快跑！", "Беги!", "快跑！" } },
        { "Kitchen Beat", new[] { "リズムキッチン", "Cuisine en rythme", "Cucina a Ritmo", "Küchenbeat", "Cocina con ritmo", "주방 리듬", "厨房节拍", "Кухня в ритме", "廚房節拍" } },
        { "Chop the food to the beat!", new[] { "リズムに合わせて食べ物を切ろう！", "Coupe la nourriture en rythme !", "Taglia il cibo a ritmo!", "Schneide das Essen im Takt!", "¡Corta la comida al ritmo!", "박자에 맞춰 음식을 자르세요!", "跟着节拍切食物！", "Руби еду в ритм!", "跟著節拍切食物！" } },
        { "Chop!", new[] { "切れ！", "Coupe !", "Taglia!", "Schneiden!", "¡Corta!", "자르세요!", "开切！", "Руби!", "開切！" } },
        { "Paint more floor than everyone else before time runs out!", new[] { "時間内に、だれよりもたくさん床をぬろう！", "Peins plus de sol que les autres avant la fin !", "Dipingi più pavimento degli altri prima che scada il tempo!", "Male mehr Boden an als alle anderen, bevor die Zeit abläuft!", "¡Pinta más suelo que nadie antes de que acabe el tiempo!", "시간이 끝나기 전에 바닥을 가장 많이 칠하세요!", "在时间结束前，比谁涂的地板最多！", "Закрась больше пола, чем другие, пока не вышло время!", "在時間結束前，比誰塗的地板最多！" } },
        { "Hold {#Attack#} to fill up, release to shoot", new[] { "{#Attack#} 長押しでためて、放して発射", "Maintiens {#Attack#} pour remplir, relâche pour tirer", "Tieni premuto {#Attack#} per riempire, rilascia per sparare", "Halte {#Attack#} zum Füllen, lass los zum Schießen", "Mantén {#Attack#} para llenar y suelta para disparar", "{#Attack#}을(를) 길게 눌러 채우고, 떼서 쏘세요", "按住{#Attack#}装满，松开发射", "Удерживай {#Attack#}, чтобы наполнить, отпусти для выстрела", "長按 {#Attack#} 裝滿，放開發射" } },
        { "Get rid of the coal! Last one not toasted wins.", new[] { "炭を手放せ！ 最後までこげなかった人の勝ち。", "Débarrasse-toi du charbon ! Le dernier non grillé gagne.", "Liberati del carbone! Vince l'ultimo non tostato.", "Werde die Kohle los! Wer zuletzt nicht geröstet ist, gewinnt.", "¡Líbrate del carbón! Gana el último sin tostarse.", "숯을 떼어내세요! 끝까지 타지 않으면 승리합니다.", "甩掉炭火！最后没烤焦的获胜。", "Избавься от уголька! Победит последний несгоревший.", "甩掉炭火！最後沒烤焦的人獲勝。" } },
        { "Hold {#Attack#} and release to throw", new[] { "{#Attack#} を長押しして、放して投げよう", "Maintiens {#Attack#} et relâche pour lancer", "Tieni premuto {#Attack#} e rilascia per lanciare", "Halte {#Attack#} und lass los, um zu werfen", "Mantén {#Attack#} y suelta para lanzar", "{#Attack#}을(를) 길게 눌렀다 떼서 던지세요", "按住{#Attack#}再松开即可扔出", "Удерживай {#Attack#} и отпусти, чтобы бросить", "長按 {#Attack#} 再放開即可丟出" } },
        { "Bash the wasps! The queen takes 3 hits and is worth more.", new[] { "ハチをたたけ！ 女王は3回でたおせて、高得点だ。", "Frappe les guêpes ! La reine encaisse 3 coups et rapporte plus.", "Colpisci le vespe! La regina resiste a 3 colpi e vale di più.", "Klatsche die Wespen! Die Königin hält 3 Treffer aus und zählt mehr.", "¡Dale a las avispas! La reina aguanta 3 golpes y vale más.", "말벌을 때려잡으세요! 여왕은 3번 맞아야 하고 점수가 더 높습니다.", "击掉黄蜂！女王要打3下，得分更高。", "Бей ос! Королева выдержит 3 удара и даёт больше очков.", "擊倒黃蜂！女王要打 3 下，得分更高。" } },
        { "Everyone together against the Pigeon Boss!", new[] { "みんなでハトのボスに立ち向かおう！", "Tous ensemble contre le Pigeon en chef !", "Tutti insieme contro il Piccione Boss!", "Alle zusammen gegen den Taubenboss!", "¡Todos juntos contra el Jefe Paloma!", "모두 함께 비둘기 대장에게 맞서세요!", "大家一起对抗鸽子大王！", "Все вместе против Босса-голубя!", "大家一起對抗鴿子大王！" } },
        { "{#Interact#} grab and throw      {#Attack#} hit", new[] { "{#Interact#} 持つ・投げる      {#Attack#} たたく", "{#Interact#} prendre et lancer      {#Attack#} frapper", "{#Interact#} prendi e lancia      {#Attack#} colpisci", "{#Interact#} greifen und werfen      {#Attack#} schlagen", "{#Interact#} coger y lanzar      {#Attack#} golpear", "{#Interact#} 들고 던지기      {#Attack#} 때리기", "{#Interact#} 拿起和扔出      {#Attack#} 攻击", "{#Interact#} взять и бросить      {#Attack#} ударить", "{#Interact#} 拿起和丟出      {#Attack#} 攻擊" } },
        { "Stay away from the chef's mouth! Last cake standing wins.", new[] { "シェフの口に近づくな！ 最後に残ったお菓子の勝ち。", "Loin de la bouche du chef ! Le dernier gâteau gagne.", "Stai lontano dalla bocca dello chef! Vince l'ultimo dolce.", "Weg vom Mund des Kochs! Das letzte Kuchenstück gewinnt.", "¡Aléjate de la boca del chef! Gana la última tarta.", "요리사의 입을 피하세요! 마지막까지 남은 케이크가 승리합니다.", "远离厨师的嘴！最后剩下的蛋糕获胜。", "Подальше от рта повара! Победит последний тортик.", "遠離廚師的嘴！最後剩下的糕點獲勝。" } },
        { "Keep running away from him!", new[] { "止まらずに逃げ続けよう！", "Continue de courir !", "Continua a scappare!", "Lauf immer weiter!", "¡No dejes de correr!", "멈추지 말고 도망치세요!", "不停地跑，离他远点！", "Беги от него без остановки!", "不停地跑，離他遠點！" } },
        { "Chop the food to the beat of the music!", new[] { "音楽に合わせて食べ物を切ろう！", "Coupe la nourriture au rythme de la musique !", "Taglia il cibo a ritmo di musica!", "Schneide das Essen im Takt der Musik!", "¡Corta la comida al ritmo de la música!", "음악 박자에 맞춰 음식을 자르세요!", "跟着音乐的节拍切食物！", "Руби еду в ритм музыки!", "跟著音樂的節拍切食物！" } },
        { "Press {#Attack#} to chop", new[] { "{#Attack#} で切る", "Appuie sur {#Attack#} pour couper", "Premi {#Attack#} per tagliare", "Drücke {#Attack#} zum Schneiden", "Pulsa {#Attack#} para cortar", "{#Attack#}을(를) 눌러 자르세요", "按{#Attack#}切", "Нажми {#Attack#}, чтобы рубить", "按 {#Attack#} 切" } },
        { "All together!", new[] { "みんなで！", "Tous ensemble !", "Tutti insieme!", "Alle zusammen!", "¡Todos juntos!", "다 함께!", "大家一起！", "Все вместе!", "大家一起！" } },
        { "Extra round: Boss!", new[] { "追加ラウンド：ボス！", "Manche bonus : boss !", "Turno extra: boss!", "Extrarunde: Boss!", "Ronda extra: ¡jefe!", "추가 라운드: 대장!", "加赛：大王！", "Доп. раунд: босс!", "加賽：大王！" } },
        { "{0}-way tie!", new[] { "{0}人で引き分け！", "Égalité à {0} !", "Pareggio a {0}!", "{0} Sieger, Gleichstand!", "¡Empate a {0}!", "{0}명 무승부!", "{0}人平局！", "Ничья: {0}!", "{0} 人平手！" } },
        { "Team Strawberry wins!", new[] { "イチゴチームの勝ち！", "L'équipe Fraise gagne !", "Vince la squadra Fragola!", "Team Erdbeere gewinnt!", "¡Gana el equipo Fresa!", "딸기 팀이 승리합니다!", "草莓队获胜！", "Победа команды «Клубника»!", "草莓隊獲勝！" } },
        { "Team Blueberry wins!", new[] { "ブルーベリーチームの勝ち！", "L'équipe Myrtille gagne !", "Vince la squadra Mirtillo!", "Team Blaubeere gewinnt!", "¡Gana el equipo Arándano!", "블루베리 팀이 승리합니다!", "蓝莓队获胜！", "Победа команды «Черника»!", "藍莓隊獲勝！" } },
        { "Teams: ON", new[] { "チーム戦：オン", "Équipes : OUI", "Squadre: SÌ", "Teams: AN", "Equipos: SÍ", "팀전: 켜기", "组队：开", "Команды: ВКЛ", "組隊：開" } },
        { "Teams: off", new[] { "チーム戦：オフ", "Équipes : non", "Squadre: no", "Teams: aus", "Equipos: no", "팀전: 끄기", "组队：关", "Команды: выкл", "組隊：關" } },
        { "Your team wins!", new[] { "チームの勝利！", "Votre équipe gagne !", "Avete vinto!", "Euer Team gewinnt!", "¡Vuestro equipo gana!", "여러분의 팀이 승리합니다!", "你们赢了！", "Ваша команда победила!", "你們贏了！" } },
        { "The pigeon wins this time...", new[] { "今回はハトの勝ち…", "Le pigeon gagne cette fois...", "Stavolta vince il piccione...", "Diesmal gewinnt die Taube ...", "Esta vez gana la paloma...", "이번에는 비둘기의 승리예요...", "这次鸽子赢了...", "На этот раз победил голубь...", "這次鴿子贏了……" } },
        { "Look alive, it's player number five!", new[] { "元気いっぱい、プレイヤー5！", "Prêt à vaincre, numéro cinq !", "Con grande grinta, ecco il giocatore cinque!", "Kommt auf flinken Strümpfen - Spieler 5!", "Pega unos brincos, ¡es el jugador cinco!", "오늘도 신나는, 플레이어 5예요!", "活力满满，当属五号！", "Пятый игрок — румяный бочок!", "是活力滿滿的五號糕點！" } },
        { "Full of tricks, it's player number six!", new[] { "ワザがいっぱい、プレイヤー6！", "Plein de malices, numéro six !", "Pronto anche lui, il giocatore sei!", "Voller Tricks - Spieler 6!", "No lo pilléis, ¡es el jugador seis!", "재주가 넘치는, 플레이어 6이에요!", "花样百出，当属六号！", "Шестой игрок — хитрый прыжок!", "是花樣百出的六號糕點！" } },
        { "Sent from heaven, it's player number seven!", new[] { "天からのおくりもの、プレイヤー7！", "Il est chouette, numéro sept !", "Dolce come le fette, ecco il giocatore sette!", "Vom Himmel geblieben - Spieler 7!", "Siempre se mete, ¡es el jugador siete!", "하늘이 보낸, 플레이어 7이에요!", "从天而降，当属七号！", "Седьмой игрок — небесный цветок!", "是從天而降的七號糕點！" } },
        { "Fashionably late, it's player number eight!", new[] { "おくれて登場、プレイヤー8！", "Toujours en fuite, numéro huit !", "Arriva di botto, il giocatore otto!", "Kommt spät in der Nacht - Spieler 8!", "Llega tarde pero pocho, ¡es el jugador ocho!", "멋지게 늦은, 플레이어 8이에요!", "姗姗来迟，当属八号！", "Восьмой игрок — опоздал на часок!", "是姍姍來遲的八號糕點！" } },
        { "Looking so fine, it's player number nine!", new[] { "今日もかっこいい、プレイヤー9！", "Tout beau, tout neuf, numéro neuf !", "Fresco e nuovo, ecco il giocatore nove!", "Kann sich gut freu'n - Spieler 9!", "Mirad cómo se mueve, ¡es el jugador nueve!", "오늘도 멋진, 플레이어 9예요!", "光彩照人，当属九号！", "Девятый игрок — нарядный пирог!", "是光彩照人的九號糕點！" } },
        { "Let's hear it again for player number ten!", new[] { "もう一度はくしゅを、プレイヤー10！", "Voilà mon complice, numéro dix !", "Un dolce coi fiocchi e i ceci, il giocatore dieci!", "Zuletzt noch zu seh'n - Spieler 10!", "Ya lo veis otra vez, ¡es el jugador diez!", "마지막 주인공, 플레이어 10이에요!", "十全十美，当属十号！", "Десятый игрок — последний кусок!", "是十全十美的十號糕點！" } },
    };
    // sem traducao, fica em ingles
    public static string Em(string cod, string en)
    {
        int i = System.Array.IndexOf(Codigos, cod); string[] v;
        return i >= 0 && T.TryGetValue(en, out v) ? v[i] : en;
    }
}
