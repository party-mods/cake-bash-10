using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Batata Quente: carvoes em brasa caem na fase e grudam em quem passa perto. Bater passa o carvao adiante;
// quem soma 10 segundos com um deles pega fogo, tosta e sai. Ganha o ultimo que nao tostou.
public class BrasaGameMode : GameMode, ITimeAliveGameMode
{
    CB10Brasas c; bool erro; readonly float[] tempos = new float[16];
    public BrasaGameMode(GameModeInfo info) : base(info) { }
    // guardado fora do mapa: na tela final a fase ja foi embora, e ainda e preciso saber quem tostou
    static readonly HashSet<TastyPlayerInfo> tostou = new HashSet<TastyPlayerInfo>(); static readonly Dictionary<TastyPlayerInfo, Color> corDe = new Dictionary<TastyPlayerInfo, Color>();
    static bool Valendo { get { var m = Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyMatchSystem>(); return m != null && m.CurrentGameMode is BrasaGameMode; } }
    public static bool Saiu(TastyPlayerInfo p) { return Valendo && tostou.Contains(p); }
    public static void Zerar() { tostou.Clear(); corDe.Clear(); }
    public static void Entrou(TastyPlayerInfo p, Color c) { corDe[p] = c; }
    public static void Tostou(TastyPlayerInfo p) { tostou.Add(p); }
    // tela final: quem ganhou aparece limpo e quem perdeu aparece tostado
    public static void Final(EndMatchMenu m, List<TastyPlayerInfo> v)
    {
        if (v == null || corDe.Count == 0 || !Valendo) return;
        try { new GameObject("CB10_Tostados").AddComponent<CB10Tostados>().Montar(m, corDe, v); } catch (Exception e) { CB10.Aviso("Brasa: tela final: " + e); }
    }

    public override void Init()
    {
        base.Init();
        try { c = new GameObject("CB10_Brasas").AddComponent<CB10Brasas>(); c.tempos = tempos; Zerar(); c.Montar(); }
        catch (Exception e) { erro = true; CB10.Aviso("Brasa: falha ao montar: " + e); }
        m_CharacterSystem.SpawnAllReadyPlayers(GameModeInfo.PlayerPrefab);
        if (c != null) c.total = c.doces.Count;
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
        try { if (c != null) c.Entrar(p, m_CharacterSystem.CharactersParentObject.transform); } catch (Exception e) { CB10.Aviso("Brasa: entrada: " + e); }
    }
    public override void Update(float dt)
    {
        base.Update(dt);
        if (erro || c == null) return;
        try { c.Passo(dt); }
        catch (Exception e) { erro = true; CB10.Aviso("Brasa: erro durante a partida: " + e); }
    }
    public override bool MustEnd() { return erro || c == null || c.Acabou; }
    public float GetTimeAliveForPlayer(int i) { return i >= 0 && i < 16 ? tempos[i] : -1f; }
    protected override void OnMatchStateChange(TastyMatchSystem.MatchState s)
    {
        if (s == TastyMatchSystem.MatchState.Ending && c != null) c.Fim();
        base.OnMatchStateChange(s);
    }
    public override void Destroy()
    {
        try { if (c != null) { c.Limpar(); UnityEngine.Object.Destroy(c.gameObject); } }
        catch (Exception e) { CB10.Aviso("Brasa: erro ao encerrar: " + e); }
        base.Destroy();
    }
}

public class CB10Brasas : MonoBehaviour
{
    const float LIMITE = 10, QUEIMA = 2.7f, TOSTA = .75f, RC = .315f;
    public class Doce
    {
        public TastyPlayerInfo p; public TastyPlayerDataModule d; public Carvao c;
        public float calor, imune, fogo = -1, tosta = -1, bate = -1, soco, pensa; public bool fora;
        public Material mat; public Color cor; public Transform alvo; public Carvao viu; public CB10Mola pulo; public Vector3 lugar; public float defesa, parado, poupa, carga, arma = -1, mira, bateF = -1, levanta, razao, religa; public List<AttackEffect> golpes; public float avanco; public bool semGolpe; public CharacterAttackLauncher l;
        public Transform disco, num; public Mesh malha; public int visto = -1, tique = 99; public float salta;
        public bool Livre { get { return !fora && fogo < 0 && p.IsSpawned; } }
    }
    public class Carvao
    {
        public Transform corpo, pedra, brilho, halo, sombra; public Vector3 p, v; public float alt, va, espera, solto, some = -1; public bool caindo = true;
        public Doce dono, ultimo; public float tUltimo, tGruda = 9; public Quaternion gira = Quaternion.identity; public float faisca;
        public Vector3 pos, vel, restoP; public Transform resto; public float tRumo, lado = 1; public Vector3 rumo; public float tRic, tResto = 9, tLivre, salto = -1; public int saltos; public Vector3 deSalto, ateSalto; public Doce presa; public CB10Fios fios;
    }
    class Ovo { public Transform go, s, fundo, aro, xis; public Mesh aroM, xisM; public Vector3 p; public float t; public string tipo; }
    class Solto { public Transform go; public Vector3 p, v; public float t, raio, esc, alt, va, dura; public string tipo; public Quaternion gira; public readonly HashSet<Doce> bateu = new HashSet<Doce>(); }
    readonly List<Solto> soltos = new List<Solto>();
    static readonly string[] COMIDA = { "morango", "scone", "biscoito", "coracao", "urso" };
    static bool Redondo(string t) { return t == "trufa" || t == "roda"; }
    class Caco { public Transform go; public Vector3 v; public float t, tam; }
    readonly List<Ovo> ovos = new List<Ovo>(); readonly List<Caco> cacos = new List<Caco>(); Material matClara, matGema;
    float proxOvo = 9, calma; int caiOvo, tontos, empurrados;
    class Fagulha { public Transform go; public Vector3 v; public float t, vida, tam; public bool fumaca, rosa; }

    public readonly List<Doce> doces = new List<Doce>();
    public float[] tempos = new float[16];
    public int total; public bool Acabou { get; private set; }
    readonly List<Carvao> carvoes = new List<Carvao>();
    readonly List<Fagulha> fag = new List<Fagulha>(); readonly Stack<Transform> velhas = new Stack<Transform>();
    readonly List<Vector3> chao = new List<Vector3>();
    Transform pai; CB10Placas pl; Transform titulo; float tTitulo = 9, t, relogio, prox = 1.0f; bool dois;
    int saidos, rebates, ricos, pulos, chutes, passes, caidos, fogos; float piso;
    Material brasaMat; CB10Som tique, chia, foi, ploc;

    public void Montar()
    {
        gameObject.AddComponent<CB10Musica>(); CB10Pecas.Carregar(); CB10Pecas.Mais("barra.dat"); CB10Pecas.Mais("brasa.dat"); CB10Pecas.Mais("chiclete.dat");
        pl = new CB10Placas(transform);
        titulo = pl.Nova("t_passe", 1, 1, Color.white, 3412, true); titulo.localScale = ZERO;
        try { Sons(); } catch (Exception e) { CB10.Aviso("Brasa: sem sons proprios: " + e.Message); }
    }
    static readonly Vector3 ZERO = new Vector3(.0001f, .0001f, .0001f);
    // sons curtos feitos na hora: o tique da contagem, o chiado de quem recebe e o fogo pegando
    void Sons()
    {
        var a = new short[3600]; var b = new short[17000]; var f = new short[26000]; var r = new System.Random(5); float s1 = 0, s2 = 0;
        for (int i = 0; i < a.Length; i++) { float x = i / 44100f; a[i] = (short)(11000 * Mathf.Sin(x * 6.2832f * 1150) * Mathf.Exp(-x * 70)); }
        for (int i = 0; i < b.Length; i++) { float x = i / 44100f, z = (float)r.NextDouble() * 2 - 1; s1 += (z - s1) * .45f; b[i] = (short)(9500 * (z - s1) * Mathf.Exp(-x * 9) * Mathf.Min(1, x * 90)); }
        s1 = 0;
        for (int i = 0; i < f.Length; i++) { float x = i / 44100f, z = (float)r.NextDouble() * 2 - 1; s1 += (z - s1) * .10f; s2 += (s1 - s2) * .10f; f[i] = (short)Mathf.Clamp(52000 * s2 * Mathf.Sin(Mathf.Min(1, x / .16f) * 1.5708f) * Mathf.Exp(-Mathf.Max(0, x - .16f) * 7), -32000, 32000); }
        var c = new short[5200]; double fase = 0;
        for (int i = 0; i < c.Length; i++) { float x = i / 44100f; fase += 6.2832 * (260 + 900 * Mathf.Min(1, x / .07f)) / 44100; c[i] = (short)(15000 * Mathf.Sin((float)fase) * Mathf.Min(1, x * 300) * Mathf.Exp(-x * 34)); }
        ploc = new CB10Som(c, 1, .8f);
        tique = new CB10Som(a, 1, .55f); chia = new CB10Som(b, 1, .8f); foi = new CB10Som(f, 1, .9f);
    }
    static void Tocar(CB10Som s) { if (s != null) s.Tocar(); }

    public void Entrar(TastyPlayerInfo p, Transform pai)
    {
        this.pai = pai;
        var d = p.PlayerDataModule;
        var o = new Doce { p = p, d = d, imune = 1 };
        if (p.CakeModel != null && p.CakeModel.MainMaterialInstance != null && p.CakeModel.MainMaterialInstance.HasProperty("_Color")) { o.mat = p.CakeModel.MainMaterialInstance; o.cor = o.mat.GetColor(Shader.PropertyToID("_Color")); BrasaGameMode.Entrou(p, o.cor); }
        o.disco = pl.Nova("b_disco", 1, 1, Color.white, 3300, true); o.num = pl.Nova("b_num", 1, 1, Color.white, 3301, true);
        o.malha = new Mesh(); o.num.GetComponent<MeshFilter>().sharedMesh = o.malha; o.disco.localScale = o.num.localScale = ZERO;
        doces.Add(o);
        var l = d.AttackLauncher;
        if (l == null) { CB10.Aviso("Brasa: doce sem ataque"); return; }
        o.l = l as CharacterAttackLauncher;
        // so o ataque carregado arremessa; um toque apenas balanca o chiclete
        if (o.l != null) o.l.OnChargeStarted += () => { if (o.c != null && d.AnimationController != null) d.AnimationController.SetChargingAttack(false); };
        l.OnAttack += a => { bool forte = o.c != null && l.m_Attacks.Count > 3 && a == l.m_Attacks[3]; if (forte) Arremessar(o); o.bate = forte ? .15f : o.c != null ? .10f : .04f; o.defesa = .28f; o.bateF = l.m_Attacks.Count > 3 && a == l.m_Attacks[3] ? Mathf.Max(.15f, p.IsBot ? o.carga : Forca(o.l)) : -1; };
        foreach (var a in l.m_Attacks) if (a != null) a.OnHit += (q, h) => { try { Acertou(o, h as CharacterHittable); } catch (Exception e) { CB10.Aviso("Brasa: golpe: " + e.Message); } };
    }

    // arremesso: os bracos levantam segurando o carvao, o corpo inclina e joga, com a animacao do proprio jogo de atirar coisas
    void Arremessar(Doce o)
    {
        o.religa = .5f; var ac = o.d.AnimationController; if (ac != null) ac.m_AttackAnimationsEnabled = false;
        if (o.p.CakeModel != null) { var an = o.p.CakeModel.m_Animator; an.ResetTrigger("ChargeAttack"); an.ResetTrigger("OnLift"); an.SetTrigger("OnThrow"); }
    }
    // com o carvao na cabeca o ataque carregado so arremessa: sem soco e sem avanco
    void SemGolpe(Doce o, bool sem)
    {
        if (o.semGolpe == sem || o.l == null || o.l.m_Attacks.Count < 4 || o.l.m_Attacks[3] == null) return;
        var f = o.l.m_Attacks[3]; var mv = f as MovingAttack; o.semGolpe = sem;
        if (sem) { o.golpes = f.m_Hitboxes; f.m_Hitboxes = new List<AttackEffect>(); if (mv != null) { o.avanco = mv.m_MoveForce; mv.m_MoveForce = 0; } }
        else { f.m_Hitboxes = o.golpes; if (mv != null) mv.m_MoveForce = o.avanco; }
    }
    void Animar(Doce o, float dt)
    {
        var ac = o.d.AnimationController; if (ac == null || o.p.CakeModel == null) return;
        bool era = o.religa > 0; o.religa -= dt;
        if (era && o.religa <= 0) ac.m_AttackAnimationsEnabled = true;
        bool meu = !o.fora && (o.c != null || o.religa > 0);
        if (o.l != null && !o.l.IsAttacking) SemGolpe(o, meu);      // nunca troca no meio de um golpe
        ac.m_CarryAndThrowAnimationsEnabled = !meu;
        if (!meu) { o.levanta = o.razao = 0; return; }
        float quer = o.c != null && o.religa <= 0 && o.carga > .01f ? 1 : 0;
        o.levanta += (quer - o.levanta) * (1 - Mathf.Exp(-dt * 14)); if (o.religa <= 0) o.razao += (o.carga - o.razao) * (1 - Mathf.Exp(-dt * 10));
        var an = o.p.CakeModel.m_Animator; if (!an.isActiveAndEnabled) return;
        an.SetFloat("Lifting", o.levanta); an.SetFloat("ThrowDistanceRatio", o.razao);
    }
    static float Forca(CharacterAttackLauncher l) { return l == null || !l.IsCharging ? 0 : Mathf.Clamp01((Time.timeSinceLevelLoad - l.ChargeStartTime) / Mathf.Max(.1f, l.m_MaximumChargeTime)); }

    // ---------- onde da para andar ----------
    bool Mapear()
    {
        const float P = .5f; const int N = 40;
        Vector3 c = Vector3.zero; int n = 0;
        foreach (var o in doces) if (o.p.IsSpawned) { c += o.d.transform.position; n++; }
        if (n == 0) return false;
        c /= n; piso = c.y;
        var visto = new bool[N * N]; var fila = new Queue<int>();
        foreach (var o in doces)
        {
            if (!o.p.IsSpawned) continue;
            Vector3 v = o.d.transform.position - c; int a = Mathf.RoundToInt(v.x / P) + N / 2, b = Mathf.RoundToInt(v.z / P) + N / 2;
            if (a < 0 || b < 0 || a >= N || b >= N || visto[b * N + a]) continue;
            visto[b * N + a] = true; fila.Enqueue(b * N + a);
        }
        while (fila.Count > 0)
        {
            int k = fila.Dequeue(), a = k % N, b = k / N; Vector3 r;
            if (!Chao(new Vector3(c.x + (a - N / 2) * P, piso, c.z + (b - N / 2) * P), .25f, out r)) continue;
            chao.Add(r);
            for (int i = 0; i < 4; i++)
            {
                int a2 = a + (i == 0 ? 1 : i == 1 ? -1 : 0), b2 = b + (i == 2 ? 1 : i == 3 ? -1 : 0);
                if (a2 < 0 || b2 < 0 || a2 >= N || b2 >= N || visto[b2 * N + a2]) continue;
                visto[b2 * N + a2] = true; fila.Enqueue(b2 * N + a2);
            }
        }
        if (chao.Count < 8) { chao.Clear(); return false; }
        CB10.Aviso("Brasa: " + total + " doces, chao " + chao.Count + " pontos, altura " + piso);
        return true;
    }
    // ponto andavel bem embaixo de q
    static bool Chao(Vector3 q, float folga, out Vector3 r)
    {
        NavMeshHit h; r = q;
        if (!NavMesh.SamplePosition(q, out h, .6f, -1)) return false;
        Vector3 d = h.position - q;
        if (d.x * d.x + d.z * d.z > folga * folga || Mathf.Abs(d.y) > .5f) return false;
        r = h.position; return true;
    }

    // ---------- partida ----------
    bool cheio; CB10Derrame derrame;
    float Tam { get { return CB10.tamanho; } }
    float Ritmo { get { return 1 + Mathf.Clamp(t - 75, 0, 90) / 60f; } }     // partida longa: queima mais depressa
    public void Passo(float dt)
    {
        if (Acabou || dt <= 0) return;
        if (chao.Count == 0) { t += dt; if (t > prox) { prox = t + .5f; if (!Mapear() && t > 7) throw new Exception("sem chao"); } if (chao.Count == 0) return; prox = .8f; t = 0; }
        t += dt;
        int vivos = 0, livres = 0;
        foreach (var o in doces) { if (!o.fora) vivos++; if (o.Livre) livres++; }
        if (livres == 2 && total > 2 && !dois) { dois = true; Titulo("t_dois"); }

        int ativos = 0; foreach (var c in carvoes) if (c.some < 0) ativos++;
        // comeca com 3 e entra mais um a cada 20 segundos, ate 5; dai em diante sao sempre 5, mesmo com poucos doces
        int quer = livres <= 1 && total > 1 ? 0 : Mathf.Min(5, 3 + (int)(t / 20));
        // sempre sobra pelo menos um doce sem carvao, para quem esta com um ter para quem passar: os que sobram ficam soltos no chao
        int presos = 0; foreach (var o in doces) if (o.Livre && o.c != null) presos++;
        cheio = total > 1 && presos >= Mathf.Max(1, livres - 1);
        prox -= dt;
        if (ativos < quer && prox <= 0) { Cair(); prox = t < 6 ? .5f : 1.3f; }

        foreach (var o in doces)
            if (o.Livre) { Vector3 v = o.d.transform.position; if (Plano(v - o.lugar).magnitude > .9f) { o.lugar = v; o.parado = 0; } else o.parado += dt; }
        Ovos(dt, livres); Perigos(dt); if (derrame != null) derrame.Passo(dt);
        for (int i = carvoes.Count - 1; i >= 0; i--) Rolar(carvoes[i], dt);
        carvoes.RemoveAll(c => c.corpo == null);
        foreach (var o in doces) if (!o.fora) Cuidar(o, dt, ref livres);
        foreach (var o in doces) if (o.p.IsSpawned && o.p.IsBot && o.Livre) Bot(o, dt);
    }

    readonly CB10Perigos perigos = new CB10Perigos("Brasa", 3, 9);
    void Perigos(float dt) { if (perigos.Passo(dt)) calma = Mathf.Max(calma, 4); }

    // ovos caem do ceu com a mira no chao e atordoam quem estiver embaixo; quem fica parado vira alvo
    void Ovos(float dt, int livres)
    {
        if (livres > 1 || total == 1)
        {
            proxOvo -= dt; calma -= dt;
            // um ovo por vez, e nenhum enquanto um perigo do mapa esta acontecendo
            if (proxOvo <= 0 && calma <= 0 && ovos.Count == 0)
            {
                proxOvo = Mathf.Lerp(8f, 5f, Mathf.Clamp01(t / 70)) * UnityEngine.Random.Range(.85f, 1.15f); calma = 2;
                for (int i = 0; i < 1; i++)
                {
                    var a = doces[UnityEngine.Random.Range(0, doces.Count)];
                    Vector3 q = a.Livre && UnityEngine.Random.value < .7f ? a.d.transform.position + Plano(UnityEngine.Random.insideUnitSphere) * .6f : chao[UnityEngine.Random.Range(0, chao.Count)], z;
                    Botar(Chao(q, .3f, out z) ? z : chao[UnityEngine.Random.Range(0, chao.Count)]);
                }
            }
            foreach (var o in doces)
            {
                o.poupa -= dt;
                if (o.Livre && !o.d.IsStunned && o.parado > 3.5f && o.poupa <= 0 && calma <= 0 && ovos.Count == 0) { o.poupa = 6f; calma = 3; Botar(o.d.transform.position); }
            }
        }
        Soltos(dt);
        for (int i = ovos.Count - 1; i >= 0; i--)
        {
            var b = ovos[i]; b.t += dt / 1.15f;
            if (b.t < 1) continue;
            foreach (var o in doces)
            {
                if (!o.Livre) continue;
                Vector3 v = Plano(o.d.transform.position - b.p); var h = o.d.Hittable;
                if (v.magnitude > .85f * Tam || Mathf.Abs(o.d.transform.position.y - b.p.y) > 1 || h == null || h.IsInvincible || h.IsImmuneToStun || h.IsStunned) continue;
                bool ovo = b.tipo == "ovocasca" || b.tipo == "coco";
                h.Hit(10, ovo ? 3 : 8, ovo ? 1 : 0, .4f, v.sqrMagnitude < .01f ? o.d.transform.forward : v.normalized, o.d.transform.position, Vector3.up, null); if (ovo) tontos++; else empurrados++; o.pulo.d -= 5;
            }
            if (b.tipo != "ovocasca" && b.tipo != "coco") { Destroy(b.s.gameObject); ovos.RemoveAt(i); Aterrissar(b); continue; }
            if (b.tipo == "coco") CB10Coco.Quebrar(transform, b.p, Escala(b.tipo)); else CB10Cascas.Quebrar(transform, b.p, .95f * Escala(b.tipo));
            if (derrame != null) derrame.Por(b.p);
            Destroy(b.go.gameObject); Destroy(b.s.gameObject); ovos.RemoveAt(i);
        }
    }
    // metade ovos; o resto comidas do jogo, e as redondas saem rolando pela fase
    string Sorteio()
    {
        if (derrame == null) derrame = new CB10Derrame(transform, 1.5f * Mathf.Lerp(Tam, 1, .5f), "Brasa");
        if (derrame.coco) return "coco";      // no patio quem suja a mesa e a pomba
        return "ovocasca";      // as comidas que rolam ficam guardadas: cada mapa ja tem os seus objetos
    }
    void Aterrissar(Ovo b)
    {
        var o = new Solto { tipo = b.tipo, go = b.go, p = b.p, esc = Escala(b.tipo), gira = Quaternion.Euler(0, UnityEngine.Random.value * 360, 0), va = 3.2f, dura = 1.3f };
        o.raio = .60f * o.esc;
        if (Redondo(b.tipo))
        {
            // rola na direcao de alguem
            Vector3 d = Plano(UnityEngine.Random.insideUnitSphere); Doce m = null; float md = 99;
            foreach (var x in doces) if (x.Livre) { float q = Plano(x.d.transform.position - b.p).magnitude + UnityEngine.Random.value * 3; if (q > 1 && q < md) { md = q; m = x; } }
            if (m != null) d = Plano(m.d.transform.position - b.p);
            o.v = (d.sqrMagnitude < .01f ? Vector3.right : d.normalized) * Mathf.Lerp(3.2f, 4.6f, Mathf.Clamp01(t / 70)); o.dura = 5; o.gira = Quaternion.LookRotation(o.v.normalized);
        }
        else for (int c = 0; c < 6; c++) Pedaco(matClara, b.p, new Vector3(UnityEngine.Random.Range(-2f, 2f), UnityEngine.Random.Range(1.2f, 2.6f), UnityEngine.Random.Range(-2f, 2f)), .05f);
        soltos.Add(o); Som(doces[0], true);
    }
    float Escala(string t) { return Mathf.Lerp(Tam, 1, .3f) * (t == "ovocasca" ? 1.35f : t == "coco" ? CB10Coco.tam : t == "trufa" ? .80f : t == "roda" ? .70f : .72f); }
    void Soltos(float dt)
    {
        for (int i = soltos.Count - 1; i >= 0; i--)
        {
            var o = soltos[i]; o.t += dt;
            o.va -= 15 * dt; o.alt += o.va * dt; if (o.alt < 0) { o.alt = 0; o.va = o.va < -1.5f ? -o.va * .4f : 0; }
            if (o.v.sqrMagnitude > .01f)
            {
                Vector3 r, q = o.p + o.v * dt;
                if (Chao(q, .15f, out r)) o.p = new Vector3(q.x, r.y, q.z); else { o.t = Mathf.Max(o.t, o.dura); o.p = q; }      // saiu da fase: some
                float gr = o.v.magnitude * dt / o.raio * 57.3f; o.gira = Quaternion.AngleAxis(gr, Vector3.Cross(Vector3.up, o.v.normalized)) * o.gira;
                if (o.t < o.dura) foreach (var x in doces)
                    {
                        if (!x.Livre || o.bateu.Contains(x)) continue;
                        Vector3 v = Plano(x.d.transform.position - o.p); var h = x.d.Hittable;
                        if (v.magnitude > o.raio + .30f * Tam || h == null || h.IsInvincible || Mathf.Abs(x.d.transform.position.y - o.p.y) > 1) continue;
                        o.bateu.Add(x); h.Hit(8, 9, 0, .25f, (o.v.normalized + v.normalized * .5f).normalized, x.d.transform.position, Vector3.up, null); x.pulo.d -= 3; empurrados++;
                    }
            }
            if (o.t > o.dura + .3f) { Destroy(o.go.gameObject); soltos.RemoveAt(i); }
        }
    }
    void Botar(Vector3 p)
    {
        if (ovos.Count > 9) return;
        if (matClara == null) { matClara = CB10Pecas.Material((Texture)null, new Color(1, .99f, .94f), .85f); matGema = CB10Pecas.Material((Texture)null, new Color(1, .74f, .12f), .85f); }
        var b = new Ovo { p = p, tipo = Sorteio(), s = new GameObject("CB10_Mira").transform };
        b.go = b.tipo == "coco" ? CB10Coco.Nova(transform) : CB10Pecas.Nova(b.tipo, transform);
        b.s.SetParent(transform, false); b.s.position = p + Vector3.up * .05f; b.s.localScale = ZERO; b.go.localScale = ZERO;
        b.fundo = CB10Pecas.Sombra(b.s, new Color(1, .16f, .22f, .34f)); b.aro = CB10Pecas.Marca(b.s, 1, out b.aroM); b.xis = CB10Pecas.Marca(b.s, 0, out b.xisM);
        b.aro.localPosition = new Vector3(0, .012f, 0); b.xis.localPosition = new Vector3(0, .02f, 0);
        ovos.Add(b); caiOvo++;
        // os bots percebem, uns mais rapido que outros
        foreach (var o in doces) if (o.p.IsBot && Plano(o.d.transform.position - p).magnitude < 1.2f) o.pensa = UnityEngine.Random.Range(.15f, .95f);
    }
    void Pedaco(Material m, Vector3 p, Vector3 v, float z)
    {
        if (cacos.Count > 80) return;
        var g = CB10Pecas.Nova("gota", transform, m); g.position = p + Vector3.up * .2f; g.localScale = new Vector3(z, z, z); cacos.Add(new Caco { go = g, v = v, tam = z });
    }
    void DesenharOvos(float dt, float e)
    {
        foreach (var b in ovos)
        {
            float k = Mathf.Clamp01(b.t), f = Mathf.Lerp(.25f, 1.02f, Mathf.Clamp01(k * 2.5f)), a = Mathf.Lerp(2.1f, 1.22f, k * k * (3 - 2 * k)), x = k < .75f ? .52f : .82f * (1 + .05f * Mathf.Sin(relogio * 22)), z = Escala(b.tipo);
            b.go.position = b.p + Vector3.up * (.4f + 9.5f * (1 - k * k)); b.go.rotation = b.tipo == "coco" ? Quaternion.Euler(0, b.t * 120, 0) : Quaternion.Euler(b.t * 300, b.t * 100, 0); b.go.localScale = new Vector3(z, z, z);
            b.s.localScale = new Vector3(.80f * e, 1, .80f * e); int n = (int)(relogio / .15f);
            CB10Pecas.Quadro(b.aroM, n, 1); CB10Pecas.Quadro(b.xisM, n + 1, 0);
            b.fundo.localScale = new Vector3(f, 1, f); b.aro.localScale = new Vector3(a, 1, a); b.xis.localScale = new Vector3(x, 1, x);
        }
        foreach (var o in soltos)
        {
            float some = Mathf.Clamp01(1 - (o.t - o.dura) / .3f), z = o.esc * some + .0001f, am = o.v.sqrMagnitude > .01f ? 0 : .22f * Mathf.Exp(-o.t * 6) * Mathf.Cos(o.t * 26);
            o.go.localScale = new Vector3(z * (1 + am * .6f), z * (1 - am), z * (1 + am * .6f)); o.go.rotation = o.gira;
            o.go.position = o.p + Vector3.up * (o.alt + (o.tipo == "trufa" ? .58f : o.tipo == "roda" ? .70f : 0) * z);
        }
        for (int i = cacos.Count - 1; i >= 0; i--)
        {
            var c = cacos[i]; c.t += dt; c.v.y -= 10 * dt; c.go.position += c.v * dt;
            if (c.t > .8f) { Destroy(c.go.gameObject); cacos.RemoveAt(i); continue; }
            float z = c.tam * Mathf.Clamp01((.8f - c.t) * 4) + .0001f; c.go.localScale = new Vector3(z, z, z);
        }
    }

    void Cair()
    {
        // longe de quem ja esta com um, e nunca dois no mesmo canto
        Vector3 m = chao[0]; float nota = -1;
        for (int k = 0; k < 30; k++)
        {
            Vector3 q = chao[UnityEngine.Random.Range(0, chao.Count)]; float n = UnityEngine.Random.value * 2, perto = 9;
            foreach (var c in carvoes) perto = Mathf.Min(perto, Plano(c.p - q).magnitude);
            n += Mathf.Min(3, perto);
            // nunca em cima de alguem
            float gente = 9; foreach (var x in doces) if (x.Livre) gente = Mathf.Min(gente, Plano(x.d.transform.position - q).magnitude);
            n += 4 * Mathf.Min(1.8f, gente);
            if (n > nota) { nota = n; m = q; }
        }
        var o = new Carvao { p = m, alt = 9.5f, va = -1.5f, corpo = new GameObject("CB10_Carvao").transform };
        o.corpo.SetParent(transform, false);
        o.pedra = CB10Pecas.Nova("carvao", o.corpo);
        o.brilho = CB10Pecas.Nova("carvao", o.corpo, Brilho()); o.brilho.localScale = new Vector3(1.012f, 1.012f, 1.012f); Sem(o.brilho);
        CB10Pecas.Nova("chiclete", o.corpo);
        o.fios = new CB10Fios(transform);
        o.halo = pl.Nova("halo", 1, 1, new Color(1, .75f, .55f, .8f), 3090, false);
        o.sombra = CB10Pecas.Sombra(transform, new Color(.55f, .06f, .02f, .60f));
        o.gira = UnityEngine.Random.rotation;
        carvoes.Add(o); caidos++;
        if (caidos == 1) Titulo("t_passe");
    }
    static void Sem(Transform x) { var r = x.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
    // as rachaduras acesas, desenhadas por cima da pedra e pulsando
    Material Brilho()
    {
        if (brasaMat != null) return brasaMat;
        brasaMat = new Material(pl.Mat("brasa", Color.white, 3000, false));      // o mapa de brilho original, com a intensidade dele
        return brasaMat;
    }
    static Vector3 Plano(Vector3 v) { v.y = 0; return v; }

    void Rolar(Carvao c, float dt)
    {
        c.tUltimo -= dt; c.tGruda += dt; c.tResto += dt;
        if (c.some >= 0) { c.some += dt; if (c.some > .3f) { Destroy(c.corpo.gameObject); Destroy(c.sombra.gameObject); c.fios.Fechar(); Destroy(c.halo.gameObject); c.corpo = null; } return; }
        if (c.dono != null) { c.solto = c.tLivre = 0; c.saltos = 0; c.salto = -1; return; }
        if (!c.caindo) c.tLivre += dt;
        if (cheio) c.tLivre = Mathf.Min(c.tLivre, 2);
        // muito tempo sem alcancar ninguem: pode estar preso num canto, leva um empurrao e tenta de novo
        if (c.tLivre > 12) { c.tLivre = 4; c.v = Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward * 5; c.lado = -c.lado; }
        if (c.alt > 0 || c.va > 0)
        {
            c.va -= 15 * dt; c.alt += c.va * dt;
            if (c.alt <= 0)
            {
                c.alt = 0;
                if (c.caindo) { c.caindo = false; Faiscas(c.p + Vector3.up * .1f, 12, 2.4f); Tocar(chia); }
                c.va = c.va < -2.2f ? -c.va * .36f : 0;
            }
        }
        if (!c.caindo)
        {
            c.solto += dt;
            // ninguem pegou: ele vai rolando pelo chao atras do doce mais perto, cada vez mais rapido, sem pular
            if (cheio) c.solto = Mathf.Min(c.solto, 2);
            if (c.solto > 3.2f)
            {
                Doce m = null; float md = 99;
                foreach (var o in doces) if (o.Livre && o.c == null && o.imune <= 0) { float q = Plano(o.d.transform.position - c.p).magnitude; if (q < md) { md = q; m = o; } }
                if (m != null)
                {
                    c.tRumo -= dt; if (c.tRumo <= 0) { c.tRumo = .12f; c.rumo = Rumo(c, m.d.transform.position); }
                    c.v = Vector3.Lerp(c.v, c.rumo * Mathf.Min(6f, 1.4f + (c.solto - 3.2f) * .55f), 1 - Mathf.Exp(-dt * 4));
                }
            }
            else c.v *= Mathf.Exp(-dt * (c.alt > .02f ? .3f : 1.5f));
            Andar(c, dt);
        }
        // gruda em quem estiver perto
        if (c.caindo || c.alt > 1.25f * Tam) return;
        // soco na hora certa, antes de grudar: rebate
        if (!c.caindo && c.v.sqrMagnitude > 5) foreach (var o in doces) if (Rebater(c, o)) return;
        // bateu em quem ja tem um carvao: ricocheteia para um lado qualquer
        c.tRic -= dt;
        if (c.tRic <= 0 && !c.caindo && c.v.sqrMagnitude > 6)
            foreach (var o in doces)
            {
                if (o.fora || o.c == null || o == c.ultimo && c.tUltimo > 0) continue;
                Vector3 w = Plano(c.p - o.d.transform.position);
                if (w.magnitude > .68f * Tam || Vector3.Dot(w, c.v) > 0 || Mathf.Abs(o.d.transform.position.y - c.p.y) > 1.1f) continue;
                Vector3 sai = Quaternion.Euler(0, UnityEngine.Random.Range(-85f, 85f), 0) * (w.sqrMagnitude > .001f ? w.normalized : -c.v.normalized);
                c.v = sai * Mathf.Clamp(c.v.magnitude * 1.05f, 6.5f, 12); c.va = UnityEngine.Random.Range(1.8f, 2.8f); c.tRic = .25f; c.ultimo = null; c.tUltimo = 0; c.solto = 0; ricos++;
                o.pulo.d -= 4; o.c.vel += (-sai * 6 + Vector3.up * 2) * Tam;
                Faiscas(c.p + Vector3.up * (c.alt + .2f), 12, 2.8f); Tocar(ploc); Som(o, true);
                break;
            }
        Doce g = null; float gd = (c.v.sqrMagnitude > 9 ? .74f : .63f) * Tam;
        foreach (var o in doces)
        {
            if (!o.Livre || o.c != null || o.imune > 0 || o.bate >= 0 || c.tUltimo > 0 && o == c.ultimo) continue;
            float q = Plano(o.d.transform.position - c.p).magnitude;
            if (q < gd && Mathf.Abs(o.d.transform.position.y - c.p.y) < 1.1f) { gd = q; g = o; }
        }
        if (g == null) return;
        if (!cheio) { Grudar(c, g); cheio = false; int n = 0, l = 0; foreach (var o in doces) if (o.Livre) { l++; if (o.c != null) n++; } cheio = total > 1 && n >= Mathf.Max(1, l - 1); return; }
        // ja tem carvao demais nos doces: este so e chutado para o lado
        Vector3 f = Plano(c.p - g.d.transform.position); c.v = (f.sqrMagnitude < .001f ? g.d.transform.forward : f.normalized) * Mathf.Clamp(c.v.magnitude, 2.6f, 5); c.solto = 0;
    }
    // direcao ate o doce rolando pelo chao: se a frente esta tapada, abre o angulo e contorna, sem trocar de lado a toa
    static Vector3 Rumo(Carvao c, Vector3 ate)
    {
        Vector3 d = Plano(ate - c.p), r; float L = d.magnitude; if (L < .05f) return Vector3.zero; d /= L;
        for (int i = 0; i < 6; i++)
            for (int k = 0; k < (i == 0 ? 1 : 2); k++)
            {
                float lado = k == 0 ? c.lado : -c.lado; Vector3 q = Quaternion.Euler(0, 28 * i * lado, 0) * d;
                if (!Chao(c.p + q * .35f, .10f, out r) || L > .7f && !Chao(c.p + q * .75f, .10f, out r)) continue;
                if (i > 0) c.lado = lado; return q;
            }
        return d;
    }
    void Andar(Carvao c, float dt)
    {
        if (c.v.sqrMagnitude < .0004f) { c.v = Vector3.zero; return; }
        Vector3 antes = c.p, r, q = c.p + c.v * dt;
        if (Chao(q, .12f, out r)) c.p = new Vector3(q.x, r.y, q.z);
        else if (Chao(c.p + new Vector3(c.v.x * dt, 0, 0), .12f, out r)) { c.p = new Vector3(c.p.x + c.v.x * dt, r.y, c.p.z); c.v.z *= -.6f; }
        else if (Chao(c.p + new Vector3(0, 0, c.v.z * dt), .12f, out r)) { c.p = new Vector3(c.p.x, r.y, c.p.z + c.v.z * dt); c.v.x *= -.6f; }
        else { c.v *= -.6f; if (!Chao(c.p, .2f, out r) && NavMeshPerto(c.p, out r)) c.p = r; }
        Vector3 a = c.p - antes; a.y = 0;
        if (a.sqrMagnitude > 1e-7f) c.gira = Quaternion.AngleAxis(a.magnitude / (RC * Tam) * 57.3f, Vector3.Cross(Vector3.up, a.normalized)) * c.gira;
    }
    static bool NavMeshPerto(Vector3 q, out Vector3 r) { NavMeshHit h; r = q; if (!NavMesh.SamplePosition(q, out h, 3, -1)) return false; r = h.position; return true; }

    void Grudar(Carvao c, Doce o)
    {
        c.pos = c.corpo.position; c.vel = c.v * .4f; c.tGruda = 0; c.caindo = false; c.v = Vector3.zero; c.alt = c.va = 0; c.dono = o; o.c = c;
        o.calor = Mathf.Min(o.calor, LIMITE - 1);      // quem ja esta quase ainda tem 1 segundo para reagir
        o.pulo.d += 5; o.tique = 99; o.salta = 1; o.pensa = 0; o.soco = UnityEngine.Random.Range(.6f, 1f); o.bate = -1;
        if (o.d.AnimationController != null) o.d.AnimationController.SetChargingAttack(false);
        o.d.MovementController.AddSpeedMultiplier(1.13f, c);
        Tocar(chia); Tocar(ploc); Pingos(o.d.transform.position + Vector3.up * .9f * Tam, 8);
    }
    void Soltar(Doce o) { if (o.c == null) return; if (o.p.IsSpawned) o.d.MovementController.RemoveSpeedMultiplier(o.c); o.c.dono = null; o.c = null; }

    // quem esta com o carvao passa para quem levar a pancada
    void Acertou(Doce o, CharacterHittable h)
    {
        if (Acabou || h == null || o.c == null || !o.Livre) return;
        foreach (var q in doces)
        {
            if (q.d != h.m_PlayerDataModule || q == o) continue;
            if (!q.Livre || q.c != null || q.imune > 0 || CB10Times.Parceiros(q.p, o.p)) return;
            var c = o.c; Fiapo(c, o.d.transform, Vector3.zero); o.bate = -1;
            Soltar(o); o.imune = 1.5f; c.ultimo = o; c.tUltimo = 1.5f;
            Grudar(c, q); passes++;
            Faiscas(q.d.transform.position + Vector3.up * .8f * Tam, 9, 2.2f);
            return;
        }
    }
    // ataque com o carvao na cabeca: o chiclete estica, solta e ele voa para a frente
    void Lancar(Doce o)
    {
        var c = o.c; Transform m = o.d.transform; float e = Tam, f = Mathf.Clamp01(o.bateF); Vector3 r, dir = Mirar(o, m.forward);
        Fiapo(c, m, Vector3.zero); Soltar(o); o.imune = 1.2f; o.pulo.d -= 3;
        c.ultimo = o; c.tUltimo = 1.4f; c.solto = 0; c.p = Chao(m.position + dir * (.35f * e), .15f, out r) ? r : m.position;
        c.pos = c.corpo.position; c.alt = Mathf.Clamp(c.pos.y - c.p.y - RC * e, .5f * e, 1.1f * e); c.va = 1.2f + .8f * f; c.v = dir * Mathf.Lerp(5.5f, 11.5f, f); c.tGruda = 0; o.carga = 0; o.arma = -1; chutes++;
        Som(o, true); Tocar(ploc); Faiscas(c.pos, 8, 2.2f);
    }
    // ajuda a mirar em quem esta mais ou menos na frente
    Vector3 Mirar(Doce o, Vector3 frente)
    {
        frente = Plano(frente).normalized; Vector3 bom = frente; float nota = .80f;
        foreach (var q in doces)
        {
            if (q == o || !q.Livre || q.c != null || q.imune > 0 || CB10Times.Parceiros(q.p, o.p)) continue;
            Vector3 v = Plano(q.d.transform.position - o.d.transform.position); float d = v.magnitude;
            if (d < .05f || d > 6) continue;
            float n = Vector3.Dot(v / d, frente) - d * .012f; if (n > nota) { nota = n; bom = v / d; }
        }
        return (frente * .25f + bom * .75f).normalized;
    }
    bool Rebater(Carvao c, Doce o)
    {
        if (!o.Livre || o.c != null || o.defesa <= 0 || c.tUltimo > 0 && o == c.ultimo) return false;
        Vector3 v = Plano(c.p - o.d.transform.position);
        if (v.magnitude > 1.25f * Tam + .1f || Vector3.Dot(v, o.d.transform.forward) < -.15f * Tam || Mathf.Abs(o.d.transform.position.y - c.p.y) > 1.1f) return false;
        c.v = Quaternion.Euler(0, UnityEngine.Random.Range(-50f, 50f), 0) * o.d.transform.forward * Mathf.Clamp(c.v.magnitude * 1.1f, 8, 13);
        c.va = UnityEngine.Random.Range(1.6f, 2.6f); c.solto = 0; c.tRic = .1f; c.ultimo = o; c.tUltimo = .8f; o.imune = Mathf.Max(o.imune, .5f); o.defesa = 0; o.bate = -1; o.pulo.d += 3; rebates++;
        Faiscas(c.p + Vector3.up * (c.alt + .2f), 14, 3); Tocar(ploc); Som(o, true); return true;
    }
    // fios que ficam presos em quem soltou (ou no chao) e arrebentam
    void Fiapo(Carvao c, Transform de, Vector3 p) { c.resto = de; c.restoP = p; c.tResto = 0; }

    // pancada em carvao solto: sai rolando
    void Chutar(Doce o)
    {
        Transform k = o.d.transform; float e = Tam;
        foreach (var c in carvoes)
        {
            if (c.dono != null || c.some >= 0 || c.caindo || c.salto >= 0 || c.alt > .8f) continue;
            Vector3 v = Plano(c.p - k.position); float f = Vector3.Dot(v, k.forward), l = Mathf.Abs(Vector3.Dot(v, k.right));
            if (f < -.1f || f > 1.55f * e || l > .75f * e) continue;
            Vector3 dir = (k.forward + (v.sqrMagnitude > .01f ? v.normalized * .5f : Vector3.zero)).normalized;
            dir = Mirar(o, dir); Fiapo(c, null, c.p); Tocar(ploc); chutes++;
            // toque: empurra de leve; carregado: vai longe
            c.v = dir * (o.bateF < 0 ? 4f : Mathf.Lerp(6, 11.5f, o.bateF)); c.va = o.bateF < 0 ? 1.1f : 1.9f; c.solto = 0; c.ultimo = o; c.tUltimo = 1.2f;
            Faiscas(c.p + Vector3.up * .2f, 7, 2); Som(o, true);
        }
    }
    static void Som(Doce o, bool forte)
    {
        try { var h = o.d.Hittable; var e = h == null ? null : forte ? h.m_OnLargeHitSoundEvent : h.m_OnStunSoundEvent; if (e != null) e.Post(o.d.gameObject); }
        catch (Exception) { }
    }

    void Cuidar(Doce o, float dt, ref int livres)
    {
        if (!o.p.IsSpawned) { Soltar(o); Sair(o); return; }
        o.imune -= dt; o.defesa -= dt;
        if (o.bate >= 0) { o.bate -= dt; if (o.bate < 0 && o.Livre) 
            {
                if (o.c == null) Chutar(o);
                else if (o.bateF >= 0 && o.c.tGruda > .35f) Lancar(o);
                else { o.c.vel += (o.d.transform.forward * 7 + Vector3.up) * Tam; Tocar(ploc); }
            }
        }
        if (!o.p.IsBot)
        {
            bool sim = o.c != null && o.fogo < 0 && o.l != null && o.l.IsCharging && Time.timeSinceLevelLoad - o.l.ChargeStartTime > o.l.m_ChargeToStartStrongAttack;
            o.carga = sim ? Forca(o.l) : Mathf.Max(0, o.carga - dt * 7);
        }
        else if (o.c == null || o.arma < 0) o.carga = Mathf.Max(0, o.carga - dt * 7);
        if (o.tosta >= 0) { o.tosta += dt; if (o.tosta >= TOSTA) Sumir(o); return; }
        if (o.fogo >= 0)
        {
            o.fogo += dt;
            if (o.fogo < QUEIMA) o.d.MovementController.TriggerFireEffect(1.35f, null);
            else Tostar(o);
            return;
        }
        if (o.c == null) return;      // o calor nao baixa: os segundos com carvao vao somando ate o fim
        o.calor = Mathf.Min(LIMITE, o.calor + dt * Ritmo);
        int s = Mathf.CeilToInt(LIMITE - o.calor);
        if (s != o.tique) { if (s <= 3 && s > 0) { Tocar(tique); o.salta = 1; } o.tique = s; }
        if (o.calor < LIMITE || livres < 2 && total > 1) return;
        // pegou fogo: corre desesperado como no mapa do forno
        livres--; fogos++; o.fogo = 0;
        // o carvao de quem queimou nao some: cai e sai rolando
        var c = o.c; Soltar(o); Faiscas(c.corpo.position, 16, 3);
        c.p = o.d.transform.position; Vector3 pe; if (Chao(c.p, .3f, out pe) || NavMeshPerto(c.p, out pe)) c.p = pe;
        c.alt = .8f * Tam; c.va = 2.4f; c.v = Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward * 3.5f; c.solto = c.tLivre = 0; c.ultimo = o; c.tUltimo = 1;
        SoltarBot(o);
        o.d.MovementController.TriggerFireEffect(1.35f, null);
        Tocar(foi);
    }
    void Tostar(Doce o)
    {
        o.tosta = 0;
        o.d.MovementController.StopFireEffect();
        Som(o, false);
        o.d.SetNavigationActive(false);
        o.d.MovementController.DisableAgent(); o.d.MovementController.DisableOrientation(); o.d.MovementController.ReplicatePosition = false;
        if (o.d.NavMeshRigidbody != null) o.d.NavMeshRigidbody.ForceDisable = true;
        if (o.d.Hittable != null) o.d.Hittable.AddInvincibility();
        if (o.d.AttackLauncher != null) o.d.AttackLauncher.DisableAttack();
        if (pai != null) o.d.transform.SetParent(pai);
        CB10Times.Desmarca(o.d);
        if (o.d.FloorRing != null) o.d.FloorRing.gameObject.SetActive(false);
        o.pulo.d -= 3;
        for (int i = 0; i < 8; i++) Fumaca(o.d.transform.position + Vector3.up * (.4f + .5f * UnityEngine.Random.value) * Tam, .9f);
        Titulo("t_tostou");
    }
    void Sumir(Doce o)
    {
        for (int i = 0; i < 14; i++) Fumaca(o.d.transform.position + Vector3.up * (.1f + .9f * UnityEngine.Random.value) * Tam, 1.5f);
        Faiscas(o.d.transform.position + Vector3.up * .5f, 10, 2.5f);
        if (o.p.CakeModel != null) o.p.CakeModel.transform.localScale = Vector3.one;
        o.d.gameObject.SetActive(false);
        Sair(o);
    }
    // um de cada vez, para nunca empatar
    void Sair(Doce o)
    {
        if (o.fora || Acabou) return;
        o.fora = true; saidos++; BrasaGameMode.Tostou(o.p); o.disco.localScale = o.num.localScale = ZERO;
        Marcar(o, saidos);
        Doce u = null; int n = 0;
        foreach (var q in doces) if (!q.fora) { n++; u = q; }
        // em equipes acaba quando so sobra um time
        bool time = CB10Times.ligado && u != null; if (time) foreach (var q in doces) if (!q.fora && q != u && !CB10Times.Parceiros(q.p, u.p)) time = false;
        if (n > (total > 1 ? 1 : 0) && !time) return;
        Acabou = true;
        if (u == null) return;
        foreach (var c in carvoes) if (c.some < 0) { c.dono = null; c.some = 0; }
        foreach (var b in ovos) { Destroy(b.go.gameObject); Destroy(b.s.gameObject); }
        ovos.Clear();
        foreach (var b in soltos) Destroy(b.go.gameObject);
        soltos.Clear();
        foreach (var q in doces)
        {
            if (q.fora) continue;
            Marcar(q, total); q.disco.localScale = q.num.localScale = ZERO;
            if (q.c != null && q.p.IsSpawned) q.d.MovementController.RemoveSpeedMultiplier(q.c);
            q.c = null; SoltarBot(q);
            if (!q.p.IsSpawned) continue;
            if (q.fogo >= 0) { q.d.MovementController.StopFireEffect(); q.fogo = -1; }
            q.calor = 0; q.p.CakeModel.m_Animator.SetTrigger("OnVictory");
        }
        Titulo("t_brasa_fim");
        CB10.Aviso("Brasa: fim aos " + (int)t + "s, vence P" + (u.p.PlayerIndex + 1) + (u.p.IsBot ? " (bot)" : "") + "; " + caidos + " carvoes, " + passes + " passes, " + chutes + " chutes, " + ricos + " ricochetes, " + fogos + " tostados, " + caiOvo + " ovos, " + perigos.quantos + " perigos do mapa, " + rebates + " rebatidas, " + tontos + " atordoados, " + empurrados + " empurrados");
    }
    void Marcar(Doce o, int pontos) { o.p.SetScore(pontos); if (o.p.PlayerIndex >= 0 && o.p.PlayerIndex < 16) tempos[o.p.PlayerIndex] = t; }

    // ---------- bots ----------
    void Bot(Doce o, float dt)
    {
        Vector3 v = o.d.transform.position;
        o.pensa -= dt; o.soco -= dt;
        if (o.d.IsStunned) { o.arma = -1; return; }
        if (o.alvo == null)
        {
            o.alvo = new GameObject("CB10_AlvoBot").transform; o.alvo.SetParent(transform, false); o.alvo.position = v;
            o.d.MovementController.ForceFollowTarget(o.alvo, true); o.d.NavMeshRigidbody.ForceDisable = false;
        }
        var l = o.d.AttackLauncher; bool pode = l != null && l.CanAttack && !l.IsAttacking && o.soco <= 0;
        if (o.c != null)
        {
            // com o carvao: corre atras do mais facil de alcancar
            Doce m = null; float md = 99;
            foreach (var q in doces)
            {
                if (q == o || !q.Livre || q.c != null || q.imune > .5f || CB10Times.Parceiros(q.p, o.p)) continue;
                float z = Plano(q.d.transform.position - v).magnitude; if (z < md) { md = z; m = q; }
            }
            if (m == null) { o.alvo.position = v; return; }
            Vector3 ate = Plano(m.d.transform.position - v);
            o.alvo.position = m.d.transform.position;
            if (o.arma >= 0)
            {
                // carregando: estica o chiclete e solta
                o.arma += dt; o.carga = Mathf.Clamp01(o.arma / 1.1f);
                if (o.arma < o.mira) return;
                o.arma = -1; o.soco = UnityEngine.Random.Range(.5f, 1f);
                if (l == null || !l.CanAttack || l.IsAttacking || l.m_Attacks.Count < 4) return;
                // de vez em quando erra a mira, para dar chance a quem foge
                float erra = UnityEngine.Random.value < .3f ? UnityEngine.Random.Range(50, 90) * (UnityEngine.Random.value < .5f ? -1 : 1) : 0;
                if (ate.sqrMagnitude > .001f) o.d.MovementController.ForceOrientation(Quaternion.Euler(0, erra, 0) * Quaternion.LookRotation(ate));
                l.ExecuteAttack(3, o.carga);
                return;
            }
            if (md < 1.05f * Tam && pode)
            {
                o.soco = UnityEngine.Random.Range(.6f, 1.1f);
                if (ate.sqrMagnitude > .001f) o.d.MovementController.ForceOrientation(Quaternion.LookRotation(ate));
                l.ExecuteAttack(0);
            }
            else if (md < 4.2f * Tam && pode && UnityEngine.Random.value < dt * 3) { o.arma = 0; o.mira = UnityEngine.Random.Range(.35f, .85f); }
            return;
        }
        o.arma = -1;
        // sem carvao: chuta o que estiver chegando e foge de quem esta com um
        foreach (var c in carvoes)
        {
            if (c.dono != null || c.some >= 0 || c.caindo || c.salto >= 0) continue;
            Vector3 q = Plano(c.p - v);
            if (c.v.sqrMagnitude > 9 && q.magnitude < 1.5f * Tam && Vector3.Dot(q, c.v) < 0)
            {
                // vem voando: as vezes consegue rebater
                if (pode && c != o.viu) { o.viu = c; if (UnityEngine.Random.value < .35f) { o.soco = .8f; o.d.MovementController.ForceOrientation(Quaternion.LookRotation(q)); l.ExecuteAttack(0); return; } }
                continue;
            }
            if (q.magnitude < 1.35f * Tam && q.magnitude > .65f * Tam && pode && UnityEngine.Random.value < dt * 4)
            {
                o.soco = UnityEngine.Random.Range(.8f, 1.5f);
                o.d.MovementController.ForceOrientation(Quaternion.LookRotation(q)); l.ExecuteAttack(0); return;
            }
        }
        if (o.pensa > 0) return;
        o.pensa = UnityEngine.Random.Range(.25f, .55f);
        // o bot mais perto de um carvao solto vai la chutar, se ninguem com carvao estiver por perto
        foreach (var c in carvoes)
        {
            if (c.dono != null || c.some >= 0 || c.caindo || c.salto >= 0 || o.calor > LIMITE * .75f) continue;
            float meu = Plano(c.p - v).magnitude; bool vou = meu < 7;
            foreach (var x in doces) if (x != o && x.Livre)
                {
                    if (x.c != null) { if (Plano(x.d.transform.position - v).magnitude < 2.2f) vou = false; }
                    else if (x.p.IsBot && x.calor <= LIMITE * .75f && Plano(c.p - x.d.transform.position).magnitude < meu) vou = false;
                }
            foreach (var b in ovos) if (Plano(b.p - v).magnitude < .95f) vou = false;
            if (!vou) continue;
            o.alvo.position = c.p + Plano(v - c.p).normalized * (.95f * Tam); o.pensa = .15f; return;
        }
        Vector3 bom = v; float nota = -99;
        for (int k = 0; k < 14; k++)
        {
            Vector3 q = k == 0 ? v : chao[UnityEngine.Random.Range(0, chao.Count)]; float dist = Plano(q - v).magnitude;
            if (dist > 4.5f) continue;
            float n = -.10f * dist + UnityEngine.Random.value * .9f - (k == 0 ? .5f : 0);      // nao fica plantado
            foreach (var x in doces) if (x.c != null && x.Livre) n += Medo(v, q, x.d.transform.position, 3.2f);
            foreach (var c in carvoes) if (c.dono == null && c.some < 0) n += Medo(v, q, c.p + c.v * .3f, 1.7f);
            foreach (var b in ovos) n += Medo(v, q, b.p, 1.1f);
            foreach (var b in soltos) if (b.v.sqrMagnitude > .01f) n += Medo(v, q, b.p + b.v * .4f, 1.4f);
            foreach (var x in doces) if (x != o && x.Livre && Plano(x.d.transform.position - q).magnitude < 1) n -= .35f;
            if (n > nota) { nota = n; bom = q; }
        }
        o.alvo.position = bom;
    }
    // quanto o caminho de a ate b passa perto do perigo
    static float Medo(Vector3 a, Vector3 b, Vector3 x, float raio)
    {
        Vector3 ab = Plano(b - a), ax = Plano(x - a); float L = ab.sqrMagnitude, k = L < .001f ? 0 : Mathf.Clamp01(Vector3.Dot(ax, ab) / L);
        float meio = (ax - ab * k).magnitude, fim = Plano(x - b).magnitude, r = -1.2f * Mathf.Clamp01(1 - fim / raio);
        if (k > .02f) r -= 1.6f * Mathf.Clamp01(1 - meio / (raio * .55f));
        return r;
    }
    void SoltarBot(Doce o)
    {
        if (o.alvo == null) return;
        if (o.p.IsSpawned) o.d.MovementController.StopFollowTarget();
        Destroy(o.alvo.gameObject); o.alvo = null;
    }

    // ---------- faiscas e fumaca ----------
    void Faiscas(Vector3 p, int n, float f) { for (int i = 0; i < n; i++) Nova(p, UnityEngine.Random.insideUnitSphere * f + Vector3.up * f * .7f, .45f, .16f, false); }
    void Fumaca(Vector3 p, float f) { Nova(p + Plano(UnityEngine.Random.insideUnitSphere) * .25f, Plano(UnityEngine.Random.insideUnitSphere) * .7f * f + Vector3.up * UnityEngine.Random.Range(.4f, 1.1f), UnityEngine.Random.Range(.7f, 1.1f), .42f * f, true); }
    static readonly Color[] TOM = { new Color(1, .80f, .45f, .95f), new Color(1, .62f, .40f, .55f), new Color(.24f, .20f, .22f, .55f), new Color(.24f, .20f, .22f, .30f), new Color(1, .52f, .74f, 1), new Color(1, .52f, .74f, .8f) };
    void Nova(Vector3 p, Vector3 v, float vida, float tam, bool fumaca, bool rosa = false)
    {
        if (fag.Count > 150) return;
        string n = fumaca || rosa ? "fumo" : "halo"; var cor = TOM[rosa ? 4 : fumaca ? 2 : 0]; int fila = fumaca ? 3080 : 3095; Transform g;
        if (velhas.Count > 0) { g = velhas.Pop(); pl.Trocar(g, n, cor, fila, false); } else g = pl.Nova(n, 1, 1, cor, fila, false);
        g.position = p; g.localScale = ZERO; fag.Add(new Fagulha { go = g, v = v, vida = vida, tam = tam, fumaca = fumaca, rosa = rosa });
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(.05f, Time.deltaTime); var cam = Camera.main;
        if (cam == null || dt <= 0) return;
        relogio += dt; Transform k = cam.transform; float e = Tam;
        if (brasaMat != null) { float b = .80f + .20f * Mathf.Sin(relogio * 5.2f) * Mathf.Sin(relogio * 2.3f + 1); brasaMat.SetColor("_Color", new Color(2.0f, 1.45f, 1.0f, b)); }
        foreach (var c in carvoes) if (c.corpo != null) { if (Acabou && c.some >= 0) c.some += dt; Desenhar(c, dt, k, e); }
        DesenharOvos(dt, e);
        foreach (var o in doces) Pintar(o, dt, k, e);
        for (int i = fag.Count - 1; i >= 0; i--)
        {
            var f = fag[i]; f.t += dt / f.vida;
            if (f.t >= 1) { f.go.localScale = ZERO; velhas.Push(f.go); fag.RemoveAt(i); continue; }
            f.v *= Mathf.Exp(-dt * (f.fumaca ? 2.2f : 2f)); if (!f.fumaca) f.v.y -= 6 * dt;
            f.go.position += f.v * dt; f.go.rotation = k.rotation;
            float z = f.fumaca ? f.tam * Mathf.Sin(Mathf.Sqrt(f.t) * 3.1416f) * 1.6f : f.tam * (1 - f.t * f.t); z = Mathf.Max(.0001f, z); f.go.localScale = new Vector3(z, z, 1);
            if (!f.rosa && f.t > .6f && f.t - dt / f.vida <= .6f) pl.Trocar(f.go, f.fumaca ? "fumo" : "halo", TOM[f.fumaca ? 3 : 1], f.fumaca ? 3080 : 3095, false);
        }
        // letreiro
        tTitulo += dt;
        float D = 1.5f, H = Mathf.Tan(cam.fieldOfView * .5f * .0174533f) * D, w = tTitulo < .16f ? tTitulo / .16f * 1.12f : tTitulo < .26f ? 1.12f - (tTitulo - .16f) * 1.2f : tTitulo < 1.7f ? 1 : Mathf.Max(0, 1 - (tTitulo - 1.7f) * 6);
        titulo.position = k.position + k.forward * D + k.up * (H * .55f); titulo.rotation = k.rotation;
        titulo.localScale = w < .01f ? ZERO : new Vector3(titLarg * H * w, .30f * H * w, 1);
    }
    float titLarg = 1.2f;
    void Titulo(string n) { pl.Trocar(titulo, n, Color.white, 3412, true); titLarg = n == "t_tostou" ? .96f : 1.2f; tTitulo = 0; }

    void Desenhar(Carvao c, float dt, Transform k, float e)
    {
        float r = RC * e, s = e * .93f * (c.some >= 0 ? Mathf.Max(.001f, 1 - c.some / .3f) : 1); Vector3 onde;
        if (c.dono != null && c.dono.p.IsSpawned)
        {
            var o = c.dono; Transform m = o.d.transform;
            // o chiclete lanca os fios na cabeca, estica e puxa o carvao, que balanca preso neles
            Vector3 topo = m.position + Vector3.up * (1.28f * e * (1 + .12f * o.pulo.v)) - m.forward * (.42f * e * Mathf.Sqrt(o.carga));
            if (c.tGruda > .10f)
                for (int i = 0; i < 3; i++)
                {
                    float dh = dt / 3, w = 4.4f * 6.2832f; Vector3 ac = (topo - c.pos) * (w * w) - c.vel * (2 * .24f * w);
                    c.vel += ac * dh; c.pos += c.vel * dh;
                    Vector3 l = Plano(c.pos - topo);
                    if (l.magnitude < .38f * e && c.pos.y < topo.y - .10f * e) { c.pos.y = topo.y - .10f * e; if (c.vel.y < 0) c.vel.y *= -.3f; }
                }
            // solavanco dos passos e do calor
            c.vel += UnityEngine.Random.insideUnitSphere * (dt * (3 + 22 * o.calor / LIMITE * o.calor / LIMITE));
            onde = c.pos;
            Vector3 cab = m.position + Vector3.up * .80f * e;
            c.gira = Quaternion.Slerp(c.gira, Quaternion.FromToRotation(Vector3.up, (onde - cab).normalized), 1 - Mathf.Exp(-dt * 12)); c.p = m.position; c.alt = 0;
            c.sombra.localScale = ZERO;
        }
        else
        {
            onde = c.p + Vector3.up * (c.alt + r); c.pos = onde;
            if (c.caindo) c.gira = Quaternion.Euler(260 * dt, 90 * dt, 0) * c.gira;
            float a = c.caindo || c.salto >= 0 ? Mathf.Lerp(.72f, .36f, Mathf.Clamp01(c.alt / 9)) * (1 + .10f * Mathf.Sin(relogio * 20)) : .37f; a *= e * (c.some >= 0 ? 0.01f : 1);
            c.sombra.position = (c.salto >= 0 ? c.ateSalto : c.p) + Vector3.up * .03f; c.sombra.localScale = new Vector3(a, 1, a);
        }
        c.corpo.position = onde; c.corpo.rotation = c.gira; c.corpo.localScale = new Vector3(s, s, s);
        float calor = c.dono == null ? 0 : c.dono.calor / LIMITE, h = s * (1.75f + .5f * calor + .12f * Mathf.Sin(relogio * (7 + 16 * calor)));
        c.halo.position = onde - k.forward * -.05f; c.halo.rotation = k.rotation; c.halo.localScale = new Vector3(h, h, 1);
        Fiar(c, onde, e);
        // fagulhas subindo, e fumaca quando esta quase
        c.faisca -= dt;
        if (c.faisca <= 0 && c.some < 0)
        {
            c.faisca = Mathf.Lerp(.16f, .05f, calor);
            Nova(onde + UnityEngine.Random.insideUnitSphere * r, Plano(UnityEngine.Random.insideUnitSphere) * .4f + Vector3.up * UnityEngine.Random.Range(1.6f, 2.8f), .42f, .13f + .06f * calor, false);
            if (calor > .55f) Fumaca(onde + Vector3.up * r, .45f);
        }
    }

    void Fiar(Carvao c, Vector3 onde, float e)
    {
        c.fios.Comecar();
        if (c.some < 0)
        {
            if (c.dono != null && c.dono.p.IsSpawned) Ponte(c, c.dono.d.transform, Vector3.zero, onde, e, 5, Mathf.Clamp01(c.tGruda / .10f), 1);
            if (c.tResto < 9)
            {
                Vector3 de = c.resto != null ? c.resto.position + Vector3.up * .8f * e : c.restoP;
                if (c.tResto > .28f || (onde - de).magnitude > 2.6f * e || c.resto != null && !c.resto.gameObject.activeInHierarchy)
                {
                    c.tResto = 9; c.resto = null;      // arrebentou
                    Pingos(Vector3.Lerp(de, onde, .5f), 7); Tocar(ploc);
                }
                else Ponte(c, c.resto, c.restoP, onde, e, 3, 1, 1 - c.tResto * 2);
            }
        }
        c.fios.Fim();
    }
    void Ponte(Carvao c, Transform m, Vector3 p, Vector3 onde, float e, int n, float cresce, float grosso)
    {
        for (int i = 0; i < n; i++)
        {
            float a = i * 2.4f + .5f; Vector3 lado = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Vector3 b = m != null ? m.position + (m.rotation * lado * .18f + Vector3.up * .80f) * e : p + lado * .14f * e;
            Vector3 d = (b - onde).normalized, k = onde + d * (.19f * e) + (lado - d * Vector3.Dot(lado, d)) * (.125f * e);
            b = Vector3.Lerp(k, b, cresce); float L = (b - k).magnitude, g = grosso * Mathf.Clamp(.50f * e / (L + .02f), .34f, 1);
            c.fios.Fio(b, k, .092f * e * g, .085f * e * g, .05f * L * Mathf.Sin(relogio * 7 + i * 2));
        }
    }
    void Pingos(Vector3 p, int n) { for (int i = 0; i < n; i++) Nova(p, UnityEngine.Random.insideUnitSphere * 2 + Vector3.up * 1.4f, .5f, .12f, false, true); }

    // o doce vai ficando vermelho com o calor e preto quando tosta; em cima, os segundos que faltam
    void Pintar(Doce o, float dt, Transform k, float e)
    {
        if (!o.p.IsSpawned) { o.disco.localScale = o.num.localScale = ZERO; return; }
        if (!o.fora) Animar(o, dt);
        for (int i = 0; i < 2; i++) o.pulo.Passo(0, 3.4f, .22f, dt * .5f);
        float q = o.calor / LIMITE;
        if (o.mat != null)
        {
            Color c = Color.Lerp(Color.white, new Color(1.5f, .52f, .34f), q * q * (.72f + .28f * Mathf.Sin(relogio * (6 + 14 * q))));
            if (o.fogo >= 0) c = Color.Lerp(new Color(1.3f, .55f, .35f), new Color(.17f, .13f, .12f), Mathf.Clamp01(o.fogo / QUEIMA));
            o.mat.SetColor("_Color", new Color(o.cor.r * c.r, o.cor.g * c.g, o.cor.b * c.b, o.cor.a));
        }
        if (o.p.CakeModel != null && !o.fora && !Acabou)
        {
            float y = Mathf.Clamp(o.pulo.v, -.35f, .35f), x = 0;
            if (o.tosta >= 0) { y = -.25f * Mathf.Clamp01(o.tosta / .5f); x = .05f * Mathf.Sin(relogio * 60) * (1 - o.tosta / TOSTA); }
            o.p.CakeModel.transform.localScale = new Vector3(1 - y * .5f + x, 1 + y, 1 - y * .5f - x);
        }
        if (o.c == null && o.calor < LIMITE - 3 || o.fogo >= 0 || Acabou || o.fora) { o.disco.localScale = o.num.localScale = ZERO; return; }
        int s = Mathf.Max(0, Mathf.CeilToInt(LIMITE - o.calor)); bool mal = s <= 3;
        if (s != o.visto) { CB10Cartao.Escrever(o.malha, s.ToString()); pl.Trocar(o.disco, "b_disco", mal ? new Color(1, .25f, .18f) : s <= 6 ? new Color(1, .62f, .20f) : new Color(1, .84f, .36f), 3300, true); o.visto = s; }
        o.salta = Mathf.Max(0, o.salta - dt * 4);
        float z = .50f * e * (1 + .35f * o.salta + (mal ? .06f * Mathf.Sin(relogio * 18) : 0));
        // sem o carvao o numero continua, menor: e o tempo que ainda resta
        if (o.c == null) z = .34f * e;
        o.disco.position = o.d.transform.position + Vector3.up * (1.30f * e) + k.up * ((o.c == null ? .12f : .74f) * e); o.disco.rotation = k.rotation; o.disco.localScale = new Vector3(z, z, 1);
        o.num.position = o.disco.position - k.forward * .02f; o.num.rotation = k.rotation; o.num.localScale = new Vector3(z * .62f, z * .62f, 1);
    }

    public void Fim() { if (derrame != null) { derrame.Limpar(); derrame = null; } foreach (var o in doces) if (o != null) { SoltarBot(o); o.disco.localScale = o.num.localScale = ZERO; if (o.p.IsSpawned && !o.fora && o.p.CakeModel != null) o.p.CakeModel.transform.localScale = Vector3.one; } }
    public void Limpar()
    {
        foreach (var o in doces) { if (o.d != null) { SemGolpe(o, false); var ac = o.d.AnimationController; if (ac != null) { ac.m_CarryAndThrowAnimationsEnabled = true; ac.m_AttackAnimationsEnabled = true; } }
            if (o.mat != null) o.mat.SetColor("_Color", o.cor); if (o.d != null) o.d.transform.localScale = Vector3.one; }
        foreach (var s in new[] { tique, chia, foi, ploc }) if (s != null) s.Fechar();
        tique = chia = foi = ploc = null;
    }
}

// segura a cor de cada doce na tela final: a poca e o cheiro do jogo devolviam a cor normal a quem ja tinha tostado
public class CB10Tostados : MonoBehaviour
{
    EndMatchMenu menu; readonly List<CakeModel> quem = new List<CakeModel>(); readonly List<Color> cor = new List<Color>(), limpa = new List<Color>();
    public void Montar(EndMatchMenu m, Dictionary<TastyPlayerInfo, Color> cores, List<TastyPlayerInfo> venceu)
    {
        menu = m; int n = 0;
        foreach (var x in cores)
        {
            if (x.Key == null || x.Key.CakeModel == null || x.Key.CakeModel.MainMaterialInstance == null) continue;
            Color c = x.Value; bool q = !venceu.Contains(x.Key); if (q) n++;
            quem.Add(x.Key.CakeModel); limpa.Add(c); cor.Add(q ? new Color(c.r * .17f, c.g * .13f, c.b * .12f, c.a) : c);
        }
        CB10.Aviso("Brasa: tela final com " + n + " tostados e " + (quem.Count - n) + " limpos"); Por(cor);
    }
    void Por(List<Color> c) { int id = Shader.PropertyToID("_Color"); for (int i = 0; i < quem.Count; i++) if (quem[i] != null && quem[i].MainMaterialInstance != null) quem[i].MainMaterialInstance.SetColor(id, c[i]); }
    void LateUpdate() { if (menu == null || !menu.gameObject.activeInHierarchy) { Destroy(gameObject); return; } Por(cor); }
    void OnDestroy() { Por(limpa); }
}

// fios de chiclete: tubinhos finos no meio e grossos nas pontas, refeitos a cada quadro numa malha so
public class CB10Fios
{
    const int S = 8, L = 6, MAX = 8, NV = (S + 1) * L;
    static Material mat;
    readonly Mesh m = new Mesh(); readonly GameObject go;
    readonly Vector3[] v = new Vector3[MAX * NV], n = new Vector3[MAX * NV];
    int k; bool vazio;
    public CB10Fios(Transform pai)
    {
        go = new GameObject("CB10_Fios"); go.transform.SetParent(pai, false); go.transform.position = Vector3.zero;
        var t = new int[MAX * S * L * 6]; int q = 0;
        for (int f = 0; f < MAX; f++) for (int i = 0; i < S; i++) for (int j = 0; j < L; j++)
                {
                    int a = f * NV + i * L + j, b = f * NV + i * L + (j + 1) % L, c = a + L, d = b + L;
                    t[q++] = a; t[q++] = b; t[q++] = c; t[q++] = b; t[q++] = d; t[q++] = c;
                }
        for (int i = 0; i < n.Length; i++) n[i] = Vector3.up;
        m.MarkDynamic(); m.vertices = v; m.normals = n; m.uv = new Vector2[v.Length]; m.triangles = t; m.bounds = new Bounds(Vector3.zero, new Vector3(200, 200, 200));
        go.AddComponent<MeshFilter>().sharedMesh = m;
        if (mat == null) { mat = CB10Pecas.Material((Texture)null, new Color(1, .52f, .74f), .88f); UnityEngine.Object.DontDestroyOnLoad(mat); }
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }
    public void Comecar() { k = 0; }
    public void Fio(Vector3 a, Vector3 b, float ra, float rb, float curva)
    {
        if (k >= MAX) return;
        Vector3 d = b - a; if (d.sqrMagnitude < 1e-6f) return;
        d = d.normalized; Vector3 x = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(d, x);
        for (int i = 0; i <= S; i++)
        {
            float t = i / (float)S, r = Mathf.Lerp(ra, rb, t) * (.30f + .70f * (2 * t - 1) * (2 * t - 1)); Vector3 p = a + (b - a) * t + x * (curva * 4 * t * (1 - t));
            for (int j = 0; j < L; j++)
            {
                float w = j * 6.2832f / L; Vector3 h = x * Mathf.Cos(w) + y * Mathf.Sin(w); int q = k * NV + i * L + j;
                v[q] = p + h * r; n[q] = h;
            }
        }
        k++;
    }
    public void Fim()
    {
        if (k == 0 && vazio) return;
        vazio = k == 0; Vector3 z = k > 0 ? v[0] : Vector3.zero;
        for (int i = k * NV; i < v.Length; i++) v[i] = z;
        m.vertices = v; m.normals = n;
    }
    public void Fechar() { UnityEngine.Object.Destroy(m); UnityEngine.Object.Destroy(go); }
}

// os perigos de cada mapa, os mesmos dos modos originais: bola e caranguejos na praia, caixas na confeitaria,
// estouros e fatias no aniversario, ventilador e fogo no forno, pombo no cafe. Sem biscoitos nem armas
public class CB10Perigos
{
    readonly string quem; readonly float pausa; readonly bool comChao; List<TastyMapEvent> lista; readonly Dictionary<TastyMapEvent, float> vezes = new Dictionary<TastyMapEvent, float>(); float falta; public int quantos;
    public CB10Perigos(string quem, float primeiro, float pausa, bool comChao = true) { this.quem = quem; falta = primeiro; this.pausa = pausa; this.comChao = comChao; }
    // verdadeiro quando um perigo novo comeca
    public bool Passo(float dt)
    {
        try
        {
            if (lista == null)
            {
                lista = new List<TastyMapEvent>(); string q = "";
                var m = GameModeDataModule<CookieBashGameModeDataModule>.Instance;
                if (m != null && m.EventController != null)
                    foreach (var e in m.EventController.m_EventList)
                        if (e != null && !(e is CookieSpawner) && !(e is ItemSpawner) && (comChao || !(e is BirthdayCakeFloorEvent)) && e.m_EventType != TastyMapEvent.EventType.ObjectiveDrop && e.m_EventType != TastyMapEvent.EventType.WeaponDrop && !lista.Contains(e))
                        { e.Init(); lista.Add(e); vezes[e] = 0; q += " " + e.GetType().Name; }
                CB10.Aviso(quem + ": perigos do mapa:" + (q == "" ? " nenhum" : q));
            }
            TastyMapEvent x = null; bool ja = false; float nota = 1e9f; falta -= dt;
            foreach (var e in lista)
            {
                if (e == null) continue;
                bool deve = e.MustHappen();
                if (!deve && (ja || falta > 0 || !e.CouldHappen())) continue;
                float n = vezes[e] + UnityEngine.Random.value * .5f; if (deve && !ja) { ja = true; nota = 1e9f; }
                if (n < nota) { nota = n; x = e; }
            }
            if (x == null) return false;
            if (!ja) falta = pausa;
            vezes[x] += Mathf.Max(.1f, x.PriorityIncreasePerTrigger); quantos++; x.TriggerEvent();
            return !ja;
        }
        catch (Exception e) { CB10.Aviso(quem + ": perigo do mapa: " + e); lista = new List<TastyMapEvent>(); return false; }
    }
}
