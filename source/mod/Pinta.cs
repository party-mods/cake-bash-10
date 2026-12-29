using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

// Pinta Tudo: cada doce pinta o chao por onde anda; ganha quem tiver mais area no fim.
public class PintaTudoGameMode : GameMode
{
    public static PintaTudoGameMode atual;
    const float CEL = .125f;     // celula do chao, em metros
    const int PPC = 7;           // pontos de tinta por celula (56 por metro)
    const float PPM = PPC / CEL;
    static float RAIO { get { return .45f * Mathf.Clamp(CB10.tamanho / .67f, .80f, 1); } }
    const int MAXC = 240, LAD = 32;

    class Item { public GameObject go; public int tipo; public ItemGrabInteractable g; public WeaponItem w; public float t, uso; public TastyPlayerInfo dono; }
    class Tiro { public Transform go; public Vector3 p, dir; public float anda, alcance, forca; public int j; public TastyPlayerInfo dono; }
    readonly List<Tiro> tiros = new List<Tiro>();
    readonly CB10Saco[] saco = new CB10Saco[16];
    readonly HashSet<TastyPlayerDataModule> ligados = new HashSet<TastyPlayerDataModule>();
    readonly float[] botAlvo = new float[16], botCarga = new float[16], botPausa = new float[16];
    CB10Faixa faixa;
    class Gota { public Transform go; public Vector3 v; public int j; public float r; }
    struct Marca { public Vector3 p; public float r, ir, t; public int j; }

    int gx, gz, tw, th, lx, lz;
    float x0, z0;
    float[] alt;                 // altura do chao por celula (NaN = fora)
    byte[] dono, tinta;          // quem e dono do ponto / cor desenhada
    float[] rel, cob, borda;     // relevo, cobertura e limite do chao
    readonly int[] conta = new int[17];
    int total;
    bool[] sujo;
    readonly Color[] cores = new Color[17], quadro = new Color[LAD * LAD], quadroN = new Color[LAD * LAD];
    Texture2D tex, nor;
    GameObject chao;
    static float[] ru1, ru2;
    bool pronto;
    float tentar, proxItem = 4f, tempo, parcial, desenha;
    readonly float[] humor = new float[16], anda = new float[16];
    readonly Vector3[] ultimo = new Vector3[16];
    readonly bool[] tem = new bool[16], pintando = new bool[16];
    readonly Transform[] alvo = new Transform[16];
    readonly List<Item> itens = new List<Item>();
    readonly List<Gota> gotas = new List<Gota>();
    readonly List<Marca> marcas = new List<Marca>();
    readonly List<int> livres = new List<int>();
    readonly Material[] matGota = new Material[17];
    readonly List<GameObject> jogaveis = new List<GameObject>();
    GameObject pirulito;

    public PintaTudoGameMode(GameModeInfo info) : base(info) { }

    public override void Init()
    {
        base.Init();
        atual = this;
        CB10Aro.Montar();       // antes do tutorial, para a boca do fogao ja aparecer pequena
        m_CharacterSystem.SpawnAllReadyPlayers(GameModeInfo.PlayerPrefab);
    }

    protected override void OnPlayerSpawned(TastyPlayerInfo p)
    {
        var m = GameModeDataModule<CookieBashGameModeDataModule>.Instance;
        if (m != null && m.PlayerSpawnPoints != null)
        {
            SpawnPoint s = m.PlayerSpawnPoints.GetRandomSpawnPoint(true);
            if (s != null) { s.Use(); p.PlayerDataModule.Teleport(s.GetPosition(), s.GetOrientation()); }
        }
        base.OnPlayerSpawned(p);
        try { Equipar(p); } catch (Exception e) { CB10.Aviso("Pinta Tudo: saco de glace: " + e); }
    }

    bool largou; float quando;
    public override void Start() { largou = true; Preparar(); }

    // ---------- saco de confeiteiro ----------
    // o sorteio dos times acontece depois de os sacos nascerem: aqui eles trocam para a cor do time
    public static void CorDosTimes()
    {
        if (atual == null) return; int n = 0;
        foreach (var x in atual.saco) if (x != null && x.p != null) { x.Pintar(Viva(CB10Times.Cor(x.p, x.p.PlayerColor))); n++; }
        CB10.Aviso("Pinta Tudo: " + n + " tubos na cor do time");
    }
    void Equipar(TastyPlayerInfo p)
    {
        int j = p.PlayerIndex;
        if (j < 0 || j > 15) return;
        CB10Pecas.Carregar();
        if (saco[j] == null)
        {
            var go = new GameObject("CB10_Saco" + j);
            saco[j] = go.AddComponent<CB10Saco>();
            saco[j].p = p;
            saco[j].Montar(Viva(CB10Times.Cor(p, p.PlayerColor)));
        }
        var d = p.PlayerDataModule;
        if (d == null || d.AttackLauncher == null || !ligados.Add(d)) return;
        var l = d.AttackLauncher;
        l.m_MaximumChargeTime = 1.05f;
        // o golpe forte vira so o disparo: sem investida, sem soco e sem a animacao de soco
        if (l.m_Attacks.Count > 3)
        {
            var f = l.m_Attacks[3];
            if (f.m_Hitboxes != null) f.m_Hitboxes = new List<AttackEffect>();
            var mv = f as MovingAttack; if (mv != null) mv.m_MoveForce = -1.6f;
        }
        // o marcador do ataque forte do jogo continua, mas quem manda nele e o tubo: mostra ate onde o glace vai
        if (l.m_ChargeMarker != null)
        {
            var k = l.m_ChargeMarker; k.Hide(); l.m_ChargeMarker = null; marca[j] = k; k.m_PlayerDataModule = d;
            k.transform.position = k.transform.position + Vector3.up * .06f;      // acima da tinta
        }
        l.OnChargeStarted += () => { if (atual == this && d.AnimationController != null) d.AnimationController.SetChargingAttack(false); };
        l.OnAttack += a =>
        {
            if (atual != this || tex == null || l.m_Attacks.Count < 4 || a != l.m_Attacks[3]) return;
            if (d.AnimationController != null) { d.AnimationController.m_AttackAnimationsEnabled = false; saco[j].religar = d.AnimationController; }
            try { Disparar(p, Forca(l)); } catch (Exception e) { CB10.Aviso("Pinta Tudo: disparo: " + e); }
        };
    }
    readonly ChargeAttackMarker[] marca = new ChargeAttackMarker[16]; readonly bool[] marcando = new bool[16];
    static float Alcance(float forca) { return Mathf.Lerp(1.1f, 3.3f, forca); }
    static float Real(CB10Saco s, float forca) { return s.cheio < .5f ? 0 : forca * Mathf.Clamp01(s.cheio * 1.1f); }
    void Marcar(int j, float c)
    {
        var k = marca[j]; if (k == null) return;
        if (c <= 0) { if (marcando[j]) { marcando[j] = false; k.Hide(); } return; }
        if (!marcando[j])
        {
            marcando[j] = true; k.Show(); var b = new MaterialPropertyBlock(); b.SetColor(Shader.PropertyToID("_Color"), cores[j + 1]); k.m_MaterialPropertyBlock = b;
            if (k.m_LinesRenderer != null) k.m_LinesRenderer.SetPropertyBlock(b); if (k.m_MarkerEndRenderer != null) k.m_MarkerEndRenderer.SetPropertyBlock(b);
        }
        k.m_MaxLength = (.45f + Alcance(Real(saco[j], c))) / Mathf.Max(.05f, c); k.UpdateDistance(c, 1);
    }
    static readonly bool Andando = CB10.Opcao("pinta_andando", "nao") == "sim";
    // o chao na frente ja e meu ou do meu time?
    bool Meu(Vector3 p, int j)
    {
        int a = (int)((p.x - x0) * PPM), b = (int)((p.z - z0) * PPM); if (a < 0 || b < 0 || a >= tw || b >= th) return true; int d = dono[b * tw + a];
        return borda[b * tw + a] <= 0 || d == j + 1 || d > 0 && CB10Times.ligado && cores[d] == cores[j + 1];
    }
    static float Forca(CharacterAttackLauncher l) { return Mathf.Clamp01((Time.timeSinceLevelLoad - l.ChargeStartTime) / Mathf.Max(.1f, l.m_MaximumChargeTime)); }
    void Disparar(TastyPlayerInfo p, float forca)
    {
        int j = p.PlayerIndex;
        if (j > 15 || saco[j] == null) return;
        // o saco esvazia no disparo e demora para encher: apertar de novo cedo sai so um esguicho
        float tem_ = saco[j].cheio; forca = Real(saco[j], forca);
        saco[j].cheio = Mathf.Min(tem_, tem_ < .5f ? 0 : 1 - Mathf.Lerp(.55f, 1, forca));
        Vector3 f = p.PlayerDataModule.transform.forward; f.y = 0; f.Normalize();
        // sai do bico e vai para a ponta do marcador
        Vector3 v = p.PlayerDataModule.transform.position + f * .45f, bc = saco[j].Bico; bc.y = v.y; Vector3 fimT = v + f * Alcance(forca);
        if ((bc - v).sqrMagnitude < 1 && !float.IsNaN(AltEm(bc))) v = bc; f = fimT - v; f.y = 0; float ate = f.magnitude; f /= Mathf.Max(.01f, ate);
        saco[j].Atirar(); saco[j].carga = 0;
        var g = CB10Pecas.Nova("gota", chao.transform, matGota[j + 1]);
        g.position = v + Vector3.up * .45f; { float e = Mathf.Lerp(.16f, .27f, forca); g.localScale = new Vector3(e, e, e * 1.9f); }      // sem isto aparecia uma bola enorme no primeiro quadro
        tiros.Add(new Tiro { go = g, p = v, dir = f, alcance = ate, forca = forca, j = j, dono = p });
        for (int i = 0; i < 6; i++) Soltar(v + Vector3.up * .45f, f * UnityEngine.Random.Range(2f, 5f) + new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(1f, 2.4f), UnityEngine.Random.Range(-1f, 1f)), UnityEngine.Random.Range(.05f, .10f), j);
        Som(p);
    }
    void Tiros(float dt)
    {
        for (int i = tiros.Count - 1; i >= 0; i--)
        {
            var s = tiros[i];
            float passo = 12.5f * dt, r = Mathf.Lerp(.22f, .34f, s.forca);      // a pedido: risco mais fino
            bool fim = false;
            for (float a = 0; a < passo && !fim; a += .10f)
            {
                s.anda += .10f; s.p += s.dir * .10f;
                float y = AltEm(s.p);
                if (float.IsNaN(y)) { fim = true; s.p -= s.dir * .15f; break; }
                s.p.y = y;
                Carimbo(s.p, r, .14f, s.j, .5f);
                if (s.anda >= s.alcance) fim = true;
                foreach (var q in m_CharacterSystem.PlayersParty.Players)
                {
                    if (!q.IsSpawned || q == s.dono || CB10Times.Parceiros(q, s.dono)) continue;
                    Vector3 d = q.PlayerDataModule.transform.position - s.p; d.y = 0;
                    if (d.magnitude < .55f) fim = true;
                }
            }
            float k = Mathf.Clamp01(s.anda / s.alcance), e = Mathf.Lerp(.16f, .27f, s.forca);
            s.go.position = s.p + Vector3.up * (.42f * (1 - k * k) + .22f * Mathf.Sin(k * 3.1416f) + .08f);
            s.go.rotation = Quaternion.LookRotation(s.dir);
            s.go.localScale = new Vector3(e, e, e * 1.9f);
            if (UnityEngine.Random.value < dt * 45) Soltar(s.go.position, new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(.5f, 1.8f), UnityEngine.Random.Range(-1.2f, 1.2f)), UnityEngine.Random.Range(.04f, .09f), s.j);
            if (!fim) continue;
            // estouro: pinta em volta e atordoa quem estiver na area
            float raio = Mathf.Lerp(.40f, .80f, s.forca);      // a pedido: estouro menor, na tinta e no golpe
            Estourar(s.p, s.j, Mathf.Lerp(.32f, .74f, s.forca));
            foreach (var q in m_CharacterSystem.PlayersParty.Players)
            {
                if (!q.IsSpawned || q == s.dono || CB10Times.Parceiros(q, s.dono)) continue;
                Vector3 d = q.PlayerDataModule.transform.position - s.p; d.y = 0;
                var h = q.PlayerDataModule.Hittable;
                if (d.magnitude > raio || h == null || h.IsInvincible || h.IsImmuneToStun || h.IsStunned) continue;
                h.Hit(10, Mathf.Lerp(2.2f, 4, s.forca), s.forca > .8f ? 1 : .30f, .3f, d.sqrMagnitude < .02f ? s.dir : d.normalized, q.PlayerDataModule.transform.position, Vector3.up, s.dono.PlayerDataModule);
            }
            UnityEngine.Object.Destroy(s.go.gameObject);
            tiros.RemoveAt(i);
        }
        foreach (var p in m_CharacterSystem.PlayersParty.Players)
        {
            int j = p.PlayerIndex;
            if (j > 15 || saco[j] == null) continue; if (!p.IsSpawned) { Marcar(j, 0); continue; }
            var l = p.PlayerDataModule.AttackLauncher;
            float c = l != null && l.IsCharging && Time.timeSinceLevelLoad - l.ChargeStartTime > l.m_ChargeToStartStrongAttack ? Mathf.Max(.05f, Forca(l)) : 0;
            if (p.IsBot) c = Mathf.Max(c, BotAtira(j, p, dt));
            saco[j].carga = c; Marcar(j, c);
        }
    }
    // bot: com alguem na frente, carrega um pouco e solta
    float BotAtira(int j, TastyPlayerInfo p, float dt)
    {
        var d = p.PlayerDataModule;
        if (d.IsStunned) { botCarga[j] = 0; return 0; }
        botPausa[j] -= dt;
        if (botCarga[j] <= 0)
        {
            if (botPausa[j] > 0 || d.WeaponHolder != null && d.WeaponHolder.HasWeapon) return 0;
            foreach (var q in m_CharacterSystem.PlayersParty.Players)
            {
                if (q == p || !q.IsSpawned || q.PlayerDataModule.IsStunned || CB10Times.Parceiros(q, p)) continue;
                Vector3 v = q.PlayerDataModule.transform.position - d.transform.position; v.y = 0;
                if (v.magnitude > 3.6f || v.magnitude < .6f || Vector3.Dot(v.normalized, d.transform.forward) < .90f) continue;
                botCarga[j] = .01f; botAlvo[j] = UnityEngine.Random.Range(.45f, .98f);
                break;
            }
            // sem ninguem na mira, atira para pintar o que ainda nao e dele
            if (botCarga[j] <= 0 && !Andando)
            {
                Vector3 o = d.transform.position, fr = d.transform.forward; int falta = 0; for (int i = 1; i < 5; i++) if (!Meu(o + fr * (.75f * i), j)) falta++;
                if (falta >= 2) { botCarga[j] = .01f; botAlvo[j] = UnityEngine.Random.Range(.55f, 1f); }
            }
            if (botCarga[j] <= 0) { botPausa[j] = .15f; return 0; }
        }
        botCarga[j] += dt / 1.15f;
        if (botCarga[j] < botAlvo[j]) return botCarga[j];
        Disparar(p, botCarga[j]);
        botCarga[j] = 0; botPausa[j] = Andando ? UnityEngine.Random.Range(4.5f, 9f) : UnityEngine.Random.Range(.7f, 1.7f);
        return 0;
    }

    // mede o mapa e monta a tinta com a tela ainda preta, depois do sorteio dos times: na largada isso dava uma travada
    public static void Cedo() { var m = Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyMatchSystem>(); if (atual != null && m != null && m.CurrentGameMode == atual) atual.Preparar(); }
    void Preparar()
    {
        if (pronto) return; float t0 = Time.realtimeSinceStartup;
        try
        {
            if (!Mapear()) return;
            pronto = true;
            CB10Pecas.Carregar();
            Montar();
            if (ComItens) Procurar();
            // o que a barra e o primeiro pingo iam carregar ja com a partida andando
            CB10Pecas.Mais("ritmo.dat"); CB10Pecas.Mais("chefao.dat"); CB10Pecas.Mais("barra.dat"); if (CB10Times.ligado) CB10Pecas.Mais("equipes.dat");
            sujo[0] = true; Desenhar(true);
            CB10.Aviso("Pinta Tudo: chao pronto em " + (int)((Time.realtimeSinceStartup - t0) * 1000) + " ms, " + (largou ? "ja na largada" : "antes da largada"));
        }
        catch (Exception e) { pronto = true; CB10.Aviso("Pinta Tudo: falha ao preparar o chao: " + e); }
    }

    // ---------- chao ----------
    bool Mapear()
    {
        var ini = new List<Vector3>();
        foreach (var p in m_CharacterSystem.PlayersParty.Players) if (p.IsSpawned) ini.Add(p.PlayerDataModule.transform.position);
        if (ini.Count == 0) return false;
        Vector3 c = Vector3.zero;
        foreach (var v in ini) c += v;
        c /= ini.Count;
        gx = gz = MAXC;
        x0 = c.x - MAXC * CEL * .5f;
        z0 = c.z - MAXC * CEL * .5f;
        alt = new float[gx * gz];
        for (int i = 0; i < alt.Length; i++) alt[i] = float.NaN;
        var visto = new bool[alt.Length];
        var ref_ = new float[alt.Length];
        var fila = new Queue<int>();
        foreach (var v in ini)
        {
            int a = (int)((v.x - x0) / CEL), b = (int)((v.z - z0) / CEL);
            if (a < 0 || b < 0 || a >= gx || b >= gz) continue;
            int k = b * gx + a;
            if (!visto[k]) { visto[k] = true; ref_[k] = v.y; fila.Enqueue(k); }
        }
        int n = 0;
        NavMeshHit h;
        RaycastHit rh;
        while (fila.Count > 0)
        {
            int k = fila.Dequeue(), a = k % gx, b = k / gx;
            float y = ref_[k];
            var p = new Vector3(x0 + (a + .5f) * CEL, y, z0 + (b + .5f) * CEL);
            if (!NavMesh.SamplePosition(p, out h, .4f, -1)) continue;
            Vector3 q = h.position;
            float dx = q.x - p.x, dz = q.z - p.z;
            if (dx * dx + dz * dz > .006f || Mathf.Abs(q.y - y) > .3f) continue;
            float f = q.y;
            if (Physics.Raycast(new Vector3(p.x, q.y + .3f, p.z), Vector3.down, out rh, .7f, -5, QueryTriggerInteraction.Ignore) && rh.point.y < q.y + .06f) f = rh.point.y;
            alt[k] = f;
            n++;
            Viz(k, q.y, visto, ref_, fila);
        }
        if (n < 600) return false;
        // a tinta vai um pouco alem de onde da para andar, ate a beira do chao
        for (int volta = 0; volta < 3; volta++)
        {
            var novo = new List<int>(); var hs = new List<float>();
            for (int k = 0; k < alt.Length; k++)
            {
                if (!float.IsNaN(alt[k])) continue;
                int a = k % gx, b = k / gx;
                float y = float.NaN;
                for (int d = 0; d < 4; d++) { float w = Alt(a + (d == 0 ? 1 : d == 1 ? -1 : 0), b + (d == 2 ? 1 : d == 3 ? -1 : 0)); if (!float.IsNaN(w)) y = w; }
                if (float.IsNaN(y)) continue;
                if (Physics.Raycast(new Vector3(x0 + (a + .5f) * CEL, y + .25f, z0 + (b + .5f) * CEL), Vector3.down, out rh, .5f, -5, QueryTriggerInteraction.Ignore) && Mathf.Abs(rh.point.y - y) < .05f) { novo.Add(k); hs.Add(rh.point.y); }
            }
            for (int i = 0; i < novo.Count; i++) alt[novo[i]] = hs[i];
        }
        Recortar();
        CB10.Aviso("Pinta Tudo: " + n + " celulas de chao, area " + gx * CEL + "x" + gz * CEL);
        return true;
    }
    void Viz(int k, float y, bool[] visto, float[] ref_, Queue<int> fila)
    {
        int a = k % gx, b = k / gx;
        for (int d = 0; d < 4; d++)
        {
            int a2 = a + (d == 0 ? 1 : d == 1 ? -1 : 0), b2 = b + (d == 2 ? 1 : d == 3 ? -1 : 0);
            if (a2 < 0 || b2 < 0 || a2 >= gx || b2 >= gz) continue;
            int k2 = b2 * gx + a2;
            if (visto[k2]) continue;
            visto[k2] = true;
            ref_[k2] = y;
            fila.Enqueue(k2);
        }
    }
    void Recortar()
    {
        int a0 = gx, a1 = 0, b0 = gz, b1 = 0;
        for (int k = 0; k < alt.Length; k++)
            if (!float.IsNaN(alt[k])) { int a = k % gx, b = k / gx; if (a < a0) a0 = a; if (a > a1) a1 = a; if (b < b0) b0 = b; if (b > b1) b1 = b; }
        int nx = a1 - a0 + 1, nz = b1 - b0 + 1;
        var novo = new float[nx * nz];
        for (int b = 0; b < nz; b++) for (int a = 0; a < nx; a++) novo[b * nx + a] = alt[(b + b0) * gx + a + a0];
        x0 += a0 * CEL; z0 += b0 * CEL; gx = nx; gz = nz; alt = novo;
    }
    float Alt(int a, int b) { return a < 0 || b < 0 || a >= gx || b >= gz ? float.NaN : alt[b * gx + a]; }
    float AltEm(Vector3 p) { return Alt((int)Mathf.Floor((p.x - x0) / CEL), (int)Mathf.Floor((p.z - z0) / CEL)); }

    static float[] Ruido(int cel, int semente, float peso, float[] soma)
    {
        int n = 256 / cel;
        var g = new float[n * n];
        uint s = (uint)semente * 2654435761u + 12345u;
        for (int i = 0; i < g.Length; i++) { s = s * 1664525u + 1013904223u; g[i] = (s >> 8 & 0xFFFF) / 65535f; }
        if (soma == null) soma = new float[65536];
        for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
            {
                int a = x / cel, b = y / cel, a2 = (a + 1) % n, b2 = (b + 1) % n;
                float u = (float)(x % cel) / cel, v = (float)(y % cel) / cel;
                u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
                soma[y * 256 + x] += peso * Mathf.Lerp(Mathf.Lerp(g[b * n + a], g[b * n + a2], u), Mathf.Lerp(g[b2 * n + a], g[b2 * n + a2], u), v);
            }
        return soma;
    }

    void Montar()
    {
        if (ru1 == null) { ru1 = Ruido(16, 2, .35f, Ruido(8, 1, .65f, null)); ru2 = Ruido(32, 6, .4f, Ruido(16, 5, .6f, null)); }
        tw = gx * PPC; th = gz * PPC;
        int T = tw * th;
        dono = new byte[T]; tinta = new byte[T]; rel = new float[T]; cob = new float[T]; borda = new float[T];
        for (int b = 0; b < gz; b++)
            for (int a = 0; a < gx; a++)
                if (!float.IsNaN(alt[b * gx + a]))
                {
                    livres.Add(b * gx + a);
                    for (int j = 0; j < PPC; j++) for (int i = 0; i < PPC; i++) borda[(b * PPC + j) * tw + a * PPC + i] = 1;
                }
        // arredonda os degraus da beira
        for (int v = 0; v < 2; v++) { Borrar(1, tw, th, 6); Borrar(tw, th, tw, 6); }
        for (int k = 0; k < T; k++) { borda[k] = Mathf.Clamp01((borda[k] - .5f) * 2.4f + .5f); if (borda[k] > .5f) total++; }
        lx = (tw + LAD - 1) / LAD; lz = (th + LAD - 1) / LAD;
        sujo = new bool[lx * lz]; molhado = new bool[T];
        foreach (var p in m_CharacterSystem.PlayersParty.Players)
            if (p.PlayerIndex >= 0 && p.PlayerIndex < 16)
            {
                cores[p.PlayerIndex + 1] = Viva(CB10Times.Cor(p, p.PlayerColor));
                matGota[p.PlayerIndex + 1] = CB10Pecas.Material((Texture)null, cores[p.PlayerIndex + 1], .90f);
            }

        Fase(); Liquido();
        // malha do chao, um quadrado por celula com cantos compartilhados
        var V = new List<Vector3>(); var U = new List<Vector2>(); var Tr = new List<int>();
        var canto = new int[(gx + 1) * (gz + 1)];
        for (int i = 0; i < canto.Length; i++) canto[i] = -1;
        var q = new int[4];
        for (int b = 0; b < gz; b++)
            for (int a = 0; a < gx; a++)
            {
                float y = Alt(a, b);
                // beira: a tinta arredondada pode usar meia celula vizinha
                if (float.IsNaN(y)) for (int d = 0; d < 9 && float.IsNaN(y); d++) y = Alt(a + d % 3 - 1, b + d / 3 - 1);
                if (float.IsNaN(y)) continue;
                for (int c = 0; c < 4; c++)
                {
                    int i = a + (c & 1), j = b + (c >> 1), k = j * (gx + 1) + i;
                    if (canto[k] >= 0 && Mathf.Abs(V[canto[k]].y - y - .03f) < .08f) { q[c] = canto[k]; continue; }
                    q[c] = canto[k] = V.Count;
                    V.Add(new Vector3(x0 + i * CEL, y + .03f, z0 + j * CEL));
                    U.Add(new Vector2((float)i / gx, (float)j / gz));
                }
                Tr.Add(q[0]); Tr.Add(q[2]); Tr.Add(q[1]); Tr.Add(q[1]); Tr.Add(q[2]); Tr.Add(q[3]);
            }
        var n = new Vector3[V.Count]; var t = new Vector4[V.Count];
        for (int i = 0; i < n.Length; i++) { n[i] = Vector3.up; t[i] = new Vector4(1, 0, 0, -1); }
        var me = new Mesh();
        me.vertices = V.ToArray(); me.uv = U.ToArray(); me.normals = n; me.tangents = t; me.triangles = Tr.ToArray();
        me.RecalculateBounds();
        tex = new Texture2D(tw, th, TextureFormat.RGBA32, false, false);
        nor = new Texture2D(tw, th, TextureFormat.RGBA32, false, true);
        tex.wrapMode = nor.wrapMode = TextureWrapMode.Clamp;
        var tudo = new Color[T];
        tex.SetPixels(tudo); tex.Apply(false, false);
        for (int i = 0; i < T; i++) tudo[i] = new Color(1, .5f, 1, .5f);
        nor.SetPixels(tudo); nor.Apply(false, false);
        chao = new GameObject("CB10_Tinta");
        chao.AddComponent<MeshFilter>().sharedMesh = me;
        var r = chao.AddComponent<MeshRenderer>();
        r.sharedMaterial = CB10Pecas.Material(tex, Color.white, .90f, true, nor);
        // o brilho de beirada do liquido do jogo
        r.sharedMaterial.SetFloat(Shader.PropertyToID("_AdditionalFresnelPower"), 2.0f);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Erguer();
        CB10.Aviso("Pinta Tudo: tinta " + tw + "x" + th + ", malha " + V.Count);
    }
    void Borrar(int passo, int n, int linhas, int r)
    {
        int salto = passo == 1 ? tw : 1;
        var l = new float[n];
        for (int i = 0; i < linhas; i++)
        {
            int k0 = i * salto;
            for (int j = 0; j < n; j++) l[j] = borda[k0 + j * passo];
            float s = 0;
            for (int j = -r; j <= r; j++) s += j < 0 || j >= n ? 0 : l[j];
            for (int j = 0; j < n; j++)
            {
                borda[k0 + j * passo] = s / (2 * r + 1);
                if (j - r >= 0) s -= l[j - r];
                if (j + r + 1 < n) s += l[j + r + 1];
            }
        }
    }
    static Color Viva(Color c)
    {
        float m = (c.r + c.g + c.b) / 3f;
        return new Color(Mathf.Clamp01(m + (c.r - m) * 1.45f), Mathf.Clamp01(m + (c.g - m) * 1.45f), Mathf.Clamp01(m + (c.b - m) * 1.45f), 1);
    }

    // ---------- desenho do piso ----------
    byte[] desenho; float fino = 2.4f;
    // ondas e claro-escuro do liquido do jogo, o mesmo das pocas que deixam lento
    static float[] ondaX, ondaY, leite; const float ONDA = 1.6f;
    static void Liquido()
    {
        if (ondaX != null) return;
        byte[] b; using (Stream f = new FileStream(Application.streamingAssetsPath + "/CakeBash10/liquido.dat", FileMode.Open, FileAccess.Read)) b = CB10Pecas.Bytes(f, 65536 * 3);
        var x = new float[65536]; var y = new float[65536]; leite = new float[65536];
        for (int i = 0; i < 65536; i++) { x[i] = (b[i * 3] - 128) / 640f; y[i] = (b[i * 3 + 1] - 128) / 640f; leite[i] = (b[i * 3 + 2] - 128) / 127f; }
        ondaY = y; ondaX = x;
    }
    // le o piso desta fase (madeira, metal, tapete) para a tinta tingir o desenho dele em vez de cobrir
    void Fase()
    {
        desenho = null; fino = 2.4f;
        try
        {
            var s = Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyMatchSystem>();
            string cenaNome = s == null || s.CurrentMapInfo == null || s.CurrentMapInfo.SceneName == null ? "" : s.CurrentMapInfo.SceneName.ToLower();
            using (Stream f = new FileStream(Application.streamingAssetsPath + "/CakeBash10/chao.dat", FileMode.Open, FileAccess.Read))
                for (int n = CB10Pecas.Int(f); n > 0; n--)
                {
                    string nome = CB10Pecas.Txt(f); int w = CB10Pecas.Int(f), h = CB10Pecas.Int(f);
                    var r = new float[3]; Buffer.BlockCopy(CB10Pecas.Bytes(f, 12), 0, r, 0, 12);
                    var d = CB10Pecas.Bytes(f, w * h); var livre = CB10Pecas.Bytes(f, w * h);
                    if (!cenaNome.Contains(nome)) continue;
                    var q = new byte[tw * th]; int tirou = 0; bool aro = nome == "factory" && CB10Aro.Montar();
                    for (int b = 0; b < th; b++)
                        for (int a = 0; a < tw; a++)
                        {
                            int x = (int)Mathf.Floor((x0 + (a + .5f) / PPM - r[0]) * r[2]), y = (int)Mathf.Floor((z0 + (b + .5f) / PPM - r[1]) * r[2]), k = b * tw + a;
                            bool dentro = x >= 0 && y >= 0 && x < w && y < h;
                            q[k] = dentro ? d[y * w + x] : (byte)150;
                            if (aro)
                            {
                                float wx = x0 + (a + .5f) / PPM, wz = z0 + (b + .5f) / PPM, ra = Mathf.Sqrt(wx * wx + wz * wz);
                                if (ra >= CB10Aro.DENTRO + .07f && ra < 2.62f)
                                {
                                    // em cima do aro o desenho e o do piso ao lado, espelhado
                                    float m = (2.62f + (2.62f - ra) * .6f) / ra; int x2 = Mathf.Clamp((int)Mathf.Floor((wx * m - r[0]) * r[2]), 0, w - 1), y2 = Mathf.Clamp((int)Mathf.Floor((wz * m - r[1]) * r[2]), 0, h - 1);
                                    q[k] = livre[y2 * w + x2] != 0 ? d[y2 * w + x2] : (byte)150;
                                    int ce = b / PPC * gx + a / PPC; if (!float.IsNaN(alt[ce]) && alt[ce] < 0) alt[ce] = 0;
                                    continue;
                                }
                            }
                            // a grelha do fogo nao recebe tinta nem conta pontos
                            if (dentro && livre[y * w + x] == 0 && borda[k] > 0) { if (borda[k] > .5f) { total--; tirou++; } borda[k] = 0; }
                        }
                    for (int i = livres.Count - 1; i >= 0; i--) { int a = livres[i] % gx, b = livres[i] / gx; if (borda[(b * PPC + PPC / 2) * tw + a * PPC + PPC / 2] <= 0) livres.RemoveAt(i); }
                    desenho = q; fino = 1.9f;
                    CB10.Aviso("Pinta Tudo: piso de " + nome + ", fora da pintura " + 100 * tirou / Mathf.Max(1, total + tirou) + "%");
                    return;
                }
            CB10.Aviso("Pinta Tudo: piso sem desenho para " + cenaNome);
        }
        catch (Exception e) { CB10.Aviso("Pinta Tudo: desenho do piso: " + e); }
    }

    // ---------- tinta ----------
    void Carimbo(Vector3 p, float raio, float irregular, int j, float yMax)
    {
        irregular = Mathf.Min(irregular, raio * .55f);
        float px = (p.x - x0) * PPM, pz = (p.z - z0) * PPM, R = raio * PPM, I = irregular * PPM, m = R + I * .5f + 5;
        int a0 = Mathf.Max(0, (int)(px - m)), a1 = Mathf.Min(tw - 1, (int)(px + m)), b0 = Mathf.Max(0, (int)(pz - m)), b1 = Mathf.Min(th - 1, (int)(pz + m));
        if (a0 > a1 || b0 > b1) return;
        byte d = (byte)(j + 1); bool mudou = false;
        for (int b = b0; b <= b1; b++)
        {
            int k = b * tw + a0, rk = (b & 255) * 256;
            float dz = b + .5f - pz;
            for (int a = a0; a <= a1; a++, k++)
            {
                if (borda[k] <= 0 || molhado[k]) continue;
                float dx = a + .5f - px, e = R + (ru1[rk + (a & 255)] - .5f) * I - Mathf.Sqrt(dx * dx + dz * dz);
                if (e <= -4) continue;
                float y = alt[(b / PPC) * gx + a / PPC];
                if (Mathf.Abs(y - p.y) > yMax) continue;
                float c = .5f + e * .125f;
                if (c > 1) c = 1;
                if (c > cob[k]) { cob[k] = c; mudou = true; }
                if (e <= 0) { if (dono[k] == 0 && tinta[k] != d) { tinta[k] = d; mudou = true; } continue; }
                float pr = e / 6f;
                if (pr > 1) pr = 1;
                pr = pr * pr * (3 - 2 * pr);
                if (dono[k] != d)
                {
                    if (borda[k] > .5f) { conta[dono[k]]--; conta[d]++; }
                    dono[k] = tinta[k] = d;
                    rel[k] = pr; mudou = true;
                }
                else if (pr > rel[k]) { rel[k] = pr; mudou = true; }
            }
        }
        if (!mudou) return;
        int la1 = Mathf.Min(lx - 1, (a1 + 3) / LAD), lb1 = Mathf.Min(lz - 1, (b1 + 3) / LAD);
        for (int b = Mathf.Max(0, b0 - 3) / LAD; b <= lb1; b++) for (int a = Mathf.Max(0, a0 - 3) / LAD; a <= la1; a++) sujo[b * lx + a] = true;
    }
    // ---------- sujeira do pombo e outros liquidos do mapa: lavam a tinta, e ali nao da para pintar enquanto a poca existe ----------
    bool[] molhado; int lavadas; float olhaPoca;
    class Poca { public LiquidSpillBrush l; public Vector3 p; public float r, t; public bool viva; }
    readonly List<Poca> pocas = new List<Poca>();
    void Erguer()
    {
        // o liquido do jogo ficava desenhado embaixo da tinta
        foreach (var l in UnityEngine.Object.FindObjectsOfType<LiquidRenderer>())
        {
            var v = l.m_LiquidRenderer; if (v == null) continue;
            v.transform.position += Vector3.up * .035f;
            CB10.Aviso("Pinta Tudo: liquido do mapa por cima da tinta");
        }
    }
    void Pocas(float dt)
    {
        olhaPoca -= dt;
        if (olhaPoca <= 0)
        {
            olhaPoca = .35f;
            foreach (var o in pocas) o.viva = false;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<LiquidSpillBrush>())
            {
                if (l == null || l.m_Brush.Size.x > 1.8f || l.m_Brush.Size.y > 1.8f) continue;
                Vector3 v = l.transform.position; Poca a = null;
                foreach (var o in pocas) if (o.l == l && (o.p - v).sqrMagnitude < .01f) a = o;
                if (a == null) { a = new Poca { l = l, p = v, r = .52f * l.m_Brush.Size.x }; pocas.Add(a); lavadas++; }
                a.viva = true;
            }
            for (int i = pocas.Count - 1; i >= 0; i--)
                if (!pocas[i].viva) { Lavar(pocas[i].p, pocas[i].r + .1f, false); pocas.RemoveAt(i); foreach (var o in pocas) o.t = Mathf.Min(o.t, .39f); }
        }
        foreach (var o in pocas) if (o.t < .4f) { o.t += dt; Lavar(o.p, o.r * Mathf.Clamp01(o.t / .4f), true); }
    }
    void Lavar(Vector3 p, float raio, bool suja)
    {
        float px = (p.x - x0) * PPM, pz = (p.z - z0) * PPM, R = raio * PPM, I = suja ? .12f * PPM : 0, m = R + I + 5; bool mudou = false;
        int a0 = Mathf.Max(0, (int)(px - m)), a1 = Mathf.Min(tw - 1, (int)(px + m)), b0 = Mathf.Max(0, (int)(pz - m)), b1 = Mathf.Min(th - 1, (int)(pz + m));
        if (a0 > a1 || b0 > b1) return;
        for (int b = b0; b <= b1; b++)
            for (int a = a0; a <= a1; a++)
            {
                int k = b * tw + a; float dx = a + .5f - px, dz = b + .5f - pz, e = R + (suja ? (ru1[(b & 255) * 256 + (a & 255)] - .5f) * I : 0) - Mathf.Sqrt(dx * dx + dz * dz);
                if (e <= -4) continue;
                if (!suja) { molhado[k] = false; continue; }
                if (e > 0) molhado[k] = true;
                float c = Mathf.Clamp01(.5f - e * .125f);
                if (c < cob[k]) { cob[k] = c; mudou = true; }
                if (e <= 0) continue;
                if (dono[k] != 0) { if (borda[k] > .5f) { conta[dono[k]]--; conta[0]++; } dono[k] = 0; mudou = true; }
                rel[k] = 0;
                if (e > 5) tinta[k] = 0;
            }
        if (!mudou) return;
        int la1 = Mathf.Min(lx - 1, (a1 + 3) / LAD), lb1 = Mathf.Min(lz - 1, (b1 + 3) / LAD);
        for (int b = Mathf.Max(0, b0 - 3) / LAD; b <= lb1; b++) for (int a = Mathf.Max(0, a0 - 3) / LAD; a <= la1; a++) sujo[b * lx + a] = true;
    }
    // relevo do quadro com margem, ja alisado, para a luz nao mostrar os pontinhos
    const int ME = 3, LM = LAD + 2 * ME;
    readonly float[] rb = new float[LM * LM], rc = new float[LM * LM];
    void Alisar(int a0, int b0)
    {
        for (int y = 0; y < LM; y++)
        {
            int b = b0 + y - ME;
            if (b < 0) b = 0; else if (b >= th) b = th - 1;
            for (int x = 0; x < LM; x++)
            {
                int a = a0 + x - ME;
                if (a < 0) a = 0; else if (a >= tw) a = tw - 1;
                rb[y * LM + x] = rel[b * tw + a];
            }
        }
        for (int y = 0; y < LM; y++)
            for (int x = 2; x < LM - 2; x++) { int k = y * LM + x; rc[k] = (rb[k - 2] + rb[k + 2] + 4 * (rb[k - 1] + rb[k + 1]) + 6 * rb[k]) * .0625f; }
        for (int y = 2; y < LM - 2; y++)
            for (int x = 2; x < LM - 2; x++)
            {
                int k = y * LM + x, n = ((b0 + y - ME) & 255) * 256 + ((a0 + x - ME) & 255);
                float h = (rc[k - 2 * LM] + rc[k + 2 * LM] + 4 * (rc[k - LM] + rc[k + LM]) + 6 * rc[k]) * .0625f;
                rb[k] = h * (fino + (ru2[n] - .5f) * fino * .8f);
            }
    }
    int ronda; bool subirCor, subirRelevo;
    // poucos quadros por vez, em rodizio, para o jogo nao engasgar; tudo = a tela inteira de uma vez, no fim
    void Desenhar(bool tudo = false)
    {
        int fila = 0, feitos = 0;
        for (int i = 0; i < sujo.Length; i++) if (sujo[i]) fila++;
        int cota = tudo ? sujo.Length : Mathf.Min(6 + fila / 10, 14);
        for (int v = 0; v < sujo.Length && feitos < cota; v++)
        {
            int l = ronda; ronda = (ronda + 1) % sujo.Length;
            if (!sujo[l]) continue;
            sujo[l] = false;
            feitos++; subirCor = subirRelevo = true;
            int a0 = l % lx * LAD, b0 = l / lx * LAD, w = Mathf.Min(LAD, tw - a0), h = Mathf.Min(LAD, th - b0), n = 0;
            Color[] q = quadro, qn = quadroN;
            if (w != LAD || h != LAD) { q = new Color[w * h]; qn = new Color[w * h]; }
            Alisar(a0, b0);
            for (int b = b0; b < b0 + h; b++)
                for (int a = a0; a < a0 + w; a++, n++)
                {
                    int k = b * tw + a, t = tinta[k];
                    if (t == 0) { q[n] = new Color(0, 0, 0, 0); qn[n] = new Color(1, .5f, 1, .5f); continue; }
                    Color c = cores[t];
                    if (a > 0 && b > 0 && a < tw - 1 && b < th - 1 && (tinta[k - 1] != t || tinta[k + 1] != t || tinta[k - tw] != t || tinta[k + tw] != t))
                    {
                        // divisa entre duas cores: mistura com os vizinhos
                        float r = c.r * 4, g = c.g * 4, z = c.b * 4, s0 = 4;
                        for (int u = 0; u < 8; u++)
                        {
                            int t2 = tinta[k + viz[u] % 3 - 1 + (viz[u] / 3 - 1) * tw];
                            if (t2 == 0) continue;
                            float p = u < 4 ? 2 : 1;
                            Color d = cores[t2];
                            r += d.r * p; g += d.g * p; z += d.b * p; s0 += p;
                        }
                        c = new Color(r / s0, g / s0, z / s0);
                    }
                    int m = (b - b0 + ME) * LM + a - a0 + ME;
                    float re = rb[m] / fino, s;
                    // glace liquido: cor cheia, manchas do leite, beirada mais clara e so um pouco do piso aparecendo
                    int lq = (b & 255) * 256 + (a & 255); if (re > 1) re = 1;
                    s = .95f + .10f * leite[lq] + .16f * (1 - re) * (1 - re);
                    if (desenho != null) s *= .85f + .15f * desenho[k] * (1 / 150f);
                    float co = (cob[k] - .5f) * 1.7f + .5f;   // rampa larga: o corte em .5 sai liso entre os pontos
                    if (co > borda[k]) co = borda[k];
                    q[n] = new Color(c.r * s, c.g * s, c.b * s, co < 0 ? 0 : co);
                    float sx = (rb[m - 1] - rb[m + 1]) * .5f + ondaX[lq] * ONDA, sz = (rb[m - LM] - rb[m + LM]) * .5f + ondaY[lq] * ONDA, i = 1f / Mathf.Sqrt(sx * sx + sz * sz + 1);
                    // relevo no formato que o jogo espera: x no canal alfa, y no verde
                    qn[n] = new Color(1, sz * i * .5f + .5f, 1, sx * i * .5f + .5f);
                }
            tex.SetPixels(a0, b0, w, h, q, 0);
            nor.SetPixels(a0, b0, w, h, qn, 0);
        }
        // as duas figuras sobem para a placa de video em quadros alternados
        if (tudo) { tex.Apply(false, false); nor.Apply(false, false); subirCor = subirRelevo = false; return; }
        if (desenha > 0) return;
        if (subirCor && (!vezRelevo || !subirRelevo)) { tex.Apply(false, false); subirCor = false; vezRelevo = true; desenha = tw * th > 200000 ? .034f : .024f; }
        else if (subirRelevo) { nor.Apply(false, false); subirRelevo = false; vezRelevo = false; desenha = tw * th > 200000 ? .034f : .024f; }
    }
    static readonly int[] viz = { 1, 3, 5, 7, 0, 2, 6, 8 };

    // estouro de tinta com bracos e respingos que voam
    void Estourar(Vector3 p, int j, float f)
    {
        float y = AltEm(p);
        if (!float.IsNaN(y)) p.y = y;
        marcas.Add(new Marca { p = p, r = .8f * f, ir = .3f, j = j, t = tempo });
        int k = UnityEngine.Random.Range(8, 11);
        for (int i = 0; i < k; i++)
        {
            float a = 6.2832f * (i + UnityEngine.Random.value * .7f) / k, L = UnityEngine.Random.Range(1f, 1.75f) * f;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            for (float s = .6f * f; s < L; s += .06f) marcas.Add(new Marca { p = p + d * s, r = (.30f - .17f * s / L) * f, ir = .1f, j = j, t = tempo + s * .07f });
            marcas.Add(new Marca { p = p + d * L, r = .17f * f * UnityEngine.Random.Range(.7f, 1.2f), ir = .08f, j = j, t = tempo + L * .08f });
        }
        for (int i = 0; i < 14; i++)
        {
            float a = UnityEngine.Random.value * 6.2832f, v = UnityEngine.Random.Range(1.6f, 3.6f) * f;
            Soltar(p + Vector3.up * .25f, new Vector3(Mathf.Cos(a) * v, UnityEngine.Random.Range(2.5f, 5f), Mathf.Sin(a) * v), UnityEngine.Random.Range(.06f, .15f), j);
        }
    }
    void Soltar(Vector3 p, Vector3 v, float r, int j)
    {
        if (gotas.Count > 48) return;
        var g = CB10Pecas.Nova("gota", chao.transform, matGota[j + 1]);
        g.position = p;
        g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        g.localScale = new Vector3(r, r, r) * .8f;
        gotas.Add(new Gota { go = g, v = v, r = r, j = j });
    }
    void Gotas(float dt)
    {
        for (int i = marcas.Count - 1; i >= 0; i--)
            if (marcas[i].t <= tempo) { Carimbo(marcas[i].p, marcas[i].r, marcas[i].ir, marcas[i].j, .5f); marcas.RemoveAt(i); }
        for (int i = gotas.Count - 1; i >= 0; i--)
        {
            var g = gotas[i];
            g.v.y -= 14f * dt;
            Vector3 p = g.go.position + g.v * dt;
            g.go.position = p;
            float y = AltEm(p);
            bool bateu = !float.IsNaN(y) && p.y <= y + .02f && p.y > y - .6f;
            if (bateu) Carimbo(new Vector3(p.x, y, p.z), g.r, .05f, g.j, .4f);
            if (bateu || p.y < -6f) { UnityEngine.Object.Destroy(g.go.gameObject); gotas.RemoveAt(i); }
        }
    }

    // os perigos de cada mapa tambem entram aqui; so as fatias do aniversario ficam de fora, porque a tinta ficaria no ar
    readonly CB10Perigos perigos = new CB10Perigos("Pinta Tudo", 6, 8, false);
    public override void Update(float dt)
    {
        base.Update(dt);
        if (!pronto)
        {
            tentar -= dt;
            if (tentar <= 0) { tentar = .5f; Preparar(); }
            return;
        }
        if (tex == null) return;
        try
        {
            tempo += dt;
            if (dt > 0) { perigos.Passo(dt); Pocas(dt); }
            var L = m_CharacterSystem.PlayersParty.Players;
            for (int i = 0; i < L.Count && i < 16; i++)
            {
                var p = L[i];
                if (!p.IsSpawned) { tem[i] = false; continue; }
                Vector3 v = p.PlayerDataModule.transform.position;
                float raio = RAIO;
                // andar nao pinta: so o tiro (pinta_andando=sim em CakeBash10.txt volta ao jeito antigo)
                if (Andando && !p.PlayerDataModule.IsStunned)
                {
                    Vector3 de = tem[i] ? ultimo[i] : v;
                    float dist = Vector3.Distance(de, v);
                    if (dist > 3f) { de = v; dist = 0; }
                    if (!tem[i] || dist > .05f)
                    {
                        int passos = Mathf.Min(16, 1 + (int)(dist / .12f));
                        for (int s = 1; s <= passos; s++) Carimbo(Vector3.Lerp(de, v, (float)s / passos), raio, .16f, p.PlayerIndex, .5f);
                        ultimo[i] = v;
                        anda[i] += dist;
                        if (anda[i] > .4f)
                        {
                            anda[i] = 0;
                            float a = UnityEngine.Random.value * 6.2832f, vv = UnityEngine.Random.Range(1.2f, 2.2f);
                            Soltar(v + Vector3.up * .1f, new Vector3(Mathf.Cos(a) * vv, UnityEngine.Random.Range(1.5f, 2.6f), Mathf.Sin(a) * vv), UnityEngine.Random.Range(.04f, .09f), p.PlayerIndex);
                        }
                        tem[i] = true;
                    }
                }
                if (p.IsBot) Bot(i, p, v, dt);
            }
            Itens(dt, L.Count);
            Tiros(dt);
            Gotas(dt);
            Painel(dt);
            parcial -= dt;
            if (parcial <= 0) { parcial = 1f; Contar(false); }
            desenha -= dt;
            Desenhar();
            Medir();
        }
        catch (Exception e) { tex = null; CB10.Aviso("Pinta Tudo: erro durante a partida: " + e); }
    }

    // ---------- bots: alternam entre pintar e brigar ----------
    void Bot(int i, TastyPlayerInfo p, Vector3 v, float dt)
    {
        humor[i] -= dt;
        var mov = p.PlayerDataModule.MovementController;
        if (humor[i] <= 0)
        {
            pintando[i] = !pintando[i];
            humor[i] = pintando[i] ? UnityEngine.Random.Range(6f, 10f) : UnityEngine.Random.Range(2f, 4f);
            if (pintando[i])
            {
                if (alvo[i] == null) alvo[i] = new GameObject("CB10_AlvoBot" + i).transform;
                alvo[i].position = Destino(p.PlayerIndex, v);
                mov.ForceFollowTarget(alvo[i], true);
                p.PlayerDataModule.NavMeshRigidbody.ForceDisable = false;
            }
            else mov.StopFollowTarget();
        }
        if (pintando[i] && alvo[i] != null)
        {
            Vector3 d = alvo[i].position - v; d.y = 0;
            if (d.sqrMagnitude < .35f || UnityEngine.Random.value < dt * .25f) alvo[i].position = Destino(p.PlayerIndex, v);
        }
        // pega e usa o que estiver perto
        var ic = p.PlayerDataModule.InteractionController;
        if (ic == null) return;
        var arma = p.PlayerDataModule.WeaponHolder == null ? null : p.PlayerDataModule.WeaponHolder.CurrentlyHeldWeapon;
        foreach (var it in itens)
        {
            if (it.go == null || it.t < 1.2f) continue;
            if (it.w != null && it.w == arma && it.tipo == 1 && UnityEngine.Random.value < dt * .8f) { it.uso += 99; Golpe(p); return; }
            if (it.dono != null || (it.go.transform.position - v).sqrMagnitude > .8f) continue;
            if (it.g != null)
            {
                if (!ic.CanInteractWith(it.g)) continue;
                float a = UnityEngine.Random.value * 6.2832f;
                it.dono = p;
                it.g.ThrowToTarget(v + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * UnityEngine.Random.Range(1.5f, 3f), 60f, ic);
                return;
            }
            if (it.w != null && arma == null && ic.CanInteractWith(it.w)) { ic.ValidateInteractionResult(ic.TryStartInteraction(it.w), it.w); return; }
        }
    }

    Vector3 Destino(int j, Vector3 v)
    {
        float melhor = -99; Vector3 r = v;
        for (int t = 0; t < 14; t++)
        {
            int k = livres[UnityEngine.Random.Range(0, livres.Count)], a = k % gx, b = k / gx;
            var q = new Vector3(x0 + (a + .5f) * CEL, alt[k], z0 + (b + .5f) * CEL);
            int o = dono[(b * PPC + 1) * tw + a * PPC + 1];
            float nota = (o == j + 1 ? -3f : o == 0 ? 1.5f : 1f) - Vector3.Distance(q, v) * .22f + UnityEngine.Random.value;
            if (nota > melhor) { melhor = nota; r = q; }
        }
        foreach (var it in itens) if (it.go != null && it.dono == null && (it.go.transform.position - v).sqrMagnitude < 6f && UnityEngine.Random.value < .6f) r = it.go.transform.position;
        return r;
    }

    bool vezRelevo; int quadros, lentos; float tempoReal, pior;
    void Medir() { float u = Time.unscaledDeltaTime; if (u > .5f) return; quadros++; tempoReal += u; if (u > .04f) lentos++; if (u > pior) { pior = u; quando = tempoReal; } }

    // ---------- painel: quanto cada cor tem e os ultimos segundos ----------
    void Painel(float dt)
    {
        if (faixa == null) faixa = new GameObject("CB10_Faixa").AddComponent<CB10Faixa>();
        var L = m_CharacterSystem.PlayersParty.Players;
        faixa.n = 0;
        for (int i = 0; i < L.Count && faixa.n < 16; i++)
        {
            int j = L[i].PlayerIndex;
            if (j < 0 || j > 15 || !L[i].IsTakingPartInGame()) continue;
            faixa.parte[faixa.n] = conta[j + 1] / (float)Mathf.Max(1, total); faixa.cor[faixa.n] = cores[j + 1]; faixa.quem[faixa.n] = L[i]; faixa.n++;
        }
        if (CB10Times.ligado)
        {
            // em equipes a barra so tem os dois times
            float a = 0, b = 0; for (int i = 0; i < faixa.n; i++) { int k = CB10Times.Time(faixa.quem[i]); if (k == 0) a += faixa.parte[i]; else if (k == 1) b += faixa.parte[i]; }
            a *= CB10Times.Peso(0); b *= CB10Times.Peso(1); float z = Mathf.Max(1, a + b);
            faixa.n = 2; faixa.parte[0] = a / z; faixa.parte[1] = b / z; for (int i = 0; i < 2; i++) { faixa.cor[i] = Viva(CB10Times.CorTime(i)); faixa.quem[i] = null; }
        }
        var s = Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyMatchSystem>();
        faixa.resta = s != null && s.MatchTimerEnabled ? s.CurrentMatchTimer : 99;
    }

    // ---------- itens do proprio jogo ----------
    // so os de ataque: 1 = pirulito (pancada), 3 = o que se arremessa na fase
    void Procurar()
    {
        var achados = new List<ItemSpawner>();
        var m = GameModeDataModule<CookieBashGameModeDataModule>.Instance;
        if (m != null) achados.AddRange(m.transform.root.GetComponentsInChildren<ItemSpawner>(true));
        if (achados.Count == 0) achados.AddRange(UnityEngine.Object.FindObjectsOfType<ItemSpawner>());
        foreach (var s in achados)
        {
            if (s.m_PickablePrefabs == null || s.name.Contains("Gross") || s.name.Contains("Fruit") || s.name.Contains("Cookie")) continue;
            foreach (var g in s.m_PickablePrefabs)
            {
                if (g == null) continue;
                if (pirulito == null && g.GetComponent<WeaponItem>() != null) pirulito = g;
                if (g.GetComponent<ItemGrabInteractable>() != null && g.GetComponent<JamFruit>() == null && (g.GetComponent<ItemGrabInteractable>().m_InteractableType & InteractableType.ThrowableWeapon) != 0 && !jogaveis.Contains(g)) jogaveis.Add(g);
            }
        }
        string t = "";
        foreach (var g in jogaveis) t += " " + g.name;
        CB10.Aviso("Pinta Tudo: itens da fase: pirulito=" + (pirulito != null) + ", arremesso=" + t);
    }

    void Itens(float dt, int n)
    {
        proxItem -= dt;
        if (proxItem <= 0 && ComItens)
        {
            proxItem = UnityEngine.Random.Range(2.5f, 5f);
            int vivos = 0;
            foreach (var it in itens) if (it.go != null) vivos++;
            if (vivos < 5) try { NovoItem(); } catch (Exception e) { proxItem = 9999; CB10.Aviso("Pinta Tudo: falha ao criar item: " + e); }
        }
        for (int i = itens.Count - 1; i >= 0; i--)
        {
            var it = itens[i];
            if (it.go == null) { itens.RemoveAt(i); continue; }
            it.t += dt;
            if (it.w != null)
            {
                if (!it.w.m_CanPick && !it.w.IsCarried && it.t > 1.1f && !it.w.Destroying) it.w.SetCanPick(true);
                var d = it.w.IsCarried ? Portador(it.w) : null;
                if (d != it.dono) { it.dono = d; }
                if (it.w.IsCarried && d != null && it.uso > 90f) { d.PlayerDataModule.WeaponHolder.DropWeapon(true); it.uso = -999; }
            }
            // item largado fora do chao
            if (it.go != null && it.go.transform.position.y < -8f) UnityEngine.Object.Destroy(it.go);
        }
    }
    TastyPlayerInfo Portador(WeaponItem w)
    {
        foreach (var p in m_CharacterSystem.PlayersParty.Players)
            if (p.IsSpawned && p.PlayerIndex < 16 && p.PlayerDataModule.WeaponHolder != null && p.PlayerDataModule.WeaponHolder.CurrentlyHeldWeapon == w) return p;
        return null;
    }

    // sem itens caindo: so tinta, soco e o saco de confeiteiro
    static bool ComItens { get { return CB10.Opcao("pinta_itens", "nao") == "sim"; } }
    void NovoItem()
    {
        int tipo = UnityEngine.Random.value < .45f ? 1 : 3;
        if (pirulito == null) tipo = 3;
        if (jogaveis.Count == 0) tipo = 1;
        if (tipo == 1 && pirulito == null) return;
        int k = livres[UnityEngine.Random.Range(0, livres.Count)];
        var pos = new Vector3(x0 + (k % gx + .5f) * CEL, alt[k] + 5f, z0 + (k / gx + .5f) * CEL);
        var pre = tipo == 1 || tipo == 2 ? pirulito : jogaveis[UnityEngine.Random.Range(0, jogaveis.Count)];
        var go = UnityEngine.Object.Instantiate(pre, pos, Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0));
        go.name = "CB10_Item" + tipo;
        var it = new Item { go = go, tipo = tipo, g = go.GetComponent<ItemGrabInteractable>(), w = go.GetComponent<WeaponItem>() };
        if (it.g != null) { var c = go.AddComponent<CB10Bomba>(); c.modo = this; c.item = it.g; }
        if (it.w != null) it.w.m_MaximumUseCount = tipo == 1 ? 3 : 999;
        go.SetActive(true);
        itens.Add(it);
    }

    // o ovo (ou outro arremessavel) bateu em algo depois de jogado
    public void Bateu(ItemGrabInteractable g, TastyPlayerInfo p)
    {
        if (tex == null || p == null || p.PlayerIndex > 15) return;
        Estourar(g.transform.position, p.PlayerIndex, g.gameObject.name == "CB10_Item0" ? 1.2f : .95f);
        Som(p);
        if (g.gameObject.name == "CB10_Item0") UnityEngine.Object.Destroy(g.gameObject); else UnityEngine.Object.Destroy(g.gameObject, 1.5f);
    }
    // pancada com o item na mao
    public static void Pancada(WeaponHolder h)
    {
        try { if (atual != null && atual.tex != null && h.m_PlayerDataModule != null && h.HasWeapon) atual.Golpe(h.m_PlayerDataModule.PlayerInfo); }
        catch (Exception e) { CB10.Aviso("Pinta Tudo: erro na pancada: " + e); }
    }
    void Golpe(TastyPlayerInfo p)
    {
        if (p == null || p.PlayerIndex > 15) return;
        Vector3 v = p.PlayerDataModule.transform.position, f = p.PlayerDataModule.transform.forward;
        f.y = 0; f.Normalize();
        Estourar(v + f * 1.0f, p.PlayerIndex, .85f);
        Som(p);
    }
    static void Som(TastyPlayerInfo p)
    {
        try { var h = p.PlayerDataModule.Hittable; if (h != null && h.m_OnSmallHitSoundEvent != null) h.m_OnSmallHitSoundEvent.Post(p.PlayerDataModule.gameObject); } catch (Exception) { }
    }

    // ---------- resultado: partes de 1000 do chao ----------
    void Contar(bool fim)
    {
        if (dono == null || total == 0) return;
        string s = "Pinta Tudo, " + lavadas + " pocas lavaram a tinta, resultado:";
        foreach (var p in m_CharacterSystem.PlayersParty.Players)
        {
            if (!p.IsTakingPartInGame() || p.PlayerIndex > 15) continue;
            p.SetScore(Mathf.Round(1000f * conta[p.PlayerIndex + 1] / total));
            s += " P" + (p.PlayerIndex + 1) + "=" + p.CurrentScore;
        }
        if (fim) CB10.Aviso(s);
    }

    void SoltarBots()
    {
        var L = m_CharacterSystem.PlayersParty.Players;
        for (int i = 0; i < L.Count && i < 16; i++)
        {
            if (alvo[i] == null) continue;
            if (L[i].IsSpawned && pintando[i]) L[i].PlayerDataModule.MovementController.StopFollowTarget();
            UnityEngine.Object.Destroy(alvo[i].gameObject);
            alvo[i] = null;
            pintando[i] = false;
        }
    }

    // quando a partida acaba o jogo para de atualizar o modo: o que estava voando ficava parado no ar
    void Varrer()
    {
        foreach (var x in tiros) if (x.go != null) UnityEngine.Object.Destroy(x.go.gameObject); tiros.Clear();
        foreach (var x in gotas) if (x.go != null) UnityEngine.Object.Destroy(x.go.gameObject); gotas.Clear();
        foreach (var x in saco) if (x != null) x.carga = 0;
    }
    protected override void OnMatchStateChange(TastyMatchSystem.MatchState s)
    {
        if (s == TastyMatchSystem.MatchState.Ending || s == TastyMatchSystem.MatchState.Ended) Varrer();
        if (s == TastyMatchSystem.MatchState.Ending)
        {
            for (int j = 0; j < 16; j++) Marcar(j, 0);
            try { SoltarBots(); if (faixa != null) faixa.acabou = true; if (tex != null) Desenhar(true); Contar(true); CB10.Aviso("Pinta Tudo: " + (int)(quadros / Mathf.Max(.1f, tempoReal)) + " quadros por segundo em media, " + lentos + " engasgos de mais de 40 ms, pior " + (int)(pior * 1000) + " ms aos " + (int)quando + "s"); } catch (Exception e) { CB10.Aviso("Pinta Tudo: erro na contagem: " + e); }
        }
        if (s == TastyMatchSystem.MatchState.Ended)
        {
            // tira da mao antes da tela final
            try { foreach (var p in m_CharacterSystem.PlayersParty.Players) if (p.IsSpawned && p.PlayerDataModule.WeaponHolder != null && p.PlayerDataModule.WeaponHolder.HasWeapon) p.PlayerDataModule.WeaponHolder.DropWeapon(); } catch (Exception e) { CB10.Aviso("Pinta Tudo: erro ao largar itens: " + e); }
        }
        base.OnMatchStateChange(s);
    }

    public override void Destroy()
    {
        try
        {
            if (atual == this) atual = null; CB10Aro.Tirar();
            SoltarBots();
            foreach (var it in itens) if (it.go != null) UnityEngine.Object.Destroy(it.go);
            itens.Clear();
            foreach (var x in saco) if (x != null) UnityEngine.Object.Destroy(x.gameObject);
            if (faixa != null) UnityEngine.Object.Destroy(faixa.gameObject);
            if (chao != null) UnityEngine.Object.Destroy(chao);
            if (tex != null) UnityEngine.Object.Destroy(tex);
            if (nor != null) UnityEngine.Object.Destroy(nor);
        }
        catch (Exception e) { CB10.Aviso("Pinta Tudo: erro ao encerrar: " + e); }
        base.Destroy();
    }
}

// percebe quando o arremessavel bate depois de jogado
public class CB10Bomba : MonoBehaviour
{
    public PintaTudoGameMode modo;
    public ItemGrabInteractable item;
    bool usado;
    void OnCollisionEnter(Collision c)
    {
        if (usado || item == null || modo == null || item.IsGrabbed) return;
        var q = item.GetLatestThrower();
        if (q == null || q.m_PlayerDataModule == null || c.gameObject == q.m_PlayerDataModule.gameObject) return;
        usado = true;
        try { modo.Bateu(item, q.m_PlayerDataModule.PlayerInfo); } catch (Exception e) { CB10.Aviso("Pinta Tudo: erro no estouro: " + e); }
    }
}


// barra embaixo da tela dividida pelas cores do chao, com as porcentagens; nos ultimos 10 segundos vira contagem
public class CB10Faixa : MonoBehaviour
{
    public int n; public readonly float[] parte = new float[16]; public readonly Color[] cor = new Color[16];
    public float resta = 99; public bool acabou;
    public readonly TastyPlayerInfo[] quem = new TastyPlayerInfo[16];
    CB10Placas pl;
    Transform trilho, moldura, brilho, aviso, seg, titulo; Mesh segM;
    // cada doce tem a sua cor no trilho, a divisa, a medalha com o rosto e o numero
    class Vaga { public Transform tira, div, disco, cor, rosto, num; public Mesh malha; public float v, x, tam = 1, salto; public int visto = -1; public bool posto; }
    readonly Vaga[] vaga = new Vaga[16];
    int ultimo = -1, lider = -1; float pulo, entra, relogio, tTitulo = 9; bool avisou;
    const float PROP = .050f, MX = 1804f / 1760, MY = 132f / 88;      // medidas da figura da moldura
    static readonly Vector3 Nada = new Vector3(.0001f, .0001f, .0001f);
    void Awake()
    {
        CB10Pecas.Carregar(); CB10Pecas.Mais("ritmo.dat"); CB10Pecas.Mais("chefao.dat"); CB10Pecas.Mais("barra.dat");
        pl = new CB10Placas(transform);
        trilho = pl.Nova("b_fundo", 1, 1, Color.white, 3400, true); brilho = pl.Nova("b_brilho", 1, 1, Color.white, 3403, true); moldura = pl.Nova("b_moldura", 1, 1, Color.white, 3405, true);
        aviso = pl.Nova("pilula", 1, 1, Color.white, 3440, true); seg = pl.Nova("numeros", 1, 1, Color.white, 3441, true); segM = new Mesh(); seg.GetComponent<MeshFilter>().sharedMesh = segM;
        titulo = pl.Nova("t_dez", 1, 1, Color.white, 3442, true);
        trilho.localScale = brilho.localScale = moldura.localScale = aviso.localScale = seg.localScale = titulo.localScale = Nada;
    }
    // o rosto e o mesmo icone que o jogo usa no placar
    Transform Rosto(TastyPlayerInfo p, int fila, int time)
    {
        if (p == null) { CB10Pecas.Mais("equipes.dat"); var q = pl.Nova("eq_fruta" + time, 1, 1, Color.white, fila, true); var mq = new Material(q.GetComponent<MeshRenderer>().sharedMaterial); mq.renderQueue = fila; q.GetComponent<MeshRenderer>().sharedMaterial = mq; return q; }
        try
        {
            var s = p.CurrentPlayerSkinInfo.CakeIcon;
            var a = s.vertices; var tr = s.triangles; var uv = s.uv;
            Vector2 mi = a[0], ma = a[0];
            foreach (var q in a) { mi = new Vector2(Mathf.Min(mi.x, q.x), Mathf.Min(mi.y, q.y)); ma = new Vector2(Mathf.Max(ma.x, q.x), Mathf.Max(ma.y, q.y)); }
            float e = 1 / Mathf.Max(.001f, Mathf.Max(ma.x - mi.x, ma.y - mi.y));
            var v3 = new Vector3[a.Length]; var c = new Color[a.Length]; var t = new int[tr.Length];
            for (int i = 0; i < a.Length; i++) { v3[i] = new Vector3((a[i].x - (mi.x + ma.x) * .5f) * e, (a[i].y - (mi.y + ma.y) * .5f) * e, 0); c[i] = Color.white; }
            for (int i = 0; i < tr.Length; i++) t[i] = tr[i];
            var m = new Mesh(); m.vertices = v3; m.uv = uv; m.colors = c; m.triangles = t;
            var r = pl.Nova("b_cor", 1, 1, Color.white, fila, true);
            r.GetComponent<MeshFilter>().sharedMesh = m;
            var mat = new Material(r.GetComponent<MeshRenderer>().sharedMaterial); mat.SetTexture(Shader.PropertyToID("_MainTex"), s.texture); mat.renderQueue = fila;
            r.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return r;
        }
        catch (Exception e) { CB10.Aviso("Pinta Tudo: icone do doce: " + e.Message); return null; }
    }
    // o lider fica por cima dos vizinhos
    void Filas(Vaga g, int i, bool frente)
    {
        int f = frente ? 3430 : 3410 + i % 2 * 4;
        var c = cor[i];
        pl.Trocar(g.disco, "b_disco", Color.white, f, true); pl.Trocar(g.cor, "b_cor", c, f + 1, true); pl.Trocar(g.num, "b_num", Color.white, f + 3, true);
        if (g.rosto != null) g.rosto.GetComponent<MeshRenderer>().sharedMaterial.renderQueue = f + 2;
    }
    void LateUpdate()
    {
        var c = Camera.main;
        if (c == null) return;
        float dt = Time.deltaTime, D = Mathf.Max(1.5f, c.nearClipPlane * 3), H = Mathf.Tan(c.fieldOfView * .5f * .0174533f) * D, W = H * c.aspect;
        relogio += dt; entra = Mathf.Clamp01(entra + (acabou ? -3 : 3) * dt);
        Transform t = c.transform;
        Vector3 o = t.position + t.forward * D, X = t.right, Y = t.up, Z = t.forward * (-.001f * D);
        float larg = Mathf.Min(1.90f, W / H * 1.70f) * H, alt = larg * PROP, sobe = entra * entra * (3 - 2 * entra);
        Vector3 b = o - Y * (H * (1.30f - .47f * sobe));
        Por(trilho, b, t, larg, alt); Por(brilho, b, t, larg, alt); Por(moldura, b, t, larg * MX, alt * MY);
        int melhor = -1;
        for (int i = 0; i < n && i < 16; i++) if (melhor < 0 || parte[i] > parte[melhor] + (melhor == lider ? .004f : 0)) melhor = i;
        if (n > 0 && parte[melhor] < .01f) melhor = -1;
        float x = -larg * .5f, M = .118f * H;
        for (int i = 0; i < 16; i++)
        {
            var g = vaga[i];
            if (i >= n) { if (g != null) Sumir(g); continue; }
            if (g == null)
            {
                g = vaga[i] = new Vaga();
                g.tira = pl.Nova("", 1, 1, cor[i], 3401, true); g.div = pl.Nova("b_div", 1, 1, Color.white, 3404, true);
                g.disco = pl.Nova("b_disco", 1, 1, Color.white, 3410, true); g.cor = pl.Nova("b_cor", 1, 1, cor[i], 3411, true); g.rosto = Rosto(quem[i], 3412, i);
                g.num = pl.Nova("b_num", 1, 1, Color.white, 3413, true); g.malha = new Mesh(); g.num.GetComponent<MeshFilter>().sharedMesh = g.malha;
                Filas(g, i, false);
            }
            if (melhor != lider && (i == melhor || i == lider)) { Filas(g, i, i == melhor); if (i == melhor) g.salto = 1; }
            g.v += (parte[i] - g.v) * (1 - Mathf.Exp(-dt * 6));
            float l = larg * g.v;
            Por(g.tira, b + X * (x + l * .5f) + Z, t, l, alt);
            x += l;
            Por(g.div, b + X * x + Z, t, l > alt * .22f ? alt * .30f : 0, alt);
            g.x = x - l * .5f;
        }
        lider = melhor;
        // as medalhas ficam em cima da cor de cada um, sem encostar umas nas outras
        float lim = larg * .5f - M * .45f; float anterior = -99;
        for (int i = 0; i < n && i < 16; i++) { var g = vaga[i]; float f = M * (i == lider || i - 1 == lider ? 1.17f : 1.03f); g.x = Mathf.Max(g.x, Mathf.Max(-lim, anterior + f)); anterior = g.x; }
        anterior = 99;
        for (int i = Mathf.Min(n, 16) - 1; i >= 0; i--) { var g = vaga[i]; float f = M * (i == lider || i + 1 == lider ? 1.17f : 1.03f); g.x = Mathf.Min(g.x, Mathf.Min(lim, anterior - f)); anterior = g.x; }
        for (int i = 0; i < n && i < 16; i++)
        {
            var g = vaga[i];
            if (!g.posto) { g.posto = true; g.num.position = Vector3.zero; vx[i] = g.x; }
            vx[i] += (g.x - vx[i]) * (1 - Mathf.Exp(-dt * 9));
            g.tam += ((i == lider ? 1.28f : 1) - g.tam) * (1 - Mathf.Exp(-dt * 10));
            g.salto = Mathf.Max(0, g.salto - dt * 2.2f);
            float e = M * g.tam * (1 + .16f * Mathf.Sin(g.salto * 3.1416f)), y = alt * .62f + e * .52f + M * .35f * Mathf.Abs(Mathf.Sin(g.salto * 6.2832f)) * g.salto;
            Vector3 p = b + X * vx[i] + Y * y + Z * 2;
            Por(g.disco, p, t, e, e); Por(g.cor, p, t, e, e);
            if (g.rosto != null) { Por(g.rosto, p - Y * (e * .01f), t, e * (quem[i] == null ? .98f : .74f), e * (quem[i] == null ? .98f : .74f)); if (i == lider) g.rosto.rotation = t.rotation * Quaternion.Euler(0, 0, 5 * Mathf.Sin(relogio * 5)); }
            int q = Mathf.RoundToInt(parte[i] * 100);
            if (q != g.visto) { g.visto = q; CB10Cartao.Escrever(g.malha, q + "/"); }      // na figura b_num a ultima casa e o %
            float a = e * .46f;
            Por(g.num, p - Y * (e * .52f), t, a, a);
        }
        // ultimos 10 segundos
        int s = Mathf.CeilToInt(resta);
        if (!acabou && s <= 10 && s > 0)
        {
            if (!avisou) { avisou = true; tTitulo = 0; }
            if (s != ultimo) { ultimo = s; pulo = 1; CB10Cartao.Escrever(segM, s.ToString()); }
            pulo = Mathf.Max(0, pulo - dt * 3);
            float e = H * (.17f + .07f * pulo * pulo);
            Vector3 p = b + Y * (H * .30f);
            Por(aviso, p, t, e * 1.55f, e * .95f); Por(seg, p + Z * 3, t, e * .72f, e * .72f);
        }
        else { aviso.localScale = Nada; seg.localScale = Nada; }
        tTitulo += dt;
        float z = tTitulo < .16f ? tTitulo / .16f * 1.12f : tTitulo < .26f ? 1.12f - (tTitulo - .16f) * 1.2f : tTitulo < 1.5f ? 1 : Mathf.Max(0, 1 - (tTitulo - 1.5f) * 6);
        Por(titulo, o + Y * H * .25f + Z * 4, t, H * 1.3f * z, H * .325f * z);
    }
    readonly float[] vx = new float[16];
    static void Sumir(Vaga g) { g.tira.localScale = g.div.localScale = g.disco.localScale = g.cor.localScale = g.num.localScale = Nada; if (g.rosto != null) g.rosto.localScale = Nada; }
    static void Por(Transform a, Vector3 p, Transform cam, float w, float h) { a.position = p; a.rotation = cam.rotation; a.localScale = w < .0005f || h < .0005f ? Nada : new Vector3(w, h, 1); }
}

// na fabrica a boca do fogao tomava quase um quarto da area: durante o Pinta Tudo o piso inteiro da lugar a uma
// copia dele com a boca pequena e sem o degrau em volta, e o fogo encolhe junto
public static class CB10Aro
{
    public const float DENTRO = 1.30f, FOGO = .62f; static MeshRenderer velho;
    static GameObject go; static readonly List<KeyValuePair<Transform, Vector3>> antes = new List<KeyValuePair<Transform, Vector3>>();
    public static bool Montar()
    {
        if (go != null) { if (antes.Count == 0) Fogo(); return true; } Tirar();
        try
        {
            foreach (var x in UnityEngine.Object.FindObjectsOfType<MeshRenderer>()) if (x.gameObject.name == "FA_PlayableFloor") velho = x;
            if (velho == null) return false;
            var m = new Mesh();
            using (Stream f = new FileStream(Application.streamingAssetsPath + "/CakeBash10/forno.dat", FileMode.Open, FileAccess.Read))
            {
                int nv = CB10Pecas.Int(f), nt = CB10Pecas.Int(f); var q = new float[nv * 8]; Buffer.BlockCopy(CB10Pecas.Bytes(f, nv * 32), 0, q, 0, nv * 32); var t = new int[nt]; Buffer.BlockCopy(CB10Pecas.Bytes(f, nt * 4), 0, t, 0, nt * 4);
                var v = new Vector3[nv]; var n = new Vector3[nv]; var u = new Vector2[nv]; var c = new Color[nv];
                for (int i = 0; i < nv; i++) { v[i] = new Vector3(q[i * 3], q[i * 3 + 1], q[i * 3 + 2]); int k = nv * 3 + i * 3; n[i] = new Vector3(q[k], q[k + 1], q[k + 2]); k = nv * 6 + i * 2; u[i] = new Vector2(q[k], q[k + 1]); c[i] = Color.white; }
                m.vertices = v; m.normals = n; m.uv = u; m.colors = c; m.triangles = t; m.RecalculateTangents(); m.RecalculateBounds();
            }
            go = new GameObject("CB10_Aro"); go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = velho.sharedMaterial; velho.enabled = false;
            Fogo();
            CB10.Aviso("Pinta Tudo: boca do fogao menor, " + antes.Count + " pecas do fogo ajustadas"); return true;
        }
        catch (Exception e) { CB10.Aviso("Pinta Tudo: aro do fogao: " + e); Tirar(); return false; }
    }
    static void Fogo()
    {
            foreach (var f in UnityEngine.Object.FindObjectsOfType<FirePitMapEvent>())
            {
                if (f.m_FireDispenser == null) continue; var o = f.m_FireDispenser.transform; Menor(o);
                // as chamas so obedecem ao proprio tamanho
                foreach (var q in o.GetComponentsInChildren<ParticleSystem>(true)) if (q.transform != o) Menor(q.transform);
            }
    }
    static void Menor(Transform t) { antes.Add(new KeyValuePair<Transform, Vector3>(t, t.localScale)); t.localScale = t.localScale * FOGO; }
    public static void Tirar()
    {
        foreach (var x in antes) if (x.Key != null) x.Key.localScale = x.Value; antes.Clear();
        if (go != null) UnityEngine.Object.Destroy(go); go = null; if (velho != null) velho.enabled = true; velho = null;
    }
}
