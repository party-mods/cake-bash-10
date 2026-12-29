using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

// Fuga do Comilao: a toalha leva todos ate a boca do chefe comilao. Quem chega perto e comido;
// a classificacao e a ordem de eliminacao.
public class FugaGameMode : GameMode, ITimeAliveGameMode
{
    static float RP { get { return .34f * Mathf.Lerp(1, CB10.tamanho, .8f); } }       // raio do doce
    float LIM { get { return gig.Z1 - .95f; } }   // daqui para tras, o chefe alcanca
    readonly List<TastyPlayerDataModule> vivos = new List<TastyPlayerDataModule>(), fila = new List<TastyPlayerDataModule>(), pegos = new List<TastyPlayerDataModule>();
    readonly float[] tempos = new float[16];
    readonly Transform[] alvo = new Transform[16];
    readonly float[] pensa = new float[16];
    int total;
    float t, prox = 1.2f, proxMao = 13f;
    CB10Chefe gig;
    bool erro;

    public FugaGameMode(GameModeInfo info) : base(info) { }

    public override void Init()
    {
        base.Init();
        try { gig = new GameObject("CB10_Comilao").AddComponent<CB10Chefe>(); gig.Montar(); }
        catch (Exception e) { CB10.Aviso("Fuga: falha ao montar o cenario: " + e); }
        m_CharacterSystem.SpawnAllReadyPlayers(GameModeInfo.PlayerPrefab);
        total = vivos.Count;
        CB10.Aviso("Fuga: " + total + " doces na mesa");
    }

    protected override void OnPlayerSpawned(TastyPlayerInfo p)
    {
        // duas fileiras, de frente para a camera
        int k = vivos.Count;
        float larg = gig == null ? 7 : gig.X1 - gig.X0, x = (gig == null ? 0 : gig.CX) + ((k % 5) - 2) * (larg - 1.4f) / 5f + (k >= 5 ? .35f : -.35f);
        var pos = new Vector3(x, gig != null ? gig.piso : 0, gig == null ? 0 : Mathf.Lerp(gig.Z0, gig.Z1, k >= 5 ? .46f : .28f));
        NavMeshHit h;
        if (NavMesh.SamplePosition(pos, out h, 1.5f, -1)) pos = h.position;
        p.PlayerDataModule.Teleport(pos, Quaternion.Euler(0, 180, 0));
        vivos.Add(p.PlayerDataModule);
        base.OnPlayerSpawned(p);
    }

    float Arrasto { get { return .35f + .018f * t + .00012f * t * t + (t > 70 ? .05f * (t - 70) : 0); } }

    public override void Update(float dt)
    {
        base.Update(dt);
        if (erro || gig == null) return;
        try { Passo(dt); }
        catch (Exception e) { erro = true; CB10.Aviso("Fuga: erro durante a partida: " + e); }
    }

    void Passo(float dt)
    {
        t += dt;
        if (dt <= 0) return;
        gig.vel = Mathf.Min(5.8f, 1.7f + .030f * t + .00040f * t * t);      // cada puxao mais rapido que o anterior
        float puxao = gig.Puxo;
        Obstaculos(dt);
        Mao(dt);
        float a = Arrasto, frente = -9, fx = gig.CX;
        for (int i = vivos.Count - 1; i >= 0; i--)
        {
            var d = vivos[i];
            if (d == null) { vivos.RemoveAt(i); continue; }
            if (fila.Contains(d)) continue;
            Vector3 v = d.transform.position;
            if (v.z > frente) { frente = v.z; fx = v.x; }
            if (v.z > LIM || v.y < gig.piso - 1.5f) { Pegar(d); continue; }
            d.MovementController.AddAdditiveForce(new Vector3(0, 0, a * puxao) + Empurrao(v, dt));
            if (d.PlayerInfo.IsBot) Bot(d, v, dt, a);
        }
        gig.perto = Mathf.Clamp01((frente - gig.CZ + .5f) / (LIM - gig.CZ + .5f));
        gig.olhar = fx;
        Classificar();
    }

    // o que sai da frente dos obstaculos
    Vector3 Empurrao(Vector3 v, float dt)
    {
        Vector3 r = Vector3.zero;
        foreach (var o in gig.obs)
        {
            if (!o.solido) continue;
            float dx = v.x - o.pos.x, dz = v.z - o.pos.z, px = o.hx + RP - Mathf.Abs(dx), pz = o.hz + RP - Mathf.Abs(dz);
            if (px <= 0 || pz <= 0) continue;
            float f = Mathf.Min(9f, .5f / dt);
            if (pz <= px + .15f) r.z += (dz >= 0 ? 1 : -1) * Mathf.Min(6f, pz * f + (dz >= 0 ? o.vz * gig.Puxo : 0));
            else r.x += (dx >= 0 ? 1 : -1) * Mathf.Min(6f, px * f);
        }
        return r;
    }

    void Obstaculos(float dt)
    {
        prox -= dt;
        if (prox > 0) return;
        float k = Mathf.Clamp01(t / 70f), s = UnityEngine.Random.value;
        prox = Mathf.Lerp(2.7f, 1.15f, k);
        float x0 = gig.X0, x1 = gig.X1;
        if (t < 7 || s < .28f)
        {
            // pecas soltas, uma por faixa
            int n = 1 + (int)(k * 2.4f) + (UnityEngine.Random.value < .5f ? 1 : 0), f0 = UnityEngine.Random.Range(0, 5);
            for (int i = 0; i < n; i++) gig.Novo(SOLTAS[UnityEngine.Random.Range(0, SOLTAS.Length)], x0 + .9f + ((f0 + i * 2) % 5) * (x1 - x0 - 1.8f) / 4f, gig.vel);
        }
        else if (s < .52f)
        {
            int n = k > .5f ? 2 : 1;
            for (int i = 0; i < n; i++) gig.Novo(ROLAM[UnityEngine.Random.Range(0, ROLAM.Length)], UnityEngine.Random.Range(x0 + .8f, x1 - .8f), gig.vel * 1.15f);
        }
        else if (s < .76f)
        {
            // parede de bolo com passagem
            int nf = Mathf.Max(3, (int)((x1 - x0) / 2.02f)), livre = UnityEngine.Random.Range(0, nf), livre2 = t < 35 ? (livre + UnityEngine.Random.Range(1, nf)) % nf : livre;
            float w = (x1 - x0) / nf;
            for (int i = 0; i < nf; i++) if (i != livre && i != livre2) gig.Novo("fatia", x0 + w * (i + .5f), gig.vel);
            prox += .5f;
        }
        else
        {
            // pirulito atravessado na mesa
            gig.Novo("pirulito", UnityEngine.Random.value < .4f ? x0 + 1.8f : UnityEngine.Random.value < .66f ? x1 - 1.8f : gig.CX, gig.vel * 1.2f);
        }
    }
    // so comida, e tudo do proprio jogo
    static readonly string[] SOLTAS = { "morango", "scone", "biscoito", "coracao", "urso" }, ROLAM = { "trufa", "amora", "roda", "anel" };

    // de tempos em tempos o garfo desce para espetar alguem; a sombra vermelha avisa antes
    void Mao(float dt)
    {
        proxMao -= dt;
        if (proxMao <= 0 && gig.maoLivre && vivos.Count > 1)
        {
            proxMao = Mathf.Lerp(8f, 4f, Mathf.Clamp01(t / 80f));
            var d = vivos[UnityEngine.Random.Range(0, vivos.Count)];
            if (!fila.Contains(d)) gig.Atacar(d.transform);
        }
        if (!gig.bateu) return;
        gig.bateu = false;
        for (int i = vivos.Count - 1; i >= 0; i--)
        {
            if (fila.Contains(vivos[i])) continue;
            Vector3 q = vivos[i].transform.position - gig.golpe;
            if (Mathf.Abs(q.x) < .66f && Mathf.Abs(q.z) < .74f) { Pegar(vivos[i], !gig.Espetou); }
        }
        if (vivos.Count > 0) Som(vivos[0], 1);
    }

    static void Som(TastyPlayerDataModule d, int qual)
    {
        try
        {
            var h = d.Hittable;
            var e = h == null ? null : qual == 0 ? h.m_OnStunSoundEvent : h.m_OnLargeHitSoundEvent;
            if (e != null) e.Post(d.gameObject);
        }
        catch (Exception) { }
    }

    void Pegar(TastyPlayerDataModule d, bool noGarfo = false)
    {
        fila.Add(d);
        pegos.Add(d);
        SoltarBot(d.PlayerInfo);
        Som(d, 0);
        d.SetNavigationActive(false);
        if (d.MovementController != null)
        {
            d.MovementController.DisableAgent();
            d.MovementController.DisableOrientation();
            d.MovementController.ReplicatePosition = false;
        }
        if (d.NavMeshRigidbody != null) d.NavMeshRigidbody.ForceDisable = true;
        if (d.Hittable != null) d.Hittable.AddInvincibility();
        d.transform.SetParent(m_CharacterSystem.CharactersParentObject.transform);
        CB10Times.Desmarca(d);
        if (d.FloorRing != null) d.FloorRing.gameObject.SetActive(false);
        gig.Comer(d.transform, d.PlayerInfo.PlayerColor, true, noGarfo);
    }

    // um por quadro, para nunca empatar
    void Classificar()
    {
        if (fila.Count == 0 || vivos.Count <= 1 && total > 1) return;
        int m = 0;
        for (int i = 1; i < fila.Count; i++) if (fila[i].transform.position.z > fila[m].transform.position.z) m = i;
        var d = fila[m];
        fila.RemoveAt(m);
        vivos.Remove(d);
        Marcar(d, total - vivos.Count);
        if (vivos.Count != 1) return;
        var g = vivos[0];
        Marcar(g, total);
        if (!pegos.Contains(g) && g.PlayerInfo.IsSpawned) { SoltarBot(g.PlayerInfo); g.CakeModel.m_Animator.SetTrigger("OnVictory"); }
        gig.fim = true;
        CB10.Aviso("Fuga: fim aos " + (int)t + "s");
    }
    void Marcar(TastyPlayerDataModule d, int pontos)
    {
        d.PlayerInfo.SetScore(pontos);
        if (d.PlayerInfo.PlayerIndex < 16) tempos[d.PlayerInfo.PlayerIndex] = t;
    }

    public override bool MustEnd() { return erro || vivos.Count <= (total > 1 ? 1 : 0); }
    public float GetTimeAliveForPlayer(int i) { return i >= 0 && i < tempos.Length ? tempos[i] : -1f; }

    // ---------- bots ----------
    void Bot(TastyPlayerDataModule d, Vector3 v, float dt, float a)
    {
        int i = d.PlayerInfo.PlayerIndex;
        if (i > 15) return;
        pensa[i] -= dt;
        if (pensa[i] > 0) return;
        pensa[i] = UnityEngine.Random.Range(.2f, .45f);
        if (alvo[i] == null)
        {
            alvo[i] = new GameObject("CB10_AlvoBot" + i).transform;
            alvo[i].position = v;
            d.MovementController.ForceFollowTarget(alvo[i], true);
            d.NavMeshRigidbody.ForceDisable = false;
        }
        float melhor = 1e9f, bx = v.x, zz = gig.Z0 + 1.15f + (i % 4) * .45f;
        for (int c = 0; c < 11; c++)
        {
            float x = Mathf.Lerp(gig.X0 + .5f, gig.X1 - .5f, c / 10f), n = Mathf.Abs(x - v.x) * .4f + UnityEngine.Random.value * .9f;
            foreach (var o in gig.obs)
            {
                if (o.pos.z > v.z + .3f || Mathf.Abs(x - o.pos.x) > o.hx + .5f) continue;
                n += 4f / (.4f + (v.z - o.pos.z) / Mathf.Max(.5f, o.vz - a));
            }
            if (gig.mirando && Mathf.Abs(x - gig.golpe.x) < 1.1f && Mathf.Abs(v.z - gig.golpe.z) < 1.5f) n += 3f;
            foreach (var o in vivos) if (o != d && o != null) { Vector3 q = o.transform.position; if (Mathf.Abs(q.x - x) < .6f && Mathf.Abs(q.z - zz) < .7f) n += .35f; }
            if (n < melhor) { melhor = n; bx = x; }
        }
        alvo[i].position = new Vector3(bx, v.y, zz);
    }
    void SoltarBot(TastyPlayerInfo p)
    {
        int i = p.PlayerIndex;
        if (i > 15 || alvo[i] == null) return;
        if (p.IsSpawned) p.PlayerDataModule.MovementController.StopFollowTarget();
        UnityEngine.Object.Destroy(alvo[i].gameObject);
        alvo[i] = null;
    }

    protected override void OnMatchStateChange(TastyMatchSystem.MatchState s)
    {
        if (s == TastyMatchSystem.MatchState.Ending)
            try { foreach (var d in vivos) if (d != null) SoltarBot(d.PlayerInfo); } catch (Exception e) { CB10.Aviso("Fuga: erro no fim: " + e); }
        base.OnMatchStateChange(s);
    }

    public override void Destroy()
    {
        try
        {
            for (int i = 0; i < alvo.Length; i++) if (alvo[i] != null) UnityEngine.Object.Destroy(alvo[i].gameObject);
            foreach (var d in pegos) if (d != null) d.transform.localScale = Vector3.one;
            if (gig != null) UnityEngine.Object.Destroy(gig.gameObject);
        }
        catch (Exception e) { CB10.Aviso("Fuga: erro ao encerrar: " + e); }
        base.Destroy();
    }
}

// cenario: o chefe, a toalha, os obstaculos e a camera
public class CB10Chefe : MonoBehaviour
{
    public float X0 = -4.15f, X1 = 3.72f, Z0 = -3.45f, Z1 = 3.45f;
    public float CX { get { return (X0 + X1) * .5f; } }
    public float CZ { get { return (Z0 + Z1) * .5f; } }
    public class Obst { public Transform go, giro, sombra; public string tipo; public Vector3 pos; public float hx, hz, raio, vz, vx, cai, ang; public bool solido; }
    class Voo { public Transform go; public Vector3 de, esc; public float t; public bool jogador, garfo; public Color cor; }
    class Migalha { public Transform go; public Vector3 v; public float t; }

    public float vel, perto, olhar, piso;
    public bool maoLivre { get { return b.livre; } }
    public bool mirando { get { return b.mirando; } }
    public Vector3 golpe { get { return b.golpe; } }
    public float Puxo { get { return b.puxo; } }
    public bool Espetou { get { return b.pegou; } }
    public bool bateu, fim;
    public readonly List<Obst> obs = new List<Obst>();
    readonly List<Voo> voos = new List<Voo>();
    readonly List<Migalha> migs = new List<Migalha>();
    CB10Boneco b;
    CB10Pano pano;
    Transform cam, sombra, aro, xis, fundo; Mesh aroM, xisM, fundoM;
    Vector3 camPos;
    float anda, treme, relogio, masca;

    void Medir()
    {
        RaycastHit rh;
        piso = -99;
        for (int i = 0; i < 9; i++)
            if (Physics.Raycast(new Vector3(-3 + i % 3 * 3, 2f, -2.5f + i / 3 * 2.5f), Vector3.down, out rh, 4f, -5, QueryTriggerInteraction.Ignore) && rh.point.y > piso && rh.point.y < .5f) piso = rh.point.y;
        if (piso < -9) piso = 0;
    }

    public void Montar()
    {
        try { Medir(); } catch (Exception e) { CB10.Aviso("Fuga: medida falhou: " + e); }
        CB10.Aviso("Fuga: pista x " + X0 + " a " + X1 + ", z " + Z0 + " a " + Z1 + ", altura " + piso);
        olhar = CX;
        var cs = new GameObject("CB10_Camera");
        cs.transform.SetParent(transform, false);
        cam = new GameObject("CB10_CameraPonto").transform;
        cam.SetParent(cs.transform, false);
        camPos = new Vector3(CX, piso + 5.2f, -7.5f);
        cam.position = camPos;
        cam.rotation = Quaternion.LookRotation(new Vector3(CX, piso + 1.05f, .55f) - camPos);
        var sc = cs.AddComponent<SceneCameraSettings>();
        sc.m_CameraSpawnPoint = cam;
        sc.m_CameraFieldOfView = 50;
        sc.m_UseAveragePlayersLocation = false;
        sc.m_DisableSmoothing = true;
        sc.m_ReferenceDistance = 8;
        sc.m_Priority = -9999;

        gameObject.AddComponent<CB10Musica>();
        CB10Pecas.Carregar(); CB10Pecas.Mais("urso.dat");
        pano = new CB10Pano(X0, X1, Z0, Z1);
        var go = new GameObject("CB10_Toalha");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(0, piso + .015f, 0);
        go.AddComponent<MeshFilter>().sharedMesh = pano.m;
        var pr = go.AddComponent<MeshRenderer>();
        pr.sharedMaterial = CB10Pecas.Doce("pano", Color.white, 1);
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        b = new CB10Boneco { piso = piso, cx = CX, zMesa = Z1, parede = -4.40f };      // a vitrine da padaria fica inteira, como no original; o chefe desvia do vidro
        b.Montar(n => CB10Pecas.Nova(n, transform), CB10Pecas.pecas["chef_mao"].mesh);
        sombra = new GameObject("CB10_marca").transform; sombra.SetParent(transform, false);
        fundo = CB10Pecas.Sombra(sombra, new Color(.42f, 0, .10f, .50f));
        aro = CB10Pecas.Marca(sombra, 1, out aroM); xis = CB10Pecas.Marca(sombra, 0, out xisM);
        // a marca e uma malha fina que acompanha cada dobra da toalha
        fundoM = Grade(fundo, new Color(.42f, 0, .10f, .50f)); aroM = Grade(aro, Color.white); xisM = Grade(xis, Color.white);
        sombra.gameObject.SetActive(false);
        Mover(0);
    }

    const int GR = 14;
    static readonly Vector3[] gv = new Vector3[(GR + 1) * (GR + 1)]; static readonly Vector2[] gu = new Vector2[(GR + 1) * (GR + 1)];
    static Mesh Grade(Transform t, Color c)
    {
        var m = new Mesh(); m.MarkDynamic(); var q = new int[GR * GR * 6]; var cor = new Color[gv.Length]; int k = 0;
        for (int b = 0; b < GR; b++) for (int a = 0; a < GR; a++) { int i = b * (GR + 1) + a; q[k++] = i; q[k++] = i + GR + 1; q[k++] = i + 1; q[k++] = i + 1; q[k++] = i + GR + 1; q[k++] = i + GR + 2; }
        for (int i = 0; i < cor.Length; i++) cor[i] = c;
        m.vertices = gv; m.uv = gu; m.colors = cor; m.triangles = q; m.bounds = new Bounds(Vector3.zero, new Vector3(4, 4, 4));
        t.GetComponent<MeshFilter>().sharedMesh = m; return m;
    }
    // linha -1: figura inteira; 0 e 1: um dos quadros tremidos do X ou do aro
    void Deitar(Transform t, Mesh m, float r, float alto, int quadro, int linha)
    {
        t.localPosition = Vector3.zero; t.localScale = Vector3.one; Vector3 c = sombra.position;
        for (int b = 0, k = 0; b <= GR; b++) for (int a = 0; a <= GR; a++, k++)
            {
                float u = a / (float)GR, w = b / (float)GR, x = (u * 2 - 1) * r, z = (w * 2 - 1) * r;
                gv[k] = new Vector3(x, pano.Alto(c.x + x, c.z + z, r / GR) + alto, z);
                gu[k] = linha < 0 ? new Vector2(u, w) : new Vector2((quadro % 4 + u) * .25f, (linha + w) * .5f);
            }
        m.vertices = gv; m.uv = gu;
    }

    static bool Rola(string t) { return t == "trufa" || t == "amora" || t == "roda" || t == "anel"; }
    public void Novo(string tipo, float x, float v)
    {
        var b = CB10Pecas.pecas[tipo].mesh.bounds;
        if (tipo == "pirulito") b = new Bounds(new Vector3(0, .2f, 0), new Vector3(3.4f, .4f, 1.3f));
        var o = new Obst { tipo = tipo, hx = b.extents.x * .95f, hz = b.extents.z * .92f, raio = b.extents.y, vz = v, cai = 1, pos = new Vector3(x, piso, Z0 + .55f) };
        o.go = new GameObject("CB10_Obstaculo").transform;
        o.go.SetParent(transform, false);
        o.giro = CB10Pecas.Nova(tipo, o.go);
        if (tipo == "pirulito") CB10Pecas.Nova("cabo", o.go);
        if (tipo != "fatia" && tipo != "pirulito" && !Rola(tipo)) o.giro.localRotation = Quaternion.Euler(0, UnityEngine.Random.Range(-18, 18), 0);
        if (tipo == "trufa" || tipo == "amora") o.vx = UnityEngine.Random.value < .5f ? .9f : -.9f;
        o.sombra = CB10Pecas.Sombra(transform, new Color(.12f, .05f, .10f, .5f));
        o.sombra.position = new Vector3(x, piso + .05f, o.pos.z);
        o.sombra.localScale = new Vector3(o.hx * 1.1f, 1, o.hz * 1.15f);
        obs.Add(o);
        Por(o);
    }
    void Por(Obst o)
    {
        bool r = Rola(o.tipo);
        o.go.position = o.pos + Vector3.up * ((r ? o.raio : 0) + .01f + (o.cai > 0 ? 3.6f * o.cai * o.cai : 0));
        if (r) o.giro.localRotation = Quaternion.Euler(o.ang, 0, 0);
    }

    public void Comer(Transform go, Color cor, bool jogador, bool garfo = false)
    {
        voos.Add(new Voo { go = go, de = go.position, esc = go.localScale, jogador = jogador, cor = cor, garfo = garfo });
        if (garfo) b.pegou = true;
    }
    public void Atacar(Transform quem) { b.Atacar(quem); }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0 || b == null) return;
        try { Mover(dt); } catch (Exception e) { enabled = false; CB10.Aviso("Fuga: erro na animacao: " + e); }
    }
    static float Suave(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

    void Mover(float dt)
    {
        relogio += dt;
        if (fim) vel = Mathf.Max(0, vel - dt * 3f);
        float passo = vel * b.puxo;
        anda += passo * dt;
        for (int i = obs.Count - 1; i >= 0; i--)
        {
            var o = obs[i];
            if (o.cai > 0)
            {
                o.cai -= dt / .55f;
                if (o.cai <= 0) { o.solido = true; Destroy(o.sombra.gameObject); treme = Mathf.Max(treme, .025f); }
            }
            else
            {
                float v = fim ? vel : o.vz * b.puxo;
                o.pos.z += v * dt;
                if (Rola(o.tipo)) o.ang += v * dt / o.raio * 57.3f;
                if (o.vx != 0) { o.pos.x += o.vx * dt; if (o.pos.x < X0 + o.hx && o.vx < 0 || o.pos.x > X1 - o.hx && o.vx > 0) o.vx = -o.vx; }
            }
            Por(o);
            // o que chega na ponta tambem vai para a boca
            if (o.pos.z > Z1 - .5f) { obs.RemoveAt(i); Comer(o.go, new Color(.95f, .85f, .6f), false); }
        }
        Chefe(dt);
        for (int i = migs.Count - 1; i >= 0; i--)
        {
            var m = migs[i];
            m.t += dt;
            m.v.y -= 11f * dt;
            m.go.position += m.v * dt;
            m.go.rotation = m.go.rotation * Quaternion.Euler(220 * dt, 60 * dt, 90 * dt);
            if (m.t > 1.6f) { Destroy(m.go.gameObject); migs.RemoveAt(i); }
        }
        treme = Mathf.Max(0, treme - dt * .25f);
        cam.position = camPos + UnityEngine.Random.insideUnitSphere * treme;
    }

    void Chefe(float dt)
    {
        bool voando = false;
        foreach (var v in voos) if (!v.garfo && v.t > .1f) voando = true;
        masca -= dt;
        b.vel = vel; b.perto = perto; b.olhar = olhar; b.fim = fim; b.comendo = voando;
        b.mastigando = masca > 0 && !voando && b.fase != 4 && b.fase != 5;
        if (dt > 0) b.Passo(Mathf.Min(dt, .1f));
        pano.Mudar(anda, b.maoPano, b.agarra, Mathf.Clamp01(b.puxo - .5f) * Mathf.Clamp01(vel), b, piso + .02f);
        if (b.bateu) { b.bateu = false; bateu = true; treme = Mathf.Max(treme, .13f); }
        bool mira = b.fase == 1 || b.fase == 2;
        if (mira != sombra.gameObject.activeSelf) sombra.gameObject.SetActive(mira);
        if (mira)
        {
            sombra.position = new Vector3(b.golpe.x, piso + .015f, b.golpe.z);
            // igual ao garfo do Bolo Real: o aro fecha seguindo o alvo e o X estala quando trava
            int q = (int)(relogio / .15f);
            float k = b.mira, trava = b.fase == 1 ? Mathf.Clamp01((b.tempo - .85f) / .14f) : 1;
            float r = Mathf.Lerp(1.75f, .82f, k * k * (3 - 2 * k)), x = .50f;
            if (b.fase == 1 && b.tempo > .85f) x = Mathf.Lerp(1.05f, .70f, trava * trava);
            Deitar(fundo, fundoM, r * .92f, .030f, 0, -1); Deitar(aro, aroM, r, .040f, q, 1); Deitar(xis, xisM, x, .050f, q + 1, 0);
        }

        for (int i = voos.Count - 1; i >= 0; i--)
        {
            var v = voos[i];
            if (v.go == null) { voos.RemoveAt(i); continue; }
            v.t += dt / .62f;
            if (v.garfo && b.pegou && !b.mordeu)
            {
                // espetado: vai junto com o garfo
                v.go.position = b.ponta - b.dirGarfo * .30f - Vector3.up * .25f * v.esc.y;
                v.go.rotation = Quaternion.Slerp(v.go.rotation, Quaternion.Euler(20 * Mathf.Sin(relogio * 22), 180, 18 * Mathf.Sin(relogio * 17)), 1 - Mathf.Exp(-dt * 12));
                float q = b.fase == 4 ? .8f : 1;
                v.go.localScale = Vector3.Lerp(v.go.localScale, v.esc * q, 1 - Mathf.Exp(-dt * 5));
                continue;
            }
            float k = v.garfo ? 1 : Mathf.Clamp01(v.t);
            if (!v.garfo)
            {
                v.go.position = Vector3.Lerp(v.de, b.boca, k) + Vector3.up * (1.5f * 4 * k * (1 - k));
                v.go.rotation = v.go.rotation * Quaternion.Euler(420 * dt, 160 * dt, 0);
                v.go.localScale = v.esc * (1 - .5f * k);
            }
            if (k < 1) continue;
            voos.RemoveAt(i);
            masca = v.jogador ? 1.4f : .5f;
            Migalhas(b.boca + new Vector3(0, .1f, -1.1f), v.cor, v.jogador ? 14 : 5);
            if (v.jogador) { v.go.localScale = v.esc; v.go.gameObject.SetActive(false); treme = Mathf.Max(treme, .06f); }
            else Destroy(v.go.gameObject);
        }
        if (b.mordeu) { b.mordeu = false; b.pegou = false; }
    }

    void Migalhas(Vector3 p, Color c, int n)
    {
        if (migs.Count > 60) return;
        var m = CB10Pecas.Material((Texture)null, c, .4f);
        for (int i = 0; i < n; i++)
        {
            var g = CB10Pecas.Nova("gota", transform, m);
            g.position = p + UnityEngine.Random.insideUnitSphere * .25f;
            float e = UnityEngine.Random.Range(.05f, .13f);
            g.localScale = new Vector3(e, e, e);
            migs.Add(new Migalha { go = g, v = new Vector3(UnityEngine.Random.Range(-2.2f, 2.2f), UnityEngine.Random.Range(1f, 3.5f), UnityEngine.Random.Range(-3f, 1f)) });
        }
    }
}
