using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Rodadas em equipes: em todo torneio, de uma ate a metade das partidas rosas (sorteadas) sao jogadas por dois times.
// Vale para qualquer modo: colegas nao se machucam e o time soma os pontos.
public static class CB10Times
{
    public static bool ligado;
    public static int modo = 1;                 // 0 nunca, 1 uma rodada por torneio, 2 sempre
    static readonly int[] time = new int[16];
    public static bool receita;                 // ligado na tela de receitas, para as partidas avulsas
    static int rosas; static readonly HashSet<int> plano = new HashSet<int>();
    static TournamentData torneio;
    static int rodada;
    static CB10Placar placar;
    public static readonly string[] nome = { "Morango", "Mirtilo" };
    static readonly Color[] cor = { new Color(1f, .24f, .36f), new Color(.20f, .56f, 1f) };
    static Texture2D anel;

    static T Sis<T>() where T : GameSystem { return Singleton<GameSystemsManager>.Exists ? Singleton<GameSystemsManager>.Instance.GetGameSystem<T>() : null; }
    public static int Time(TastyPlayerInfo p) { return ligado && p != null && p.PlayerIndex >= 0 && p.PlayerIndex < 16 ? time[p.PlayerIndex] : -1; }
    public static Color Cor(TastyPlayerInfo p, Color c) { int t = Time(p); return t < 0 ? c : cor[t]; }

    // chamado assim que o modo da rodada e criado
    public static void Inicio(TastyMatchSystem ms) { Sortear(ms); PintaTudoGameMode.Cedo(); }
    static void Sortear(TastyMatchSystem ms)
    {
        ligado = false; anunciado = false; lider = -1; brilhou = -2; ordem.Clear(); aneis.Clear(); if (placar != null) UnityEngine.Object.Destroy(placar.gameObject);
        try
        {
            for (int i = 0; i < 16; i++) time[i] = -1;
            if (modo == 0 || ms.AttractMode || OnlineGameSystem.IsPlayingOnline || ms.CurrentGameMode is TutorialGameMode || ms.CurrentGameMode is PombaoGameMode) return;
            // so nos modos rosa: os roxos sao curtos e cada um por si
            var info = ms.CurrentGameModeInfo;
            if (info == null || info.Type != GameModeType.Main) return;
            var L = new List<TastyPlayerInfo>();
            foreach (var p in Sis<TastyCharacterSystem>().PlayersParty.Players) if (p.IsSpawned && p.PlayerIndex < 16) L.Add(p);
            if (L.Count < 4) return;
            if (modo == 1)
            {
                var ts = Sis<TastyTournamentSystem>();
                if (ts != null && ts.IsTournamentInProgress)
                {
                    if (!(ts.CurrentState is TournamentInGameState)) return;
                    var d = ts.CurrentTournamentData;
                    int i = ts.Settings.DefaultMatchCount - d.MatchCountLeft;
                    // no comeco do torneio ja fica sorteado quais partidas rosas serao em equipes: pelo menos uma, no maximo a metade
                    if (d != torneio)
                    {
                        torneio = d; rosas = 0; rodada = -1; plano.Clear(); int P = Mathf.Max(1, CB10.Rosas(ts)), K = UnityEngine.Random.Range(1, Mathf.Max(1, P / 2) + 1); var ids = new List<int>(); for (int k = 0; k < P; k++) ids.Add(k);
                        string q = ""; for (int k = 0; k < K; k++) { int x = UnityEngine.Random.Range(0, ids.Count); plano.Add(ids[x]); q += " " + (ids[x] + 1); ids.RemoveAt(x); }
                        CB10.Aviso("Equipes: neste torneio, partidas rosas em equipes:" + q + " de " + P);
                    }
                    if (i != rodada) { rodada = i; rosas++; }      // recomecar a mesma rodada nao conta de novo
                    if (!plano.Contains(rosas - 1)) return;
                }
                else if (!receita) return;
            }
            // sorteia; pessoas primeiro, para os bots completarem os dois lados
            for (int i = L.Count - 1; i > 0; i--) { int k = UnityEngine.Random.Range(0, i + 1); var x = L[i]; L[i] = L[k]; L[k] = x; }
            int vez = UnityEngine.Random.Range(0, 2);
            for (int volta = 0; volta < 2; volta++)
                foreach (var p in L) if (p.IsBot == (volta == 1)) { time[p.PlayerIndex] = vez; vez = 1 - vez; ordem.Add(p); }
            ligado = true;
            string s = "Equipes:";
            foreach (var p in L) { s += " P" + (p.PlayerIndex + 1) + "=" + nome[time[p.PlayerIndex]]; Marca(p); }
            CB10.Aviso(s); PintaTudoGameMode.CorDosTimes();
            placar = new GameObject("CB10_Placar").AddComponent<CB10Placar>();
        }
        catch (Exception e) { ligado = false; CB10.Aviso("Equipes: falha no sorteio: " + e); }
    }

    // anel da cor do time embaixo do doce
    static void Marca(TastyPlayerInfo p)
    {
        if (anel == null)
        {
            anel = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            var q = new Color[16384];
            for (int i = 0; i < q.Length; i++)
            {
                float x = (i % 128 - 63.5f) / 63.5f, y = (i / 128 - 63.5f) / 63.5f, r = Mathf.Sqrt(x * x + y * y);
                q[i] = new Color(1, 1, 1, Mathf.Clamp01((r - .76f) * 30f) * Mathf.Clamp01((.97f - r) * 30f));
            }
            anel.SetPixels(q); anel.Apply();
            UnityEngine.Object.DontDestroyOnLoad(anel);
        }
        Color c = cor[time[p.PlayerIndex]];
        var me = new Mesh();
        me.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1) };
        me.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        me.colors = new[] { c, c, c, c };
        me.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        var go = new GameObject("CB10_Time");
        go.transform.SetParent(p.PlayerDataModule.transform, false);
        go.transform.localPosition = new Vector3(0, .10f, 0);      // acima da tinta do Pinta Tudo
        go.transform.localScale = new Vector3(.66f, 1, .66f);
        go.AddComponent<MeshFilter>().sharedMesh = me;
        var r2 = go.AddComponent<MeshRenderer>();
        var m = new Material(Graphic.defaultGraphicMaterial);
        m.SetFloat(Shader.PropertyToID("unity_GUIZTestMode"), 4f);
        m.SetTexture(Shader.PropertyToID("_MainTex"), anel);
        m.renderQueue = 2940;
        r2.sharedMaterial = m;
        r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r2.receiveShadows = false;
        go.SetActive(false); aneis.Add(go);      // so aparece depois do sorteio na tela
    }
    public static void Desmarca(TastyPlayerDataModule d)
    {
        if (d == null) return;
        for (int i = d.transform.childCount - 1; i >= 0; i--) if (d.transform.GetChild(i).name == "CB10_Time") UnityEngine.Object.Destroy(d.transform.GetChild(i).gameObject);
    }

    public static bool Parceiros(TastyPlayerInfo a, TastyPlayerInfo b) { if (!ligado) return false; int t = Time(a); return t >= 0 && t == Time(b); }
    // colegas de time nao se machucam
    public static bool Amigo(CharacterHittable alvo, object quem)
    {
        if (!ligado && !PombaoGameMode.ativo || quem == null || alvo.m_PlayerDataModule == null) return false;
        var d = quem as TastyPlayerDataModule;
        if (d == null) { var ci = quem as CharacterInteraction; if (ci != null) d = ci.m_PlayerDataModule; }
        if (d == null || d == alvo.m_PlayerDataModule) return false;
        if (PombaoGameMode.ativo) return true;       // contra o chefao, todos sao do mesmo time
        int t = Time(d.PlayerInfo);
        return t >= 0 && t == Time(alvo.m_PlayerDataModule.PlayerInfo);
    }

    // media do time vezes o tamanho do maior time: justo tambem com times desiguais
    static void Pontos(out float a, out float b)
    {
        float s0 = 0, s1 = 0; int n0 = 0, n1 = 0;
        foreach (var p in Sis<TastyCharacterSystem>().PlayersParty.Players)
        {
            int t = Time(p);
            if (t == 0) { s0 += p.CurrentScore; n0++; } else if (t == 1) { s1 += p.CurrentScore; n1++; }
        }
        int m = Mathf.Max(n0, n1);
        a = n0 > 0 ? s0 / n0 * m : 0;
        b = n1 > 0 ? s1 / n1 * m : 0;
    }

    // ---------- placar e aviso ----------
    public static readonly List<TastyPlayerInfo> ordem = new List<TastyPlayerInfo>();     // na ordem em que o sorteio aparece
    static readonly List<GameObject> aneis = new List<GameObject>();
    static bool anunciado;
    public static int lider = -1;
    // segura a largada enquanto o sorteio passa na tela; no fim ele mesmo chama a largada
    public static bool Segurar(TastyMatchSystem ms)
    {
        if (!ligado || anunciado || ms.CurrentMatchState != TastyMatchSystem.MatchState.Starting) return false;
        anunciado = true;
        if (CB10Sorteio.Comecar(ms)) return true;
        Anunciado(); return false;
    }
    public static void Anunciado() { anunciado = true; foreach (var a in aneis) if (a != null) a.SetActive(true); aneis.Clear(); }
    // pontos do time; nos modos de eliminacao, quantos ainda estao em jogo (devolve true)
    public static bool Contagem(out int a, out int b)
    {
        var ms = Sis<TastyMatchSystem>(); a = b = 0; lider = -1;
        if (ms != null && ms.CurrentGameMode is ITimeAliveGameMode)
        {
            foreach (var p in Sis<TastyCharacterSystem>().PlayersParty.Players)
            {
                int t = Time(p); if (t < 0 || !p.IsSpawned || BrasaGameMode.Saiu(p)) continue;
                if (t == 0) a++; else b++;
            }
            if (a != b) lider = a > b ? 0 : 1;
            return true;
        }
        float x, y; Pontos(out x, out y); a = Mathf.CeilToInt(x); b = Mathf.CeilToInt(y);
        if (a != b) lider = a > b ? 0 : 1;
        return false;
    }
    // o brilho de quem esta na frente passa a ser do time inteiro
    static int brilhou = -2;
    public static void Brilhar()
    {
        if (lider == brilhou) return; brilhou = lider;
        foreach (var e in UnityEngine.Object.FindObjectsOfType<InGameWinnerEffect>()) Brilho(e);
    }
    public static bool Brilho(InGameWinnerEffect e)
    {
        if (!ligado) return false;
        if (e.m_CharacterDataModule == null || e.m_WinnerParticleEffect == null) return true;
        int t = Time(e.m_CharacterDataModule.PlayerInfo);
        if (t >= 0 && t == lider) e.m_WinnerParticleEffect.Play(); else e.m_WinnerParticleEffect.Stop();
        return true;
    }
    // quanto pesa cada doce do time quando os times tem tamanhos diferentes
    public static float Peso(int time)
    {
        int n0 = 0, n1 = 0; foreach (var p in Sis<TastyCharacterSystem>().PlayersParty.Players) { int t = Time(p); if (t == 0) n0++; else if (t == 1) n1++; }
        int n = time == 0 ? n0 : n1; return n == 0 ? 1 : Mathf.Max(n0, n1) / (float)n;
    }
    public static Color CorTime(int t) { return cor[t]; }

    // ---------- resultado ----------
    static int venceu = -1, fimA, fimB; static bool fimVivos;
    public static bool Venceu { get { return venceu >= 0; } }
    // antes de a tela final ordenar os jogadores
    public static void Somar()
    {
        venceu = -1;
        if (!ligado) return;
        try
        {
            float a, b;
            fimVivos = Contagem(out fimA, out fimB);
            if (fimVivos)
            {
                // eliminacao: ganha o time de quem ficou de pe por ultimo
                TastyPlayerInfo u = null; foreach (var p in Sis<TastyCharacterSystem>().PlayersParty.Players) if (Time(p) >= 0 && (u == null || p.CurrentScore > u.CurrentScore)) u = p;
                a = Time(u) == 0 ? 2 : 1; b = 3 - a;
            }
            else Pontos(out a, out b);
            var P = Sis<TastyCharacterSystem>().PlayersParty.Players;
            if (Mathf.CeilToInt(a) == Mathf.CeilToInt(b))
            {
                // desempate: o time de quem fez mais pontos sozinho
                TastyPlayerInfo m = null;
                foreach (var p in P) if (Time(p) >= 0 && (m == null || p.CurrentScore > m.CurrentScore)) m = p;
                if (Time(m) == 0) a = Mathf.CeilToInt(a) + 1; else b = Mathf.CeilToInt(b) + 1;
            }
            venceu = a > b ? 0 : 1;
            var ms = Sis<TastyMatchSystem>();
            foreach (var p in P)
            {
                int t = Time(p);
                if (t < 0) continue;
                p.SetScore(Mathf.CeilToInt(t == 0 ? a : b));
                if (t == venceu && p != ms.CurrentWinner) p.AddMatchWon();
                Desmarca(p.PlayerDataModule);
            }
            CB10.Aviso("Equipes: " + nome[0] + " " + a + " x " + b + " " + nome[1]);
        }
        catch (Exception e) { CB10.Aviso("Equipes: falha na soma: " + e); }
        ligado = false;
        if (placar != null) UnityEngine.Object.Destroy(placar.gameObject);
    }
    static List<TastyPlayerInfo> Membros(int t) { var L = new List<TastyPlayerInfo>(); foreach (var p in ordem) if (time[p.PlayerIndex] == t) L.Add(p); return L; }
    // o time vencedor inteiro em cima do prato: tres na frente e o resto atras, sem ninguem no ar
    static void NoPrato(List<TastyPlayerInfo> v)
    {
        int n = v.Count, a = n <= 3 ? n : (n + 1) / 2; float e = n <= 1 ? .67f : n == 2 ? .56f : .48f, vao = a <= 3 ? .42f : .84f / (a - 1);
        for (int i = 0; i < n; i++)
        {
            if (v[i].PlayerDataModule == null) continue;
            var t = v[i].PlayerDataModule.transform; bool frente = i < a; int k = frente ? i : i - a, q = frente ? a : n - a;
            t.localScale = new Vector3(e, e, e);
            t.position = t.position + t.right * ((k - (q - 1) * .5f) * vao) + t.forward * (n <= 3 ? .05f : frente ? .17f : -.27f);
        }
    }
    // depois de a tela final posicionar todo mundo
    public static void Podio(EndMatchMenu m, List<TastyPlayerInfo> v)
    {
        try
        {
            int n = Sis<TastyCharacterSystem>().GetPlayingPlayersCount();
            if (venceu >= 0) { NoPrato(v); new GameObject("CB10_Final").AddComponent<CB10Final>().Montar(m, venceu, fimA, fimB, fimVivos, Membros(0), Membros(1)); }
            else if (v.Count > 3 && v.Count < n)
                for (int i = 0; i < v.Count; i++)
                {
                    var p = v[i];
                    if (p.PlayerDataModule == null || p.CakeModel == null) continue;
                    // a pose do jogo so tem 3 lugares; os outros formam uma segunda fila
                    p.CakeModel.m_Animator.SetFloat("WinnerIndex", (float)(i % 3));
                    if (i < 3) continue;
                    var t = p.PlayerDataModule.transform;
                    t.position = t.position - t.forward * (1.0f * (i / 3)) + t.right * .45f;
                }
            if (venceu < 0 || (UnityEngine.Object)m.m_WinnerText == null) return;
            // numa linha so: quebrado em duas ele caia em cima das faixas
            m.m_WinnerText.enableAutoSizing = false; m.m_WinnerText.fontSize = 104; m.m_WinnerText.enableWordWrapping = false;
            ((RectTransform)m.m_WinnerText.transform).sizeDelta = new Vector2(1400, 150);
            m.m_WinnerText.text = CB10.L("Time " + nome[venceu] + " venceu!", venceu == 0 ? "Team Strawberry wins!" : "Team Blueberry wins!");
            m.m_WinnerText.color = cor[venceu];
            venceu = -1;
        }
        catch (Exception e) { CB10.Aviso("Equipes: falha no podio: " + e); }
    }
}

// "Equipes: sim/nao" na barra de botoes da tela de receitas
public class CB10OpcaoEquipes : MonoBehaviour
{
    TMPro.TMP_Text texto; float pulo; const float LARG = 300;
    public static void Por(LevelSelectMenu m)
    {
        try
        {
            Transform b = null;
            foreach (var t in m.GetComponentsInChildren<Transform>(true)) if (t.name == "CB10_Equipes") return; else if (t.name == "RandomPick") b = t;
            if (b == null) { CB10.Aviso("Equipes: barra de botoes nao encontrada"); return; }
            var barra = b.parent; var outros = new List<Transform>();
            for (int i = 0; i < barra.childCount; i++) outros.Add(barra.GetChild(i));
            bool ligada = b.gameObject.activeSelf; b.gameObject.SetActive(false);
            var g = Instantiate(b.gameObject, barra); g.name = "CB10_Equipes"; b.gameObject.SetActive(ligada);
            foreach (var h in g.GetComponentsInChildren<LocalisationHelperComponent>(true)) DestroyImmediate(h);
            foreach (var k in g.GetComponentsInChildren<KeyMappingUpdater>(true)) k.m_ActionName = "UIAddBot";
            var o = g.AddComponent<CB10OpcaoEquipes>();
            foreach (var x in g.GetComponentsInChildren<TMPro.TMP_Text>(true)) if (x.gameObject.name == "Text") o.texto = x;
            if (o.texto == null) CB10.Aviso("Equipes: texto do botao nao encontrado");
            else
            {
                // o jogo apaga o texto por um quadro ao abrir a tela, e a copia nascia apagada para sempre
                o.texto.enabled = true; o.texto.enableAutoSizing = false; o.texto.fontSize = 40;
                ((RectTransform)o.texto.transform).sizeDelta = new Vector2(LARG, 50); ((RectTransform)g.transform).sizeDelta = new Vector2(LARG + 75, 80);
            }
            foreach (var t in outros) t.SetAsLastSibling();
            o.Escrever(); g.SetActive(true);
        }
        catch (Exception e) { CB10.Aviso("Equipes: opcao nas receitas: " + e); }
    }
    void OnEnable() { Escrever(); }      // o idioma pode ter mudado nas opcoes
    void Escrever()
    {
        if (texto == null) return;
        texto.text = CB10Times.receita ? CB10.L("Em equipes: SIM", "Teams: ON") : CB10.L("Em equipes: não", "Teams: off");
        texto.color = CB10Times.receita ? new Color(1f, .86f, .30f) : Color.white;
    }
    void Update()
    {
        pulo = Mathf.Max(0, pulo - Time.unscaledDeltaTime * 4); float z = 1 + .18f * Mathf.Sin(pulo * 3.1416f); if (texto != null) texto.transform.localScale = new Vector3(z, z, 1);
        var cs = CB10.Sistema(); if (cs == null) return;
        foreach (var p in cs.PlayersParty.Players)
            if (p != null && p.HasPhysicalPlayer && p.PhysicalPlayer.GetButtonDown(13)) { CB10Times.receita = !CB10Times.receita; pulo = 1; Escrever(); CB10.Aviso("Equipes: receitas " + (CB10Times.receita ? "ligado" : "desligado")); return; }
    }
}
