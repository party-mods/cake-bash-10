using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Rewired;
using Rewired.Data;

public static class CB10
{
    public static int Max = 10;
    static bool xinput = false, pronto = false, iconesDesligados = false;
    static int linhas = 0;
    static string pasta;

    // ---------- registro e configuracao ----------
    static void Preparar()
    {
        if (pronto) return;
        pronto = true;
        try
        {
            pasta = Application.dataPath + "/../";
            try { using (var w = new StreamWriter(pasta + "CakeBash10_registro.txt", false)) w.WriteLine("Cake Bash 10 - versao 100 (1.0)"); } catch (Exception) { }
            string cfg = pasta + "CakeBash10.txt";
            if (File.Exists(cfg))
                using (var r = new StreamReader(cfg))
                {
                    string l;
                    while ((l = r.ReadLine()) != null)
                    {
                        l = l.Trim();
                        int p = l.IndexOf('=');
                        if (l.StartsWith("#") || p < 0) continue;
                        string k = l.Substring(0, p).Trim(), v = l.Substring(p + 1).Trim();
                        Traduzir(ref k, ref v);
                        opcoes[k] = v;
                        int n;
                        if (k == "jogadores" && int.TryParse(v, out n)) Max = Mathf.Clamp(n, 4, 10);
                        if (k == "xinput") xinput = v == "1";
                        if (k == "equipes") CB10Times.modo = v == "nunca" ? 0 : v == "sempre" ? 2 : 1;
                    }
                }
            Application.logMessageReceivedThreaded += Receber;
            Log("jogadores=" + Max + " xinput=" + xinput);
        }
        catch (Exception e) { Erro("Preparar", e); }
    }
    static readonly Dictionary<string, string> opcoes = new Dictionary<string, string>();
    // o idioma do jogo, ou o escolhido no arquivo de opcoes
    static readonly string[] codigos = { "en", "ja", "fr", "it", "de", "es", "pt", "ko", "zh_cn", "ru", "zh_tw" };
    public static string Cod
    {
        get
        {
            string f = Opcao("idioma", "auto").Replace('-', '_').ToLower(); if (Array.IndexOf(codigos, f) >= 0) return f;
            try { int k = Singleton<GameSystemsManager>.Exists ? (int)Singleton<GameSystemsManager>.Instance.GetGameLanguage() : 6; return k >= 0 && k < codigos.Length ? codigos[k] : "en"; } catch (Exception) { return "en"; }
        }
    }
    public static bool Portugues { get { return Cod == "pt"; } }
    static string Em(string cod, string pt, string en) { return cod == "pt" ? pt : cod == "en" ? en : CB10Idiomas.Em(cod, en); }
    public static string L(string pt, string en) { return Em(Cod, pt, en); }
    // o arquivo de opcoes aceita os nomes em ingles tambem
    static readonly string[] chaves = { "language", "idioma", "players", "jogadores", "teams", "equipes", "unlock_all", "liberar", "more_space", "espaco", "map_size", "mapa", "beat_delay", "ritmo_atraso", "beat_image", "ritmo_imagem", "pigeon_boss", "chefao", "paint_items", "pinta_itens", "original_wasps", "vespas_original", "paint_walking", "pinta_andando" };
    static readonly string[] valores = { "yes", "sim", "no", "nao", "never", "nunca", "always", "sempre", "tournament", "torneio" };
    static void Traduzir(ref string k, ref string v)
    {
        for (int i = 0; i < chaves.Length; i += 2) if (k == chaves[i]) k = chaves[i + 1];
        for (int i = 0; i < valores.Length; i += 2) if (v == valores[i]) v = valores[i + 1];
    }
    public static string Opcao(string k, string padrao) { string v; return opcoes.TryGetValue(k, out v) ? v : padrao; }
    static void Receber(string m, string pilha, LogType t)
    {
        if (t == LogType.Exception || t == LogType.Error || t == LogType.Assert) Log("[" + t + "] " + m + "\n" + pilha);
    }
    static void Log(string s)
    {
        if (linhas > 600) return;
        linhas++;
        try { using (var w = new StreamWriter(pasta + "CakeBash10_registro.txt", true)) w.WriteLine(s); } catch (Exception) { }
    }
    static void Erro(string onde, Exception e) { Log("[MOD] falha em " + onde + ": " + e); }

    // ---------- controles ----------
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    public static void Controles(InputManager_Base im)
    {
        Preparar();
        try
        {
            UserData ud = im.userData;
            if (ud == null) { Log("sem userData"); return; }
            var lista = (List<Player_Editor>)typeof(UserData).GetField("players", BF).GetValue(ud);
            int normais = lista.Count - 1; // o primeiro e o jogador de sistema
            if (normais >= Max) return;
            ud.ConfigVars.useXInput = xinput;
            Type tp = typeof(Player_Editor);
            FieldInfo id = tp.GetField("_id", BF);
            int maior = 0;
            foreach (var p in lista) { int v = (int)id.GetValue(p); if (v < 9999 && v > maior) maior = v; }
            Player_Editor modelo = lista[lista.Count - 1];
            while (normais < Max)
            {
                normais++;
                var novo = new Player_Editor();
                foreach (FieldInfo f in tp.GetFields(BF)) if (!f.IsStatic && !f.IsLiteral) f.SetValue(novo, f.GetValue(modelo));
                id.SetValue(novo, ++maior);
                tp.GetField("_name", BF).SetValue(novo, "Player" + normais);
                tp.GetField("_descriptiveName", BF).SetValue(novo, "Player " + normais);
                lista.Add(novo);
            }
            Log("controles: " + (lista.Count - 1) + " jogadores");
        }
        catch (Exception e) { Erro("Controles", e); }
    }

    // ---------- cores ----------
    static readonly Color[] extras = { new Color(0.698f, 0.463f, 0.961f), new Color(1.000f, 0.580f, 0.251f), new Color(0.251f, 0.792f, 0.863f), new Color(1.000f, 0.518f, 0.808f), new Color(0.361f, 0.400f, 0.573f), new Color(0.667f, 0.439f, 0.290f) };
    public static void Cores(TastyCharacterSystem cs)
    {
        Preparar();
        try
        {
            if (cs.m_PlayersColor == null || cs.m_PlayersColor.Length != 4) return;
            var c = new Color[10];
            for (int i = 0; i < 10; i++) c[i] = i < 4 ? cs.m_PlayersColor[i] : extras[i - 4];
            cs.m_PlayersColor = c;
            Log("controles ligados: " + ReInput.controllers.joystickCount + "; jogadores no Rewired: " + ReInput.players.playerCount);
            foreach (var j in ReInput.controllers.Joysticks) Log("  controle " + j.id + ": " + j.name);
        }
        catch (Exception e) { Erro("Cores", e); }
    }

    // ---------- doces novos ----------
    static bool docesProntos = false;
    static readonly string[] doces = { "Brigadeiro", "Pudim", "Rocambole" };
    static readonly string[][] skins = {
        new[] { "Tradicional|Brigadeiro|Brigadeiro", "Festa|Granulado|Sprinkles", "Beijinho|Beijinho|Coconut Kiss", "BichoDePe|Bicho-de-pé|Pink Brigadeiro", "Realeza|Brigadeiro Real|Royal Brigadeiro", "Joaninha|Joaninha|Ladybug", "Morcego|Morcegueiro|Batgadeiro" },
        new[] { "Leite|Pudim|Flan", "Chocolate|Chocolate|Chocolate", "Coco|Coco e Açaí|Coconut & Açaí", "Morango|Morango|Strawberry", "Domingo|Pudim de Domingo|Sundae Flan", "Gatinho|Pudim Miau|Meow Flan", "Frank|Frankpudim|Frankenflan" },
        new[] { "Goiabada|Rocambole|Swiss Roll", "Chocolate|Chocolate|Chocolate", "Matcha|Matcha|Matcha", "RedVelvet|Red Velvet|Red Velvet", "Natal|Rocanatal|Yule Roll", "Caracol|Caracambole|Snail Roll", "Abobora|Rocabóbora|Pumpkin Roll" } };
    static int Texto(LocalisationDatabase db, ref int id, string pt, string t)
    {
        id++;
        string f = Opcao("idioma", "auto"); Func<string, string> q = c => Em(f == "auto" ? c : Cod, pt, t);
        db.m_ElementList.Add(new LocalisationText { UniqueID = id, Name = "CB10_" + id, EnglishText = q("en"), JapaneseText = q("ja"), FrenchText = q("fr"), ItalianText = q("it"), GermanText = q("de"), SpanishText = q("es"), PortugueseText = q("pt"), KoreanText = q("ko"), SimplifiedChineseText = q("zh_cn"), RussianText = q("ru"), TraditionalChineseText = q("zh_tw") });
        return id;
    }
    static Sprite Icone(AssetBundle b, string n)
    {
        var s = b.LoadAsset("icone_" + n.ToLower() + ".png", typeof(Sprite)) as Sprite;
        if (s == null) Log("icone ausente: " + n);
        return s;
    }
    // antes de ser escolhido o doce e so um doce: sem rosto, bracos e pernas. Ele ganha vida quando o jogador confirma
    static GameObject Parado(AssetBundle b, CakeModel cm, string id)
    {
        try
        {
            var go = b.LoadAsset("assets/data/prefabs/environment/cs_characterselect_prefabs/cakeselectionprefabs/cs_muffin.prefab", typeof(GameObject)) as GameObject;
            var mf = go == null ? null : go.GetComponentInChildren<MeshFilter>(true);
            if (mf == null) { Log("doces: modelo parado ausente em " + id); return null; }
            var o = cm.m_SkinnedMeshRenderer.sharedMesh; var mats = cm.m_SkinnedMeshRenderer.sharedMaterials;
            var v = o.vertices; var n = o.normals; var u = o.uv; var tg = o.tangents;
            var de = new int[v.Length]; var T = new List<int>(); var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var G = new List<Vector4>();
            float baixo = 99;
            for (int k = 0; k < o.subMeshCount; k++)
            {
                if (k >= mats.Length || mats[k] != cm.m_MainMaterialReference) continue;
                foreach (int i in o.GetTriangles(k))
                {
                    if (de[i] == 0) { V.Add(v[i]); N.Add(n[i]); U.Add(u[i]); if (tg.Length == v.Length) G.Add(tg[i]); de[i] = V.Count; baixo = Mathf.Min(baixo, v[i].y); }
                    T.Add(de[i] - 1);
                }
            }
            if (V.Count == 0) { Log("doces: corpo vazio em " + id); return null; }
            for (int i = 0; i < V.Count; i++) V[i] = V[i] - new Vector3(0, baixo, 0);      // sem as pernas, apoia no prato
            var m = new Mesh();
            m.vertices = V.ToArray(); m.normals = N.ToArray(); m.uv = U.ToArray(); if (G.Count == V.Count) m.tangents = G.ToArray(); m.triangles = T.ToArray();
            m.RecalculateBounds();
            UnityEngine.Object.DontDestroyOnLoad(m);
            mf.sharedMesh = m;
            var r = mf.GetComponent<MeshRenderer>(); if (r != null) r.sharedMaterial = cm.m_MainMaterialReference;
            return go;
        }
        catch (Exception e) { Erro("Parado " + id, e); return null; }
    }
    public static void Doces()
    {
        if (docesProntos) return;
        try
        {
            var db = GameSystemSingleton<CakeCharacterDatabase>.Instance;
            var tx = GameSystemSingleton<LocalisationDatabase>.Instance;
            if (db == null || tx == null || db.m_ElementList.Count == 0) { Log("doces: cadastro ainda nao carregado"); return; }
            docesProntos = true; CB10Fonte.Por();
            foreach (var x in tx.m_ElementList)
            {
                string s = x.PortugueseText;
                if (string.IsNullOrEmpty(s)) continue;
                if (x.UniqueID == 41) x.PortugueseText = "Escolha seu doce";
                else if (x.UniqueID == 582 || x.UniqueID == 589) x.PortugueseText = s.Replace("Escolha um bolo", "Escolha seu doce");
                else if (x.UniqueID == 199 || x.UniqueID == 186 || x.UniqueID == 232 || x.UniqueID == 595 || x.UniqueID == 596 || x.UniqueID == 23 || x.UniqueID == 217) x.PortugueseText = s.Replace("BOLO", "DOCE").Replace("bolo", "doce");
            }
            string dir = Application.streamingAssetsPath + "/CakeBash10/";
            if (!File.Exists(dir + "icones")) { Log("doces: pasta nao encontrada"); return; }
            var ic = AssetBundle.LoadFromFile(dir + "icones");
            if (ic == null) { Log("doces: icones nao abriram"); return; }
            int uid = 0, tid = 900000;
            foreach (var e in db.m_ElementList) if (e.UniqueID > uid) uid = e.UniqueID;
            for (int d = 0; d < doces.Length; d++)
            {
                var bas = AssetBundle.LoadFromFile(dir + doces[d].ToLower() + "_base");
                if (bas == null) { Log("doces: base nao abriu " + doces[d]); continue; }
                Sprite trava = Icone(ic, doces[d] + "Travado");
                var info = new CakeCharacterInfo { Name = doces[d], Enabled = true, SkinLockedIcon = trava, Skins = new List<CakeCharacterInfo.SkinInfo>() };
                for (int k = 0; k < skins[d].Length; k++)
                {
                    var pt = skins[d][k].Split('|');
                    string id = doces[d] + pt[0];
                    // as versoes especiais tem modelo proprio
                    if (File.Exists(dir + id.ToLower() + "_base") && AssetBundle.LoadFromFile(dir + id.ToLower() + "_base") == null) { Log("doces: modelo nao abriu " + id); continue; }
                    var b = AssetBundle.LoadFromFile(dir + id.ToLower());
                    var pre = b == null ? null : b.LoadAsset("assets/data/prefabs/player_muffin.prefab", typeof(GameObject)) as GameObject;
                    if (pre == null) { Log("doces: boneco nao abriu " + id); continue; }
                    var cm = pre.GetComponent<CakeModel>();
                    if (cm == null) cm = pre.GetComponentInChildren<CakeModel>(true);
                    if (cm == null || cm.m_SkinnedMeshRenderer == null || cm.m_SkinnedMeshRenderer.sharedMesh == null || cm.m_MainMaterialReference == null) { Log("doces: boneco incompleto " + id); continue; }
                    foreach (var mt in cm.m_SkinnedMeshRenderer.sharedMaterials) if (mt == null) Log("doces: material ausente em " + id);
                    int t = Texto(tx, ref tid, pt[1], pt[2]);
                    var sk = new CakeCharacterInfo.SkinInfo { Enabled = true, DisplayName = t, Description = t, LockedDescription = t, CakeCharacterPrefab = pre, CakeIcon = Icone(ic, id), LockedCakeIcon = trava, Default = info.Skins.Count == 0, DisplayInCollection = false, StartsUnlocked = true, AchievementToUnlock = -1 };
                    sk.Unlock();
                    info.Skins.Add(sk);
                    if (info.Skins.Count == 1) { info.CakeSelectionPrefab = Parado(b, cm, id) ?? pre; info.CakeDefaultIcon = sk.CakeIcon; }
                }
                if (info.Skins.Count == 0) continue;
                info.UniqueID = ++uid;
                db.m_ElementList.Add(info);
                Log("doce novo: " + info.Name + " (id " + uid + ") com " + info.Skins.Count + " skins");
            }
            Modos(tx, ref tid, ic);
            tx.RefreshFastAccessDictionary();
            db.RefreshFastAccessDictionary();
        }
        catch (Exception e) { Erro("Doces", e); }
    }

    // o efeito de brilho do lider que o jogo poe nos modos principais
    public static WinnerParticleEffectSpawner Brilho()
    {
        foreach (var e in GameSystemSingleton<GameModeDatabase>.Instance.m_ElementList) if (e.UniqueID == idPinta && e.PlayerPrefab != null) return e.PlayerPrefab.GetComponent<WinnerParticleEffectSpawner>();
        return null;
    }
    // o doce das vespas e da centopeia vem do jogo sem som de pancada: recebe os mesmos dos modos principais
    static bool avisouSom;
    public static void ComSom(CharacterHittable h)
    {
        try
        {
            if (h == null || h.m_OnSmallHitSoundEvent != null && h.m_OnSmallHitSoundEvent.IsValid()) return;
            foreach (var e in GameSystemSingleton<GameModeDatabase>.Instance.m_ElementList)
            {
                if (e.UniqueID != idPinta || e.PlayerPrefab == null) continue;
                foreach (var o in e.PlayerPrefab.GetComponentsInChildren<CharacterHittable>(true))
                {
                    if (o.m_OnSmallHitSoundEvent == null || !o.m_OnSmallHitSoundEvent.IsValid()) continue;
                    h.m_OnSmallHitSoundEvent = o.m_OnSmallHitSoundEvent; h.m_OnLargeHitSoundEvent = o.m_OnLargeHitSoundEvent; h.m_OnStunSoundEvent = o.m_OnStunSoundEvent;
                    if (!avisouSom) { avisouSom = true; Log("som: doce sem pancada recebeu os sons dos modos principais"); } return;
                }
            }
            if (!avisouSom) { avisouSom = true; Log("som: nao achei os sons de pancada"); }
        }
        catch (Exception e) { if (!avisouSom) { avisouSom = true; Erro("ComSom", e); } }
    }
    // os numeros de pontos que sobem na fase usam a cor do time quando a partida e em equipes
    public static Color CorPonto(TastyPlayerInfo p) { return CB10Times.Cor(p, p.PlayerColor); }
    // ---------- equipes ----------
public static float TamanhoPara(int n) { return n < 6 || Opcao("espaco", "sim") == "nao" ? 1 : Mathf.Lerp(.80f, .67f, (n - 6) / 4f); }
public static float tamanho = 1;    // tamanho dos doces nesta partida
    public static void TimesInicio(TastyMatchSystem m)
    {
        tamanho = escala; bool maior = false;
        if (!(m.CurrentGameMode is PombaoGameMode)) PombaoGameMode.Zerar();
        try
        {
            // com 6 ou mais, os doces encolhem: e o mesmo que uma fase ate 50% maior, sem perder nitidez
            int n = 0;
            foreach (var p in Sistema().PlayersParty.Players) if (p.IsSpawned) n++;
            var g = m.CurrentGameModeInfo;
            if (escala == 1 && n >= 6 && Opcao("espaco", "sim") != "nao" && g != null && (g.Type == GameModeType.Main || g.UniqueID == idFuga || g.UniqueID == idRitmo || g.UniqueID == idChefao))
            {
                tamanho = TamanhoPara(n);
                // nos modos rosa a fase cresce (50% por padrao), com os itens na mesma proporcao dos doces
                maior = g.Type == GameModeType.Main;
                if (maior) { float quanto; if (!float.TryParse(Opcao("mapa", "50"), out quanto)) quanto = 50; if (Fabrica(m)) quanto *= 1.3f; else if (m.CurrentMapInfo != null && m.CurrentMapInfo.SceneName != null && m.CurrentMapInfo.SceneName.ToLower().Contains("birthday")) quanto *= 1.4f; tamanho = 1 / (1 + Mathf.Clamp(quanto, 0, 100) / 100); }
                Log("espaco: " + n + " jogadores, tamanho " + tamanho);
            }
        }
        catch (Exception e) { Erro("TimesInicio", e); }
        if (tamanho != 1)
        {
            var esp = new GameObject("CB10_Espaco"); esp.AddComponent<CB10Espaco>();
            if (maior)
            {
                if (Opcao("objetos", "menor") != "original") { esp.AddComponent<CB10Itens>().pinta = m.CurrentGameMode is PintaTudoGameMode; CB10Itens.escala = tamanho; }     // a pedido: os objetos diminuem junto com os doces
                else if (m.CurrentGameMode is JamJarGameMode) { esp.AddComponent<CB10Itens>().frutas = true; CB10Itens.escala = tamanho; }     // a pedido: as frutas acompanham os doces
                esp.AddComponent<CB10Caixas>();
                // no Pinta Tudo e bom ver a pintura toda, entao chega menos perto
                esp.AddComponent<CB10Lente>().limite = m.CurrentGameModeInfo.UniqueID == idPinta ? .16f : .28f;
            }
        }
        escala = 1;
        CB10Times.Inicio(m);
        if (!OnlineGameSystem.IsPlayingOnline) { int n = 0; foreach (var p in Sistema().PlayersParty.Players) if (p.IsSpawned) n++; CB10Equilibrio.Montar(m, n); }
        if (m.CurrentGameMode is SprinklesGameMode && !OnlineGameSystem.IsPlayingOnline) { int n = 0; foreach (var p in Sistema().PlayersParty.Players) if (p.IsSpawned) n++; CB10Granulado.Montar(n); }
    }
    // tudo liberado: doces, visuais, mapas, modos e ingredientes. As conquistas e o progresso salvo nao mudam
    public static void Liberar(PlayerDataSystem s)
    {
        try
        {
            if (Opcao("liberar", "sim") == "nao") return;
            s.DetachCallbackFromUnlocks();
            int n = 0;
            foreach (var x in GameSystemSingleton<MapDatabase>.Instance.m_ElementList) if (!x.IsUnlocked) { x.Unlock(); n++; }
            foreach (var x in GameSystemSingleton<GameModeDatabase>.Instance.m_ElementList) if (!x.IsUnlocked) { x.Unlock(); n++; }
            foreach (var x in GameSystemSingleton<IngredientDatabase>.Instance.m_ElementList) if (!x.IsUnlocked) { x.Unlock(); n++; }
            foreach (var c in GameSystemSingleton<CakeCharacterDatabase>.Instance.m_ElementList) if (c.Skins != null) foreach (var x in c.Skins) if (!x.IsUnlocked) { x.Unlock(); n++; }
            s.AttachCallbackFromUnlocks();
            Log("liberado: " + n + " itens");
        }
        catch (Exception e) { Erro("Liberar", e); }
    }
    public static bool TimesSegurar(TastyMatchSystem m) { try { return CB10Times.Segurar(m); } catch (Exception e) { Erro("TimesSegurar", e); return false; } }
    public static bool Bicada(AttackLauncher l, Attack a, float forca, GameObject alvo) { try { return CB10Bicada.Segurar(l, a, forca, alvo); } catch (Exception e) { Erro("Bicada", e); return false; } }
    public static bool TimesBrilho(InGameWinnerEffect e) { return CB10Times.Brilho(e); }
    // no fogao a esteira e a boca tomam espaco: a fase ganha um pouco mais
    static bool Fabrica(TastyMatchSystem m) { return m.CurrentMapInfo != null && m.CurrentMapInfo.SceneName != null && m.CurrentMapInfo.SceneName.ToLower().Contains("factory"); }
    public static bool NoPinta(TastyMatchSystem m) { return m.CurrentGameModeInfo != null && m.CurrentGameModeInfo.UniqueID == idPinta; }
    public static void TimesSomar(EndMatchMenu m) { CB10Espaco.Fim(); Tamanhos(1); tamanho = 1; PombaoGameMode.Fechar(); CB10Times.Somar(); }
    public static void TimesPodio(EndMatchMenu m, List<TastyPlayerInfo> v) { Assentar(); Empate(m, v); CB10Times.Podio(m, v); BrasaGameMode.Final(m, v); PombaoGameMode.Podio(m, v); if (v != null) { Fileiras(v); FocoFinal(v.Count >= Sistema().GetPlayingPlayersCount() ? 4.0f : 2.1f); } }
    // o foco da tela final e fixo em 1,5 m, mais perto do que os doces: aqui ele vai ate eles
    static void FocoFinal(float dist)
    {
        try
        {
            foreach (var v in UnityEngine.Object.FindObjectsOfType<UnityEngine.Rendering.PostProcessing.PostProcessVolume>())
            {
                UnityEngine.Rendering.PostProcessing.DepthOfField d; if (v.profile != null && v.profile.TryGetSettings<UnityEngine.Rendering.PostProcessing.DepthOfField>(out d) && d != null) d.focusDistance.value = dist;
            }
        }
        catch (Exception e) { Erro("FocoFinal", e); }
    }
    // na tela final todos ficam com os pes no chao: alguns modos levantam ou encolhem o boneco
    static void Assentar()
    {
        try
        {
            var L = Sistema().PlayersParty.Players;
            int n = 0;
            foreach (var p in L) if (p.IsSpawned) n++;
            float e = TamanhoPara(n);
            foreach (var p in L)
            {
                if (!p.IsSpawned) continue;
                p.PlayerDataModule.transform.localScale = new Vector3(e, e, e);
                if (p.CakeModel == null) continue;
                p.CakeModel.transform.localPosition = Vector3.zero; p.CakeModel.transform.localScale = Vector3.one;
            }
        }
        catch (Exception e) { Erro("Assentar", e); }
    }
    // todos empatados: o jogo so tem 4 lugares, os outros ficavam onde a partida acabou
    static void Fileiras(List<TastyPlayerInfo> v)
    {
        try
        {
            if (v.Count <= 4 || v.Count < Sistema().GetPlayingPlayersCount()) return;
            int a = (v.Count + 1) / 2;
            for (int i = 0; i < v.Count; i++)
            {
                if (!v[i].IsSpawned) continue;
                bool f = i < a; int k = f ? i : i - a, n = f ? a : v.Count - a;
                var p = new Vector3(.15f + (k - (n - 1) * .5f) * (f ? .82f : .95f), 0, f ? .25f : 1.35f);
                var t = v[i].PlayerDataModule.transform;
                t.position = p; t.rotation = Quaternion.LookRotation(new Vector3(1.03f - p.x, 0, -3.37f - p.z));
            }
            Log("tela final: " + v.Count + " empatados em duas fileiras");
        }
        catch (Exception e) { Erro("Fileiras", e); }
    }
    // ---------- fase extra do torneio: o Pombo Chefao, uma antes da final, sem votacao ----------
    static int rodadas = -1; static float tempoVoto = -1; static bool chefe; static Sprite cartaoJuntos, trilhoChefe;
    static bool Extra { get { return idChefao >= 0 && Opcao("chefao", "sim") != "nao" && !OnlineGameSystem.IsPlayingOnline; } }
    static TastyTournamentSystem Torneio_() { return Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyTournamentSystem>(); }
    public static void RodadaExtra(TastyTournamentSystem ts)
    {
        try
        {
            if (rodadas < 0) { rodadas = ts.Settings.DefaultMatchCount; tempoVoto = ts.Settings.TimeToVoteForGameModeAndMap; }
            ts.Settings.DefaultMatchCount = rodadas + (Extra ? 1 : 0); ts.Settings.TimeToVoteForGameModeAndMap = tempoVoto; chefe = false;
            Log("torneio: " + ts.Settings.DefaultMatchCount + " rodadas" + (Extra ? ", a penultima e o Pombo Chefao" : ""));
        }
        catch (Exception e) { Erro("RodadaExtra", e); }
    }
    // a loja tem um canto para cada parada das 7 rodadas do jogo. Com a fase do chefao sobra uma parada: a votacao depois dele
    // usa de novo o canto do chefao, e a ultima compra fica no canto da final, onde estao a prateleira e a maquina
    public static int Canto(int pedido)
    {
        try
        {
            var ts = Torneio_(); var d = ts == null ? null : ts.CurrentTournamentData;
            if (pedido <= 0 || d == null || OnlineGameSystem.IsPlayingOnline) return pedido;
            int n = ts.Settings.DefaultMatchCount, real = n - d.MatchCountLeft + 1, c = Extra && rodadas >= 0 && n == rodadas + 1 && real >= rodadas ? real - 1 : real;
            var m = GameModeDataModule<TournamentModeDataModule>.Instance; if (m != null) c = Mathf.Clamp(c, 0, m.TournamentLocations.Count - 1);
            Log("torneio: parada " + real + " de " + n + ", canto " + c); return c;
        }
        catch (Exception e) { Erro("Canto", e); return pedido; }
    }
    // quantas partidas rosas tem o torneio (rosa e roxa se alternam, comecando pela rosa; a fase do chefao nao conta)
    public static int Rosas(TastyTournamentSystem ts) { int n = ts.Settings.DefaultMatchCount; if (Extra && rodadas >= 0 && n == rodadas + 1) n--; return (n + 1) / 2; }
    // nenhum modo volta no mesmo torneio, nem reaparece na votacao; e os do torneio anterior ficam por ultimo
    static TournamentData torneioDe; static readonly HashSet<GameModeInfo> oferecidos = new HashSet<GameModeInfo>(), anteriores = new HashSet<GameModeInfo>();
    static void Anotar(List<TournamentData.GameModeAvailabilityScore> L) { if (L != null) foreach (var x in L) if (x.Score >= 1) anteriores.Add(x.GameMode); }
    static List<GameModeInfo> Escolher(List<TournamentData.GameModeAvailabilityScore> L, int quantos)
    {
        var r = new List<GameModeInfo>(); var nota = new List<float>();
        foreach (var x in L)
        {
            if (x.GameMode.UniqueID == idChefao) continue;
            float v = UnityEngine.Random.value + (x.Score >= 1 ? 100 * x.Score : 0) + (oferecidos.Contains(x.GameMode) ? 10 : 0) + (anteriores.Contains(x.GameMode) ? 3 : 0);
            int k = 0; while (k < nota.Count && nota[k] <= v) k++; nota.Insert(k, v); r.Insert(k, x.GameMode);
        }
        if (r.Count > quantos) r.RemoveRange(quantos, r.Count - quantos); return r;
    }
    static void Ineditos(ref VoteOptions o, TournamentData d)
    {
        if (OnlineGameSystem.IsPlayingOnline) return;
        if (d != torneioDe) { if (torneioDe != null) { anteriores.Clear(); Anotar(torneioDe.AvailableMainModes); Anotar(torneioDe.AvailableMiniGames); } torneioDe = d; oferecidos.Clear(); }
        if (!o.AreGameModeOptions)
        {
            var r = Escolher(d.AvailableMainModes, 1); if (r.Count == 1) { d.GameModeInfo = r[0]; Log("torneio: rosa " + r[0].Name); }
        }
        else
        {
            var r = Escolher(d.AvailableMiniGames, 2); if (r.Count == 2) { o.FirstOption = r[0]; o.SecondOption = r[1]; oferecidos.Add(r[0]); oferecidos.Add(r[1]); Log("torneio: roxas " + r[0].Name + " ou " + r[1].Name); }
        }
    }
    public static VoteOptions Chefao(VoteOptions o, TournamentData d)
    {
        try
        {
            var ts = Torneio_();
            int n = ts.Settings.DefaultMatchCount, i = n - d.MatchCountLeft;
            Ineditos(ref o, d);
            chefe = false; if (tempoVoto > 0) ts.Settings.TimeToVoteForGameModeAndMap = tempoVoto;
            if (!Extra || rodadas < 0 || n != rodadas + 1 || i != n - 2) return o;
            foreach (var g in GameSystemSingleton<GameModeDatabase>.Instance.m_ElementList) if (g.UniqueID == idChefao) { o.AreGameModeOptions = true; o.FirstOption = g; o.SecondOption = g; chefe = true; }
            if (chefe) { ts.Settings.TimeToVoteForGameModeAndMap = 4; Log("torneio: rodada " + (i + 1) + " de " + n + " e o Pombo Chefao"); }
        }
        catch (Exception e) { Erro("Chefao", e); }
        return o;
    }
    // do mapa do torneio direto para a luta: nao ha o que votar, entao os doces nem passam pela confeitaria
    static bool VaiDireto(TastyTournamentSystem ts)
    {
        var d = ts.CurrentTournamentData; int n = ts.Settings.DefaultMatchCount;
        return Extra && !OnlineGameSystem.IsPlayingOnline && d != null && rodadas >= 0 && n == rodadas + 1 && n - d.MatchCountLeft == n - 2;
    }
    // indo direto para o Pombo, a musica da confeitaria tocava so um instante e era cortada
    public static bool SemMusica(TastyTournamentSystem ts, bool forca) { try { return forca && VaiDireto(ts); } catch (Exception e) { Erro("SemMusica", e); return false; } }
    public static bool Direto(TastyTournamentSystem ts)
    {
        try
        {
            var d = ts.CurrentTournamentData; int n = ts.Settings.DefaultMatchCount;
            if (!Extra || d == null || rodadas < 0 || n != rodadas + 1 || n - d.MatchCountLeft != n - 2) return false;
            GameModeInfo g = null; foreach (var x in GameSystemSingleton<GameModeDatabase>.Instance.m_ElementList) if (x.UniqueID == idChefao) g = x; if (g == null) return false;
            MapInfo mapa = null; foreach (var x in GameSystemSingleton<MapDatabase>.Instance.m_ElementList) if (x.UniqueID == g.GameModeMap) mapa = x; if (mapa == null) return false;
            chefe = false; d.GameModeInfo = g; d.MapInfo = mapa; Log("torneio: rodada " + (n - 1) + " de " + n + ", direto para o Pombo Chefao");
            ts.StateMachine.ChangeState<TournamentInGameState>(); return true;
        }
        catch (Exception e) { Erro("Direto", e); return false; }
    }
    // na fase extra: sem bandeiras, sem dica de votacao e sem resultado
    public static bool SemVoto() { return chefe; }
    public static bool TituloChefe()
    {
        if (!chefe) return false;
        try { Torneio_().TournamentMenu.DisplayPhaseTitle(L("Fase extra: Chefão!", "Extra round: Boss!")); return true; }
        catch (Exception e) { Erro("TituloChefe", e); return false; }
    }
    public static void QuadroChefe()
    {
        if (!chefe) return;
        try
        {
            var m = Torneio_().CurrentTournamentData.CurrentSceneLocation.Monitors;
            foreach (var x in m) { x.DisableInteraction(); if (x.m_IsNewStickerObject != null) x.m_IsNewStickerObject.SetActive(false); }
            if (m.Count > 1 && cartaoJuntos != null) { m[1].m_DisplayImage.sprite = cartaoJuntos; ((TMPro.TMP_Text)m[1].m_OptionNameText).text = L("Todos juntos!", "All together!"); }
        }
        catch (Exception e) { Erro("QuadroChefe", e); }
    }
    // mapa do torneio: mais um marcador, entre o ultimo lanche e a final
    public static void Trilho(TournamentProgressionTimeline t)
    {
        try
        {
            var ts = Torneio_();
            if (!Extra || rodadas < 0 || ts.Settings.DefaultMatchCount != rodadas + 1 || t.m_MatchesMarkers.Length != rodadas + 1 || t.m_ShopMarkers.Length != rodadas + 1) return;
            int k = rodadas - 1; var antes = t.m_MatchesMarkers[k - 1];
            var go = UnityEngine.Object.Instantiate(antes.gameObject, antes.parent); go.name = "CB10_Chefao";
            int lugar = 0; for (int i = 0; i < antes.parent.childCount; i++) if (antes.parent.GetChild(i) == antes) lugar = i;
            go.transform.SetSiblingIndex(lugar + 1);
            var im = go.GetComponent<UnityEngine.UI.Image>(); if (im != null && trilhoChefe != null) { im.sprite = trilhoChefe; im.color = Color.white; im.preserveAspect = true; }
            var r = go.GetComponent<RectTransform>(); r.sizeDelta = new Vector2(170, 170);
            var pai = antes.parent as RectTransform; pai.sizeDelta = new Vector2(pai.sizeDelta.x + 175, pai.sizeDelta.y);
            RectTransform linha = null; for (int i = 0; i < pai.parent.childCount; i++) if (pai.parent.GetChild(i).name == "Line") linha = pai.parent.GetChild(i) as RectTransform;
            if (linha != null) linha.sizeDelta = new Vector2(linha.sizeDelta.x + 175, linha.sizeDelta.y);
            var a = new List<RectTransform>(t.m_MatchesMarkers); a.Insert(k, r); t.m_MatchesMarkers = a.ToArray();
            var b = new List<RectTransform>(t.m_ShopMarkers); b.Insert(k, b[k - 1]); t.m_ShopMarkers = b.ToArray();
            Log("torneio: marcador do chefao no mapa");
        }
        catch (Exception e) { Erro("Trilho", e); }
    }
    public static void TrilhoTexto(TournamentProgressionTimeline t, int ate)
    {
        try { if (Extra && rodadas >= 0 && t.m_MatchesMarkers.Length == rodadas + 2 && ate == rodadas - 1) ((TMPro.TMP_Text)t.m_NextPhaseNameText).text = L("Fase extra: Chefão!", "Extra round: Boss!"); }
        catch (Exception e) { Erro("TrilhoTexto", e); }
    }
    public static bool NossoPremio(List<TastyPlayerInfo> v) { return v.Count > 4 || PombaoGameMode.perdeu; }
    public static void Pancada(WeaponHolder h) { PintaTudoGameMode.Pancada(h); }
    public static bool Amigo(CharacterHittable h, object quem) { return CB10Times.Amigo(h, quem); }

    // ---------- modos novos ----------
    public static void Aviso(string s) { Log(s); }
    static int idPinta = -1, idFuga = -1, idRitmo = -1, idChefao = -1, idVespas = -1, idBrasa = -1, idTirado = -1;
    // encontra a classe do modo tambem neste arquivo
    public static Type Tipo(Assembly a, string nome, bool erro, bool caixa)
    {
        if (nome == "PintaTudoGameMode") return typeof(PintaTudoGameMode);
        if (nome == "FugaGameMode") return typeof(FugaGameMode);
        if (nome == "RitmoGameMode") return typeof(RitmoGameMode);
        if (nome == "PombaoGameMode") return typeof(PombaoGameMode);
        if (nome == "VespasGameMode") return typeof(VespasGameMode);
        if (nome == "BrasaGameMode") return typeof(BrasaGameMode);
        return a.GetType(nome, erro, caixa);
    }
    // para os bots, o Pinta Tudo se comporta como a briga de biscoitos
    // as vespas usam os bots e o placar da caca as vespas original
    public static bool VespaAlvo(FindTargetWaspNode no, float dt, AgentTreeData a) { return CB10Enxame.Alvo(no, dt, a); }
    public static int ModoPlacar(int id) { return id >= 0 && id == idVespas ? 18 : id; }
    public static int ModoBot(int id) { if (id >= 0 && id == idVespas) return 18; return id >= 0 && (id == idPinta || id == idFuga || id == idRitmo || id == idChefao || id == idBrasa) ? 9 : id; }
    static void Modos(LocalisationDatabase tx, ref int tid, AssetBundle ic)
    {
        try
        {
            var db = GameSystemSingleton<GameModeDatabase>.Instance;
            if (db == null) { Log("modos: cadastro nao carregado"); return; }
            cartaoJuntos = Icone(ic, "CartaoJuntos"); trilhoChefe = Icone(ic, "ChefaoTrilho");
            GameModeInfo b = null;
            foreach (var e in db.m_ElementList) { if (e.GameModeClassName == "CookieBashGameMode") b = e; }
            if (b == null) { Log("modos: base ausente"); return; }
            idPinta = Modo(db, tx, ref tid, ic, b, "PintaTudo", "Pinta Tudo|Paint It All", "Pinte mais chão do que todo mundo!|Paint more floor than everyone else!", "Pinte tudo!|Paint it all!", GameModeType.Main, -1, EndScreenScoreBar.BarType.Generic, 90f);
            idBrasa = Modo(db, tx, ref tid, ic, b, "Brasa", "Batata Quente|Hot Potato", "Passe o carvão grudento antes de tostar!|Pass on the sticky coals before you burn!", "Não queime!|Don't burn!", GameModeType.Main, -1, EndScreenScoreBar.BarType.Timer, 0f);
            GameModeInfo sw = null;
            foreach (var e in db.m_ElementList) if (e.GameModeClassName == "SwatGameMode") sw = e;
            if (sw == null) Log("modos: caca as vespas nao encontrada");
            else
            {
                idVespas = Modo(db, tx, ref tid, ic, b, "Vespas", "Rainha das Vespas|Wasp Queen", "Acerte as vespas e derrube a rainha!|Bash the wasps and take down the queen!", "Cacem!|Bash!", GameModeType.Main, -1, EndScreenScoreBar.BarType.Generic, 90f);
                foreach (var x in db.m_ElementList) if (x.UniqueID == idVespas) { x.PlayerPrefab = sw.PlayerPrefab; x.PlayerAnimatorController = sw.PlayerAnimatorController; x.TutorialScreen = sw.TutorialScreen; }
                // a caca as vespas original sai: fica so a da rainha
                if (idVespas >= 0 && Opcao("vespas_original", "nao") == "nao") { sw.IsAvailableInMenus = sw.IsAvailableForTournament = sw.IsAvailableForRandom = false; idTirado = sw.UniqueID; }
            }
int mapa = -1;
            foreach (var x in GameSystemSingleton<MapDatabase>.Instance.m_ElementList) if (x.SceneName != null && x.SceneName.ToLower().Contains("bakerydisplay")) mapa = x.UniqueID;
int cafe = -1;
            foreach (var x in GameSystemSingleton<MapDatabase>.Instance.m_ElementList) if (x.SceneName != null && x.SceneName.ToLower().Contains("gardencafe")) cafe = x.UniqueID;
            if (cafe < 0) Log("modos: cafe do jardim nao encontrado");
            else
            {
                idChefao = Modo(db, tx, ref tid, ic, b, "Pombao", "Pombo Chefão|Pigeon Boss", "Unam-se para derrotar o Pombo Chefão!|Team up to beat the Pigeon Boss!", "Unam-se!|Team up!", GameModeType.MiniGame, cafe, EndScreenScoreBar.BarType.Generic, 210f);
                foreach (var x in db.m_ElementList) if (x.UniqueID == idChefao) x.IsAvailableForTournament = false;
            }
            if (mapa < 0) Log("modos: confeitaria nao encontrada");
else
            {
                idFuga = Modo(db, tx, ref tid, ic, b, "Fuga", "Fuga do Comilão|Chef Chase", "Fuja da boca do chefe comilão!|Run away from the hungry chef!", "Corra!|Run!", GameModeType.MiniGame, mapa, EndScreenScoreBar.BarType.Timer, 0f);
                idRitmo = Modo(db, tx, ref tid, ic, b, "Ritmo", "Cozinha no Ritmo|Kitchen Beat", "Corte as comidas na batida da música!|Chop the food to the beat!", "Corte!|Chop!", GameModeType.MiniGame, mapa, EndScreenScoreBar.BarType.Generic, 0f);
            }
            try
            {
                SimpleTutorialHUDElement rosa = b.TutorialScreen, roxo = null, vespa = sw == null ? null : sw.TutorialScreen;
                foreach (var e in db.m_ElementList) if (e.TutorialScreen != null && e.GameModeClassName.StartsWith("Gateau")) roxo = e.TutorialScreen;
                if (roxo == null) roxo = rosa;
                foreach (var e in db.m_ElementList)
                {
                    int u = e.UniqueID; if (u < 0) continue;
                    if (u == idPinta) e.TutorialScreen = CB10Tutorial.Criar(rosa, "PintaTudo", e.DisplayName, Texto(tx, ref tid, "Pinte mais chão que todo mundo antes do tempo acabar!", "Paint more floor than everyone else before time runs out!"), Texto(tx, ref tid, "Segure {#Attack#} para encher e solte para disparar", "Hold {#Attack#} to fill up, release to shoot"), true);
                    else if (u == idBrasa) e.TutorialScreen = CB10Tutorial.Criar(rosa, "Brasa", e.DisplayName, Texto(tx, ref tid, "Livre-se do carvão! O último que não tostar vence.", "Get rid of the coal! Last one not toasted wins."), Texto(tx, ref tid, "Segure {#Attack#} e solte para arremessar", "Hold {#Attack#} and release to throw"), true);
                    else if (u == idVespas) e.TutorialScreen = CB10Tutorial.Criar(vespa, "Vespas", e.DisplayName, Texto(tx, ref tid, "Acerte as vespas! A rainha aguenta 3 golpes e vale mais.", "Bash the wasps! The queen takes 3 hits and is worth more."), -1, false);
                    else if (u == idChefao) e.TutorialScreen = CB10Tutorial.Criar(roxo, "Pombao", e.DisplayName, Texto(tx, ref tid, "Todos juntos contra o Pombo Chefão!", "Everyone together against the Pigeon Boss!"), Texto(tx, ref tid, "{#Interact#} pega e joga      {#Attack#} bate", "{#Interact#} grab and throw      {#Attack#} hit"), true);
                    else if (u == idFuga) e.TutorialScreen = CB10Tutorial.Criar(roxo, "Fuga", e.DisplayName, Texto(tx, ref tid, "Fique longe da boca do chefe! O último doce vence.", "Stay away from the chef's mouth! Last cake standing wins."), Texto(tx, ref tid, "Corra sem parar para longe dele!", "Keep running away from him!"), true);
                    else if (u == idRitmo) e.TutorialScreen = CB10Tutorial.Criar(roxo, "Ritmo", e.DisplayName, Texto(tx, ref tid, "Corte as comidas na batida da música!", "Chop the food to the beat of the music!"), Texto(tx, ref tid, "Aperte {#Attack#} para cortar", "Press {#Attack#} to chop"), true);
                }
            }
            catch (Exception e) { Erro("Tutoriais", e); }
            db.RefreshFastAccessDictionary();
        }
        catch (Exception e) { Erro("Modos", e); }
    }
    static int Par(LocalisationDatabase tx, ref int tid, string s) { int i = s.IndexOf('|'); return Texto(tx, ref tid, s.Substring(0, i), s.Substring(i + 1)); }
    static int Modo(GameModeDatabase db, LocalisationDatabase tx, ref int tid, AssetBundle ic, GameModeInfo b, string id, string titulo, string texto, string largada, GameModeType tipo, int mapa, EndScreenScoreBar.BarType placar, float tempo)
    {
        Sprite s = Icone(ic, id);
        if (s == null) return -1;
        // no quadro de votacao os lanches aparecem como cartoes a lapis
        var cartao = tipo == GameModeType.MiniGame ? Icone(ic, "Cartao" + id) : null; if (cartao == null) cartao = s;
        int uid = 0;
        foreach (var e in db.m_ElementList) if (e.UniqueID > uid) uid = e.UniqueID;
        int nome = Par(tx, ref tid, titulo), desc = Par(tx, ref tid, texto);
        // no cartao da tela de modos o japones nao tem espacos para quebrar a linha no lugar certo
        int cartaz = Par(tx, ref tid, titulo); var ct = tx.m_ElementList[tx.m_ElementList.Count - 1];
        foreach (var q in new[] { "ぜんぶ|ぬっちゃえ！", "アツアツ・|パニック", "シェフから|逃げろ！", "リズム|キッチン" }) if (ct.JapaneseText == q.Replace("|", "")) ct.JapaneseText = q.Replace('|', '\n'); if (ct.GermanText == "Wespenkönigin") ct.GermanText = "Wespen-\nkönigin";
        var g = new GameModeInfo
        {
            UniqueID = uid + 1, Name = id, Enabled = true, Type = tipo, GameModeMap = mapa, GameModeClassName = id + "GameMode",
            PlayerPrefab = b.PlayerPrefab, PlayerAnimatorController = b.PlayerAnimatorController, TutorialScreen = null,
            EndScreenScoreDisplayType = placar, IsAvailableInMenus = true, IsAvailableForRandom = true, IsAvailableForTournament = true,
            UseTimer = tempo > 0, TimerDuration = tempo, StartsUnlocked = true, AchievementToUnlock = -1,
            DisplayName = nome, DisplayNameLevelSelect = cartaz, DisplayNameTournamentDisplay = nome, GameModeDescription = desc, GameModeDescriptionCollectionMenu = desc, GameModeLockedDescription = desc,
            GameModeThumbnail = s, GameModeLockedThumbnail = s, VoteOptionImage = cartao,
            CountdownText = Par(tx, ref tid, largada), CountdownFinalSound = b.CountdownFinalSound, MatchEndText = b.MatchEndText, MatchEndSound = b.MatchEndSound
        };
        g.Unlock();
        // logo depois do ultimo modo do mesmo tipo
        int pos = db.m_ElementList.Count;
        for (int i = 0; i < db.m_ElementList.Count; i++) if (db.m_ElementList[i].Type == tipo) pos = i + 1;
        db.m_ElementList.Insert(pos, g);
        Log("modo novo: " + titulo + " (id " + g.UniqueID + ")");
        return g.UniqueID;
    }
    // a tela de modos e montada quando o jogo abre, antes dos nossos entrarem: aqui eles sao acrescentados
    public static void Faltantes(LevelSelectMenu m, List<GameModeThumbnail> a, List<GameModeThumbnail> b)
    {
        Doces(); CB10Fonte.Por(); CB10OpcaoEquipes.Por(m);
        try
        {
            if (a == null || b == null) return;
            int n = 0;
            for (int i = b.Count - 1; i >= 0; i--)
                if (idTirado >= 0 && b.Count > 1 && b[i] != null && b[i].GameModeInfo != null && b[i].GameModeInfo.UniqueID == idTirado) { b[i].transform.SetParent(null); UnityEngine.Object.Destroy(b[i].gameObject); b.RemoveAt(i); Log("modo tirado da tela: caca as vespas original"); }
            foreach (var g in GameSystemSingleton<GameModeDatabase>.Instance.m_ElementList)
            {
                if (g.UniqueID < 0 || g.UniqueID != idPinta && g.UniqueID != idFuga && g.UniqueID != idRitmo && g.UniqueID != idChefao && g.UniqueID != idVespas && g.UniqueID != idBrasa) continue;
                bool pri = g.Type == GameModeType.Main, tem = false;
                var L = pri ? a : b;
                foreach (var x in L) if (x.GameModeInfo == g) tem = true;
                if (tem) continue;
                var t = UnityEngine.Object.Instantiate((pri ? m.m_MainModeThumbnailPrefab : m.m_MiniGameThumbnailPrefab).gameObject).GetComponent<GameModeThumbnail>();
                t.AssignGameModeInfo(g);
                t.transform.SetParent(pri ? m.m_MainModeListParent : m.m_MiniGameListParent);
                t.transform.localScale = Vector3.one;
                t.transform.localRotation = Quaternion.identity;
                t.transform.localPosition = Vector3.zero;
                L.Add(t);
                n++;
            }
            if (n == 0) return;
            m.m_MainGameCursor.transform.SetAsLastSibling();
            m.m_MiniGameCursor.transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            Fileira(m);
            Log("tela de modos: +" + n + ", agora " + a.Count + " principais e " + b.Count + " mini jogos");
        }
        catch (Exception e) { Erro("Faltantes", e); }
    }
    // seis modos principais na mesma linha
    public static void Fileira(LevelSelectMenu m)
    {
        try
        {
            var p = m.m_MainModeListParent;
            int n = 0;
            for (int i = 0; i < p.childCount; i++) if (p.GetChild(i).GetComponent<GameModeThumbnail>() != null) n++;
            var g = p.GetComponent<GridLayoutGroup>();
            Log("fileira: " + n + " modos");
            // a fila inteira encolhe junto, cartao e espaco, ate caber na tela
            var r = p as RectTransform; var pai = p.parent as RectTransform;
            if (g != null && r != null)
            {
                float tela = pai == null ? 0 : pai.rect.width; if (tela < 1000) tela = 1920;
                float quer = n * (g.cellSize.x + g.spacing.x) + 10, k = Mathf.Min(1, (tela - 70) / quer);
                r.localScale = new Vector3(k, k, 1); r.sizeDelta = new Vector2(tela / k - tela, r.sizeDelta.y);
            }
        }
        catch (Exception e) { Erro("Fileira", e); }
    }
    public static Texture2D Imagem(string arq, int qual)
    {
        using (Stream s = typeof(CB10).Assembly.GetManifestResourceStream(arq))
        {
            byte[] cab = new byte[8];
            for (int k = 0; Ler(s, cab); k++)
            {
                int w = cab[0] | cab[1] << 8, h = cab[4] | cab[5] << 8;
                byte[] b = new byte[w * h * 4];
                Ler(s, b);
                if (k != qual) continue;
                var c = new Color[w * h];
                for (int i = 0; i < c.Length; i++) c[i] = new Color(b[i * 4] / 255f, b[i * 4 + 1] / 255f, b[i * 4 + 2] / 255f, b[i * 4 + 3] / 255f);
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                t.SetPixels(c);
                t.Apply();
                UnityEngine.Object.DontDestroyOnLoad(t);
                return t;
            }
        }
        return null;
    }

    // indice seguro para listas de 4 itens
    public static int Mod(int i, int n) { return n > 0 && i >= n ? i % n : i; }
    public static int Ate4(int n) { return n > 4 ? 4 : n; }
    public static int Ate3(int n) { return CB10Times.Venceu ? 1 : n > 3 ? 3 : n; }      // em equipes cada um faz a pose de vencedor no seu lugar

    public static TastyCharacterSystem Sistema()
    {
        return Singleton<GameSystemsManager>.Exists ? Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyCharacterSystem>() : null;
    }

    // com mais jogadores que personagens, permite repetir
    public static bool SoLivres(bool pedido, TastyPlayerInfo quem)
    {
        if (!pedido) return false;
        try
        {
            var cs = Sistema();
            if (cs == null) return pedido;
            int livres = 0;
            var todos = DatabaseAsset<CakeCharacterDatabase, CakeCharacterInfo>.GetAllElements();
            for (int i = 0; i < todos.Count; i++)
            {
                if (!todos[i].Enabled) continue;
                bool usado = false;
                foreach (var p in cs.PlayersParty.Players)
                    if (p != quem && p.CurrentState == TastyPlayerInfo.PlayerState.CharacterSelected && p.CurrentPlayerCharacterInfo == todos[i]) usado = true;
                if (!usado) livres++;
            }
            return livres > 0;
        }
        catch (Exception e) { Erro("SoLivres", e); return pedido; }
    }

    // sorteio de personagem: usa os menos repetidos, com qualquer skin liberada, e sempre poe doces novos na roda
    public static bool Sortear(TastyPlayerInfo quem)
    {
        try
        {
            Doces();
            var cs = Sistema();
            var todos = DatabaseAsset<CakeCharacterDatabase, CakeCharacterInfo>.GetAllElements();
            if (cs == null || todos == null) return false;
            int menor = 999, novos = 0;
            var usos = new int[todos.Count];
            for (int i = 0; i < usos.Length; i++)
            {
                if (!todos[i].Enabled) { usos[i] = 999; continue; }
                foreach (var p in cs.PlayersParty.Players)
                    if (p != quem && (p.CurrentState == TastyPlayerInfo.PlayerState.CharacterSelected || p.CurrentState == TastyPlayerInfo.PlayerState.Playing) && p.CurrentPlayerCharacterInfo == todos[i]) usos[i]++;
                if (usos[i] < menor) menor = usos[i];
                if (Novo(todos[i])) novos += usos[i];
            }
            var L = new List<CakeCharacterInfo>();
            // o primeiro bot ja vem com um doce novo se ninguem estiver usando
            if (quem.PlayerType == PlayerType.AI && novos == 0) for (int i = 0; i < usos.Length; i++) if (Novo(todos[i]) && usos[i] == 0) L.Add(todos[i]);
            if (L.Count == 0) for (int i = 0; i < usos.Length; i++) if (usos[i] == menor) L.Add(todos[i]);
            if (L.Count == 0) return false;
            var c = L[UnityEngine.Random.Range(0, L.Count)];
            var s = c.GetRandomSkin();
            Log("sorteio: P" + (quem.PlayerIndex + 1) + " " + c.Name);
            quem.SelectCharacter(c, s);
            return true;
        }
        catch (Exception e) { Erro("Sortear", e); return false; }
    }
    static bool Novo(CakeCharacterInfo c) { return c.Enabled && Array.IndexOf(doces, c.Name) >= 0; }

    // ---------- pontos de entrada nas fases ----------
    public static void Entradas(SpawnPointCollection col)
    {
        try
        {
            if (col.SpawnPoints == null || col.SpawnPoints.Length < 1 || col.SpawnPoints.Length >= Max) return;
            var cs = Sistema();
            if (cs == null) return;
            int maior = 0, qtd = 0;
            foreach (var p in cs.PlayersParty.Players) if (p.IsTakingPartInGame()) { qtd++; if (p.PlayerIndex + 1 > maior) maior = p.PlayerIndex + 1; }
            int preciso = Mathf.Max(qtd, maior);
            if (preciso <= col.SpawnPoints.Length) return;
            if (Fila(col, preciso)) return;
            var L = new List<SpawnPoint>(col.SpawnPoints);
            int n0 = L.Count;
            Vector3 c = Vector3.zero;
            foreach (var s in L) c += s.transform.position;
            c /= n0;
            var ang = new List<SpawnPoint>(L);
            ang.Sort((a, b) => Ang(a, c).CompareTo(Ang(b, c)));
            var cand = new List<Vector3>();
            if (n0 > 1)
            {
                for (int i = 0; i < n0; i++) cand.Add((ang[i].transform.position + ang[(i + 1) % n0].transform.position) * .5f);
                for (int i = 0; i < n0; i++) cand.Add(Vector3.Lerp(ang[i].transform.position, c, .5f));
                cand.Add(c);
            }
            for (int volta = 1; volta < 4; volta++)
                for (int k = 0; k < 8; k++) cand.Add(c + Quaternion.Euler(0, 45 * k + 20 * volta, 0) * Vector3.forward * (.9f * volta));
            for (int passo = 0; passo < 3 && L.Count < Max; passo++)
            {
                float dist = passo == 0 ? 1.0f : passo == 1 ? .6f : 0f;
                foreach (var alvo in cand)
                {
                    if (L.Count >= Max) break;
                    Vector3 pos = alvo;
                    NavMeshHit h;
                    if (NavMesh.SamplePosition(alvo, out h, 1.5f, -1)) pos = h.position; else if (passo < 2) continue;
                    bool perto = false;
                    foreach (var s in L) if (Vector3.Distance(s.transform.position, pos) < dist) { perto = true; break; }
                    if (perto) continue;
                    var baseP = ang[L.Count % n0];
                    var go = UnityEngine.Object.Instantiate(baseP.gameObject, baseP.transform.parent);
                    go.transform.position = pos;
                    Vector3 olhar = c - pos; olhar.y = 0;
                    go.transform.rotation = olhar.sqrMagnitude > .05f ? Quaternion.LookRotation(olhar) : baseP.transform.rotation;
                    L.Add(go.GetComponent<SpawnPoint>());
                }
            }
            while (L.Count < Max) L.Add(L[L.Count % n0]);
            col.SpawnPoints = L.ToArray();
            Log("entradas: " + n0 + " -> " + L.Count + " (" + qtd + " jogando)");
        }
        catch (Exception e) { Erro("Entradas", e); }
    }
    // mini jogos em que cada um tem seu lugar: todos em fila, na ordem P1, P2, P3...
    static float escala = 1;
    static bool Fila(SpawnPointCollection col, int n)
    {
        var ms = Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyMatchSystem>();
        string modo = ms == null || ms.CurrentGameModeInfo == null ? "" : ms.CurrentGameModeInfo.GameModeClassName;
        float sobra, menor;
        bool anda = true;
        switch (modo)
        {
            case "RoastGameMode": sobra = 0; menor = .70f; anda = false; break;
            case "BakewellGameMode": sobra = .35f; menor = .62f; anda = false; break;
            case "CaterpillarGameMode": sobra = .25f; menor = .82f; break;
            case "IceCreamGameMode": sobra = .15f; menor = .85f; break;
            case "SkewerGameMode": sobra = 0; menor = .9f; break;
            case "SwatGameMode": sobra = .3f; menor = 1; break;
            case "DecoratingGameMode": return Rechear(col, n);
            default: return false;
        }
        int n0 = col.SpawnPoints.Length;
        if (n0 != 4 || n <= 4) return false;
        var o = new List<SpawnPoint>(col.SpawnPoints);
        o.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        var pos = new Vector3[n]; var rot = new Quaternion[n];
        for (int i = 0; i < n; i++)
        {
            if (modo == "RoastGameMode")
            {
                // em arco no aro de pedra, todos virados para o fogo
                float a = Mathf.Lerp(-66, 66, i / (n - 1f)) * .0174533f;
                pos[i] = new Vector3(2.3f * Mathf.Sin(a), o[0].transform.position.y, -.577f + 2.3f * Mathf.Cos(a));
                rot[i] = Quaternion.LookRotation(new Vector3(-pos[i].x, 0, -1.05f - pos[i].z));
                continue;
            }
            float t = Mathf.Lerp(-sobra, 3 + sobra, i / (n - 1f));
            int k = Mathf.Clamp((int)Mathf.Floor(t), 0, 2);
            pos[i] = o[k].transform.position + (o[k + 1].transform.position - o[k].transform.position) * (t - k);
            rot[i] = Quaternion.Slerp(o[k].transform.rotation, o[k + 1].transform.rotation, Mathf.Clamp01(t - k));
            NavMeshHit h;
            if (anda && NavMesh.SamplePosition(pos[i], out h, 1f, -1)) pos[i] = h.position;
        }
        while (o.Count < n) o.Add(UnityEngine.Object.Instantiate(o[0].gameObject, o[0].transform.parent).GetComponent<SpawnPoint>());
        for (int i = 0; i < n; i++) { o[i].transform.position = pos[i]; o[i].transform.rotation = rot[i]; }
        col.SpawnPoints = o.ToArray();
        escala = Mathf.Lerp(1, menor, (n - 4) / 6f);
        if (modo == "RoastGameMode")
        {
            // a camera recua um pouco para caber todo mundo
            var c = SceneCameraSettings.GetHighestPriorityActiveSettings();
            if (c != null && c.m_CameraSpawnPoint != null) c.m_CameraSpawnPoint.position -= c.m_CameraSpawnPoint.forward * (.6f * (n - 4) / 6f);
        }
        Log("fila " + modo + ": 4 -> " + n + ", tamanho " + escala);
        return true;
    }
    // Rechear: a mesa so tinha 4 lugares, e do quinto em diante todos nasciam em cima dos outros
    static float bolo = 1;
    static bool Rechear(SpawnPointCollection col, int n)
    {
        bolo = 1; var d = GameModeDataModule<DecoratingGameModeDataModule>.Instance;
        if (d == null || n <= 4 || d.CakeSpawnLocationPerPlayer == null || d.CakeSpawnLocationPerPlayer.Length != 4 || col.SpawnPoints.Length != 4) return false;
        float t = (n - 4) / 6f, meio = Mathf.Lerp(2.25f, 3.3f, t), vao = 2 * meio / (n - 1); bolo = Mathf.Min(1, vao / 1.17f); escala = bolo;
        var sp = new SpawnPoint[n]; var ca = new Transform[n]; var al = new Transform[n];
        for (int i = 0; i < n; i++)
        {
            float x = -meio + vao * i; var a = col.SpawnPoints[i % 4]; var b = d.CakeSpawnLocationPerPlayer[i % 4]; var c = d.ReadyCakeTargetPerPlayer[i % 4];
            sp[i] = i < 4 ? a : UnityEngine.Object.Instantiate(a.gameObject, a.transform.parent).GetComponent<SpawnPoint>(); ca[i] = i < 4 ? b : Copia(b); al[i] = i < 4 ? c : Copia(c);
        }
        for (int i = 0; i < n; i++)
        {
            float x = -meio + vao * i; Vector3 p = sp[i].transform.position; sp[i].transform.position = new Vector3(x, p.y, 1.3f * (.4f + .6f * bolo));
            p = ca[i].position; ca[i].position = new Vector3(x, p.y > .2f ? p.y * bolo : p.y, p.z); p = al[i].position; al[i].position = new Vector3(x, p.y, p.z);
        }
        col.SpawnPoints = sp; d.CakeSpawnLocationPerPlayer = ca; d.ReadyCakeTargetPerPlayer = al;
        var s = SceneCameraSettings.GetHighestPriorityActiveSettings(); if (s != null && s.m_CameraSpawnPoint != null) s.m_CameraSpawnPoint.position -= s.m_CameraSpawnPoint.forward * (.42f * t);
        // o pano e a bandeja das pontas sao altos e entrariam nos bolos
        if (meio > 2.7f) foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>()) if (r.gameObject.name == "GinghamCloth" || r.gameObject.name == "TinTray") r.enabled = false;
        // os bolos prontos saem andando por um piso invisivel que so tinha a largura dos 4 lugares: os das pontas ficavam presos e a rodada nunca mais comecava
        int pisos = 0;
        foreach (var k in UnityEngine.Object.FindObjectsOfType<NavMeshDynamicSourceCollector>())
            if (k.m_ObjectToUse == NavMeshDynamicSourceCollector.ObjectToUse.Box) { var q = k.m_BoxBounds; k.m_BoxBounds = new Bounds(q.center, new Vector3(Mathf.Max(q.size.x, 4 * (meio + .9f)), q.size.y, q.size.z)); k.SetDirty(); pisos++; }
        presos = 0; new GameObject("CB10_Quadros").AddComponent<CB10Quadros>().nome = "Rechear"; Log("Rechear: piso alargado em " + pisos);
        Log("Rechear: 4 -> " + n + " lugares, tamanho " + bolo); return true;
    }
    static Transform Copia(Transform t) { var g = new GameObject(t.name + "_CB10").transform; g.SetParent(t.parent, false); g.position = t.position; g.rotation = t.rotation; return g; }
    // o tamanho so vale enquanto a mesa desta partida tiver os lugares extras
    static float Lugar() { var d = GameModeDataModule<DecoratingGameModeDataModule>.Instance; return d != null && d.CakeSpawnLocationPerPlayer != null && d.CakeSpawnLocationPerPlayer.Length > 4 ? bolo : 1; }
    // antes de o bolo cair: tamanho do lugar e o pedaco de chao em que o bico daquele jogador anda
    public static void BoloCai(DecoratingCake c)
    {
        try
        {
            float e = Lugar(); c.transform.localScale = new Vector3(e, e, e); if (c.CurrentOwner == null) return;
            if (e < .99f) c.m_NavMeshComponent.m_Mesh = Folga(c.m_NavMeshComponent.m_Mesh, e); else foreach (var k in folga) if (k.Value == c.m_NavMeshComponent.m_Mesh) { c.m_NavMeshComponent.m_Mesh = k.Key; break; }
            c.m_NavMeshComponent.m_Area = NavMesh.GetAreaFromName("P" + (Mod(c.CurrentOwner.PlayerIndex, 4) + 1) + "Only");
        }
        catch (Exception e) { Erro("BoloCai", e); }
    }
    // a beira que o bico nao alcanca tem largura fixa (10 cm); no bolo menor ela comeria quase metade, entao a area cresce para compensar
    static readonly Dictionary<Mesh, Mesh> folga = new Dictionary<Mesh, Mesh>(); static float folgaE;
    static Mesh Folga(Mesh m, float e)
    {
        if (m == null || folga.ContainsValue(m) && folgaE == e) return m; Mesh o = m; foreach (var k in folga) if (k.Value == m) o = k.Key;
        if (folgaE != e) { folga.Clear(); folgaE = e; }
        Mesh n; if (folga.TryGetValue(o, out n) && n != null) return n;
        const float R = .42f; float s = (e * (R - .1f) + .1f) / (e * R); var v = o.vertices; for (int i = 0; i < v.Length; i++) v[i] = new Vector3(v[i].x * s, v[i].y, v[i].z * s);
        n = new Mesh(); n.vertices = v; n.triangles = o.triangles; n.RecalculateBounds(); folga[o] = n; return n;
    }
    // nenhum bolo pode segurar a rodada: se empacar no caminho, sai da mesa assim mesmo
    static int presos;
    public static void BoloAnda(DecoratingCake c)
    {
        if (c.CurrentState != DecoratingCake.State.MovingAway || c.StateDuration < 5f || c.CurrentOwner == null) return;
        try { if (presos++ < 3) Log("Rechear: bolo do P" + (c.CurrentOwner.PlayerIndex + 1) + " empacou, retirado"); c.ReturnToPool(); } catch (Exception e) { Erro("BoloAnda", e); }
    }
    public static void Granulado(AgentTreeData d) { CB10Granulado.Escolher(d); }
    public static void Fondue(SkewerTargetSpawner s) { CB10Fondue.Montar(s); }
    public static bool FinalEvento(TournamentResultState s, int id) { return CB10Apresenta.Evento(s, id); }
    public static bool FinalSom(WwiseEventList l) { return CB10Apresenta.Som(l); }
    public static void FinalCor(PlayerResultPlate p, TastyPlayerInfo j) { CB10Apresenta.Cor(p, j); }
    public static void Loja(TournamentShoppingState e) { CB10Loja.Abrir(e); }
    // o jogo so tem frase para empate de dois, de tres ou de todos
    static void Empate(EndMatchMenu m, List<TastyPlayerInfo> v)
    {
        if (v == null || (UnityEngine.Object)m.m_WinnerText == null || v.Count < 4 || v.Count >= Sistema().GetPlayingPlayersCount()) return;
        m.m_WinnerText.text = L("Empate entre {0} jogadores!", "{0}-way tie!").Replace("{0}", v.Count.ToString()); Log("tela final: empate entre " + v.Count);
    }
    public static void Prato(AgentTreeData d) { CB10Equilibrio.Prato(d); }
    public static int[] Vagas() { return CB10Controles.Vagas(); }
    public static void ControleAntes(ControllerAssignmentElement e) { try { CB10Controles.Antes(e); } catch (Exception x) { Erro("ControleAntes", x); } }
    public static void ControleDepois(ControllerAssignmentElement e, int[] v) { try { CB10Controles.Depois(e, v); } catch (Exception x) { Erro("ControleDepois", x); } }
    public static void ControleLinhas(OptionsMenu.DeviceAssignmentSubMenu s) { try { CB10Controles.Linhas(s); } catch (Exception x) { Erro("ControleLinhas", x); } }
    public static int Quarto(int i) { return Mod(i, 4); }
    // mira e saco do Rechear no tamanho do lugar e na cor de cada um
    public static void Confeiteiro(DecoratingAimController a)
    {
        try
        {
            float bolo = Lugar();
            a.m_DefaultMaxMoveSpeed *= bolo; a.m_Acceleration *= bolo; a.AimCursorInstance.transform.localScale = a.AimCursorInstance.transform.localScale * Mathf.Lerp(1, bolo, .8f);
            var b = a.PipingBagInstance; b.m_CollisionHeight *= bolo; b.transform.localScale = b.transform.localScale * bolo;
            if (a.m_PlayerDataModule.PlayerInfo.PlayerIndex < 4 || b.m_Renderer == null) return;
            Color c = a.m_PlayerDataModule.PlayerInfo.PlayerColor; var m = new Material(b.m_MaterialPerPlayerIndex[0]); m.SetColor(Shader.PropertyToID("_Color"), c); m.SetColor(Shader.PropertyToID("_AdditionalFresnelHighColor"), Color.Lerp(c, Color.white, .5f)); b.m_Renderer.sharedMaterial = m;
        }
        catch (Exception e) { Erro("Confeiteiro", e); }
    }
    static void Tamanhos(float e)
    {
        try { var cs = Sistema(); if (cs != null) foreach (var p in cs.PlayersParty.Players) if (p.IsSpawned) p.PlayerDataModule.transform.localScale = new Vector3(e, e, e); }
        catch (Exception x) { Erro("Tamanhos", x); }
    }
    // o Rechear agora tem lugar para todos: volta ao torneio
    public static void Disponiveis(TournamentData d)
    {
        try
        {
            var cs = Sistema();
            int n = 0;
            foreach (var p in cs.PlayersParty.Players) if (p.IsReadyForGame() || p.IsTakingPartInGame()) n++;
            foreach (var g in GameSystemSingleton<GameModeDatabase>.Instance.m_ElementList) if (g.GameModeClassName == "DecoratingGameMode") g.IsAvailableForTournament = n <= Max;
        }
        catch (Exception e) { Erro("Disponiveis", e); }
    }
    static float Ang(SpawnPoint s, Vector3 c) { var d = s.transform.position - c; return Mathf.Atan2(d.z, d.x); }

    // ---------- tela de escolha: parte 2D ----------
    const float ESC = .42f;
    // com os doces novos sobrava um sozinho na linha de baixo: encolhe so o necessario para caber tudo numa fila
    static void UmaFila(CharacterSelectMenu m)
    {
        try
        {
            var g = m.m_CakeSelectIconsParent == null ? null : m.m_CakeSelectIconsParent.GetComponent<GridLayoutGroup>();
            if (g == null) return;
            int n = 0; foreach (var c in GameSystemSingleton<CakeCharacterDatabase>.Instance.m_ElementList) if (c.Enabled) n++;
            float w = ((RectTransform)g.transform).rect.width; if (w < 100) w = 1920;
            const float E = 10; float c2 = Mathf.Min(180, (w * .97f - (n - 1) * E) / n);
            if (n * 195 - 15 <= w) return;
            g.spacing = new Vector2(E, 0); g.cellSize = new Vector2(c2, c2);
            Log("tela de escolha: " + n + " doces numa fila, " + (int)c2 + " de lado");
        }
        catch (Exception e) { Erro("UmaFila", e); }
    }
    public static void Menu(CharacterSelectMenu m)
    {
        Doces();
        try
        {
            UmaFila(m);
            var d = m.m_PlayerCharacterSelectData;
            if (Max <= 4 || d == null || d.Length != 4) return;
            var pai = (RectTransform)d[0].transform.parent;
            float larg = pai.rect.width > 10 ? pai.rect.width : 1700, alt = pai.rect.height > 10 ? pai.rect.height : 550;
            var grupo = pai.GetComponent<HorizontalLayoutGroup>();
            if (grupo != null) grupo.enabled = false;
            var novo = new PlayerCharacterSelectData[Max];
            for (int i = 0; i < Max; i++)
            {
                if (i < 4) { novo[i] = d[i]; continue; }
                var go = UnityEngine.Object.Instantiate(d[i % 4].gameObject, pai);
                go.name = "PlayerSlot_P" + (i + 1);
                novo[i] = go.GetComponent<PlayerCharacterSelectData>();
                var cur0 = d[i % 4].m_CharacterSelectCursor;
                var cur = UnityEngine.Object.Instantiate(cur0.gameObject, cur0.transform.parent);
                cur.name = "Cursor_P" + (i + 1);
                foreach (var im in cur.GetComponentsInChildren<Image>(true))
                {
                    if (im.name == "CursorImageHover") Por(im, i, 0);
                    else if (im.name == "CursorImageConfirm") Por(im, i, 1);
                }
                novo[i].m_CharacterSelectCursor = cur.GetComponent<CakeSelectCursorController>();
            }
            float cel = larg / Max, w0 = larg / 4, esc = Mathf.Min(1f, ESC * 10f / Max);
            for (int i = 0; i < Max; i++)
            {
                var r = (RectTransform)novo[i].transform;
                Caber(novo[i].m_CharacterNameText);
                r.anchorMin = r.anchorMax = Vector2.zero;
                r.pivot = Vector2.zero;
                r.sizeDelta = new Vector2(w0, alt);
                r.localScale = new Vector3(esc, esc, 1);
                r.anchoredPosition = new Vector2(i * cel + (cel - w0 * esc) / 2, (1 - esc) * alt * .28f);
            }
            m.m_PlayerCharacterSelectData = novo;
            Log("menu: " + novo.Length + " vagas, largura " + larg);
        }
        catch (Exception e) { Erro("Menu", e); }
    }

    // ---------- tela de escolha: pratos 3D ----------
    static Transform Achar(Transform t, Transform velho, Transform novo)
    {
        if (t == null) return null;
        if (t == velho) return novo;
        if (t.parent == null) return null;
        var p = Achar(t.parent, velho, novo);
        if (p == null) return null;
        for (int i = 0; i < t.parent.childCount; i++) if (t.parent.GetChild(i) == t) return i < p.childCount ? p.GetChild(i) : null;
        return null;
    }
    static T Comp<T>(T c, Transform velho, Transform novo) where T : Component
    {
        if ((UnityEngine.Object)c == null) return null;
        var t = Achar(c.transform, velho, novo);
        return t == null ? null : t.GetComponent<T>();
    }
    static AnchorableParticles Part(AnchorableParticles p, Transform v, Transform n)
    {
        if (p == null) return null;
        return new AnchorableParticles { Prefab = p.Prefab, Anchor = Achar(p.Anchor, v, n) };
    }
    public static void Pratos(CharacterSelectMapDataModule m)
    {
        try
        {
            var s = m.m_SelectedCharacterSlots;
            if (Max <= 4 || s == null || s.Length != 4) return;
            Vector3 a = s[0].SlotParent.position, b = s[3].SlotParent.position, passo = (b - a) / 3f;
            Vector3 centro = (a + b) * .5f;
            float esc = Mathf.Min(1f, ESC * 10f / Max);
            var novo = new SelectedCharacterSlot[Max];
            var desvio = new Vector3[4];
            for (int i = 0; i < 4; i++) desvio[i] = s[i].FlagParent.position - s[i].SlotParent.position;
            for (int i = 0; i < Max; i++)
            {
                var o = s[i % 4];
                if (i < 4) { novo[i] = o; continue; }
                Transform sp = UnityEngine.Object.Instantiate(o.SlotParent.gameObject, o.SlotParent.parent).transform;
                Transform fp = UnityEngine.Object.Instantiate(o.FlagParent.gameObject, o.FlagParent.parent).transform;
                Color cor = extras[i - 4];
                novo[i] = new SelectedCharacterSlot
                {
                    SlotParent = sp, FlagParent = fp,
                    DisabledMaterial = o.DisabledMaterial, BotMaterial = o.BotMaterial,
                    EnabledMaterial = Tinta(o.BotMaterial, cor),
                    SlotRenderer = Comp(o.SlotRenderer, o.SlotParent, sp),
                    FlagRenderer = Comp(o.FlagRenderer, o.FlagParent, fp),
                    NameText = Comp(o.NameText, o.FlagParent, fp),
                    OnlinePlayerNameText = null,
                    SlotLocation = Achar(o.SlotLocation, o.SlotParent, sp),
                    PlateStartRotatingSoundEvent = o.PlateStartRotatingSoundEvent,
                    PlateStopRotatingSoundEvent = o.PlateStopRotatingSoundEvent,
                    RemoveCharacterSoundEvent = o.RemoveCharacterSoundEvent,
                    SpawnParticles = Part(o.SpawnParticles, o.SlotParent, sp),
                    DestroyParticles = Part(o.DestroyParticles, o.SlotParent, sp)
                };
            }
            for (int i = 0; i < Max; i++)
            {
                var x = novo[i];
                Vector3 pos = centro + passo * ((i - (Max - 1) / 2f) * 4f / Max);
                Caber(x.NameText);
                x.SlotParent.position = pos;
                x.FlagParent.position = pos + desvio[i % 4] * esc;
                x.SlotParent.localScale = x.SlotParent.localScale * esc;
                x.FlagParent.localScale = x.FlagParent.localScale * esc;
                if (x.SlotRenderer == null || x.SlotLocation == null || (UnityEngine.Object)x.NameText == null) Log("prato " + i + " incompleto");
            }
            m.m_SelectedCharacterSlots = novo;
            Log("pratos: " + novo.Length);
        }
        catch (Exception e) { Erro("Pratos", e); }
    }
    static Material Tinta(Material m, Color c)
    {
        if (m == null) return null;
        var n = new Material(m);
        if (n.HasProperty("_Color")) n.SetColor("_Color", c);
        return n;
    }
    // o boneco precisa acompanhar o tamanho do prato
    public static void Tamanho(GameObject boneco, GameObject modelo)
    {
        try { if (boneco != null && modelo != null) boneco.transform.localScale = modelo.transform.localScale; }
        catch (Exception e) { Erro("Tamanho", e); }
    }

    // ---------- fim de partida ----------
    public static void Perdedores(VictoryMapDataModule v)
    {
        try
        {
            var a = v.m_OtherPlayersAnchors;
            if (a == null || a.Length == 0 || a.Length >= Max - 1) return;
            int n0 = a.Length;
            var L = new List<VictoryMapDataModule.PlayerModelAnchors>(a);
            while (L.Count < Max - 1)
            {
                int k = L.Count;
                Transform o = a[k % n0].AnchorLocation;
                var x = new VictoryMapDataModule.PlayerModelAnchors();
                if (o != null)
                {
                    var t = UnityEngine.Object.Instantiate(o.gameObject, o.parent).transform;
                    t.position = o.position - o.forward * (.8f * (k / n0)) + o.right * (.45f * ((k / n0) % 2 == 1 ? 1 : -1));
                    x.AnchorLocation = t;
                }
                L.Add(x);
            }
            v.m_OtherPlayersAnchors = L.ToArray();
            Log("lugares dos perdedores: " + n0 + " -> " + L.Count);
        }
        catch (Exception e) { Erro("Perdedores", e); }
    }
    public static void Torneio(TournamentModeDataModule t)
    {
        try
        {
            var L = t.DecorationPlateInstances;
            if (L == null || L.Count < 2 || L.Count >= Max) return;
            CB10Apresenta.Arrumar(t);
            int n0 = L.Count;
            Vector3 passo = L[n0 - 1].transform.position - L[n0 - 2].transform.position;
            while (L.Count < Max)
            {
                var go = UnityEngine.Object.Instantiate(L[n0 - 1].gameObject, L[n0 - 1].transform.parent);
                go.transform.position = L[n0 - 1].transform.position + passo * (L.Count - n0 + 1);
                L.Add(go.GetComponent<PlayerResultPlate>());
            }
            Log("pratos do torneio: " + n0 + " -> " + L.Count);
        }
        catch (Exception e) { Erro("Torneio", e); }
    }

    // ---------- placares centralizados ----------
    static void Alinhar(Transform barra, float larg, float passoMax, float icone)
    {
        try
        {
            var L = new List<RectTransform>();
            for (int i = 0; i < barra.childCount; i++)
            {
                var c = barra.GetChild(i);
                var h = c.GetComponent<TastyHUDElement>();
                if (h != null && h.m_AttachedPlayerInfo != null && c.gameObject.activeSelf) L.Add((RectTransform)c);
            }
            var g = barra.GetComponent<HorizontalLayoutGroup>();
            if (L.Count <= 4)
            {
                if (g != null && !g.enabled) { g.enabled = true; barra.localScale = Vector3.one; }
                return;
            }
            if (g != null) g.enabled = false;
            float passo = Mathf.Min(passoMax, larg / L.Count), esc = Mathf.Min(1f, passo / icone);
            barra.localScale = new Vector3(esc, esc, 1);
            for (int i = 0; i < L.Count; i++)
            {
                L[i].anchorMin = L[i].anchorMax = L[i].pivot = new Vector2(.5f, .5f);
                L[i].anchoredPosition = new Vector2((i - (L.Count - 1) * .5f) * passo / esc, 0);
            }
        }
        catch (Exception e) { Erro("Alinhar", e); }
    }
    public static void AlinharJogo(MonoBehaviour b) { Alinhar(b.transform, 1550, 170, 125); }
    public static void AlinharFim(MonoBehaviour b)
    {
        var r = (RectTransform)b.transform;
        var L = new List<RectTransform>();
        for (int i = 0; i < r.childCount; i++)
        {
            var h = r.GetChild(i).GetComponent<TastyHUDElement>();
            if (h != null && h.m_AttachedPlayerInfo != null && r.GetChild(i).gameObject.activeSelf) L.Add((RectTransform)r.GetChild(i));
        }
        var g = r.GetComponent<HorizontalLayoutGroup>();
        if (L.Count <= 4) { if (g != null && !g.enabled) { g.enabled = true; r.localScale = Vector3.one; } return; }
        if (g != null) g.enabled = false;
        float passo = Mathf.Min(170, 960f / (L.Count - 1)), esc = Mathf.Min(1f, passo / 165f);
        r.localScale = new Vector3(esc, esc, 1);
        for (int i = 0; i < L.Count; i++)
        {
            L[i].anchorMin = L[i].anchorMax = new Vector2(0, .5f);
            L[i].pivot = new Vector2(.5f, .5f);
            L[i].anchoredPosition = new Vector2((85 + i * passo - r.anchoredPosition.x) / esc, 0);
        }
    }

    // ---------- moedas do torneio ----------
    // 10 jogadores: 10, 9, 8 ... 1. Empatados recebem o mesmo.
    public static int Premio(List<TastyPlayerInfo> lista, TastyPlayerInfo quem)
    {
        int n = lista.Count, pos = 0;
        if (PombaoGameMode.perdeu) return 2;      // perderam juntos: so uma lembrancinha
        if (n < 2) return 7;
        float maior = Mathf.Max(7, n), menor = n <= 6 ? 2 : 1;
        for (int i = 0; i < n; i++)
        {
            if (i > 0 && Mathf.CeilToInt(lista[i].CurrentScore) != Mathf.CeilToInt(lista[i - 1].CurrentScore)) pos = i;
            if (lista[i] == quem) return Mathf.Max(1, Mathf.FloorToInt(maior - (maior - menor) * pos / (n - 1) + .5f));
        }
        return 0;
    }

    // ---------- bandeiras da votacao ----------
    static AttachmentSlot[] MaisBandeiras(AttachmentSlot[] a)
    {
        if (a == null || a.Length != 4 || Max <= 4) return a;
        var L = new List<AttachmentSlot>(a);
        Vector3 passo = (a[3].transform.localPosition - a[0].transform.localPosition) / 3f;
        // completa a coluna para cima e, no fim, uma para baixo
        for (int k = 1; L.Count < Max; k++)
        {
            bool baixo = k > 5;
            var o = baixo ? a[3] : a[0];
            var go = UnityEngine.Object.Instantiate(o.gameObject, o.transform.parent);
            go.transform.localPosition = baixo ? a[3].transform.localPosition + passo * (k - 5) : a[0].transform.localPosition - passo * k;
            go.transform.localRotation = a[k % 4].transform.localRotation;
            L.Add(go.GetComponent<AttachmentSlot>());
        }
        return L.ToArray();
    }
    public static void Bandeiras(TournamentVoteDisplay v)
    {
        try
        {
            v.m_LeftSideAttachment.AttachmentSlotAnchors = MaisBandeiras(v.m_LeftSideAttachment.AttachmentSlotAnchors);
            v.m_RightSideAttachment.AttachmentSlotAnchors = MaisBandeiras(v.m_RightSideAttachment.AttachmentSlotAnchors);
        }
        catch (Exception e) { Erro("Bandeiras", e); }
    }

    // ---------- cenas de abertura ----------
    static readonly Vector3[] fila = { new Vector3(.5f, 0, -.95f), new Vector3(.5f, 0, -.95f), new Vector3(.5f, 0, -.95f), new Vector3(-.5f, 0, -1.9f), new Vector3(0, 0, -1.9f), new Vector3(0, 0, -1.9f) };
    static readonly int[] guia = { 0, 1, 2, 3, 1, 2 };
    public static void Cena(Cutscene c)
    {
        CB10Apresenta.Cena(c);
        try
        {
            var t = c.m_PlayersTargetPerIndex;
            if (Max <= 4 || !c.m_InvolvePlayers) return;
            var cs = Sistema();
            if (cs != null) foreach (var p in cs.PlayersParty.Players)
                    if (p.IsSpawned && p.CakeModel != null && p.CakeModel.gameObject.GetComponent<CB10Passos>() == null) p.CakeModel.gameObject.AddComponent<CB10Passos>();
            if (t != null && t.Length == 4)
            {
                var L = new List<Transform>(t);
                for (int i = 4; i < Max; i++)
                {
                    var go = new GameObject("CB10_Alvo" + (i + 1));
                    go.transform.SetParent(t[guia[i - 4]], false);
                    go.transform.localPosition = fila[i - 4];
                    L.Add(go.transform);
                }
                c.m_PlayersTargetPerIndex = L.ToArray();
                Log("cena " + c.name + ": alvos 4 -> " + L.Count);
            }
            if (c.m_PlayersTargetPerIndex == null || c.m_PlayersTargetPerIndex.Length < 5 || cs == null) return;
            for (int i = 4; i < Max && i < cs.PlayersParty.Players.Count; i++)
            {
                var p = cs.PlayersParty.Players[i];
                var q = cs.PlayersParty.Players[guia[i - 4]];
                if (!p.IsSpawned || !q.IsSpawned || p.CakeModel == null || q.CakeModel == null) continue;
                var x = p.CakeModel.gameObject.GetComponent<CB10Espelho>();
                if (x == null) x = p.CakeModel.gameObject.AddComponent<CB10Espelho>();
                if (x == null) { Log("espelho nao criado"); return; }
                x.Ligar(q.CakeModel, c);
            }
        }
        catch (Exception e) { Erro("Cena", e); }
    }

    // ---------- estatisticas finais do torneio ----------
    public static void Final(TournamentEndStatsGlobalDisplay d)
    {
        try
        {
            var L = d.m_PlayerDisplays;
            var cs = Sistema();
            if (L == null || L.Count == 0 || cs == null) return;
            int n = 0;
            foreach (var p in cs.PlayersParty.Players) if (p.IsReadyForGame()) n++;
            if (n <= 4 || n <= L.Count && L.Count <= 4) return;
            while (L.Count < n)
            {
                var o = L[L.Count % 4];
                var dono = o.transform.parent.name == "CB10_Quadro" ? o.transform.parent.parent : o.transform.parent;
                L.Add(UnityEngine.Object.Instantiate(o.gameObject, dono).GetComponent<TournamentEndStatsPlayerDisplay>());
            }
            var g = d.GetComponent<HorizontalLayoutGroup>();
            if (g != null) g.enabled = false;
            float passo = Mathf.Min(420, 1860f / n), esc = Mathf.Min(1f, passo / 400f);
            for (int i = 0; i < L.Count; i++)
            {
                var r = (RectTransform)L[i].transform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                r.anchoredPosition = new Vector2((i - (n - 1) * .5f) * passo, 0);
                // o Animator pode mexer na escala do proprio quadro; por isso um pai intermediario
                if (r.parent.name != "CB10_Quadro")
                {
                    var pai = new GameObject("CB10_Quadro").AddComponent<RectTransform>();
                    pai.SetParent(r.parent, false);
                    pai.anchorMin = pai.anchorMax = pai.pivot = new Vector2(.5f, .5f);
                    pai.sizeDelta = Vector2.zero;
                    r.SetParent(pai, false);
                }
                var q = (RectTransform)r.parent;
                q.anchoredPosition = new Vector2((i - (n - 1) * .5f) * passo, 0);
                q.localScale = new Vector3(esc, esc, 1);
                r.anchoredPosition = Vector2.zero;
            }
            Log("quadros finais: " + L.Count);
        }
        catch (Exception e) { Erro("Final", e); }
    }

    // ---------- bandeirinha de papel (votacao e final) na cor de quem passa do quarto ----------
    static readonly Dictionary<string, Texture2D> papeis = new Dictionary<string, Texture2D>();
    // bandeiras.dat: dois moldes de 256 por 256 (jogador e bot), com a parte pintada e o quanto o risco e branco
    static Texture2D Papel(Texture o, Color c)
    {
        string k = o.name + "/" + c.ToString(); Texture2D t;
        if (papeis.TryGetValue(k, out t) && t != null) return t;
        const int N = 256; var b = new byte[N * N * 2]; var bege = new Color(.925f, .784f, .655f);
        using (Stream s = new FileStream(Application.streamingAssetsPath + "/CakeBash10/bandeiras.dat", FileMode.Open, FileAccess.Read)) { if (o.name.Contains("BOTS")) s.Seek(b.Length, SeekOrigin.Begin); b = CB10Pecas.Bytes(s, b.Length); }
        var p = new Color[N * N];
        for (int i = 0; i < p.Length; i++) p[i] = Color.Lerp(bege, Color.Lerp(c, Color.white, b[i * 2 + 1] / 255f), b[i * 2] / 255f);
        t = new Texture2D(N, N, TextureFormat.RGBA32, true); t.SetPixels(p); t.Apply(); t.wrapMode = TextureWrapMode.Clamp; UnityEngine.Object.DontDestroyOnLoad(t);
        papeis[k] = t; return t;
    }
    public static void PintarPapel(Transform raiz, Color c)
    {
        foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
        {
            var m = r.sharedMaterial; if (m == null || !m.HasProperty("_MainTex")) continue;
            var o = m.GetTexture(Shader.PropertyToID("_MainTex")); if (o == null || !o.name.StartsWith("VoteFlags")) continue;
            var n = new Material(m); n.SetTexture(Shader.PropertyToID("_MainTex"), Papel(o, c)); r.sharedMaterial = n;
        }
    }
    public static void CorVoto(VoteFlag f, TastyPlayerInfo j)
    {
        try { if (f != null && j != null && j.PlayerIndex >= 4) { PintarPapel(f.transform, j.PlayerColor); Log("bandeira da votacao: jogador " + (j.PlayerIndex + 1)); } }
        catch (Exception e) { Erro("CorVoto", e); }
    }
    // ---------- nome na bandeirinha ----------
    static void Caber(TMPro.TMP_Text t)
    {
        if ((UnityEngine.Object)t == null || t.enableAutoSizing) return;
        float f = t.fontSize;
        t.fontSizeMax = f;
        t.fontSizeMin = f * .3f;
        t.enableWordWrapping = true;
        t.enableAutoSizing = true;
    }

    // ---------- desenhos ----------
    class Img { public int w, h; public Color[] p; }
    static Img[] arte;
    static readonly Dictionary<int, Texture2D> feitos = new Dictionary<int, Texture2D>();
    static void CarregarArte()
    {
        if (arte != null) return;
        var L = new List<Img>();
        using (Stream s = typeof(CB10).Assembly.GetManifestResourceStream("arte.dat"))
        {
            byte[] cab = new byte[8];
            while (Ler(s, cab))
            {
                var g = new Img { w = cab[0] | cab[1] << 8, h = cab[4] | cab[5] << 8 };
                byte[] b = new byte[g.w * g.h * 4];
                Ler(s, b);
                g.p = new Color[g.w * g.h];
                for (int i = 0; i < g.p.Length; i++) g.p[i] = new Color(b[i * 4] / 255f, b[i * 4 + 1] / 255f, b[i * 4 + 2] / 255f, b[i * 4 + 3] / 255f);
                L.Add(g);
            }
        }
        arte = L.ToArray();
        Log("desenhos: " + arte.Length);
    }
    static bool Ler(Stream s, byte[] b)
    {
        int n = 0;
        while (n < b.Length) { int k = s.Read(b, n, b.Length - n); if (k <= 0) return false; n += k; }
        return true;
    }
    // tipo: 0 cursor, 1 confirmado, 2 cabeca, 3 cabeca bot, 4 placar, 5 placar bot, 6 colocacao
    static Texture2D Arte(int jogador, int tipo)
    {
        CarregarArte();
        int k = (jogador - 4) * 7 + tipo;
        Texture2D t;
        if (feitos.TryGetValue(k, out t) && t != null) return t;
        var g = arte[k];
        t = new Texture2D(g.w, g.h, TextureFormat.RGBA32, false);
        t.SetPixels(g.p);
        t.Apply();
        UnityEngine.Object.DontDestroyOnLoad(t);
        feitos[k] = t;
        return t;
    }
    // troca a figura do jogo pela nossa quando o jogador e o 5o em diante
    static void Por(Image img, int indice, int tipo)
    {
        if (iconesDesligados || (UnityEngine.Object)img == null) return;
        try
        {
            RawImage r = null;
            Transform f = null;
            for (int i = 0; i < img.transform.childCount; i++) if (img.transform.GetChild(i).name == "CB10") f = img.transform.GetChild(i);
            if (f != null) r = f.GetComponent<RawImage>();
            if (indice < 4 || indice > 9)
            {
                if (r != null) { f.gameObject.SetActive(false); img.enabled = true; }
                return;
            }
            if (r == null)
            {
                var go = new GameObject("CB10");
                f = go.AddComponent<RectTransform>();
                f.SetParent(img.transform, false);
                go.layer = img.gameObject.layer;
                r = go.AddComponent<RawImage>();
                r.raycastTarget = false;
            }
            var rt = (RectTransform)f;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
            rt.pivot = new Vector2(.5f, .5f);
            rt.anchoredPosition = Vector2.zero;
            r.texture = Arte(indice, tipo);
            r.color = img.color;
            f.gameObject.SetActive(true);
            img.enabled = false;
        }
        catch (Exception e) { iconesDesligados = true; Erro("Por", e); }
    }
    static void Por(Image img, TastyPlayerInfo p, int tipo) { if (p != null) Por(img, p.PlayerIndex, p.IsBot ? tipo + 1 : tipo); }
    public static void Icone(InGamePlayerIcon x, TastyPlayerInfo p) { Por(x.m_IndicatorImage, p, 2); }
    public static void Icone(InGamePlayerScoreIconHUDElement x) { Por(x.m_PlayerIndicatorImage, x.m_AttachedPlayerInfo, 4); }
    public static void Icone(GenericPlayerScoreIconHUDElement x) { Por(x.m_PlayerIndicatorImage, x.m_AttachedPlayerInfo, 4); }
    public static void Icone(PlayerScoreIcon x) { Por(x.m_PlayerIndicatorImage, x.m_AttachedPlayerInfo, 4); }
    public static void Colocacao(RankOnlyEndScreenPlayerScoreIcon x, int rank) { Por(x.m_RankIconImage, rank, 6); }
}

// durante as cenas, do 5o em diante o boneco repete a pose do colega da frente
public class CB10Espelho : MonoBehaviour
{
    Transform[] de, para;
    Cutscene cena; public float ate;
    public void Ligar(CakeModel modelo, Cutscene c)
    {
        cena = c; ate = 0;
        var meu = GetComponent<CakeModel>();
        var a = new Dictionary<string, Transform>();
        foreach (var b in modelo.m_SkinnedMeshRenderer.bones) if (b != null) a[b.name] = b;
        var x = new List<Transform>();
        var y = new List<Transform>();
        foreach (var b in meu.m_SkinnedMeshRenderer.bones)
        {
            Transform o;
            if (b != null && a.TryGetValue(b.name, out o)) { x.Add(o); y.Add(b); }
        }
        de = x.ToArray();
        para = y.ToArray();
        enabled = true;
    }
    void LateUpdate()
    {
        if (cena == null || Cutscene.CurrentPlayingCutscene != cena || de == null || ate > 0 && Time.time > ate) { enabled = false; return; }
        for (int i = 0; i < de.Length; i++)
        {
            if (de[i] == null || para[i] == null) { enabled = false; return; }
            para[i].localPosition = de[i].localPosition;
            para[i].localRotation = de[i].localRotation;
        }
    }
}

// som de passo so para quem esta andando de verdade: na cena da loja, quem copia a pose de outro ou nao consegue
// chegar no lugar marcado ficava "andando parado" por baixo, com o som ligado
public class CB10Passos : MonoBehaviour
{
    CharacterFootstepEffects som; CB10Espelho copia; Vector3 antes; float parado; bool calou;
    void Start() { som = GetComponentInChildren<CharacterFootstepEffects>(true); antes = transform.position; }
    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0 || som == null) return;
        Vector3 v = transform.position - antes; v.y = 0; antes = transform.position;
        parado = v.magnitude / dt < .25f ? parado + dt : 0;
        if (copia == null) copia = GetComponent<CB10Espelho>();
        bool toca = parado < .15f && !(copia != null && copia.enabled);
        if (som.enabled != toca) som.enabled = toca;
        if (!toca && !calou && parado > 1 && Cutscene.CurrentPlayingCutscene != null) { calou = true; CB10.Aviso("passos: calou um doce parado na cena"); }
    }
}

// aplica o tamanho da partida em cada doce que nasce (e tambem em quem volta depois de cair)
public class CB10Espaco : MonoBehaviour
{
    static CB10Espaco atual;
    readonly HashSet<TastyPlayerDataModule> feitos = new HashSet<TastyPlayerDataModule>();
    void Awake() { if (atual != null) Destroy(atual.gameObject); atual = this; Update(); }
    public static void Fim() { if (atual != null) Destroy(atual.gameObject); atual = null; }
    void Update()
    {
        var cs = CB10.Sistema();
        if (cs == null) return;
        foreach (var p in cs.PlayersParty.Players)
        {
            if (!p.IsSpawned || p.PlayerDataModule == null || !feitos.Add(p.PlayerDataModule)) continue;
            float e = CB10.tamanho;
            p.PlayerDataModule.transform.localScale = new Vector3(e, e, e);
            // o passo encolhe menos que o corpo, para o jogo nao ficar lento
            if (p.PlayerDataModule.MovementController != null) p.PlayerDataModule.MovementController.AddSpeedMultiplier(1 - (1 - e) * .35f, this);
        }
    }
}

// mede a fluidez de uma partida para o registro
public class CB10Quadros : MonoBehaviour
{
    public string nome; int n, lentos; float t, pior, quando;
    void Update() { float u = Time.unscaledDeltaTime; if (u > 1 || t == 0 && n++ < 30) return; if (t == 0) n = 0; n++; t += u; if (u > .04f) lentos++; if (u > pior) { pior = u; quando = t; } }
    void OnDestroy() { if (t > 1) CB10.Aviso(nome + ": " + (int)(n / t) + " quadros por segundo em media, " + lentos + " engasgos, pior " + (int)(pior * 1000) + " ms aos " + (int)quando + "s"); }
}
