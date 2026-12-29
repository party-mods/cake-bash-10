using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

// placas com figura (textos, selos, barras) que ficam na cena
public class CB10Placas
{
    static Mesh quad;
    readonly Transform pai;
    // chave sem criar texto: isto e chamado centenas de vezes por segundo e o lixo na memoria dava engasgo
    struct Chave { public string n; public Color c; public int fila; public bool frente; }
    class Igual : IEqualityComparer<Chave>
    {
        public bool Equals(Chave a, Chave b) { return a.fila == b.fila && a.frente == b.frente && a.c.r == b.c.r && a.c.g == b.c.g && a.c.b == b.c.b && a.c.a == b.c.a && a.n == b.n; }
        public int GetHashCode(Chave a) { return a.n.GetHashCode() ^ a.fila * 397 ^ (int)(a.c.r * 1021) * 31 ^ (int)(a.c.g * 1021) * 1009 ^ (int)(a.c.b * 1021) * 7919 ^ (int)(a.c.a * 1021) * 104729; }
    }
    readonly Dictionary<Chave, Material> mats = new Dictionary<Chave, Material>(new Igual());
    public CB10Placas(Transform pai) { this.pai = pai; }
    static Mesh Quad()
    {
        if (quad != null) return quad;
        quad = new Mesh();
        quad.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0) };
        quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        quad.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        UnityEngine.Object.DontDestroyOnLoad(quad);
        return quad;
    }
    public Material Mat(string n, Color c, int fila, bool frente)
    {
        Material m; var k = new Chave { n = n, c = c, fila = fila, frente = frente };
        if (mats.TryGetValue(k, out m)) return m;
        m = new Material(Graphic.defaultGraphicMaterial);
        m.SetFloat(Shader.PropertyToID("unity_GUIZTestMode"), frente ? 8f : 4f);
        if (n != "") m.SetTexture(Shader.PropertyToID("_MainTex"), CB10Pecas.tex[n]);
        m.SetColor(Shader.PropertyToID("_Color"), c);
        m.renderQueue = fila;
        mats[k] = m;
        return m;
    }
    public Transform Nova(string n, float w, float h, Color c, int fila, bool frente)
    {
        var go = new GameObject("CB10_Placa");
        go.transform.SetParent(pai, false);
        go.transform.localScale = new Vector3(w, h, 1);
        // o que fica na frente de tudo e desenhado pela camera de letreiros do jogo, sem o desfoque do fundo
        if (frente) go.layer = 20;
        go.AddComponent<MeshFilter>().sharedMesh = Quad();
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = Mat(n, c, fila, frente);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go.transform;
    }
    public void Trocar(Transform t, string n, Color c, int fila, bool frente) { t.GetComponent<MeshRenderer>().sharedMaterial = Mat(n, c, fila, frente); }
}

// Chefao Pombo: todos contra um. Fase 1: pimenta nele ate espirrar e ficar tonto, ai todo mundo bate.
// Fase 2: ele voa; o grupo se divide em dois botoes ao mesmo tempo para derruba-lo.
public class PombaoGameMode : GameMode
{
    public static bool ativo, perdeu, venceu;
    static int destaque = -1; static string quemFoi = "";
    CB10Pombao c;
    public readonly List<TastyPlayerInfo> gente = new List<TastyPlayerInfo>();
    bool erro;

    public PombaoGameMode(GameModeInfo info) : base(info) { }

    public override void Init()
    {
        base.Init();
        ativo = true; perdeu = venceu = aplicar = fechado = false; destaque = -1;
        try { c = new GameObject("CB10_Pombao").AddComponent<CB10Pombao>(); c.modo = this; c.Montar(); }
        catch (Exception e) { erro = true; CB10.Aviso("Chefao: falha ao montar: " + e); }
        m_CharacterSystem.SpawnAllReadyPlayers(GameModeInfo.PlayerPrefab);
        CB10.Aviso("Chefao: " + gente.Count + " doces");
    }
    protected override void OnPlayerSpawned(TastyPlayerInfo p)
    {
        // meia lua na frente da mesa, olhando para o fundo
        int k = gente.Count;
        float a = (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 13f * .0174533f;
        var pos = new Vector3(Mathf.Sin(a) * 4.3f, 0, 1.6f - Mathf.Cos(a) * 3.9f);
        NavMeshHit h;
        if (NavMesh.SamplePosition(pos, out h, 2f, -1)) pos = h.position;
        p.PlayerDataModule.Teleport(pos, Quaternion.LookRotation(new Vector3(-pos.x, 0, 2 - pos.z)));
        gente.Add(p);
        base.OnPlayerSpawned(p);
    }
    protected override void OnMatchStateChange(TastyMatchSystem.MatchState s)
    {
        if (c != null)
        {
            if (s == TastyMatchSystem.MatchState.Running) c.Comecar();
            if (s == TastyMatchSystem.MatchState.Ending) { Apurar(); c.Parar(); }
        }
        base.OnMatchStateChange(s);
    }
    public override bool MustEnd() { return erro || c != null && c.acabou; }

    // todos ganham juntos ou perdem juntos
    static bool fechado = true;
    // no instante em que a partida termina
    void Apurar()
    {
        if (fechado) return;
        fechado = true;
        float pct = c == null ? 0 : c.Tirado();
        venceu = c != null && c.vida <= 0; perdeu = !venceu; pontos = venceu ? 100 : Mathf.Max(1, Mathf.Round(pct * 99));
        float m = -1;
        foreach (var p in gente) if (p.CurrentScore > m) { m = p.CurrentScore; destaque = p.PlayerIndex; quemFoi = Nome(p); }
        aplicar = true;
        CB10.Aviso("Chefao: " + (venceu ? "vitoria" : "derrota") + ", vida tirada " + (int)(pct * 100) + "%, destaque P" + (destaque + 1));
    }
    // o mesmo nome que aparece no placar; bot leva o nome do doce
    static string Nome(TastyPlayerInfo p)
    {
        try
        {
            if (!p.IsBot) return string.IsNullOrEmpty(p.PlayerName) ? "P" + (p.PlayerIndex + 1) : p.PlayerName;
            string s = p.CurrentPlayerSkinInfo == null ? null : LocalisationDatabase.GetLocalisedTextByID(p.CurrentPlayerSkinInfo.DisplayName);
            return string.IsNullOrEmpty(s) ? "BOT" : s + " (bot)";
        }
        catch (Exception) { return "P" + (p.PlayerIndex + 1); }
    }
    static float pontos; static bool aplicar;
    // antes de a tela final ordenar os jogadores
    public static void Fechar()
    {
        if (!aplicar) return;
        aplicar = false; ativo = false;
        try { foreach (var p in CB10.Sistema().PlayersParty.Players) if (p.IsTakingPartInGame()) p.SetScore(pontos); }
        catch (Exception e) { CB10.Aviso("Chefao: falha no fim: " + e); }
    }
    public static void Zerar() { perdeu = venceu = aplicar = false; }
    public static void Podio(EndMatchMenu m, List<TastyPlayerInfo> v)
    {
        if (!venceu && !perdeu) return;
        bool g = venceu; venceu = false;
        try
        {
            if ((UnityEngine.Object)m.m_WinnerText != null)
            {
                m.m_WinnerText.text = g ? CB10.L("Equipe vencedora!", "Your team wins!") : CB10.L("O pombo venceu desta vez...", "The pigeon wins this time...");
                m.m_WinnerText.color = g ? new Color(.98f, .45f, .72f) : new Color(.55f, .50f, .65f);
            }
            // todos jogaram juntos: fica so a fileira de rostos, sem pontos nem coroa
            foreach (var p in CB10.Sistema().PlayersParty.Players) if (p.IsTakingPartInGame()) p.SetScore(0);
            new GameObject("CB10_SemPontos").AddComponent<CB10SemPontos>().menu = m;
            if (!g) return;
            for (int i = 0; i < v.Count; i++)
            {
                if (v[i].CakeModel == null) continue;
                var a = v[i].CakeModel.m_Animator;
                a.ResetTrigger("OnLose");
                // as poses de 2 e 3 vencedores deslocam e jogam o boneco para o alto; a de um so fica no lugar
                a.SetFloat("RandomlySelectedEndPose", (float)(i % 3));
                a.SetTrigger("OnWin1");
            }
        }
        catch (Exception e) { CB10.Aviso("Chefao: falha no podio: " + e); }
    }
    public override void Destroy()
    {
        try { if (c != null) { c.Parar(); UnityEngine.Object.Destroy(c.gameObject); } } catch (Exception e) { CB10.Aviso("Chefao: erro ao encerrar: " + e); }
        ativo = false;
        base.Destroy();
    }
}

// esconde os numeros da tela final enquanto ela estiver aberta
public class CB10SemPontos : MonoBehaviour
{
    public EndMatchMenu menu;
    void Mostrar(bool sim)
    {
        if (menu == null || menu.m_GenericScoreBar == null) return;
        foreach (var x in menu.m_GenericScoreBar.m_PlayerScoreIconInstances) if (x != null && x.m_ScoreCount != null) x.m_ScoreCount.enabled = sim;
    }
    void LateUpdate() { if (menu == null || !menu.gameObject.activeInHierarchy) { Destroy(gameObject); return; } Mostrar(false); }
    void OnDestroy() { Mostrar(true); }
}

// o couro do pombo: recebe os socos dos doces
public class CB10Couro : MonoBehaviour, IHittable
{
    public CB10Pombao dono;
    public bool Hit(float dano, float empurra, float tonteia, float pausa, Vector3 dir, Vector3 pos, Vector3 normal, object quem = null) { return dono != null && dono.Levou(dano, pos, quem); }
    public bool ForceHit(float dano, float empurra, float tonteia, float pausa, Vector3 dir, Vector3 pos, Vector3 normal, object quem = null) { return Hit(dano, empurra, tonteia, pausa, dir, pos, normal, quem); }
}

// pimenteira arremessada: vale se passar perto do pombo
public class CB10Pimenta : MonoBehaviour
{
    public CB10Pombao dono;
    public ItemGrabInteractable g; public int tipo;
    bool usada; float t;
    public bool Livre { get { return !usada && g != null && !g.IsGrabbed && t > 1.1f; } }
    void Update()
    {
        t += Time.deltaTime;
        if (transform.position.y < -7f) { Destroy(gameObject); return; }
        if (usada || g == null || dono == null || g.IsGrabbed) return;
        var q = g.GetLatestThrower();
        if (q == null || q.m_PlayerDataModule == null) return;
        if (dono.Perto(transform.position)) { usada = true; dono.Pimenta(transform.position, q.m_PlayerDataModule.PlayerInfo, tipo); Destroy(gameObject); }
    }
    void OnCollisionEnter(Collision c)
    {
        // caiu fora: some para dar lugar a outra
        if (usada || g == null || g.IsGrabbed || g.GetLatestThrower() == null) return;
        usada = true;
        Destroy(gameObject, 1.6f);
    }
}

public class CB10Pombao : MonoBehaviour
{
    public static CB10Pombao atual;
    public PombaoGameMode modo;
    public float vida = 1, vidaMax = 1;
    public bool acabou;
    public float Tirado() { return 1 - Mathf.Clamp01(vida / vidaMax); }

    const float ESC = .98f, KE = ESC / 1.7f;     // tamanho do pombo; KE ajusta alcances
    Transform cam, corpo;                // corpo: raiz do pombo no chao
    Vector3 camPos;
    Animator anim;
    GameObject asasAbertas, asasFechadas;
    readonly Dictionary<string, Transform> osso = new Dictionary<string, Transform>();
    readonly List<Transform> todos = new List<Transform>();
    Vector3[] lp, sp; Quaternion[] lr, sr;
    CB10Placas pl;
    float centroY;
    float tremor, relogio, mistura = 1;
    bool rodando, parado, fase2, tonto;
    readonly List<GameObject> modelosPimenta = new List<GameObject>();
    readonly List<CB10Pimenta> pimentas = new List<CB10Pimenta>();
    float proxPimenta;
    int turma = 4, tonturas;
    float ardido; int ardeCom = 3;       // postura quebrada quando ardido chega em ardeCom
    float vistaP, tQuebra = 9;

    // ---------- pose propria (voo, espirro, tontura) por cima do esqueleto do jogo ----------
    bool proprio;                        // true: nos posamos; false: animacao do jogo
    float pCostas, pCabX, pCabZ, pBico, pAsa, pDobra, pInclina, pRola, pAltura, pPerna;      // atual
    float qCostas, qCabX, qCabZ, qBico, qAsa, qDobra, qInclina, qRola, qAltura, qPerna;      // desejado
    float bate, bateVel, bateAmp, rapidez = 7, golpe, fervor;
    float olhaS;
    static readonly Vector3 X = new Vector3(1, 0, 0), Y = new Vector3(0, 1, 0), Z = new Vector3(0, 0, 1);

    Transform modelo;
    readonly List<Transform> estrelas = new List<Transform>();
    class Pena { public Transform go; public Vector3 v; public float t, vida, g; public Vector3 gira, esc; }
    readonly List<Pena> penas = new List<Pena>();
    Material matPena, matPimenta, matClara, matGema, matFruta, matChoco, matMigalha;

    // placas da tela
    Transform fundo, cheio, perda, moldura, rosto, dica, titulo, cheioP; int corP;
    float vista = 1, tTitulo = 9;
    // medidas da peca desenhada (1024 x 232) e o tamanho dela na tela
    const float LW = 2.70f, PX = LW / 1024, VX = 214, VY = 92, VW = 772, VH = 46, QX = 214, QY = 160, QW = 560, QH = 24;

    static List<Transform> Raizes()
    {
        var r = new List<Transform>(); var vistos = new HashSet<Transform>();
        foreach (var t in UnityEngine.Object.FindObjectsOfType<Transform>()) if (vistos.Add(t.root)) r.Add(t.root);
        return r;
    }
    static T Achar<T>(List<Transform> R) where T : Component
    {
        foreach (var g in R) { var v = g.GetComponentsInChildren<T>(true); if (v.Length > 0) return v[0]; }
        return null;
    }
    static List<T> AcharTodos<T>(List<Transform> R) where T : Component
    {
        var r = new List<T>();
        foreach (var g in R) r.AddRange(g.GetComponentsInChildren<T>(true));
        return r;
    }
    static float Rumo(float a, float b, float d) { return Mathf.Abs(b - a) <= d ? b : a + (b > a ? d : -d); }

    public void Montar()
    {
        atual = this; gameObject.AddComponent<CB10Musica>();
        CB10Pecas.Carregar(); CB10Pecas.Mais("ritmo.dat"); CB10Pecas.Mais("chefao.dat"); CB10Pecas.Mais("pombohud.dat"); CB10Pecas.Mais("ovojogo.dat");
        pl = new CB10Placas(transform);
        var csn = new GameObject("CB10_Camera");
        csn.transform.SetParent(transform, false);
        cam = new GameObject("CB10_CameraPonto").transform;
        cam.SetParent(csn.transform, false);
        camPos = new Vector3(0, 6.2f, -8.9f);
        cam.position = camPos;
        cam.rotation = Quaternion.LookRotation(new Vector3(0, .95f, .8f) - camPos);
        var sc = csn.AddComponent<SceneCameraSettings>();
        sc.m_CameraSpawnPoint = cam; sc.m_CameraFieldOfView = 50; sc.m_UseAveragePlayersLocation = false; sc.m_DisableSmoothing = true; sc.m_ReferenceDistance = 8; sc.m_Priority = -9999;

        var R = Raizes();
        var ev = Achar<PigeonAttackEvent>(R);
        if (ev == null || ev.m_Pigeon == null) throw new Exception("pombo nao encontrado na fase");
        corpo = new GameObject("CB10_CorpoPombo").transform;
        corpo.SetParent(transform, false);
        corpo.position = new Vector3(0, 0, 1.9f); corpo.rotation = Quaternion.Euler(0, 180, 0);
        var go = Instantiate(ev.m_Pigeon.gameObject, corpo);
        go.name = "CB10_Pombo";
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) if (ms[i] != null && ms[i].HasProperty("_Color") && ms[i].name.StartsWith("Pigeon") && !ms[i].name.Contains("Silhouette")) { ms[i] = new Material(ms[i]); couro.Add(ms[i]); }
            r.sharedMaterials = ms;
        }
        modelo = go.transform; AcharLiquido(R);
        modelo.localPosition = Vector3.zero; modelo.localRotation = Quaternion.identity; modelo.localScale = new Vector3(ESC, ESC, ESC);
        var dm = go.GetComponent<PigeonDataModule>();
        dm.AIController.enabled = false; dm.NavMeshAgent.enabled = false;
        var pa = go.GetComponent<PigeonAnimationController>(); if (pa != null) pa.enabled = false;
        if (dm.AttackLauncher != null) dm.AttackLauncher.enabled = false;
        anim = dm.Animator;
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
        {
            if (!osso.ContainsKey(t.name)) osso[t.name] = t;
            if (t.name == "WingFeathers_Open") asasAbertas = t.gameObject;
            if (t.name == "WingFeathers_Closed") asasFechadas = t.gameObject;
        }
        foreach (var t in osso["Joints1"].GetComponentsInChildren<Transform>(true)) if (t.name != "Joints1") todos.Add(t);
        int n = todos.Count;
        lp = new Vector3[n]; sp = new Vector3[n]; lr = new Quaternion[n]; sr = new Quaternion[n];
        for (int i = 0; i < n; i++) { lp[i] = todos[i].localPosition; lr[i] = todos[i].localRotation; }

        foreach (var s in AcharTodos<ItemSpawner>(R))
            if (s.m_PickablePrefabs != null) foreach (var g in s.m_PickablePrefabs) if (g != null && g.GetComponent<ItemGrabInteractable>() != null && g.name.Contains("Shaker") && !modelosPimenta.Contains(g)) modelosPimenta.Add(g);
        if (modelosPimenta.Count == 0)
            foreach (var s in AcharTodos<ItemSpawner>(R))
                if (s.m_PickablePrefabs != null) foreach (var g in s.m_PickablePrefabs) if (g != null && g.GetComponent<ItemGrabInteractable>() != null && g.GetComponent<JamFruit>() == null && !modelosPimenta.Contains(g)) modelosPimenta.Add(g);
        CB10.Aviso("Chefao: pombo pronto, " + n + " ossos, " + modelosPimenta.Count + " tipo(s) de pimenteira");

        matPena = CB10Pecas.Material((Texture)null, new Color(.62f, .60f, .72f), .25f);
        matPimenta = CB10Pecas.Material((Texture)null, new Color(.20f, .16f, .15f), .2f);
        matClara = CB10Pecas.Material((Texture)null, new Color(1, .99f, .94f), .85f);
        matGema = CB10Pecas.Material((Texture)null, new Color(1, .74f, .12f), .85f);
        matFruta = CB10Pecas.Material((Texture)null, new Color(.95f, .16f, .24f), .8f);
        matChoco = CB10Pecas.Material((Texture)null, new Color(.36f, .18f, .10f), .7f);
        matMigalha = CB10Pecas.Material((Texture)null, new Color(.90f, .66f, .36f), .2f);
        for (int i = 0; i < 4; i++) { var e = CB10Pecas.Nova("estrela", transform); e.localScale = Nada; estrelas.Add(e); }

        var B = Color.white;
        fundo = pl.Nova("ph_fundo", 1, 1, B, 3200, true); perda = pl.Nova("", 1, 1, new Color(1, .90f, .62f), 3201, true); cheio = pl.Nova("ph_vida", 1, 1, B, 3202, true);
        cheioP = pl.Nova("ph_post", 1, 1, B, 3202, true); moldura = pl.Nova("ph_moldura", 1, 1, B, 3203, true); rosto = pl.Nova("ph_rosto", 1, 1, B, 3204, true);
        dica = pl.Nova("d_pimenta", 3.6f, .45f, B, 3204, true);
        titulo = pl.Nova("t_fase_um", 3.6f, .9f, B, 3206, true);
        dica.localScale = titulo.localScale = Nada;
        contaF = pl.Nova("pilula", 1, 1, B, 3204, true); contaT = pl.Nova("numeros", 1, 1, B, 3205, true); contaM = new Mesh(); contaT.GetComponent<MeshFilter>().sharedMesh = contaM;
        go.SetActive(false);
        Tela(0);
    }
    static readonly Vector3 Nada = new Vector3(.0001f, .0001f, .0001f);

    public void Comecar()
    {
        if (rodando) return;
        rodando = true;
        int n = Mathf.Max(1, modo.gente.Count);
        // cada doce a mais traz quase a mesma vida que ele consegue tirar, para dar umas duas tonturas por fase
        vidaMax = vida = 24 + 30 * n;
        ardeCom = Mathf.Clamp(n + 1, 3, 9); turma = n;
        CB10.Aviso("Chefao: " + n + " doces, vida " + vidaMax + ", postura " + ardeCom);
        // o colisor que leva os socos fica na mesma camada dos doces
        int camada = 0;
        foreach (var p in modo.gente) if (p.IsSpawned && p.PlayerDataModule.Hittable != null) { var h = p.PlayerDataModule.Hittable.GetComponentInChildren<Collider>(); camada = (h != null ? h.gameObject : p.PlayerDataModule.Hittable.gameObject).layer; break; }
        var cg = new GameObject("CB10_Couro");
        cg.layer = camada;
        cg.transform.SetParent(corpo, false);
        cg.transform.localPosition = new Vector3(0, 1.3f, .1f); cg.transform.localScale = new Vector3(2.2f * KE + .15f, 2.9f, 2.4f * KE + .15f);
        cg.AddComponent<BoxCollider>().isTrigger = true;
        var rb = cg.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        cg.AddComponent<CB10Couro>().dono = this;
        StartCoroutine(Luta());
    }
    public void Parar()
    {
        if (parado) return;
        parado = true;
        CB10.Aviso("Chefao: luta de " + (int)relogio + "s, " + tonturas + " tonturas, vida que sobrou " + (int)vida);
        StopAllCoroutines();
        foreach (var x in pocas) Destroy(x.go);
        pocas.Clear();
        foreach (var x in lentos) if (x != null) x.MovementController.RemoveSpeedMultiplier(this);
        lentos.Clear();
        for (int i = 0; i < alvo.Length; i++) SoltarBot(i);
        foreach (var x in pimentas) if (x != null) Destroy(x.gameObject);
        pimentas.Clear();
        LimparAvisos();
        foreach (var e in GetComponentsInChildren<CB10Estilingue>(true)) { e.LargarTodos(); Destroy(e.gameObject); }
        estilingues.Clear(); presos.Clear();
    }

    // ---------- roteiro da luta ----------
    IEnumerator Luta()
    {
        Dica("");
        Titulo("t_fase_um");
        modelo.gameObject.SetActive(true);
        proprio = false;
        yield return new WaitForSeconds(2.55f);
        tremor = .18f; Penas(corpo.position + Vector3.up, 14, 3f); Onda(corpo.position, 2.3f, 5f);
        yield return new WaitForSeconds(.9f);

        // ---- fase 1 ----
        while (vida > vidaMax * .5f)
        {
            Dica("d_pimenta");
            ardido = 0;
            int volta = 0;
            while (ardido < ardeCom && volta < 8)      // se ninguem acertar, ele espirra sozinho uma hora
            {
                int q = volta++ % 3;
                if (q == 2) yield return StartCoroutine(Pisao()); else yield return StartCoroutine(Bicadas(q == 0 ? 2 : 3));
            }
            yield return StartCoroutine(Espirro());
            yield return StartCoroutine(Tonto(7.2f, vidaMax * .5f));
            if (vida > vidaMax * .5f) yield return StartCoroutine(Levantar());
        }

        // ---- virada ----
        fase2 = true;
        Dica("");
        Titulo("t_fase_dois");
        LimparPimentas();
        yield return StartCoroutine(Subir());

        // ---- fase 2 ----
        int ataque = 0;
        while (vida > 0)
        {
            Dica("d_desvie");
            for (int k = 0; k < 2; k++)
            {
                int q = ataque++ % 3;
                if (q == 0) yield return StartCoroutine(Ovos(vida < vidaMax * .25f ? 3 : 2)); else if (q == 1) yield return StartCoroutine(Rasante(vida < vidaMax * .25f ? 3 : 2)); else yield return StartCoroutine(Ventania());
            }
            yield return StartCoroutine(Botoes());
            if (soprou) { soprou = false; continue; }      // sem estilingue nao ha queda: ele ataca de novo e outros caem
            yield return StartCoroutine(Queda());
            yield return StartCoroutine(Tonto(7.6f, 0));
            if (vida > 0) yield return StartCoroutine(Subir());
        }

        // ---- vitoria ----
        Dica("");
        Titulo("t_vitoria");
        Penas(corpo.position + Vector3.up * 1.2f, 40, 5f);
        tremor = .25f;
        foreach (var p in modo.gente) if (p.IsSpawned && !p.PlayerDataModule.IsStunned && p.CakeModel != null) { try { p.CakeModel.m_Animator.SetTrigger("OnVictory"); } catch (Exception) { } }
        // foge cambaleando
        Voo(true); rapidez = 9; bateVel = 26; bateAmp = 62;
        Vector3 de = corpo.position;
        for (float t = 0; t < 1.9f; t += Time.deltaTime)
        {
            float k = t / 1.9f;
            corpo.position = de + new Vector3(Mathf.Sin(t * 9) * .5f + 9 * k * k, 0, 2 * k);
            qAltura = 1 + 7 * k * k; qRola = 40 * Mathf.Sin(t * 11);
            corpo.rotation = Quaternion.Slerp(corpo.rotation, Quaternion.Euler(0, 80, 0), Time.deltaTime * 6);
            if (UnityEngine.Random.value < Time.deltaTime * 25) Penas(corpo.position + Vector3.up * (pAltura + 1), 1, 1.5f);
            yield return null;
        }
        acabou = true;
    }

    TastyPlayerDataModule Vitima(bool longe = false)
    {
        TastyPlayerDataModule r = null; float m = -1;
        foreach (var p in modo.gente)
        {
            if (!p.IsSpawned || p.PlayerDataModule.IsStunned) continue;
            float s = UnityEngine.Random.value;
            if (s > m) { m = s; r = p.PlayerDataModule; }
        }
        return r;
    }
    Vector3 NaMesa(Vector3 p)
    {
        // mesa oval
        float r = Mathf.Sqrt(p.x * p.x / (4.4f * 4.4f) + p.z * p.z / (3.1f * 3.1f));
        if (r > 1) { p.x /= r; p.z /= r; }
        p.y = 0;
        return p;
    }

    // anda ate ficar a um pescoco de distancia, marca o X, arma o bote e bica
    IEnumerator Bicadas(int n)
    {
        const float ALC = 1.8f * ESC, RAIO = .92f, TRAVA = .72f, BOTE = 1.18f;
        for (int i = 0; i < n && ardido < ardeCom; i++)
        {
            var d = Vitima();
            if (d == null) { yield return new WaitForSeconds(.4f); continue; }
            var s = Aviso(RAIO);
            Vector3 onde = d.transform.position;
            for (float t = 0; t < BOTE; t += Time.deltaTime)
            {
                float dt = Time.deltaTime;
                if (t < TRAVA && d != null) onde = Vector3.Lerp(onde, d.transform.position, 1 - Mathf.Exp(-dt * 10));
                onde.y = 0;
                Vector3 v = onde - corpo.position; v.y = 0;
                float c = v.magnitude;
                bool preso = t > TRAVA + .12f;
                Andar(preso ? Vector3.zero : v.normalized * Mathf.Clamp((c - ALC) * 2.6f, -2f, 2.7f), v, dt);
                // arma o bote: cabeca para tras, bico abrindo
                if (t > TRAVA) { rapidez = 9; qCostas = -15; qCabX = -16; qBico = 20; qInclina = -7; }
                // o X fica onde o bico alcanca
                Vector3 ponta = corpo.position + corpo.forward * Mathf.Clamp(c, ALC - .55f, ALC + .35f);
                s.position = (t < TRAVA ? ponta : Vector3.Lerp(s.position, ponta, 1 - Mathf.Exp(-dt * 14))) + Vector3.up * .05f;
                Mira(s, t / TRAVA, RAIO);
                yield return null;
            }
            rapidez = 20; qCostas = 9; qCabX = 12; qBico = 0; qInclina = 9;
            anim.SetTrigger("OnAttack");
            for (float t = 0; t < .27f; t += Time.deltaTime) { Parado(Time.deltaTime); Mira(s, 1.2f, RAIO); yield return null; }
            Vector3 p = s.position;
            Destroy(s.gameObject); avisos.Remove(s);
            Machuca(p, RAIO + .06f, 6f);
            tremor = Mathf.Max(tremor, .10f); golpe = Mathf.Max(golpe, .4f);
            Respingo(p, 10); StartCoroutine(Anel(p));
            // desencrava o bico e sacode a cabeca
            for (float t = 0; t < .62f; t += Time.deltaTime)
            {
                rapidez = 9; qCostas = 0; qInclina = 0; qCabX = 0; qCabZ = t > .25f ? 15 * Mathf.Sin((t - .25f) * 26) * (1 - (t - .25f) / .37f) : 0;
                Parado(Time.deltaTime);
                yield return null;
            }
            qCabZ = 0;
        }
        for (float t = 0; t < .3f; t += Time.deltaTime) { Parado(Time.deltaTime); yield return null; }
        rapidez = 7;
    }

    // sobe um pouco e cai com tudo
    IEnumerator Pisao()
    {
        var d = Vitima();
        Vector3 de = corpo.position, para = d == null ? new Vector3(0, 0, .5f) : NaMesa(d.transform.position);
        yield return StartCoroutine(Impulso());
        const float RP = 1.95f;
        var s = Aviso(RP);
        vAnda = Vector3.zero; vGiro = 0;
        qInclina = -14; bateVel = 20; bateAmp = 50; rapidez = 9;
        for (float t = 0; t < 1.25f; t += Time.deltaTime)
        {
            float k = t / 1.25f;
            if (k < .6f && d != null) para = NaMesa(d.transform.position);
            corpo.position = Vector3.Lerp(corpo.position, Vector3.Lerp(de, para, Mathf.SmoothStep(0, 1, k * 1.25f)), Time.deltaTime * 12);
            Vector3 v = para - corpo.position; v.y = 0;
            if (v.sqrMagnitude > .3f) corpo.rotation = Quaternion.Slerp(corpo.rotation, Quaternion.LookRotation(v), 1 - Mathf.Exp(-Time.deltaTime * 5));
            qAltura = 2.4f * Mathf.SmoothStep(0, 1, k * 1.8f);
            s.position = para + Vector3.up * .05f;
            Mira(s, k / .6f, RP);
            yield return null;
        }
        corpo.position = para;
        bateAmp = 6; qAsa = 55; rapidez = 26; qAltura = 0;
        yield return new WaitForSeconds(.13f);
        pAltura = 0;
        Destroy(s.gameObject); avisos.Remove(s);
        Machuca(para, RP + .05f, 8f);
        Onda(para, 0, 0); tremor = .22f; golpe = 1; Penas(para + Vector3.up * .6f, 10, 3.4f); Respingo(para, 16);
        qAsa = 0;
        yield return new WaitForSeconds(.35f);
        Voo(false);
        yield return new WaitForSeconds(.5f);
    }

    IEnumerator Espirro()
    {
        Dica("");
        LimparAvisos();
        Voo(true); bateAmp = 0; bateVel = 0; qAltura = 0; qPerna = 0; qInclina = 0; rapidez = 6;
        // inspira cada vez mais fundo
        for (int i = 0; i < 3; i++)
        {
            qCostas = -10 - 9 * i; qCabX = 12 + 10 * i; qBico = 14 + 9 * i; qAsa = 6 + 8 * i; fervor = .3f + .3f * i;
            yield return new WaitForSeconds(.28f);
            qCostas += 6; qCabX -= 5;
            yield return new WaitForSeconds(.14f);
        }
        rapidez = 24; qCostas = 27; qCabX = -10; qBico = 40; qAsa = 34;
        yield return new WaitForSeconds(.10f);
        tremor = .28f; fervor = 0; golpe = 1;
        Vector3 b = corpo.position + corpo.forward * 2.4f * KE + Vector3.up * 1.6f * KE;
        for (int i = 0; i < 26; i++) Solta(matPimenta, b, corpo.forward * UnityEngine.Random.Range(3f, 9f) + UnityEngine.Random.insideUnitSphere * 2.2f, .05f, .9f, 4f);
        Penas(corpo.position + Vector3.up * 1.6f, 30, 4.5f);
        foreach (var p in modo.gente)
        {
            // o vento do espirro so empurra
            if (!p.IsSpawned) continue;
            Vector3 v = p.PlayerDataModule.transform.position - corpo.position; v.y = 0;
            if (v.magnitude < 4.5f && Vector3.Dot(v.normalized, corpo.forward) > .55f) p.PlayerDataModule.NavMeshRigidbody.Velocity += corpo.forward * 5f;
        }
        yield return new WaitForSeconds(.35f);
        rapidez = 7;
    }

    // sentado, com a cabeca rodando: a hora de bater
    IEnumerator Tonto(float dur, float ate)
    {
        tonturas++; tonto = true; restoTonto = 1; vAnda = Vector3.zero; vGiro = 0; olha = 0;
        Dica("d_bate");
        proprio = true;
        Pose(16, 6, 0, 16, -16, -6, 0, 0, -.42f * KE, 0); bateAmp = 0; rapidez = 7;
        float t = 0;
        while (t < dur && vida > ate)
        {
            t += Time.deltaTime; restoTonto = 1 - t / dur;
            qCabZ = 20 * Mathf.Sin(t * 3.4f); qCabX = 8 + 8 * Mathf.Cos(t * 3.4f); qRola = 4 * Mathf.Sin(t * 3.4f + 1); qAsa = -16 + 4 * Mathf.Sin(t * 2.3f);
            yield return null;
        }
        if (ate > 0 && vida < ate) vida = ate;
        tonto = false;
    }
    IEnumerator Levantar()
    {
        // sacode as penas e se recompoe
        Dica("");
        Pose(-6, 10, 0, 20, 30, 0, 0, 0, 0, 0); bateVel = 30; bateAmp = 22; rapidez = 10;
        for (float t = 0; t < .7f; t += Time.deltaTime) { qRola = 13 * Mathf.Sin(t * 24); qCabZ = -16 * Mathf.Sin(t * 24 - 1); yield return null; }
        Onda(corpo.position, 2.4f, 7f); Penas(corpo.position + Vector3.up, 8, 3);
        Voo(false);
        yield return new WaitForSeconds(.45f);
    }
    // agacha, abre as asas e so entao pula
    IEnumerator Impulso()
    {
        Voo(true); bateVel = 0; bateAmp = 0; rapidez = 9;
        qInclina = 10; qCostas = 9; qCabX = -14; qAsa = 44; qAltura = -.30f * KE; qPerna = -10;
        yield return new WaitForSeconds(.30f);
        qPerna = 0; qCostas = 0; qAsa = 0; qCabX = 8; bate = 1.4f;
    }
    IEnumerator Subir()
    {
        yield return StartCoroutine(Impulso());
        Voo(true); bateVel = 17; bateAmp = 58; rapidez = 6; tremor = .12f;
        qInclina = -26; Penas(corpo.position + Vector3.up * .5f, 14, 3.5f);
        Onda(corpo.position, 2.4f, 7f);
        Vector3 de = corpo.position;
        for (float t = 0; t < 1.7f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0, 1, t / 1.7f);
            corpo.position = Vector3.Lerp(de, Posto(0), k);
            corpo.rotation = Quaternion.Slerp(corpo.rotation, Quaternion.Euler(0, 180, 0), Time.deltaTime * 4);
            qAltura = 1.15f * k;
            yield return null;
        }
        bateVel = 12; bateAmp = 50;
    }
    // onde ele fica pairando, no fundo da mesa
    Vector3 Posto(float t) { return new Vector3(1.9f * Mathf.Sin(t * .9f), 0, 2.7f + .3f * Mathf.Sin(t * 1.7f)); }
    void Pairar()
    {
        Ir(Posto(relogio), .68f, Time.deltaTime);
        corpo.rotation = Quaternion.Slerp(corpo.rotation, Quaternion.Euler(0, 180 - corpo.position.x * 6, 0), Time.deltaTime * 5);
        qAltura = 1.15f + .16f * Mathf.Sin(relogio * 2.4f) + .07f * Mathf.Sin(relogio * 3.7f); qRola = 0;
        qCabX = 10 + 4 * Mathf.Sin(relogio * 3);
    }

    // ovos caem em cima das sombras
    IEnumerator Ovos(int ondas)
    {
        for (int o = 0; o < ondas; o++)
        {
            int n = 2 + modo.gente.Count / 4;
            qBico = 30; bateVel = 16;
            for (int i = 0; i < n; i++)
            {
                Vector3 p;
                var d = i < (n + 1) / 2 ? Vitima() : null;
                if (d != null) p = d.transform.position + UnityEngine.Random.insideUnitSphere * .8f; else { float a = UnityEngine.Random.value * 6.283f, r = Mathf.Sqrt(UnityEngine.Random.value); p = new Vector3(Mathf.Cos(a) * 4.3f * r, 0, Mathf.Sin(a) * 3f * r - .3f); }
                StartCoroutine(Ovo(NaMesa(p), i * .07f));
            }
            for (float t = 0; t < 1.75f; t += Time.deltaTime) { Pairar(); if (t > .3f) { qBico = 0; bateVel = 12; } yield return null; }
        }
    }
    IEnumerator Ovo(Vector3 p, float espera)
    {
        yield return new WaitForSeconds(espera);
        var s = Aviso(.8f);
        s.position = p + Vector3.up * .05f;
        var ov = coco ? CB10Coco.Nova(transform) : CB10Pecas.Nova("ovocasca", transform); float te = coco ? 1.9f : 1.35f;
        ov.localScale = new Vector3(te, te, te);
        const float T = 1.15f;
        for (float t = 0; t < T; t += Time.deltaTime)
        {
            float k = t / T;
            Mira(s, k * 1.35f, .76f);
            ov.position = p + Vector3.up * (.4f + 9.5f * (1 - k * k));
            ov.rotation = coco ? Quaternion.Euler(0, t * 120, 0) : Quaternion.Euler(t * 260, t * 90, 0);
            yield return null;
        }
        Destroy(ov.gameObject); Destroy(s.gameObject); avisos.Remove(s);
        Machuca(p, .82f, 4f); Poca(p); if (coco) CB10Coco.Quebrar(transform, p); else CB10Cascas.Quebrar(transform, p, 1.28f);
        tremor = Mathf.Max(tremor, .05f);
    }

    // o ovo derramado da cozinha: o mesmo liquido, com a mesma textura, pintado na mesa do cafe. Quem pisa anda devagar
    class Suja { public GameObject go; public Vector3 p; public float t; }
    readonly List<Suja> pocas = new List<Suja>(); readonly HashSet<TastyPlayerDataModule> lentos = new HashSet<TastyPlayerDataModule>();
    const float SECA = 6.5f, POCA = 1.5f, RPOCA = .45f * POCA;
    LiquidRenderer liquido; bool coco;
    void AcharLiquido(List<Transform> R)
    {
        try
        {
            liquido = Achar<LiquidRenderer>(R);
            if (liquido == null || liquido.m_LiquidRenderer == null) { CB10.Aviso("Chefao: mesa sem liquido"); liquido = null; return; }
            coco = CB10Coco.Achar(Achar<PigeonPooEvent>(R)); if (coco) { CB10.Aviso("Chefao: cai o coco da pomba do jogo"); return; }
            // nesta mesa o segundo liquido e leite; aqui ele vira o ovo da cozinha
            var m = new Material(liquido.m_LiquidRenderer.sharedMaterial);
            m.SetTexture(Shader.PropertyToID("_SecondLiquidTex"), CB10Pecas.tex["ovo_liquido"]);
            m.SetFloat(Shader.PropertyToID("_Glossiness"), .75f); m.SetFloat(Shader.PropertyToID("_AdditionalFresnelPower"), 2.5f); m.SetFloat(Shader.PropertyToID("_LighterEdgesFactor"), 1);
            liquido.m_LiquidRenderer.sharedMaterial = m;
            CB10.Aviso("Chefao: ovo no liquido da mesa");
        }
        catch (Exception e) { liquido = null; CB10.Aviso("Chefao: liquido: " + e); }
    }
    void Poca(Vector3 p)
    {
        if (liquido == null) return;
        if (pocas.Count >= 9) pocas[0].t = Mathf.Max(pocas[0].t, SECA);
        var g = new GameObject("CB10_OvoDerramado"); g.SetActive(false); g.transform.SetParent(transform, false); g.transform.position = p;
        var l = g.AddComponent<LiquidSpillBrush>();
        l.m_LiquidColliderLayer = 1 << 19; l.m_SpillDuration = .5f; l.m_UseWithPool = false; l.m_RemoveSpillOnDisable = true;
        l.m_Brush = new BrushStroke { Size = new Vector2(POCA, POCA), Color = coco ? new Vector4(1, 0, 0, 0) : new Vector4(0, 1, 0, 0), Strength = .3f, Falloff = 1 };
        g.SetActive(true); pocas.Add(new Suja { p = p, go = g });
    }
    void Pocas(float dt)
    {
        for (int i = pocas.Count - 1; i >= 0; i--) { var s = pocas[i]; s.t += dt; if (s.t >= SECA) { Destroy(s.go); pocas.RemoveAt(i); } }
        foreach (var p in modo.gente)
        {
            if (!p.IsSpawned) continue;
            var d = p.PlayerDataModule; bool pisa = false;
            foreach (var s in pocas) { Vector3 v = d.transform.position - s.p; if (s.t > .15f && Mathf.Abs(v.y) < .5f && v.x * v.x + v.z * v.z < RPOCA * RPOCA) pisa = true; }
            if (pisa) { if (lentos.Add(d)) d.MovementController.AddSpeedMultiplier(.35f, this); } else if (lentos.Remove(d)) d.MovementController.RemoveSpeedMultiplier(this);
        }
    }

    // atravessa a mesa rente ao chao; a faixa vermelha avisa o caminho
    IEnumerator Rasante(int vezes)
    {
        int lado = UnityEngine.Random.value < .5f ? 1 : -1;
        Vector3 saiu = corpo.position;
        for (float t = 0; t < .95f; t += Time.deltaTime)
        {
            // toma impulso para o outro lado e dispara
            float k = t / .95f; corpo.position = saiu + (new Vector3(lado * 9.8f, 0, 2) - saiu) * (k * k * (1.55f * k - .55f));
            corpo.rotation = Quaternion.Slerp(corpo.rotation, Quaternion.Euler(0, lado * 90, 0), Time.deltaTime * 7); qAltura = 2.4f;
            yield return null;
        }
        for (int i = 0; i < vezes; i++)
        {
            var d = Vitima();
            float z = d == null ? 0 : Mathf.Clamp(d.transform.position.z, -2.5f, 2.3f);
            var f = pl.Nova("faixa", 11.5f, 1.75f, new Color(1, .25f, .3f, .75f), 2950, false);
            f.rotation = Quaternion.Euler(90, 0, 0); f.position = new Vector3(0, .05f, z);
            avisos.Add(f);
            corpo.position = new Vector3(lado * 9.5f, 0, z); corpo.rotation = Quaternion.Euler(0, -lado * 90, 0);
            for (float t = 0; t < 1.05f; t += Time.deltaTime)
            {
                float l = 1.75f * Mathf.Clamp01(t * 5) * (1 + .05f * Mathf.Sin(t * 30));
                f.localScale = new Vector3(11.5f, l, 1);
                qAltura = 1.6f; qInclina = 0;
                yield return null;
            }
            bateVel = 24; bateAmp = 34; rapidez = 12; qInclina = 12; qAltura = .35f; qPerna = 40;
            var pego = new HashSet<TastyPlayerDataModule>();
            for (float t = 0; t < .85f; t += Time.deltaTime)
            {
                float x = lado * Mathf.Lerp(9.5f, -9.5f, t / .85f);
                corpo.position = new Vector3(x, 0, z); float sobe = Mathf.Abs(2 * t / .85f - 1); qAltura = .35f + 1.7f * sobe * sobe * sobe;      // mergulha e sobe
                foreach (var p in modo.gente)
                {
                    if (!p.IsSpawned || pego.Contains(p.PlayerDataModule)) continue;
                    Vector3 v = p.PlayerDataModule.transform.position;
                    if (Mathf.Abs(v.x - x) > 1.3f || Mathf.Abs(v.z - z) > .92f) continue;
                    pego.Add(p.PlayerDataModule);
                    Bater(p.PlayerDataModule, new Vector3(-lado * .8f, 0, v.z > z ? .6f : -.6f), 7f);
                }
                if (UnityEngine.Random.value < Time.deltaTime * 30) Penas(corpo.position + Vector3.up, 1, 2);
                yield return null;
            }
            Destroy(f.gameObject); avisos.Remove(f);
            lado = -lado; rapidez = 6; bateVel = 14; bateAmp = 50; qInclina = -26; qPerna = 0;
        }
        for (float t = 0; t < .9f; t += Time.deltaTime) { Pairar(); yield return null; }
    }

    void Vento(float f)
    {
        foreach (var p in modo.gente)
        {
            if (!p.IsSpawned) continue;
            Vector3 v = p.PlayerDataModule.transform.position - corpo.position; v.y = 0;
            p.PlayerDataModule.MovementController.AddAdditiveForce(v.normalized * f);
        }
        if (UnityEngine.Random.value < Time.deltaTime * 40) Solta(matPena, new Vector3(UnityEngine.Random.Range(-4.5f, 4.5f), UnityEngine.Random.Range(.3f, 2.2f), 3), new Vector3(0, .3f, -11), .05f, .7f, 0, true);
    }
    // o tempo dos estilingues acabou: ele sopra ate eles quebrarem
    bool soprou; int falhou, contaVista = -1; float conta; Transform contaT, contaF; Mesh contaM;
    IEnumerator Soprar()
    {
        soprou = true; falhou++; conta = 0; juntoB = 0; Dica(""); SumirBotoes();
        CB10.Aviso("Chefao: soprou os estilingues (" + falhou + ")");
        var E = new List<CB10Estilingue>(estilingues); estilingues.Clear();
        for (float t = 0; t < .6f; t += Time.deltaTime) { Pairar(); qCostas = -18; qInclina = -42; qBico = 30; bateVel = 9; bateAmp = 44; yield return null; }
        bateVel = 26; bateAmp = 68; qInclina = -48; qCostas = -8;
        for (float t = 0; t < 2.6f; t += Time.deltaTime)
        {
            Ir(new Vector3(0, 0, 2.9f), .7f, Time.deltaTime); tremor = Mathf.Max(tremor, .035f);
            Vento(3.3f * Mathf.Clamp01(t * 2) * Mathf.Clamp01((2.6f - t) * 3));
            for (int i = E.Count - 1; i >= 0; i--)
            {
                float k = t / (1.0f + .35f * i); E[i].vento = Mathf.Clamp01(k) * Mathf.Clamp01(k); E[i].Tremer(5 * Time.deltaTime * Mathf.Sin(t * 60) * 8);
                if (k < 1) continue;
                Vector3 vai = -E[i].d;
                foreach (var x in E[i].Quebrar(transform))
                    penas.Add(new Pena { go = x, v = vai * UnityEngine.Random.Range(4f, 8.5f) + Vector3.up * UnityEngine.Random.Range(2f, 5f) + UnityEngine.Random.insideUnitSphere * 1.8f, g = 9, vida = UnityEngine.Random.Range(1.1f, 1.6f), esc = x.localScale, gira = UnityEngine.Random.insideUnitSphere * 640 });
                tremor = Mathf.Max(tremor, .16f); Respingo(E[i].p, 12); Destroy(E[i].gameObject); E.RemoveAt(i);
            }
            yield return null;
        }
        bateVel = 12; bateAmp = 50; qInclina = -26; qBico = 0; qCostas = 0;
        for (float t = 0; t < .8f; t += Time.deltaTime) { Pairar(); yield return null; }
    }

    // bate as asas com forca: empurra todos para a beira enquanto caem ovos
    IEnumerator Ventania()
    {
        for (float t = 0; t < .7f; t += Time.deltaTime) { Pairar(); qCostas = -14; qInclina = -40; yield return null; }
        bateVel = 24; bateAmp = 66; qInclina = -46; qBico = 26;
        float ovo = .4f;
        for (float t = 0; t < 3.2f; t += Time.deltaTime)
        {
            Ir(new Vector3(0, 0, 2.9f), .7f, Time.deltaTime);
            tremor = Mathf.Max(tremor, .03f);
            Vento(3.3f * Mathf.Clamp01(t * 2) * Mathf.Clamp01((3.2f - t) * 3));
            ovo -= Time.deltaTime;
            if (ovo <= 0) { ovo = 1.0f; StartCoroutine(Ovo(NaMesa(new Vector3(UnityEngine.Random.Range(-3.6f, 3.6f), 0, UnityEngine.Random.Range(-2.9f, -1.2f))), 0)); }
            yield return null;
        }
        bateVel = 12; bateAmp = 50; qInclina = -26; qBico = 0; qCostas = 0;
        for (float t = 0; t < .7f; t += Time.deltaTime) { Pairar(); yield return null; }
    }

    // dois botoes, os dois cheios ao mesmo tempo
    class Botao { public CB10Estilingue est; public float cai; public Transform disco, prog, placa, num; public Mesh malha; public Vector3 p; public int tem, precisa, visto = -1; public float raio, pulo; }
    readonly List<Botao> botoes = new List<Botao>();
    IEnumerator Botoes()
    {
        Dica("d_botoes");
        int n = 0;
        foreach (var p in modo.gente) if (p.IsSpawned) n++;
        int q = n < 2 ? 1 : 2;
        for (int i = 0; i < q; i++)
        {
            // sempre metade da turma em cada um
            int cada = n < 2 ? 1 : i == 0 ? (n + 1) / 2 : n / 2;
            var b = new Botao { precisa = cada, raio = cada <= 2 ? 1.25f : cada <= 3 ? 1.40f : 1.60f, p = new Vector3(q == 1 ? 0 : i == 0 ? -2.55f : 2.55f, 0, -.35f) };
            b.disco = pl.Nova("botao", 2.5f, 2.5f, Color.white, 2945, false);
            b.prog = pl.Nova("botao_cheio", .01f, .01f, Color.white, 2946, false);
            b.placa = pl.Nova("pilula", 1.5f, .84f, Color.white, 3180, true); b.num = pl.Nova("numeros", .58f, .58f, Color.white, 3181, true);
            b.malha = new Mesh(); b.num.GetComponent<MeshFilter>().sharedMesh = b.malha;
            botoes.Add(b);
            // o estilingue despenca na frente do circulo, apontado para o pombo
            b.est = new GameObject("CB10_Estilingue").AddComponent<CB10Estilingue>(); b.est.transform.SetParent(transform, false);
            Vector3 dir = new Vector3(0, 0, 1.9f) - b.p; dir.y = 0; b.est.d = dir.normalized; b.est.p = b.p + b.est.d * (b.raio * .62f);
            b.est.Montar(); b.cai = -.12f * i; estilingues.Add(b.est);
        }
        // tem tempo contado; cada vez que nao da certo, a proxima ganha 2 segundos: 6, 8 e 10
        float junto = 0, ovo = 1.6f, resta = 6 + 2 * Mathf.Min(falhou, 2); bool avisei = false;
        while (junto < 1)
        {
            bool todosCheios = true;
            foreach (var b in botoes)
            {
                b.tem = 0;
                foreach (var p in modo.gente)
                {
                    if (!p.IsSpawned || p.PlayerDataModule.IsStunned) continue;
                    Vector3 v = p.PlayerDataModule.transform.position - b.p; v.y = 0;
                    if (v.magnitude < b.raio) b.tem++;
                }
                if (b.tem < b.precisa) todosCheios = false;
            }
            juntoB = junto;
            junto = Mathf.Clamp01(junto + (todosCheios && botoes[0].cai >= 1 && botoes[botoes.Count - 1].cai >= 1 ? Time.deltaTime / .9f : -Time.deltaTime * .8f));
            foreach (var b in botoes)
            {
                float pulsa = 1 + .04f * Mathf.Sin(relogio * 6);
                if (b.cai < 1)
                {
                    b.cai += Time.deltaTime / 2.0f;
                    int ev = b.est.Cair(b.cai);
                    if (ev == 1) { for (int c = 0; c < 3; c++) for (int w = 0; w < 7; w++) Solta(b.est.balao[c], b.est.Balao(c), UnityEngine.Random.insideUnitSphere * 3.2f, .055f, .55f, 7); }
                    if (ev == 2) { tremor = Mathf.Max(tremor, .20f); Respingo(b.est.p, 14); StartCoroutine(Anel(b.est.p)); }
                    if (ev == 3) { tremor = Mathf.Max(tremor, .07f); Respingo(b.est.p, 6); }
                }
                b.disco.position = b.p + Vector3.up * .035f; b.disco.rotation = Quaternion.Euler(90, 0, 0); b.disco.localScale = new Vector3(2.05f * b.raio * pulsa, 2.05f * b.raio * pulsa, 1);
                float z = 1.9f * b.raio * (b.tem >= b.precisa ? .45f + .55f * junto : .45f * b.tem / b.precisa) + .01f;
                b.prog.position = b.p + Vector3.up * .042f; b.prog.rotation = b.disco.rotation; b.prog.localScale = new Vector3(z, z, 1);
                int tem = Mathf.Min(b.tem, b.precisa);
                if (tem != b.visto) { CB10Cartao.Escrever(b.malha, tem + "/" + b.precisa); pl.Trocar(b.num, "numeros", tem == b.precisa ? new Color(.45f, 1, .55f) : Color.white, 3181, true); b.visto = tem; b.pulo = 1; }
                b.pulo = Mathf.Max(0, b.pulo - Time.deltaTime * 4);
                float e = 1 + .25f * b.pulo + (tem == b.precisa ? .05f * Mathf.Sin(relogio * 12) : 0);
                b.placa.position = b.p + new Vector3(0, 1.75f, b.raio * .55f); b.placa.rotation = cam.rotation; b.placa.localScale = new Vector3(1.35f * e, .76f * e, 1);
                b.num.position = b.placa.position - cam.forward * .02f; b.num.rotation = cam.rotation; b.num.localScale = new Vector3(.56f * e, .56f * e, 1);
            }
            Pairar();
            if (botoes[0].cai >= 1 && botoes[botoes.Count - 1].cai >= 1) resta -= Time.deltaTime;
            if (resta < 4)
            {
                // vai enchendo o peito e batendo mais forte
                if (!avisei) { avisei = true; Dica("d_vento"); }
                float k = Mathf.Clamp01(1 - resta / 4); conta = Mathf.Max(.01f, resta); qCostas = -12 * k; qInclina = -26 - 14 * k; bateVel = 12 + 8 * k; tremor = Mathf.Max(tremor, .015f * k);
                foreach (var b in botoes) b.est.Tremer(k * 6 * Time.deltaTime * Mathf.Sin(relogio * 40));
                if (resta <= 0 && !todosCheios) { yield return StartCoroutine(Soprar()); yield break; }
            }
            ovo -= Time.deltaTime;
            if (ovo <= 0) { ovo = 2.4f; var d = Vitima(); if (d != null) StartCoroutine(Ovo(NaMesa(d.transform.position), 0)); }
            yield return null;
        }
        conta = 0; falhou = 0; qCostas = 0; qInclina = -26; bateVel = 12;
        yield return StartCoroutine(Puxar());
        Perder(vidaMax * .03f);
        golpe = 1; tremor = .2f;
    }
    readonly List<CB10Estilingue> estilingues = new List<CB10Estilingue>();
    readonly HashSet<TastyPlayerInfo> presos = new HashSet<TastyPlayerInfo>();
    static float Suave(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
    // cada turma puxa a corda do seu estilingue em tres trancos e um deles, sorteado, vira a bala
    IEnumerator Puxar()
    {
        var E = new List<CB10Estilingue>();
        foreach (var b in botoes)
        {
            var turma = new List<TastyPlayerInfo>();
            foreach (var p in modo.gente)
            {
                if (!p.IsSpawned || p.CakeModel == null || p.PlayerDataModule.IsStunned || presos.Contains(p)) continue;
                Vector3 v = p.PlayerDataModule.transform.position - b.p; v.y = 0;
                if (v.magnitude < b.raio + .2f) { turma.Add(p); presos.Add(p); }
            }
            if (turma.Count == 0) continue;
            int s = UnityEngine.Random.Range(0, turma.Count), k = 0;
            for (int i = 0; i < turma.Count; i++) { if (turma[i].IsBot) SoltarBot(turma[i].PlayerIndex); b.est.Prender(turma[i], i == s, i == s ? 0 : k++); }
            b.est.corda = turma.Count > 1; E.Add(b.est);
        }
        SumirBotoes(); juntoB = 0; Dica("d_puxem");
        // todos correm para a corda
        for (float t = 0; t < .40f; t += Time.deltaTime) { foreach (var e in E) Posicionar(e, Suave(t / .40f), 0, t); Pairar(); yield return null; }
        const float T = 1.75f; int tranco = -1;
        for (float t = 0; t < T; t += Time.deltaTime)
        {
            float x = t / T * 3; int n = Mathf.Min(2, (int)x); float f = x - n;
            if (n != tranco) { tranco = n; foreach (var e in E) { e.Tremer(.5f); foreach (var g in e.gente) if (!g.vitima) { Som(g.p); break; } } }
            foreach (var e in E) { e.puxa = (n + Suave(f * 2.1f)) / 3f - .035f * Mathf.Sin(Mathf.Clamp01((f - .48f) / .52f) * 3.1416f); foreach (var g in e.gente) g.forca = Mathf.Exp(-Mathf.Pow((f - .30f) / .24f, 2)); Posicionar(e, 1, 1, t); }
            Pairar(); yield return null;
        }
        // solta!
        Dica("");
        tremor = Mathf.Max(tremor, .14f);
        var tiros = new List<CB10Estilingue.Puxador>(); var sai = new List<Vector3>();
        foreach (var e in E)
        {
            e.corda = false;
            foreach (var g in e.gente) if (g.vitima) { tiros.Add(g); sai.Add(g.d.transform.position + Vector3.up * .3f); g.inclina = 0; Som(g.p); }
            StartCoroutine(Recuar(e));
        }
        for (float t = 0; t < .52f; t += Time.deltaTime)
        {
            float k = t / .52f; Vector3 alvoB = corpo.position + Vector3.up * (pAltura + 1.7f * KE);
            foreach (var e in E) if (e.puxa > 0) { e.puxa = Mathf.Max(0, e.puxa - Time.deltaTime / .07f); if (e.puxa <= 0) e.Tremer(7); }
            for (int i = 0; i < tiros.Count; i++)
            {
                Vector3 c = Vector3.Lerp(sai[i], alvoB, k) + Vector3.up * (.9f * 4 * k * (1 - k)), dir = alvoB - sai[i]; dir.y = 0;
                Girar(tiros[i], c, Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(70 + t * 1100, 0, 0));
                if (UnityEngine.Random.value < .6f) Solta(matGema, c, UnityEngine.Random.insideUnitSphere * .8f, .05f, .35f, 1);
            }
            Pairar(); yield return null;
        }
        foreach (var g in tiros) { g.p.SetScore(g.p.CurrentScore + 5); Pancada(g.p, true); tPancada = -1; }
        foreach (var e in E) { e.puxa = 0; e.fim = 0; foreach (var g in e.gente) if (!g.vitima) g.p.SetScore(g.p.CurrentScore + 2); }
        Penas(corpo.position + Vector3.up * (pAltura + 1), 22, 4.5f);
        for (int i = 0; i < 16; i++) Solta(matGema, corpo.position + Vector3.up * (pAltura + 1.7f * KE), UnityEngine.Random.insideUnitSphere * 5, .10f, .7f, 9);
        for (int i = 0; i < tiros.Count; i++) StartCoroutine(Voltar(tiros[i], i));
        foreach (var e in E) estilingues.Remove(e);
        foreach (var e in E) { var fica = e; StartCoroutine(Guardar(fica)); }
        tQuebra = 0;
    }
    // gira em volta do meio do corpo, e nao dos pes
    void Girar(CB10Estilingue.Puxador g, Vector3 centro, Quaternion r)
    {
        if (g.d == null) return;
        g.d.transform.rotation = r; g.d.transform.position = centro - r * new Vector3(0, .42f * g.d.transform.localScale.y, 0);
    }
    void Posicionar(CB10Estilingue e, float k, float puxando, float t)
    {
        var olha = Quaternion.LookRotation(e.d);
        foreach (var g in e.gente)
        {
            if (g.d == null || g.solto) continue;
            var tr = g.d.transform; float h = g.d.transform.localScale.y;
            Vector3 para; Quaternion r = olha;
            if (g.vitima) { r = olha * Quaternion.Euler(-24 * e.puxa * k, 0, 0); para = e.Bolso + e.d * .10f - r * new Vector3(0, .40f * h, 0); }
            else { para = e.Lugar(g); para.y += puxando * .05f * Mathf.Abs(Mathf.Sin(t * 13 + g.fila * 1.7f)) * (1 - g.forca); }
            tr.position = Vector3.Lerp(g.de, para, k) + Vector3.up * ((g.vitima ? .5f : .18f) * 4 * k * (1 - k));
            tr.rotation = Quaternion.Slerp(g.gira0, r, k);
            g.inclina = Suave(k * 2 - 1);
        }
    }
    // a corda some da mao: quem puxava tropeca para tras e levanta
    IEnumerator Recuar(CB10Estilingue e)
    {
        var de = new List<Vector3>(); foreach (var g in e.gente) de.Add(g.d == null ? Vector3.zero : g.d.transform.position);
        var olha = Quaternion.LookRotation(e.d);
        for (float t = 0; t < .62f; t += Time.deltaTime)
        {
            float k = t / .62f;
            for (int i = 0; i < e.gente.Count; i++)
            {
                var g = e.gente[i]; if (g.vitima || g.solto || g.d == null) continue;
                g.inclina = Mathf.Max(0, 1 - t * 9); g.forca = 0;
                Vector3 v = NaMesa(de[i] - e.d * (.34f * (1 - (1 - k) * (1 - k)))); v.y = de[i].y + .20f * 4 * k * (1 - k);
                g.d.transform.position = v; g.d.transform.rotation = olha * Quaternion.Euler(-34 * Mathf.Sin(k * 3.1416f), 0, 0);
            }
            yield return null;
        }
        foreach (var g in e.gente) if (!g.vitima) { CB10Estilingue.Largar(g); presos.Remove(g.p); }
    }
    // a bala quica no pombo e cai de pe na mesa
    IEnumerator Voltar(CB10Estilingue.Puxador g, int i)
    {
        Vector3 de = corpo.position + Vector3.up * (pAltura + 1.7f * KE), para = NaMesa(new Vector3(i == 0 ? -1.5f : 1.5f, 0, -1.3f));
        for (float t = 0; t < .85f; t += Time.deltaTime)
        {
            float k = t / .85f; if (g.d == null) yield break;
            float h = .42f * g.d.transform.localScale.y;
            Girar(g, Vector3.Lerp(de, para + Vector3.up * h, k) + Vector3.up * (1.5f * 4 * k * (1 - k)), Quaternion.Euler(0, 180, 0) * Quaternion.Euler(-720 * Mathf.Min(1, k * 1.05f), 0, 0));
            yield return null;
        }
        CB10Estilingue.Largar(g); presos.Remove(g.p);
        StartCoroutine(Anel(para));
        try { if (g.p.CakeModel != null) g.p.CakeModel.m_Animator.SetTrigger("OnVictory"); } catch (Exception) { }
    }
    IEnumerator Guardar(CB10Estilingue e) { yield return new WaitForSeconds(1.4f); if (e != null) Destroy(e.gameObject); }
    void SumirBotoes()
    {
        foreach (var b in botoes) { Destroy(b.disco.gameObject); Destroy(b.prog.gameObject); Destroy(b.placa.gameObject); Destroy(b.num.gameObject); }
        botoes.Clear();
    }

    IEnumerator Queda()
    {
        Dica("");
        Vector3 de = corpo.position, para = new Vector3(0, 0, .9f);
        bateVel = 34; bateAmp = 24; rapidez = 12; qBico = 36; float h0 = pAltura;
        for (float t = 0; t < .75f; t += Time.deltaTime)
        {
            float k = t / .75f;
            corpo.position = Vector3.Lerp(de, para, k); qRola = 50 * Mathf.Sin(t * 22); qAltura = Mathf.Max(0, h0 * (1 - k * k)); pAltura = qAltura; qInclina = -26 + 40 * k;
            yield return null;
        }
        pAltura = qAltura = 0; tremor = .3f; golpe = 1;
        Onda(corpo.position, 0, 0); Penas(corpo.position + Vector3.up * .6f, 26, 4.5f); Respingo(corpo.position, 18);
        proprio = true;
    }

    // ---------- efeitos nos doces ----------
    void Machuca(Vector3 p, float r, float forca)
    {
        foreach (var g in modo.gente)
        {
            if (!g.IsSpawned) continue;
            Vector3 v = g.PlayerDataModule.transform.position - p; v.y = 0;
            if (v.magnitude > r) continue;
            Bater(g.PlayerDataModule, v.sqrMagnitude < .01f ? corpo.forward : v.normalized, forca);
        }
    }
    void Bater(TastyPlayerDataModule d, Vector3 dir, float forca)
    {
        try
        {
            var h = d.Hittable;
            if (h == null || h.IsInvincible || h.IsImmuneToStun || h.IsStunned) return;
            h.Hit(10, forca, 1, .5f, dir.normalized, d.transform.position, Vector3.up, null);
        }
        catch (Exception e) { CB10.Aviso("Chefao: golpe: " + e.Message); }
    }
    // anel que empurra quem esta colado
    void Onda(Vector3 p, float r, float forca)
    {
        StartCoroutine(Anel(p));
        if (forca <= 0) return;
        foreach (var g in modo.gente)
        {
            if (!g.IsSpawned) continue;
            Vector3 v = g.PlayerDataModule.transform.position - p; v.y = 0;
            if (v.magnitude < r) g.PlayerDataModule.NavMeshRigidbody.Velocity += (v.sqrMagnitude < .01f ? Vector3.back : v.normalized) * forca;
        }
    }
    IEnumerator Anel(Vector3 p)
    {
        var a = pl.Nova("anel_ponto", .1f, .1f, new Color(1, 1, 1, .8f), 2960, false);
        a.position = p + Vector3.up * .06f; a.rotation = Quaternion.Euler(90, 0, 0);
        for (float t = 0; t < .4f; t += Time.deltaTime) { float z = 1 + 6 * Mathf.Sqrt(t / .4f); a.localScale = new Vector3(z, z, 1); yield return null; }
        Destroy(a.gameObject);
    }

    // ---------- pimenta e socos ----------
    public bool Perto(Vector3 p)
    {
        if (fase2 || tonto || ardido >= ardeCom) return false;
        Vector3 v = p - corpo.position;
        float y = v.y - pAltura; v.y = 0;
        return v.magnitude < 1.45f && y > -.3f && y < 4.6f * KE;
    }
    public void Pimenta(Vector3 p, TastyPlayerInfo q, int tipo)
    {
        Postura(PESO[tipo]);
        golpe = 1; if (tipo == 0) fervor = .5f;
        qCabZ = UnityEngine.Random.value < .5f ? 14 : -14; StartCoroutine(Endireita());
        var ma = tipo == 0 ? matPimenta : tipo == 1 || tipo == 4 ? matClara : tipo == 2 ? matFruta : tipo == 3 || tipo == 6 ? matChoco : matMigalha;
        for (int i = 0; i < 16; i++) Solta(ma, p, UnityEngine.Random.insideUnitSphere * 2.8f + Vector3.up, tipo < 2 ? .045f : UnityEngine.Random.Range(.05f, .11f), .9f, 6);
        if (tipo == 4) for (int i = 0; i < 5; i++) Solta(matGema, p, UnityEngine.Random.insideUnitSphere * 2 + Vector3.up, .10f, .9f, 7);
        StartCoroutine(Anel(new Vector3(p.x, 0, p.z)));
        q.SetScore(q.CurrentScore + 3);
        Perder(.6f);
        Pancada(q, true);
    }
    public bool Levou(float dano, Vector3 p, object quem)
    {
        if (!rodando || parado || vida <= 0 || pAltura > .8f) return false;
        TastyPlayerInfo q = null;
        var d = quem as TastyPlayerDataModule;
        if (d != null) q = d.PlayerInfo;
        else { var ci = quem as CharacterInteraction; if (ci != null && ci.m_PlayerDataModule != null) q = ci.m_PlayerDataModule.PlayerInfo; }
        float x = dano > 14 ? 2 : 1;
        if (!tonto) { x *= .12f; Postura(.10f * Mathf.Min(1, 4f / turma)); }      // fora da tontura as penas amortecem, mas a postura cansa
        golpe = Mathf.Max(golpe, tonto ? 1 : .35f); Pancada(q, tonto || dano > 14);
        if (tonto) { Penas(p.sqrMagnitude > .01f ? p : corpo.position + Vector3.up, 2, 2.5f); tremor = Mathf.Max(tremor, .035f); if (q != null) q.SetScore(q.CurrentScore + 1); }
        Perder(x);
        return true;
    }
    IEnumerator Endireita() { yield return new WaitForSeconds(.16f); if (!tonto) qCabZ = 0; }
    void Postura(float x)
    {
        if (fase2 || tonto || ardido >= ardeCom) return;
        ardido = Mathf.Min(ardeCom, ardido + x); folego = 2.2f;
        if (ardido >= ardeCom) { tQuebra = 0; tremor = Mathf.Max(tremor, .16f); }
    }
    float folego;
    // pancada: o mesmo som dos socos entre os doces e o pombo pisca em vermelho
    readonly List<Material> couro = new List<Material>(); float pisca, piscaAntes, tPancada = -1;
    void Pancada(TastyPlayerInfo q, bool forte)
    {
        pisca = Mathf.Max(pisca, forte ? 1 : .7f);
        if (q == null || q.PlayerDataModule == null || q.CakeModel == null || relogio - tPancada < .04f) return;
        tPancada = relogio;
        try { var h = q.PlayerDataModule.Hittable; if (h == null) return; var s = forte ? h.m_OnLargeHitSoundEvent : h.m_OnSmallHitSoundEvent; if (s != null) s.Post(q.CakeModel.gameObject); } catch (Exception) { }
    }
    void Piscar(float dt)
    {
        pisca = Mathf.Max(0, pisca - dt * 5.5f);
        if (pisca == piscaAntes) return;
        piscaAntes = pisca;
        var c = Color.Lerp(Color.white, new Color(2.6f, .26f, .26f), pisca > .5f ? 1 : pisca * 2);
        foreach (var m in couro) m.SetColor("_Color", c);
    }
    void Perder(float x)
    {
        float chao = !fase2 ? vidaMax * .5f : 0;
        vida = Mathf.Max(chao, vida - x);
    }
    static void Som(TastyPlayerInfo p)
    {
        try { var h = p.PlayerDataModule.Hittable; if (h != null && h.m_OnLargeHitSoundEvent != null) h.m_OnLargeHitSoundEvent.Post(p.PlayerDataModule.gameObject); } catch (Exception) { }
    }
    void Pimenteiras()
    {
        for (int i = pimentas.Count - 1; i >= 0; i--) if (pimentas[i] == null) pimentas.RemoveAt(i);
        if (fase2 || modelosPimenta.Count == 0) return;
        proxPimenta -= Time.deltaTime;
        if (proxPimenta > 0 || pimentas.Count >= Mathf.Clamp(2 + turma / 3, 2, 5)) return;      // na mesa ao mesmo tempo: 2 sozinho, 3 com quatro, 4 com seis, 5 com dez
        proxPimenta = Mathf.Lerp(1.6f, .95f, (turma - 2) / 8f);
        for (int k = 0; k < 12; k++)
        {
            float a = UnityEngine.Random.value * 6.283f, r = .35f + .6f * UnityEngine.Random.value;
            var p = new Vector3(Mathf.Cos(a) * 4.2f * r, 0, Mathf.Sin(a) * 2.9f * r);
            Vector3 v = p - corpo.position; v.y = 0;
            if (v.magnitude < 2.4f) continue;
            ultimoModelo = modelosPimenta[sorteio / 4 % modelosPimenta.Count];
            var go = Instantiate(ultimoModelo, p + Vector3.up * 5, Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0));
            go.name = "CB10_Pimenteira";
            var c = go.AddComponent<CB10Pimenta>();
            c.tipo = Vestir(go);
            c.dono = this; c.g = go.GetComponent<ItemGrabInteractable>();
            go.SetActive(true);
            pimentas.Add(c);
            return;
        }
    }
    // 0 pimenta, 1 sal, 2 morango, 3 trufa, 4 ovo, 5 biscoito, 6 coracao de chocolate, 7 scone
    static readonly float[] PESO = { 1.5f, 1, 1, 1.1f, 1.2f, 1, 1.1f, 1 };
    static readonly string[] ROUPA = { "", "", "morango", "trufa", "ovocasca", "biscoito", "coracao", "scone" };
    static readonly float[] LADO = { 0, 0, .74f, .66f, .80f, .74f, .80f, .84f };
    int sorteio;
    readonly Dictionary<string, Mesh> roupas = new Dictionary<string, Mesh>();
    int Vestir(GameObject go)
    {
        int natural = ultimoModelo.name.Contains("Salt") ? 1 : 0;
        int q = sorteio++ % 4 == 0 ? natural : 2 + (int)(UnityEngine.Random.value * 5.99f);
        if (q < 2) return natural;
        MeshRenderer maior = null; float mv = 0;
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) { float v = r.bounds.size.magnitude; if (r.GetComponent<MeshFilter>() != null && v > mv) { mv = v; maior = r; } }
        if (maior == null) return natural;
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) if (r != maior) r.enabled = false;
        var f = maior.GetComponent<MeshFilter>();
        var p = CB10Pecas.pecas[ROUPA[q]];
        string ch = ROUPA[q] + ultimoModelo.name;
        Mesh m;
        if (!roupas.TryGetValue(ch, out m) || m == null)
        {
            var b = p.mesh.bounds; Vector3 c = f.sharedMesh.bounds.center, s = maior.transform.lossyScale;
            float e = LADO[q] / Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) / Mathf.Max(.01f, s.y);
            var v = p.mesh.vertices;
            for (int i = 0; i < v.Length; i++) v[i] = c + (v[i] - b.center) * e;
            m = new Mesh();
            m.vertices = v; m.normals = p.mesh.normals; m.uv = p.mesh.uv; m.triangles = p.mesh.triangles;
            m.RecalculateBounds(); m.RecalculateTangents();
            roupas[ch] = m;
        }
        f.sharedMesh = m;
        var mats = new Material[Mathf.Max(1, maior.sharedMaterials.Length)];
        mats[0] = p.Mat;
        for (int i = 1; i < mats.Length; i++) mats[i] = p.Mat;
        maior.sharedMaterials = mats;
        return q;
    }
    GameObject ultimoModelo;
    void LimparPimentas() { foreach (var x in pimentas) if (x != null && (x.g == null || !x.g.IsGrabbed)) Destroy(x.gameObject); }

    // ---------- avisos no chao ----------
    readonly List<Transform> avisos = new List<Transform>();
    class Marca { public Transform fundo, aro, xis; public Mesh aroM, xisM; public float trava = -1; }
    readonly Dictionary<Transform, Marca> marcas = new Dictionary<Transform, Marca>();
    // fundo vermelho claro na area toda, aro que fecha e o X do garfo do jogo no centro
    Transform Aviso(float r)
    {
        var s = new GameObject("CB10_Aviso").transform;
        s.SetParent(transform, false);
        var q = new Marca();
        q.fundo = CB10Pecas.Sombra(s, new Color(1, .16f, .22f, .34f));
        q.aro = CB10Pecas.Marca(s, 1, out q.aroM); q.xis = CB10Pecas.Marca(s, 0, out q.xisM);
        q.aro.localPosition = new Vector3(0, .012f, 0); q.xis.localPosition = new Vector3(0, .02f, 0);
        var mortos = new List<Transform>();
        foreach (var x in marcas) if (x.Key == null) mortos.Add(x.Key);
        foreach (var x in mortos) marcas.Remove(x);
        marcas[s] = q;
        s.localScale = Nada;
        avisos.Add(s);
        return s;
    }
    // k: 0 = apareceu, 1 = travou no lugar
    void Mira(Transform s, float k, float r)
    {
        Marca q;
        if (s == null || !marcas.TryGetValue(s, out q)) return;
        s.localScale = new Vector3(r, 1, r);
        int n = (int)(relogio / .15f);
        CB10Pecas.Quadro(q.aroM, n, 1); CB10Pecas.Quadro(q.xisM, n + 1, 0);
        if (k >= 1 && q.trava < 0) q.trava = relogio;
        float e = Mathf.Clamp01(k), f = Mathf.Lerp(.25f, 1.02f, Mathf.Clamp01(k * 2.5f)), a = Mathf.Lerp(2.1f, 1.22f, e * e * (3 - 2 * e)), est = q.trava < 0 ? 1 : Mathf.Clamp01((relogio - q.trava) / .14f);
        float x = q.trava < 0 ? .52f : Mathf.Lerp(1.15f, .82f, est * est) * (1 + .05f * Mathf.Sin(relogio * 22));
        q.fundo.localScale = new Vector3(f, 1, f); q.aro.localScale = new Vector3(a, 1, a); q.xis.localScale = new Vector3(x, 1, x);
    }
    void LimparAvisos() { foreach (var a in avisos) if (a != null) Destroy(a.gameObject); avisos.Clear(); SumirBotoes(); }

    // ---------- particulas ----------
    void Solta(Material m, Vector3 p, Vector3 v, float e, float vida_, float g, bool pena = false)
    {
        if (penas.Count > 170) return;
        var t = CB10Pecas.Nova("gota", transform, m);
        t.position = p;
        t.localScale = pena ? new Vector3(e, e * .18f, e * 3.2f) : new Vector3(e, e, e);
        if (pena) t.rotation = Quaternion.LookRotation(v);
        penas.Add(new Pena { go = t, v = v, vida = vida_, g = g });
    }
    void Penas(Vector3 p, int n, float f)
    {
        for (int i = 0; i < n && penas.Count < 170; i++)
        {
            var t = CB10Pecas.Nova("gota", transform, matPena);
            float e = UnityEngine.Random.Range(.05f, .10f);
            t.localScale = new Vector3(e, e * .16f, e * 2.8f); t.position = p + UnityEngine.Random.insideUnitSphere * .5f; t.rotation = UnityEngine.Random.rotation;
            penas.Add(new Pena { go = t, v = UnityEngine.Random.insideUnitSphere * f + Vector3.up * f * .7f, vida = UnityEngine.Random.Range(1.2f, 2.2f), g = 2.2f, gira = new Vector3(UnityEngine.Random.Range(-200, 200), UnityEngine.Random.Range(-200, 200), 0) });
        }
    }
    void Respingo(Vector3 p, int n) { for (int i = 0; i < n; i++) { float a = 6.283f * i / n; Solta(matClara, p + Vector3.up * .1f, new Vector3(Mathf.Cos(a) * 3.4f, UnityEngine.Random.Range(.8f, 2f), Mathf.Sin(a) * 3.4f), .05f, .5f, 7); } }

    // ---------- pose ----------
    void Pose(float costas, float cabX, float cabZ, float bico, float asa, float dobra, float inclina, float rola, float altura, float perna)
    { qCostas = costas; qCabX = cabX; qCabZ = cabZ; qBico = bico; qAsa = asa; qDobra = dobra; qInclina = inclina; qRola = rola; qAltura = altura; qPerna = perna; }
    // passa da animacao do jogo para a nossa e volta, sem salto
    void Voo(bool sim)
    {
        if (sim) { if (!proprio) Fotografar(); proprio = true; Pose(0, 8, 0, 0, 0, 0, -14, 0, qAltura, 0); }
        else { Fotografar(); proprio = false; Pose(0, 0, 0, 0, 0, 0, 0, 0, 0, 0); bateAmp = 0; }
    }
    void Fotografar() { for (int i = 0; i < todos.Count; i++) { sp[i] = todos[i].localPosition; sr[i] = todos[i].localRotation; } mistura = 0; }
    void Gira(string n, Vector3 eixo, float graus)
    {
        Transform t;
        if (graus == 0 || !osso.TryGetValue(n, out t)) return;
        Quaternion b = osso["Joints1"].rotation, r = b * Quaternion.AngleAxis(graus, eixo) * Quaternion.Inverse(b);
        t.rotation = r * t.rotation;
        if (n.StartsWith("Back"))
        {
            // no esqueleto do jogo a cabeca nao e filha da coluna
            var h = osso["HeadGroup"];
            h.position = t.position + r * (h.position - t.position); h.rotation = r * h.rotation;
        }
    }
    static float Vai(float a, float b, float k) { return a + (b - a) * k; }
    readonly CB10Mola[] mola = new CB10Mola[8];
    float Mola(int i, float alvo, float freq, float amort, float dt)
    {
        for (int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120)), k = 0; k < n; k++) mola[i].Passo(alvo, freq, amort, dt / n);
        return mola[i].v;
    }
    CB10Mola amassa; float golpeAntes;
    // enquanto a animacao do jogo toca, somamos respiracao, olhar e o recuo do bote por cima dela
    static readonly string[] SOLTOS = { "Back_01_JOINT", "Back_02_JOINT", "Back_03_JOINT", "HeadGroup", "Neck_03_JOINT", "Head_JOINT", "Beak_JOINT", "Tail_JOINT" };
    readonly Quaternion[] baseR = new Quaternion[8], saiR = new Quaternion[8];
    Vector3 baseP, saiP; bool temSaida;
    void Limpar()
    {
        for (int i = 0; i < 8; i++)
        {
            Transform t;
            if (!osso.TryGetValue(SOLTOS[i], out t)) continue;
            if (temSaida && t.localRotation == saiR[i]) t.localRotation = baseR[i]; else baseR[i] = t.localRotation;
            if (i == 3) { if (temSaida && t.localPosition == saiP) t.localPosition = baseP; else baseP = t.localPosition; }
        }
    }
    void Guardar()
    {
        for (int i = 0; i < 8; i++) { Transform t; if (!osso.TryGetValue(SOLTOS[i], out t)) continue; saiR[i] = t.localRotation; if (i == 3) saiP = t.localPosition; }
        temSaida = true;
    }
    float olha, anda;       // para onde a cabeca vira e quanto ele esta andando
    Vector3 vAnda; float vGiro;
    static float Angulo(float a) { a = Mathf.Repeat(a + 180, 360) - 180; return a; }
    // anda e vira com peso, sem sair e parar de repente
    void Andar(Vector3 quer, Vector3 frente, float dt)
    {
        vAnda = Vector3.Lerp(vAnda, quer, 1 - Mathf.Exp(-dt * 7));
        corpo.position = NaMesa(corpo.position + vAnda * dt);
        if (frente.sqrMagnitude > .01f)
        {
            Vector3 fc = corpo.forward;
            float yaw = Mathf.Atan2(fc.x, fc.z) * 57.29578f, dif = Angulo(Mathf.Atan2(frente.x, frente.z) * 57.29578f - yaw);
            const float w = 8.5f;
            vGiro = Mathf.Clamp(vGiro + (dif * w * w - 2 * .85f * w * vGiro) * dt, -330, 330);
            corpo.rotation = Quaternion.Euler(0, yaw + vGiro * dt, 0);
            olha = Mathf.Clamp(dif, -40, 40);
        }
        qRola = Mathf.Clamp(-vGiro * .035f, -9, 9);
    }
    void Parado(float dt) { Andar(Vector3.zero, Vector3.zero, dt); vGiro *= Mathf.Exp(-dt * 10); }

    // ---------- peso: velocidade de verdade, embalo do corpo e olhar ----------
    Vector3 vR, vVoo, antesP; bool temAntes, guiado; float voando, pAmp, pVel, tFoco, giroR, antesG; TastyPlayerDataModule foco;
    CB10Mola mF, mL, mPe, mPeL, mRabo, mOlhoY, mOlhoX, mBalanco;
    // segue um ponto acelerando e freando, sem arrancar
    void Ir(Vector3 para, float freq, float dt)
    {
        guiado = true; float w = freq * 6.2832f; if (vVoo.magnitude > 7) vVoo = vVoo.normalized * 7;
        Vector3 x = corpo.position;
        for (int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120)), i = 0; i < n; i++) { vVoo += ((para - x) * (w * w) - vVoo * (2 * .82f * w)) * (dt / n); x += vVoo * (dt / n); }
        corpo.position = x;
    }
    static float Passa(ref CB10Mola m, float alvo, float freq, float amort, float dt)
    {
        for (int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120)), i = 0; i < n; i++) m.Passo(alvo, freq, amort, dt / n);
        return m.v;
    }
    void Peso(float dt)
    {
        if (dt <= 0) return;
        Vector3 q = corpo.position, vi = temAntes ? (q - antesP) / dt : Vector3.zero; antesP = q;
        float g = Mathf.Atan2(corpo.forward.x, corpo.forward.z) * 57.29578f, vg = temAntes ? Angulo(g - antesG) / dt : 0; antesG = g; temAntes = true;
        if (vi.magnitude > 40) vi = Vector3.zero;      // mudou de lugar fora da tela
        if (Mathf.Abs(vg) > 900) vg = 0;
        if (!guiado) vVoo = vi; guiado = false;
        vR = Vector3.Lerp(vR, vi, 1 - Mathf.Exp(-dt * 9)); giroR = Vai(giroR, vg, 1 - Mathf.Exp(-dt * 8));
        voando = Vai(voando, proprio && !tonto ? Mathf.Clamp01(pAltura * 1.8f) : 0, 1 - Mathf.Exp(-dt * 7));
        Vector3 l = Quaternion.Inverse(corpo.rotation) * vR;
        Passa(ref mF, Mathf.Clamp(l.z * 1.8f, -12, 12) * voando, 1.5f, .45f, dt);
        Passa(ref mL, Mathf.Clamp(-l.x * 8 - giroR * .05f, -20, 20) * voando, 1.4f, .45f, dt);
        Passa(ref mPe, (Mathf.Clamp(l.z * 2.5f, -16, 26) + 7) * voando, 1.7f, .22f, dt);
        Passa(ref mPeL, Mathf.Clamp(-l.x * 9, -20, 20) * voando, 1.7f, .22f, dt);
        Passa(ref mRabo, Mathf.Clamp(-giroR * .10f - l.x * 5 * voando, -24, 24), 2.1f, .28f, dt);
        // os olhos pulam de um doce para outro, como pombo faz
        tFoco -= dt;
        if (tFoco < 0) { tFoco = UnityEngine.Random.Range(.45f, 1.3f); foco = Vitima(); }
        float ox = 0, oy = 0;
        if (rodando && !parado && !tonto && foco != null)
        {
            Vector3 f = Quaternion.Inverse(corpo.rotation) * (foco.transform.position - corpo.position); float a = Mathf.Atan2(f.x, f.z) * 57.29578f;
            float peso = rapidez > 8 ? 0 : 1; if (Mathf.Abs(a) < 115) { oy = Mathf.Clamp(a, -46, 46) * peso; ox = Mathf.Clamp(6 - f.magnitude * 2.2f, -8, 6) * peso; }
        }
        if (!proprio) oy = oy * (1 - .65f * anda) + olha * (rapidez > 8 ? 1 : .65f * anda);
        Passa(ref mOlhoY, tonto ? 0 : oy, 2.5f, .72f, dt); Passa(ref mOlhoX, tonto ? 0 : ox, 2.5f, .72f, dt);
        pAmp = Vai(pAmp, bateAmp, 1 - Mathf.Exp(-dt * 8)); pVel = Vai(pVel, bateVel, 1 - Mathf.Exp(-dt * 7));
    }

    void LateUpdate()
    {
        if (modelo == null || !modelo.gameObject.activeSelf) return;
        float dt = Time.deltaTime, k = 1 - Mathf.Exp(-dt * rapidez);
        float w = Mathf.Clamp(rapidez * .24f, .8f, 6.5f);
        pCostas = Mola(0, qCostas, w, .52f, dt); pCabX = Mola(1, qCabX, w * .9f, .42f, dt); pCabZ = Mola(2, qCabZ, w, .6f, dt); pBico = Mola(3, qBico, w * 1.3f, .6f, dt); pAsa = Mola(4, qAsa, w, .7f, dt); pDobra = Mola(5, qDobra, w, .8f, dt);
        pInclina = Mola(6, qInclina, w, .62f, dt); pRola = Mola(7, qRola, w, .6f, dt); pAltura = Vai(pAltura, qAltura, k); pPerna = Vai(pPerna, qPerna, k);
        Peso(dt);
        // cada batida sai um pouco diferente da outra
        bate += pVel * dt * (1 + .07f * Mathf.Sin(relogio * 1.7f)); float amp = pAmp * (1 + .10f * Mathf.Sin(relogio * 1.1f + 1));
        if (proprio)
        {
            if (anim.enabled) anim.enabled = false;
            for (int i = 0; i < todos.Count; i++) { todos[i].localPosition = lp[i]; todos[i].localRotation = lr[i]; }
            // a batida desce rapido e sobe devagar; cotovelo e ponta chegam depois
            float s = Mathf.Sin(bate + .45f * Mathf.Sin(bate)), s2 = Mathf.Sin(bate - .75f + .45f * Mathf.Sin(bate - .75f)), s3 = Mathf.Sin(bate - 1.45f + .45f * Mathf.Sin(bate - 1.45f));
            float a = pAsa + amp * s, a2 = pAsa + amp * s2, a3 = pAsa + amp * 1.15f * s3, co = Mathf.Cos(bate + .45f * Mathf.Sin(bate)), d = pDobra + amp * .26f * Mathf.Max(0, co) - amp * .10f;
            // a asa vai para a frente quando desce e para tras quando sobe, e a ponta torce
            float varre = -amp * .30f * Mathf.Sin(bate - .5f), torce = -amp * .26f * co;
            Gira("Back_01_JOINT", X, pCostas); Gira("Back_02_JOINT", X, pCostas * .9f); Gira("Back_03_JOINT", X, pCostas * .7f - amp * .05f * s2);
            // a cabeca fica parada no ar enquanto o corpo balanca embaixo dela
            Gira("HeadGroup", X, pCabX * .5f + mOlhoX.v * .5f); Gira("HeadGroup", Y, mOlhoY.v * .55f); Gira("HeadGroup", Z, pCabZ - (mL.v + pRola * voando) * .7f); Gira("Neck_03_JOINT", X, pCabX * .4f); Gira("Neck_03_JOINT", Y, mOlhoY.v * .15f);
            Gira("Head_JOINT", X, pCabX * .5f - pInclina * .7f - mF.v * .8f + mOlhoX.v * .5f); Gira("Head_JOINT", Y, mOlhoY.v * .30f); Gira("Beak_JOINT", X, pBico);
            Gira("L_Wing_01_JOINT", Y, varre); Gira("R_Wing_01_JOINT", Y, -varre);
            Gira("L_Wing_01_JOINT", Z, -a); Gira("R_Wing_01_JOINT", Z, a);
            Gira("L_Wing_02_JOINT", X, torce); Gira("R_Wing_02_JOINT", X, torce);
            Gira("L_Wing_02_JOINT", Z, -a2 * .5f + d); Gira("R_Wing_02_JOINT", Z, a2 * .5f - d);
            Gira("L_Wing_03_JOINT", Z, -a3 * .45f + d); Gira("R_Wing_03_JOINT", Z, a3 * .45f - d);
            Gira("Tail_JOINT", X, -amp * .22f * s2 - pInclina * .25f - mF.v * .5f); Gira("Tail_JOINT", Y, mRabo.v);
            float solta = voando * 9 * Mathf.Sin(relogio * 5f), pe = pPerna + mPe.v;
            Gira("L_Hip_JOINT", X, pe + solta * .5f); Gira("R_Hip_JOINT", X, pe - solta * .5f); Gira("L_Hip_JOINT", Z, mPeL.v); Gira("R_Hip_JOINT", Z, mPeL.v);
            Gira("L_Knee_JOINT", X, pe * .5f + solta); Gira("R_Knee_JOINT", X, pe * .5f - solta);
        }
        else
        {
            if (!anim.enabled) { anim.enabled = true; temSaida = false; }
            // passo casado com a velocidade de verdade
            float v = vAnda.magnitude;
            anda = Vai(anda, Mathf.Clamp01(v / .7f), 1 - Mathf.Exp(-dt * 9));
            anim.SetFloat("MoveVelocity", anda);
            Limpar();
            float ar = Mathf.Sin(relogio * 2.3f), sac = Mathf.Sin(relogio * .9f) * Mathf.Sin(relogio * 2.1f);
            Gira("Back_01_JOINT", X, pCostas + 1.6f * ar); Gira("Back_02_JOINT", X, pCostas * .9f); Gira("Back_03_JOINT", X, pCostas * .7f - 1.2f * ar);
            olhaS = mOlhoY.v + 5 * sac * (1 - anda);
            // gingado: o corpo pende para o pe que esta no chao
            Transform je, jd;
            if (osso.TryGetValue("L_Knee_JOINT", out je) && osso.TryGetValue("R_Knee_JOINT", out jd)) Passa(ref mBalanco, Mathf.Clamp((je.position.y - jd.position.y) * -70, -7, 7) * anda, 2.6f, .6f, dt);
            Gira("HeadGroup", X, pCabX * .5f + mOlhoX.v * .5f); Gira("HeadGroup", Y, olhaS * .6f); Gira("HeadGroup", Z, -(pRola + mBalanco.v) * .7f); Gira("Head_JOINT", X, pCabX * .5f + mOlhoX.v * .5f); Gira("Head_JOINT", Y, olhaS * .4f); Gira("Beak_JOINT", X, pBico);
            Gira("Tail_JOINT", X, 4 * Mathf.Sin(relogio * 3.1f) + 5 * anda * Mathf.Sin(relogio * 9)); Gira("Tail_JOINT", Y, mRabo.v - mBalanco.v * 1.4f);
        }
        bool aberta = proprio;
        if (asasAbertas != null && proprio) { if (asasAbertas.activeSelf != aberta) asasAbertas.SetActive(aberta); if (asasFechadas != null && asasFechadas.activeSelf == aberta) asasFechadas.SetActive(!aberta); }
        else if (asasAbertas != null && mistura > .5f && Assentado()) { if (asasAbertas.activeSelf) asasAbertas.SetActive(false); if (asasFechadas != null && !asasFechadas.activeSelf) asasFechadas.SetActive(true); }
        if (mistura < 1)
        {
            mistura = Mathf.Min(1, mistura + dt / .36f);
            float m = mistura * mistura * (3 - 2 * mistura);
            for (int i = 0; i < todos.Count; i++) { todos[i].localPosition = Vector3.Lerp(sp[i], todos[i].localPosition, m); todos[i].localRotation = Quaternion.Slerp(sr[i], todos[i].localRotation, m); }
        }
        if (!proprio) Guardar(); else temSaida = false;
        // corpo: altura, inclinacao, tranco de quando apanha, tremedeira da pimenta
        golpe = Mathf.Max(0, golpe - dt * 6); Piscar(dt);
        fervor = Mathf.Max(0, fervor - dt * .30f);
        if (golpe > golpeAntes + .01f) amassa.d += 2.4f * golpe;
        golpeAntes = golpe;
        for (int i = 0; i < 4; i++) amassa.Passo(0, 3.1f, .20f, dt * .25f);
        float q = 1 + Mathf.Clamp(amassa.v, -.2f, .2f), t2 = fervor * .012f;
        modelo.localScale = new Vector3(ESC * q, ESC * (2 - q), ESC * q);
        modelo.localPosition = new Vector3(t2 * Mathf.Sin(relogio * 34), pAltura + (proprio ? -.0032f * amp * Mathf.Sin(bate - .6f) : 0), t2 * Mathf.Sin(relogio * 29));
        modelo.localRotation = Quaternion.Euler(pInclina + mF.v, 0, pRola + mL.v + (proprio ? 0 : mBalanco.v));

        Vector3 cab = osso["Head_JOINT"].position;
        for (int i = 0; i < estrelas.Count; i++)
        {
            float a = relogio * 3.2f + i * 6.2832f / estrelas.Count, e = tonto ? .55f : 0;
            var x = estrelas[i];
            x.localScale = Vector3.Lerp(x.localScale, e > 0 ? new Vector3(e, e, e) : Nada, 1 - Mathf.Exp(-dt * 10));
            x.position = cab + new Vector3(Mathf.Cos(a) * .95f * KE, .85f * KE + .12f * Mathf.Sin(a * 2), Mathf.Sin(a) * .95f * KE);
            x.rotation = Quaternion.Euler(70, relogio * 200, 0);
        }
    }
    bool Assentado() { var s = anim.GetCurrentAnimatorStateInfo(0); return s.IsName("Default") || s.IsName("Peck"); }

    // ---------- tela ----------
    void Dica(string n)
    {
        dicaAlvo = n == "" ? 0 : 1;
        if (n != "") pl.Trocar(dica, n, Color.white, 3204, true);
        tDica = 0;
    }
    float dicaAlvo, dicaE, tDica, restoTonto, juntoB;
    void Titulo(string n) { pl.Trocar(titulo, n, Color.white, 3206, true); tTitulo = 0; }
    void Tela(float dt)
    {
        float v = Mathf.Clamp01(vida / vidaMax);
        vista = v < vista ? Rumo(vista, v, dt * .35f) : v;
        Vector3 o = camPos + cam.forward * 6f, d = cam.right, c = cam.up;
        o = cam.position + cam.forward * 6f;
        bool ve = rodando; Vector3 b = o - c * 2.42f;
        // tudo numa peca so: calha escura, vida, postura, moldura com as janelas e o rosto do pombo
        Por(fundo, b, ve ? LW : 0, 232 * PX); Por(moldura, b, ve ? LW : 0, 232 * PX);
        Calha(perda, b, VX, VY, VW, VH, ve ? vista : 0); Calha(cheio, b, VX, VY, VW, VH, ve ? v : 0);
        // postura: enche com o que acerta nele; quando quebra, esvazia no tempo da tontura
        float pos = tonto ? restoTonto : fase2 ? juntoB : ardido / ardeCom;
        vistaP = Mathf.Lerp(vistaP, pos, 1 - Mathf.Exp(-dt * 12));
        tQuebra += dt;
        Calha(cheioP, b, QX, QY, QW, QH, ve && vistaP > .004f ? vistaP : 0);
        // quase quebrando pisca claro; tonto fica azul
        int cp = tonto ? 2 : (tQuebra < .7f || vistaP > .75f) && Mathf.Sin(relogio * 18) > .2f ? 1 : 0;
        if (cp != corP) { corP = cp; pl.Trocar(cheioP, cp == 2 ? "ph_tonto" : cp == 1 ? "" : "ph_post", cp == 1 ? new Color(1, .95f, .70f) : Color.white, 3202, true); }
        // o rosto treme quando ele apanha
        float dor = Mathf.Clamp01((vista - v) * 14), e = .60f * (1 + .10f * dor);
        Por(rosto, b + d * ((112 - 512) * PX) - c * ((118 - 116) * PX), ve ? e : 0, e);
        rosto.rotation = cam.rotation * Quaternion.Euler(0, 0, 9 * dor * Mathf.Sin(relogio * 38) + (tonto ? 8 * Mathf.Sin(relogio * 5) : 0));
        // o que fazer agora: pequeno, logo abaixo do relogio
        tDica += dt;
        dicaE = Rumo(dicaE, dicaAlvo, dt * 6);
        float pu = tonto ? 1 + .035f * Mathf.Sin(relogio * 12) : 1 + .12f * Mathf.Exp(-tDica * 5);
        Por(dica, o + c * 1.72f, 2.7f * dicaE * pu, .3375f * dicaE * pu);
        int cs = conta > 0 && !parado ? Mathf.CeilToInt(conta) : 0;
        if (cs != contaVista) { contaVista = cs; if (cs > 0) CB10Cartao.Escrever(contaM, cs.ToString()); }
        float ce = cs > 0 ? 1 + .35f * Mathf.Exp(-(cs - conta) * 7) : 0;
        Por(contaF, o + c * 1.36f, .50f * ce, .28f * ce); Por(contaT, o + c * 1.36f - cam.forward * .01f, .24f * ce, .24f * ce);
        tTitulo += dt;
        float z = tTitulo < .16f ? tTitulo / .16f * 1.12f : tTitulo < .26f ? 1.12f - (tTitulo - .16f) * 1.2f : tTitulo < 1.7f ? 1 : Mathf.Max(0, 1 - (tTitulo - 1.7f) * 6);
        Por(titulo, o + c * 1.15f, 2.6f * z, .65f * z);
    }
    void Calha(Transform t, Vector3 b, float x, float y, float w, float h, float v) { Por(t, b + cam.right * ((x + w * v * .5f - 512) * PX) - cam.up * ((y + h * .5f - 116) * PX), w * v * PX, h * PX); }
    void Por(Transform t, Vector3 p, float w, float h) { t.position = p; t.rotation = cam.rotation; t.localScale = w < .01f ? Nada : new Vector3(w, h, 1); }

    void Update()
    {
        float dt = Time.deltaTime;
        relogio += dt;
        tremor = Mathf.Max(0, tremor - dt * .3f);
        cam.position = camPos + UnityEngine.Random.insideUnitSphere * tremor;
        Tela(dt); if (!parado) Pocas(dt);
        for (int i = penas.Count - 1; i >= 0; i--)
        {
            var p = penas[i];
            p.t += dt; p.v.y -= p.g * dt;
            if (p.g < 3 && p.g > 0) p.v *= Mathf.Exp(-dt * 1.6f);
            p.go.position += p.v * dt;
            if (p.gira != Vector3.zero) p.go.rotation = p.go.rotation * Quaternion.Euler(p.gira * dt);
            if (p.esc.x > 0) p.go.localScale = p.esc * (Mathf.Clamp01((p.vida - p.t) / .3f) + .001f);
            if (p.t > p.vida) { Destroy(p.go.gameObject); penas.RemoveAt(i); }
        }
        if (!rodando || parado) return;
        folego -= dt;
        if (folego < 0 && !tonto && !fase2 && ardido < ardeCom) ardido = Mathf.Max(0, ardido - dt * .05f * ardeCom);     // recupera a postura se ninguem acerta
        try { Pimenteiras(); Afastar(); foreach (var p in modo.gente) if (p.IsBot && p.IsSpawned) Bot(p, dt); }
        catch (Exception e) { if (!avisou) { avisou = true; CB10.Aviso("Chefao: erro: " + e); } }
    }
    bool avisou;
    // ninguem atravessa o pombo
    void Afastar()
    {
        if (pAltura > .8f || !modelo.gameObject.activeSelf) return;
        foreach (var p in modo.gente)
        {
            if (!p.IsSpawned) continue;
            Vector3 v = p.PlayerDataModule.transform.position - corpo.position; v.y = 0;
            float r = 1.22f * KE, c = v.magnitude;
            if (c < r) p.PlayerDataModule.MovementController.AddAdditiveForce((c < .05f ? Vector3.back : v / c) * Mathf.Min(6, (r - c) * 14));
        }
    }

    // ---------- bots ----------
    readonly Transform[] alvo = new Transform[16];
    readonly float[] pensa = new float[16], soco = new float[16];
    void SoltarBot(int i)
    {
        if (alvo[i] == null) return;
        foreach (var p in modo.gente) if (p.PlayerIndex == i && p.IsSpawned) p.PlayerDataModule.MovementController.StopFollowTarget();
        Destroy(alvo[i].gameObject);
        alvo[i] = null;
    }
    // as pessoas escolhem o circulo; os bots completam o que falta em cada um
    Botao Destino(TastyPlayerInfo quem, out int lugar)
    {
        var usados = new int[botoes.Count];
        foreach (var p in modo.gente)
        {
            if (p.IsBot || !p.IsSpawned) continue;
            for (int k = 0; k < botoes.Count; k++) { Vector3 v = p.PlayerDataModule.transform.position - botoes[k].p; v.y = 0; if (v.magnitude < botoes[k].raio + .5f) usados[k]++; }
        }
        foreach (var p in modo.gente)
        {
            if (!p.IsBot || !p.IsSpawned) continue;
            int m = 0;
            for (int k = 1; k < botoes.Count; k++) if (botoes[k].precisa - usados[k] > botoes[m].precisa - usados[m]) m = k;
            lugar = usados[m]++;
            if (p == quem) return botoes[m];
        }
        lugar = 0;
        return botoes[0];
    }
    void Bot(TastyPlayerInfo p, float dt)
    {
        int i = p.PlayerIndex;
        if (i > 15) return;
        var d = p.PlayerDataModule;
        Vector3 v = d.transform.position;
        soco[i] -= dt; pensa[i] -= dt;
        if (d.IsStunned || presos.Contains(p)) return;
        if (alvo[i] == null)
        {
            alvo[i] = new GameObject("CB10_AlvoBot" + i).transform;
            alvo[i].position = v;
            d.MovementController.ForceFollowTarget(alvo[i], true);
            d.NavMeshRigidbody.ForceDisable = false;
        }
        Vector3 ate = v - corpo.position; ate.y = 0;
        if (tonto)
        {
            // roda de socos
            float a = i * 2.4f;
            alvo[i].position = NaMesa(corpo.position + (ate.sqrMagnitude < 9 ? ate.normalized * .9f : new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.2f));
            if (ate.magnitude < 2.1f && soco[i] <= 0 && d.AttackLauncher != null && d.AttackLauncher.CanAttack && !d.AttackLauncher.IsAttacking)
            {
                soco[i] = UnityEngine.Random.Range(.55f, .95f);
                d.MovementController.ForceOrientation(Quaternion.LookRotation(-ate));
                d.AttackLauncher.ExecuteAttack(0);
            }
            return;
        }
        // foge das areas marcadas
        foreach (var s in avisos)
        {
            if (s == null) continue;
            Vector3 q = v - s.position; q.y = 0;
            bool faixa = s.localScale.x > 6;
            if (faixa ? Mathf.Abs(q.z) < 1.2f : q.magnitude < s.localScale.x + .45f)
            {
                if (UnityEngine.Random.value < .75f || pensa[i] > .3f) { alvo[i].position = NaMesa(v + (faixa ? new Vector3(0, 0, q.z >= 0 ? 2 : -2) : (q.sqrMagnitude < .01f ? Vector3.right : q.normalized) * 2.2f)); pensa[i] = .35f; }
                return;
            }
        }
        if (pensa[i] > 0) return;
        pensa[i] = UnityEngine.Random.Range(.25f, .5f);
        if (botoes.Count > 0)
        {
            // cobre o botao que estiver faltando gente
            int lugar; Botao m = Destino(p, out lugar);
            float ang = lugar * 2.4f, rr = lugar == 0 && m.precisa < 3 ? 0 : m.raio * .55f;
            Vector3 onde = m.p + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * rr, q = v - onde; q.y = 0;
            alvo[i].position = q.magnitude > .30f ? onde : v;
            return;
        }
        if (!fase2 && ardido < ardeCom)
        {
            CB10Pimenta m = null; float md = 99;
            foreach (var x in pimentas) if (x != null && x.Livre) { float q = (x.transform.position - v).magnitude + ((x.GetInstanceID() ^ i) & 3) * .8f; if (q < md) { md = q; m = x; } }
            if (m != null && i % 3 != 2)
            {
                Vector3 q = m.transform.position; q.y = v.y;
                alvo[i].position = q;
                var ic = d.InteractionController;
                if ((q - v).magnitude < 1.0f && ic != null && ic.CanInteractWith(m.g)) m.g.ThrowToTarget(corpo.position + Vector3.up * 1.4f, 50f, ic);
                return;
            }
        }
        // circula a uma distancia segura
        float g = Mathf.Atan2(ate.z, ate.x) + UnityEngine.Random.Range(-.7f, .7f), raio = fase2 ? UnityEngine.Random.Range(1.5f, 3.5f) : 3.3f;
        alvo[i].position = NaMesa((fase2 ? new Vector3(0, 0, -.3f) : corpo.position) + new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)) * raio);
    }

    void OnDestroy() { if (atual == this) atual = null; }
}
