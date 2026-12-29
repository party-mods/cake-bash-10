using System;
using System.Collections.Generic;
using UnityEngine;

// pecas em comum das telas de equipe: medalha do doce e colocacao na frente da camera
public class CB10Tela
{
    public readonly CB10Placas pl; public Vector3 o, X, Y, F; public Quaternion r; public float H, W, D;
    public static readonly Vector3 Nada = new Vector3(.0001f, .0001f, .0001f);
    public CB10Tela(Transform pai)
    {
        CB10Pecas.Carregar(); CB10Pecas.Mais("ritmo.dat"); CB10Pecas.Mais("barra.dat"); CB10Pecas.Mais("equipes.dat");
        pl = new CB10Placas(pai);
    }
    public Transform Nova(string n, Color c, int fila) { var t = pl.Nova(n, 1, 1, c, fila, true); t.localScale = Nada; return t; }
    public Transform Nova(string n, int fila) { return Nova(n, Color.white, fila); }
    public bool Olhar()
    {
        var c = Camera.main; if (c == null) return false;
        D = Mathf.Max(1.5f, c.nearClipPlane * 3); H = Mathf.Tan(c.fieldOfView * .5f * .0174533f) * D; W = c.aspect;
        var t = c.transform; o = t.position + t.forward * D; X = t.right; Y = t.up; r = t.rotation; return true;
    }
    // x e y em meias alturas da tela: o centro e 0, o topo e 1
    public void Por(Transform a, float x, float y, float w, float h, float gira = 0)
    {
        a.position = o + X * (x * H) + Y * (y * H); a.rotation = gira == 0 ? r : r * Quaternion.Euler(0, 0, gira);
        a.localScale = w < .0008f || h < .0008f ? Nada : new Vector3(w * H, h * H, 1);
    }
    public Transform Rosto(TastyPlayerInfo p, int fila)
    {
        try
        {
            var s = p.CurrentPlayerSkinInfo.CakeIcon; var a = s.vertices; var tr = s.triangles; var uv = s.uv;
            Vector2 mi = a[0], ma = a[0];
            foreach (var q in a) { mi = new Vector2(Mathf.Min(mi.x, q.x), Mathf.Min(mi.y, q.y)); ma = new Vector2(Mathf.Max(ma.x, q.x), Mathf.Max(ma.y, q.y)); }
            float e = 1 / Mathf.Max(.001f, Mathf.Max(ma.x - mi.x, ma.y - mi.y));
            var v = new Vector3[a.Length]; var c = new Color[a.Length]; var t = new int[tr.Length];
            for (int i = 0; i < a.Length; i++) { v[i] = new Vector3((a[i].x - (mi.x + ma.x) * .5f) * e, (a[i].y - (mi.y + ma.y) * .5f) * e, 0); c[i] = Color.white; }
            for (int i = 0; i < tr.Length; i++) t[i] = tr[i];
            var m = new Mesh(); m.vertices = v; m.uv = uv; m.colors = c; m.triangles = t;
            var g = Nova("b_cor", fila); g.GetComponent<MeshFilter>().sharedMesh = m;
            var mat = new Material(g.GetComponent<MeshRenderer>().sharedMaterial); mat.SetTexture(Shader.PropertyToID("_MainTex"), s.texture); mat.renderQueue = fila;
            g.GetComponent<MeshRenderer>().sharedMaterial = mat; return g;
        }
        catch (Exception e) { CB10.Aviso("Equipes: icone do doce: " + e.Message); return null; }
    }
}

// antes da contagem: o aviso "Em equipes!" e os doces rodando no meio ate cada um pular para o seu time
public class CB10Sorteio : MonoBehaviour
{
    public const float DA = 2.0f, PASSO = .27f, VOO = .44f;      // hora do primeiro pulo, intervalo e duracao
    class Medalha { public TastyPlayerInfo p; public int time, lugar; public Transform rosto, num; public bool caiu; }
    readonly List<Medalha> M = new List<Medalha>(); readonly Transform[] carta = new Transform[2]; readonly float[] baque = new float[2]; readonly int[] tam = new int[2];
    readonly List<Transform> vagas = new List<Transform>(); readonly List<int> vagaT = new List<int>(), vagaK = new List<int>();
    Transform veu, titulo, vs, legenda; CB10Tela tela; TastyMatchSystem ms; TastyCharacterSystem cs; float t, fim; bool escondido, acabou;

    public static bool Comecar(TastyMatchSystem ms)
    {
        var g = new GameObject("CB10_Sorteio");
        try { g.AddComponent<CB10Sorteio>().Montar(ms); return true; }
        catch (Exception e) { CB10.Aviso("Equipes: sorteio na tela: " + e); Destroy(g); return false; }
    }
    void Montar(TastyMatchSystem m)
    {
        ms = m; cs = CB10.Sistema(); tela = new CB10Tela(transform);
        veu = tela.Nova("", new Color(.16f, .07f, .22f, .62f), 3500);
        for (int i = 0; i < 2; i++) carta[i] = tela.Nova("eq_carta" + i, 3502);
        foreach (var p in CB10Times.ordem)
        {
            int k = CB10Times.Time(p); if (k < 0) continue; int f = 3510 + M.Count * 4;
            var q = new Medalha { p = p, time = k, lugar = tam[k]++ };
            q.rosto = tela.Rosto(p, f + 2);
            q.num = tela.Nova((p.IsBot ? "eq_b" : "eq_p") + Mathf.Min(p.PlayerIndex, 9), f + 3); M.Add(q);
        }
        if (M.Count == 0) throw new Exception("sem doces");
        foreach (var q in M) { vagas.Add(tela.Nova("eq_vaga", 3504)); vagaT.Add(q.time); vagaK.Add(q.lugar); }
        titulo = tela.Nova("eq_titulo", 3590); legenda = tela.Nova("eq_sorteio", 3591); vs = tela.Nova("eq_vs", 3595);
        fim = DA + PASSO * (M.Count - 1) + VOO;
        cs.HUDDataModule.Hide(); escondido = true;
    }
    void Mostrar() { if (!escondido) return; escondido = false; try { cs.HUDDataModule.Display(); } catch (Exception e) { CB10.Aviso("Equipes: placar do jogo: " + e.Message); } }
    void OnDestroy() { Mostrar(); }

    // lugar de cada doce na cartela: duas colunas, o que sobra fica no meio
    public static void Lugar(int time, int k, int n, out float x, out float y, out float d)
    {
        int linhas = (n + 1) / 2; float alt = Mathf.Min(.30f, .90f / linhas); d = alt * .86f;
        float cx = time == 0 ? -1.14f : 1.14f, topo = .225f - (.90f - alt * linhas) * .5f;
        x = cx + (k == n - 1 && n % 2 == 1 ? 0 : k % 2 == 0 ? -.215f : .215f); y = topo - (k / 2 + .5f) * alt;
    }
    static float Pulo(float v) { return v <= 0 ? 0 : v >= 1 ? 1 : 1 + 2.7f * (v - 1) * (v - 1) * (v - 1) + 1.7f * (v - 1) * (v - 1); }
    static float Macio(float v) { v = Mathf.Clamp01(v); return v * v * (3 - 2 * v); }

    void LateUpdate()
    {
        if (acabou) return;
        if (ms == null || ms.CurrentMatchState != TastyMatchSystem.MatchState.Starting) { acabou = true; Destroy(gameObject); return; }
        try { Passo(Mathf.Min(Time.deltaTime, .05f)); }
        catch (Exception e) { CB10.Aviso("Equipes: sorteio parou: " + e); Fechar(); }
    }
    void Fechar()
    {
        if (acabou) return; acabou = true;
        Mostrar(); CB10Times.Anunciado(); Destroy(gameObject); ms.StartMatch();
    }
    void Passo(float dt)
    {
        t += dt; float sai = fim + 1.9f;
        if (t > .8f) foreach (var p in cs.PlayersParty.Players)
            if (p.HasPhysicalPlayer && p.PhysicalPlayer.GetButtonDown(7)) { if (t < fim) t = fim; else if (t < sai) t = sai; break; }
        if (t > sai + .38f) { Fechar(); return; }
        if (!tela.Olhar()) return;
        float some = Macio((t - sai) / .34f), z = Mathf.Min(1, tela.W / 1.80f), abre = Macio(t / .3f) * (1 - some);
        // a cor do veu e fixa; ele abre como uma cortina
        tela.Por(veu, 0, 0, tela.W * 2.1f, 2.1f * abre);
        float tt = Pulo((t - .12f) / .38f) * (1 - some), ba = Mathf.Sin(t * 2.4f) * .8f;
        tela.Por(titulo, 0, .78f * z, 1.42f * z * tt, .258f * z * tt, ba);
        for (int i = 0; i < 2; i++)
        {
            baque[i] = Mathf.Max(0, baque[i] - dt * 4.5f);
            float e = 1 + .035f * Mathf.Sin(baque[i] * 3.1416f), lado = i == 0 ? -1 : 1, ent = 1 - Pulo((t - .35f - i * .08f) / .42f) + some * 1.2f;
            tela.Por(carta[i], (1.14f * lado + ent * 1.5f * lado) * z, -.17f * z, .92f * z * e, 1.424f * z * e);
        }
        for (int i = 0; i < vagas.Count; i++)
        {
            float x, y, d; Lugar(vagaT[i], vagaK[i], tam[vagaT[i]], out x, out y, out d);
            float a = Pulo((t - .75f - vagaK[i] * .05f) / .25f) * (1 - some); tela.Por(vagas[i], x * z, (y - .17f) * z, d * .92f * z * a, d * .92f * z * a);
        }
        // roda que acelera; um por um os doces pulam para a cartela
        float gira = t < 1 ? 0 : 1.1f * (t - 1) * (t - 1) + .9f * (t - 1); if (t > DA) gira = 1.1f + .9f + 3.1f * (t - DA);
        for (int i = 0; i < M.Count; i++)
        {
            var q = M[i]; float g = gira + i * 6.2832f / M.Count + 1.5708f, raio = .40f;
            float x = Mathf.Cos(g) * raio, y = -.10f + Mathf.Sin(g) * raio, d = .225f * Pulo((t - .7f - i * .05f) / .3f), torce = 0, ex = 1, ey = 1;
            float v = (t - DA - i * PASSO) / VOO;
            if (v > 0)
            {
                float lx, ly, ld; Lugar(q.time, q.lugar, tam[q.time], out lx, out ly, out ld); ly -= .17f;
                // sai do ponto da roda onde estava na hora do pulo
                float ha = DA + i * PASSO, g0 = 1.1f + .9f + 3.1f * (ha - DA) + i * 6.2832f / M.Count + 1.5708f, k = Mathf.Clamp01(v), s = Macio(k);
                x = Mathf.Lerp(Mathf.Cos(g0) * raio, lx, s); y = Mathf.Lerp(-.10f + Mathf.Sin(g0) * raio, ly, s) + .34f * 4 * k * (1 - k); d = Mathf.Lerp(.225f, ld, s) * (1 + .25f * Mathf.Sin(k * 3.1416f)); torce = (1 - k) * (q.time == 0 ? 200 : -200) * k * 2;
                if (v >= 1)
                {
                    float u = (v - 1) * VOO, m = .22f * Mathf.Exp(-u * 7) * Mathf.Cos(u * 24); ex = 1 + m; ey = 1 - m;
                    if (!q.caiu) { q.caiu = true; baque[q.time] = 1; Som(q.p); }
                }
            }
            d *= 1 - some;
            // so o adesivo do doce com a bandeirinha, como no placar do jogo
            if (q.rosto != null) tela.Por(q.rosto, x * z, y * z, d * .98f * ex * z, d * .98f * ey * z, torce);
            float n = d * .56f; tela.Por(q.num, (x - d * .40f) * z, (y + d * .38f) * z, n * z, n * z);
        }
        float lt = Pulo((t - .8f) / .3f) * (1 - Macio((t - fim) / .2f)); tela.Por(legenda, 0, -.68f * z, .80f * z * lt, .12f * z * lt);
        float vt = Pulo((t - fim - .05f) / .35f) * (1 - some); tela.Por(vs, 0, -.10f * z, .72f * z * vt, .54f * z * vt, -6 + 2 * Mathf.Sin(t * 5));
    }
    static void Som(TastyPlayerInfo p)
    {
        try { var h = p.PlayerDataModule.Hittable; CB10.ComSom(h); if (h != null && h.m_OnSmallHitSoundEvent != null) h.m_OnSmallHitSoundEvent.Post(p.CakeModel != null ? p.CakeModel.gameObject : p.PlayerDataModule.gameObject); } catch (Exception) { }
    }
}

// na partida em equipes o placar mostra so os dois times, um de cada lado do relogio
public class CB10Placar : MonoBehaviour
{
    CB10Tela tela; readonly Transform[] ficha = new Transform[2], num = new Transform[2], tag = new Transform[2]; readonly Mesh[] malha = new Mesh[2];
    readonly int[] visto = { -1, -1 }; readonly float[] salto = new float[2], cresce = { 1, 1 }; float espera, entra; bool vivos;
    readonly List<CanvasGroup> calados = new List<CanvasGroup>(); TastyMatchSystem ms;
    void Awake()
    {
        tela = new CB10Tela(transform);
        for (int i = 0; i < 2; i++)
        {
            ficha[i] = tela.Nova("eq_placar" + i, 3380); num[i] = tela.Nova("eq_num", 3382); tag[i] = tela.Nova("eq_emjogo", 3383);
            malha[i] = new Mesh(); num[i].GetComponent<MeshFilter>().sharedMesh = malha[i];
        }
    }
    // os pontos de cada um somem da tela
    void Calar(Component b)
    {
        if (b == null) return; var g = b.gameObject.GetComponent<CanvasGroup>(); if (g == null) g = b.gameObject.AddComponent<CanvasGroup>();
        if (!calados.Contains(g)) calados.Add(g); g.alpha = 0;
    }
    void LateUpdate()
    {
        if (ms == null) ms = Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyMatchSystem>();
        if (ms == null || !CB10Times.ligado || ms.CurrentMatchState == TastyMatchSystem.MatchState.Invalid || ms.CurrentMatchState == TastyMatchSystem.MatchState.Ended) { Destroy(gameObject); return; }
        espera -= Time.unscaledDeltaTime;
        if (espera <= 0)
        {
            espera = .2f; var cs = CB10.Sistema();
            if (cs != null && cs.HUDDataModule != null)
            {
                foreach (var b in cs.HUDDataModule.GetComponentsInChildren<GenericScoreBarHUDElement>(true)) Calar(b);
                foreach (var b in cs.HUDDataModule.GetComponentsInChildren<GetTastyScoreBarHUDElement>(true)) Calar(b);
            }
            int a, c; vivos = CB10Times.Contagem(out a, out c); CB10Times.Brilhar();
            for (int i = 0; i < 2; i++) { int v = i == 0 ? a : c; if (v == visto[i]) continue; if (visto[i] >= 0) salto[i] = 1; visto[i] = v; CB10Cartao.Escrever(malha[i], v.ToString()); }
        }
        // no Pinta Tudo a barra de baixo ja e o placar dos times
        bool mostra = ms.CurrentMatchState != TastyMatchSystem.MatchState.Starting && !CB10.NoPinta(ms) && !ms.Paused;
        float dt = Time.unscaledDeltaTime; entra = Mathf.Clamp01(entra + (mostra ? 3 : -5) * dt);
        if (!tela.Olhar()) return;
        float s = entra * entra * (3 - 2 * entra), z = Mathf.Min(1, tela.W / 1.60f);
        for (int i = 0; i < 2; i++)
        {
            float lado = i == 0 ? -1 : 1; salto[i] = Mathf.Max(0, salto[i] - dt * 4); cresce[i] += ((CB10Times.lider == i ? 1.08f : 1) - cresce[i]) * (1 - Mathf.Exp(-dt * 8));
            float e = z * cresce[i] * s, x = lado * .545f * z, y = .885f + .25f * (1 - s), h = (visto[i] > 999 ? .078f : visto[i] > 99 ? .096f : .112f) * e * (1 + .22f * Mathf.Sin(salto[i] * 3.1416f));
            tela.Por(ficha[i], x, y, .66f * e, .192f * e); tela.Por(num[i], x - lado * .185f * e, y + (vivos ? .016f * e : 0), h, h);
            float g = vivos ? e : 0; tela.Por(tag[i], x - lado * .185f * e, y - .040f * e, .110f * g, .034f * g);
        }
    }
    void OnDestroy() { foreach (var g in calados) if (g != null) g.alpha = 1; }
}

// tela final em equipes: uma faixa para cada time, com os doces e a pontuacao do time, no lugar dos pontos de cada um
public class CB10Final : MonoBehaviour
{
    class Rosto { public Transform rosto; }
    readonly Transform[] faixa = new Transform[2], num = new Transform[2], tag = new Transform[2]; readonly Mesh[] malha = new Mesh[2]; readonly List<Rosto>[] gente = { new List<Rosto>(), new List<Rosto>() };
    readonly int[] fim = new int[2], visto = { -1, -1 }; readonly List<CanvasGroup> calados = new List<CanvasGroup>();
    CB10Tela tela; EndMatchMenu menu; int venceu; bool vivos; float t;
    public void Montar(EndMatchMenu m, int v, int a, int b, bool viv, List<TastyPlayerInfo> ga, List<TastyPlayerInfo> gb)
    {
        menu = m; venceu = v; fim[0] = a; fim[1] = b; vivos = viv; tela = new CB10Tela(transform); CB10Pecas.Mais("equipes.dat");
        for (int i = 0; i < 2; i++)
        {
            // o time que perdeu fica um pouco apagado
            var c = i == v ? Color.white : new Color(.80f, .78f, .84f); int f = i == v ? 3420 : 3380;
            faixa[i] = tela.Nova("eq_fim" + i, c, f); num[i] = tela.Nova("eq_num", f + 20); tag[i] = tela.Nova("eq_emjogo", f + 21);
            malha[i] = new Mesh(); num[i].GetComponent<MeshFilter>().sharedMesh = malha[i]; int k = 0;
            foreach (var p in i == 0 ? ga : gb) { gente[i].Add(new Rosto { rosto = tela.Rosto(p, f + 3 + k) }); k += 3; }
        }
        foreach (var x in new Component[] { m.m_ProgressScoreBar, m.m_GenericScoreBar, m.m_RankOnlyScoreBar, m.m_TimerScoreBar })
        {
            if (x == null) continue; var g = x.gameObject.GetComponent<CanvasGroup>(); if (g == null) g = x.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0; calados.Add(g);
        }
    }
    static float Pulo(float v) { return v <= 0 ? 0 : v >= 1 ? 1 : 1 + 2.7f * (v - 1) * (v - 1) * (v - 1) + 1.7f * (v - 1) * (v - 1); }
    void LateUpdate()
    {
        if (menu == null || !menu.gameObject.activeInHierarchy) { Destroy(gameObject); return; }
        t += Mathf.Min(Time.unscaledDeltaTime, .05f); if (!tela.Olhar()) return;
        float z = Mathf.Min(1, tela.W / 1.7778f), esq = -tela.W, sobe = Mathf.Clamp01((t - 1.0f) / 1.6f); sobe = 1 - (1 - sobe) * (1 - sobe);
        for (int i = 0; i < 2; i++)
        {
            bool g = i == venceu; float e = (g ? 1 : .80f) * z, y = (g ? .485f : .312f) * z, ent = (1 - Pulo((t - (g ? .5f : .7f)) / .45f)) * -1.8f * z;
            float bate = g && t > 2.6f ? .03f * Mathf.Sin((t - 2.6f) * 3.2f) * Mathf.Exp(-(t - 2.6f) * .25f) : 0; e *= 1 + bate;
            float x = esq + ent; tela.Por(faixa[i], x + .70f * e, y, 1.40f * e, .21f * e);
            var L = gente[i]; float passo = Mathf.Min(.130f, .60f / Mathf.Max(1, L.Count));
            for (int k = 0; k < L.Count; k++)
            {
                float a = Pulo((t - .8f - k * .07f) / .3f), d = Mathf.Min(.130f, passo * 1.02f) * e * a, px = x + (.545f + passo * (k + .5f)) * e, py = y + (g ? .012f * Mathf.Abs(Mathf.Sin(t * 4 + k * .7f)) * e : 0);
                if (L[k].rosto != null) tela.Por(L[k].rosto, px, py, d, d);
            }
            int v = vivos ? fim[i] : Mathf.RoundToInt(fim[i] * sobe); if (v != visto[i]) { visto[i] = v; CB10Cartao.Escrever(malha[i], v.ToString()); }
            float n = Pulo((t - .9f) / .3f) * e, h = (v > 999 ? .066f : v > 99 ? .086f : .115f) * n; tela.Por(num[i], x + 1.250f * e, y + (vivos ? .018f * e : 0), h, h);
            tela.Por(tag[i], x + 1.250f * e, y - .046f * e, vivos ? .125f * n : 0, .039f * n);
        }
    }
    void OnDestroy() { foreach (var g in calados) if (g != null) g.alpha = 1; }
}
