using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Rainha das Vespas: a caca as vespas do jogo em qualquer fase, com enxames que crescem e uma rainha que vale mais
public class VespasGameMode : GameMode
{
    CB10Enxame c; bool erro;
    public VespasGameMode(GameModeInfo info) : base(info) { }

    public override void Init()
    {
        base.Init();
        try { c = new GameObject("CB10_Vespas").AddComponent<CB10Enxame>(); c.Montar(); }
        catch (Exception e) { erro = true; CB10.Aviso("Vespas: falha ao montar: " + e); }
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
        try { if (c != null) c.Equipar(p); } catch (Exception e) { CB10.Aviso("Vespas: raquete: " + e); }
    }
    public override void Update(float dt)
    {
        base.Update(dt);
        if (erro || c == null) return;
        try { c.Passo(dt, m_CharacterSystem.PlayersParty.Players, GameModeInfo.TimerDuration); }
        catch (Exception e) { erro = true; CB10.Aviso("Vespas: erro durante a partida: " + e); }
    }
    public override bool MustEnd() { return erro; }
    protected override void OnMatchStateChange(TastyMatchSystem.MatchState s)
    {
        if (s == TastyMatchSystem.MatchState.Ending && c != null) c.Fim(m_CharacterSystem.PlayersParty.Players);
        base.OnMatchStateChange(s);
    }
    public override void Destroy()
    {
        if (c != null) UnityEngine.Object.Destroy(c.gameObject);
        base.Destroy();
    }
}

public class CB10Enxame : MonoBehaviour
{
    const string PASTA = "assets/data/prefabs/gameplay/gamemodes/swat/";
    WaspEvent lista;                       // os bots procuram os alvos aqui
    GameObject modelo;
    ComponentPool<Wasp> reserva;
    readonly List<Vector3> chao = new List<Vector3>();
    readonly List<Vector3> esperaDe = new List<Vector3>(), esperaAte = new List<Vector3>(); readonly List<float> esperaT = new List<float>(), esperaV = new List<float>();
    float x0, x1, z0, z1, piso, t, prox = .6f;
    int camada = 1 << 9, pontas, soltas, rainhas; bool acabou, avisouFim;
    readonly float[] quando = { .24f, .52f, .78f };
    CB10Rainha rainha;
    CB10Placas pl;
    Transform titulo; float tTitulo = 9;

    public void Montar()
    {
        atual = this;
        CB10Pecas.Carregar(); CB10Pecas.Mais("vespas.dat");
        pl = new CB10Placas(transform);
        titulo = pl.Nova("t_rainha", 1, 1, Color.white, 3412, true);
        titulo.localScale = new Vector3(.0001f, .0001f, .0001f);
        var b = AssetBundleSystem.GetBundleInfo("gamemodes/gm_minigames/swat");
        if (b == null) throw new Exception("pacote das vespas nao encontrado");
        if (!b.IsLoaded) b.LoadWithDependencies(false, false, null);
        if (!b.IsLoaded) throw new Exception("pacote das vespas nao abriu");
        modelo = b.Bundle.LoadAsset(PASTA + "wasp.prefab", typeof(GameObject)) as GameObject;
        if (modelo == null) throw new Exception("vespa nao encontrada");
        reserva = new ComponentPool<Wasp>(modelo, 14, 4, gameObject);
        var go = new GameObject("CB10_ListaVespas"); go.transform.SetParent(transform, false);
        lista = go.AddComponent<WaspEvent>(); lista.enabled = false;
        go.AddComponent<SwatGameModeDataModule>().WaspEvent = lista;
    }

    // ---------- raquetada: tambem atordoa os outros doces, e tem descanso entre uma e outra ----------
    class Braco { public TastyPlayerInfo p; public SwatAttackLauncher l; public float bate = -1, descanso, tempo = 9, volta = 9; public bool chato; public float jeito = 1, fase; public CB10Mola amassa; public Transform mod; }
    readonly List<Braco> bracos = new List<Braco>();
    const float DESCANSO = .65f;
    int atordoados;
    public void Equipar(TastyPlayerInfo p)
    {
        var d = p.PlayerDataModule;
        var l = d == null ? null : d.GetComponent<SwatAttackLauncher>();
        if (l == null) { CB10.Aviso("Vespas: doce sem raquete"); return; }
        // cada bot tem um jeito: uns sao mais lentos e erram mais que outros
        var b = new Braco { p = p, l = l, jeito = UnityEngine.Random.Range(.80f, 1.30f), fase = UnityEngine.Random.value * 50 };
        bracos.Add(b);
        try { Brilhar(d); } catch (Exception e) { CB10.Aviso("Vespas: brilho: " + e.Message); }
        l.OnAttack += a => { b.bate = .07f; b.descanso = p.IsBot ? DESCANSO + UnityEngine.Random.Range(.70f, 1.30f) * b.jeito : DESCANSO; l.m_CanAttack = false; };
        // fica amassado por um tempo e tem um respiro depois, para ninguem ficar preso
        CB10.ComSom(d.Hittable);
        if (d.Hittable != null) { d.Hittable.m_ActiveStunRecoveryRate = 1 / TONTO; d.Hittable.m_ImmunityAfterStun = 2f; }
    }
    // nas vespas o jogo nao mostrava quem esta na frente; aqui entra o mesmo brilho dos modos principais
    void Brilhar(TastyPlayerDataModule d)
    {
        var o = CB10.Brilho(); if (o == null) { CB10.Aviso("Vespas: sem o brilho do lider"); return; }
        var g = new GameObject("CB10_Brilho"); g.SetActive(false); g.transform.SetParent(d.transform, false);
        var w = g.AddComponent<WinnerParticleEffectSpawner>(); w.m_PlayerDataModule = d;
        if (o.m_OnBecomeWinnerEffect != null) w.m_OnBecomeWinnerEffect = new WinnerParticleEffectSpawner.AnchorableInGameWinnerEffect { Prefab = o.m_OnBecomeWinnerEffect.Prefab };
        if (o.m_WinnerLoopEffect != null) w.m_WinnerLoopEffect = new WinnerParticleEffectSpawner.AnchorableInGameWinnerEffect { Prefab = o.m_WinnerLoopEffect.Prefab };
        g.SetActive(true);
    }
    void Raquetadas(float dt)
    {
        foreach (var b in bracos)
        {
            if (b.descanso > 0) { b.descanso -= dt; if (b.descanso <= 0 && b.l != null) b.l.m_CanAttack = true; }
            if (b.bate < 0) continue;
            b.bate -= dt;
            if (b.bate >= 0 || !b.p.IsSpawned || b.p.PlayerDataModule.IsStunned) continue;
            b.bate = -1;
            Transform t = b.p.PlayerDataModule.transform; float e = t.localScale.x;
            foreach (var q in bracos)
            {
                if (q == b || !q.p.IsSpawned || CB10Times.Parceiros(q.p, b.p)) continue;
                var h = q.p.PlayerDataModule.Hittable;
                if (h == null || h.IsInvincible || h.IsImmuneToStun || h.IsStunned) continue;
                Vector3 v = q.p.PlayerDataModule.transform.position - t.position; v.y = 0;
                float f = Vector3.Dot(v, t.forward), l = Mathf.Abs(Vector3.Dot(v, t.right));
                if (f < .05f || f > 1.25f * e + .15f || l > .50f * e + .10f) continue;
                // bots cacam em bando: so metade das batidas deles derruba, senao vira confusao
                bool cai = !b.p.IsBot || UnityEngine.Random.value < .5f;
                h.Hit(cai ? 10 : 3, cai ? 5 : 2.5f, cai ? 1 : 0, .3f, v.sqrMagnitude < .01f ? t.forward : v.normalized, q.p.PlayerDataModule.transform.position, Vector3.up, b.p.PlayerDataModule);
                if (cai) atordoados++;
                if (h.IsStunned) { q.chato = true; q.tempo = 0; q.volta = 9; Poeira(q.p.PlayerDataModule.transform.position); }
                else q.amassa.d += 4.5f;      // de raspao: so uma espremidinha
            }
        }
    }

    // ---------- bots: cada um escolhe a sua vespa, de preferencia na sua parte da fase ----------
    static CB10Enxame atual;
    readonly Dictionary<Transform, Wasp> caca = new Dictionary<Transform, Wasp>();
    public static bool Alvo(FindTargetWaspNode no, float dt, AgentTreeData a)
    {
        try { return atual != null && !atual.acabou && atual.chao.Count > 0 && atual.Escolher(no, a); }
        catch (Exception e) { CB10.Aviso("Vespas: alvo do bot: " + e.Message); atual = null; return false; }
    }
    bool Escolher(FindTargetWaspNode no, AgentTreeData a)
    {
        Transform eu = a.Entity.transform; int i = 0, total = Mathf.Max(1, bracos.Count);
        for (int k = 0; k < bracos.Count; k++) if (bracos[k].p.IsSpawned && bracos[k].p.PlayerDataModule.transform == eu) i = k;
        float ang = i * 6.2832f / total + .5f;
        var casa = new Vector3((x0 + x1) * .5f + Mathf.Cos(ang) * (x1 - x0) * .32f, piso, (z0 + z1) * .5f + Mathf.Sin(ang) * (z1 - z0) * .32f);
        Wasp antes; caca.TryGetValue(eu, out antes);
        Wasp m = null; float nota = 1e9f;
        foreach (var w in lista.AttackingWasp)
        {
            if (w == null || w.CurrentState != Wasp.State.Attacking) continue;
            // onde ela vai estar quando ele chegar; fora da mesa nao adianta correr atras
            Vector3 v = w.transform.position; float d = (new Vector3(v.x, piso, v.z) - eu.position).magnitude;
            v += w.CurrentSwipeDirection * w.m_AttackMoveSpeed * Mathf.Min(.8f, d * .22f); v.y = piso;
            float n = (v - eu.position).magnitude + .40f * (v - casa).magnitude;
            if (v.x < x0 - .4f || v.x > x1 + .4f || v.z < z0 - .4f || v.z > z1 + .4f) n += 6;
            if (w == antes) n -= 1.2f;
            // a rainha recem-chegada fica para quem joga; depois os bots tambem vao nela
            if (w == rainha) n += rainha.Ha < 5 ? 9 : .5f;
            int outros = 0; foreach (var c in caca) if (c.Key != eu && c.Value == w) outros++;
            n += w == rainha ? Mathf.Max(0, outros - 1) * 3f : outros * 5f;
            if (n < nota) { nota = n; m = w; }
        }
        caca[eu] = m;
        if (m == null) return false;
        Vector3 p = m.transform.position + m.CurrentSwipeDirection * m.m_AttackMoveSpeed * Mathf.Min(.45f, (m.transform.position - eu.position).magnitude * .16f);
        // a pontaria deles passeia em volta da vespa
        for (int k = 0; k < bracos.Count; k++) if (bracos[k].p.IsSpawned && bracos[k].p.PlayerDataModule.transform == eu) { float q = Time.time * 1.7f + bracos[k].fase, z = .42f * bracos[k].jeito; p += new Vector3(Mathf.Sin(q) * z, 0, Mathf.Cos(q * 1.31f) * z); }
        if (!string.IsNullOrEmpty(no.m_TargetWaspLocationFact)) a.Blackboard.AddVector3(no.m_TargetWaspLocationFact, p);
        return true;
    }

    // ---------- amassado: vira uma panquequinha com a raquetada, treme e volta como gelatina ----------
    const float TONTO = 1.9f;
    class Po { public Transform go; public Vector3 v; public float t; }
    readonly List<Po> pos = new List<Po>(); Material matPo;
    void Poeira(Vector3 p)
    {
        if (matPo == null) matPo = CB10Pecas.Material((Texture)null, new Color(1, .95f, .88f), .1f);
        for (int i = 0; i < 10; i++)
        {
            float a = (i + UnityEngine.Random.value * .6f) * .6283f; var g = CB10Pecas.Nova("gota", transform, matPo);
            g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.position = p + new Vector3(Mathf.Cos(a) * .22f, .06f, Mathf.Sin(a) * .22f); g.localScale = new Vector3(.0001f, .0001f, .0001f);
            pos.Add(new Po { go = g, v = new Vector3(Mathf.Cos(a), .35f, Mathf.Sin(a)) * UnityEngine.Random.Range(1.3f, 2.1f) });
        }
    }
    void Amassados(float dt)
    {
        for (int i = pos.Count - 1; i >= 0; i--)
        {
            var o = pos[i]; o.t += dt / .45f; o.v *= Mathf.Exp(-dt * 5);
            if (o.t >= 1) { Destroy(o.go.gameObject); pos.RemoveAt(i); continue; }
            o.go.position += o.v * dt; float e = .085f * Mathf.Sin(Mathf.Sqrt(o.t) * 3.1416f) + .001f; o.go.localScale = new Vector3(e, e, e);
        }
        foreach (var b in bracos)
        {
            if (!b.p.IsSpawned || b.p.CakeModel == null) continue;
            b.mod = b.p.CakeModel.transform; b.tempo += dt; b.volta += dt;
            if (b.chato && (!b.p.PlayerDataModule.IsStunned || acabou)) { b.chato = false; b.volta = 0; b.amassa.d -= 3; }
            for (int k = 0; k < 2; k++) b.amassa.Passo(b.chato ? 1 : 0, b.chato ? 7.5f : 3.4f, b.chato ? .62f : .24f, dt * .5f);
            float v = Mathf.Clamp(b.amassa.v, -.30f, 1.06f), treme = 0;
            // no fim do tempo ele se contorce tentando desgrudar do chao
            if (b.chato && b.tempo > TONTO * .68f) treme = Mathf.Sin(b.tempo * 38) * .06f * Mathf.Clamp01((b.tempo - TONTO * .68f) / .3f);
            if (Mathf.Abs(v) < .002f && Mathf.Abs(b.amassa.d) < .02f && !b.chato) { b.mod.localScale = Vector3.one; continue; }
            float y = 1 - .80f * v + treme, x = v > 0 ? 1 + .50f * v : 1 + .38f * v;
            b.mod.localScale = new Vector3(x - treme * .6f, Mathf.Max(.14f, y), x + treme * .6f);
        }
    }

    // onde da para andar nesta fase, a partir de onde os doces nascem
    bool Mapear(List<TastyPlayerInfo> L)
    {
        const float P = .5f; const int N = 40;
        Vector3 c = Vector3.zero; int n = 0;
        foreach (var p in L) if (p.IsSpawned) { c += p.PlayerDataModule.transform.position; n++; }
        if (n == 0) return false;
        c /= n; piso = c.y;
        var visto = new bool[N * N]; var fila = new Queue<int>();
        foreach (var p in L)
        {
            if (!p.IsSpawned) continue;
            Vector3 v = p.PlayerDataModule.transform.position - c;
            int a = Mathf.RoundToInt(v.x / P) + N / 2, b = Mathf.RoundToInt(v.z / P) + N / 2;
            if (a < 0 || b < 0 || a >= N || b >= N || visto[b * N + a]) continue;
            visto[b * N + a] = true; fila.Enqueue(b * N + a);
        }
        camada = 0;
        while (fila.Count > 0)
        {
            int k = fila.Dequeue(), a = k % N, b = k / N;
            var q = new Vector3(c.x + (a - N / 2) * P, piso, c.z + (b - N / 2) * P);
            NavMeshHit h;
            if (!NavMesh.SamplePosition(q, out h, .45f, -1)) continue;
            Vector3 d = h.position - q;
            if (d.x * d.x + d.z * d.z > .06f || Mathf.Abs(d.y) > .4f) continue;
            chao.Add(h.position);
            RaycastHit rh;
            // tudo menos doces, golpes e vespas
            if (Physics.Raycast(h.position + Vector3.up * .5f, Vector3.down, out rh, 1.2f, ~(1 << 2 | 1 << 11 | 1 << 21 | 1 << 22), QueryTriggerInteraction.Ignore)) camada |= 1 << rh.collider.gameObject.layer;
            for (int i = 0; i < 4; i++)
            {
                int a2 = a + (i == 0 ? 1 : i == 1 ? -1 : 0), b2 = b + (i == 2 ? 1 : i == 3 ? -1 : 0);
                if (a2 < 0 || b2 < 0 || a2 >= N || b2 >= N || visto[b2 * N + a2]) continue;
                visto[b2 * N + a2] = true; fila.Enqueue(b2 * N + a2);
            }
        }
        if (chao.Count < 8) { CB10.Aviso("Vespas: chao pequeno demais (" + chao.Count + ")"); chao.Clear(); return false; }
        if (camada == 0) camada = 1 << 9;
        x0 = z0 = 99; x1 = z1 = -99;
        foreach (var v in chao) { x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); z0 = Mathf.Min(z0, v.z); z1 = Mathf.Max(z1, v.z); }
        CB10.Aviso("Vespas: chao " + chao.Count + " pontos, x " + x0 + " a " + x1 + ", z " + z0 + " a " + z1 + ", camada " + camada);
        return true;
    }

    Vector3 Fora(Vector3 p, Vector3 d)
    {
        for (int i = 0; i < 40 && p.x > x0 - 1.9f && p.x < x1 + 1.9f && p.z > z0 - 1.9f && p.z < z1 + 1.9f; i++) p += d * .5f;
        return p;
    }
    static Vector3 Rumo() { float a = UnityEngine.Random.value * 6.2832f; return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); }
    // rota que atravessa a fase passando por um ponto do chao
    public void Rota(out Vector3 de, out Vector3 ate, Vector3 dir, float altura)
    {
        Vector3 p = chao[UnityEngine.Random.Range(0, chao.Count)]; p.y += altura;
        de = Fora(p, -dir); ate = Fora(p, dir);
    }
    public Vector3 Meio(float altura) { return new Vector3((x0 + x1) * .5f, piso + altura, (z0 + z1) * .5f); }
    // um ponto do chao longe de onde ela esta e afastado da beira
    public Vector3 Destino(Vector3 de, float altura)
    {
        Vector3 m = Meio(altura), melhor = m; float n = -1;
        for (int i = 0; i < 12; i++)
        {
            Vector3 p = chao[UnityEngine.Random.Range(0, chao.Count)]; p = m + (new Vector3(p.x, piso + altura, p.z) - m) * .80f;
            float d = Mathf.Min((p - de).magnitude, 4) + UnityEngine.Random.value; if (d > n) { n = d; melhor = p; }
        }
        return melhor;
    }
    void Marcar(Vector3 de, Vector3 ate, float espera, float vel) { esperaDe.Add(de); esperaAte.Add(ate); esperaT.Add(espera); esperaV.Add(vel); }

    // um grupo: lado a lado, em fila, cruzando ou cada uma por si
    void Grupo(int n, float vel)
    {
        int forma = n < 3 ? 2 : UnityEngine.Random.Range(0, 4);
        Vector3 de, ate, d = Rumo(), lado = new Vector3(-d.z, 0, d.x);
        Rota(out de, out ate, d, .32f);
        for (int i = 0; i < n; i++)
        {
            float m = i - (n - 1) * .5f;
            if (forma == 0) Marcar(de + lado * (.62f * m) - d * (.35f * Mathf.Abs(m)), ate + lado * (.62f * m), 0, vel);
            else if (forma == 1) Marcar(de, ate, i * .62f / vel, vel);
            else if (forma == 3 && i % 2 == 1) Marcar(ate + lado * (.5f * m), de + lado * (.5f * m), 0, vel);
            else if (forma == 3) Marcar(de + lado * (.5f * m), ate + lado * (.5f * m), 0, vel);
            else { Rota(out de, out ate, Rumo(), .32f); Marcar(de, ate, i * .22f, vel * UnityEngine.Random.Range(.9f, 1.12f)); }
        }
    }
    void Soltar(Vector3 de, Vector3 ate, float vel)
    {
        var w = reserva.Pop();
        w.SetPool(reserva);
        w.m_GroundLayer = camada; w.m_AttackMoveSpeed = vel;
        w.transform.position = de;
        w.SwipeThroughToTarget(ate, 0, Chegou);
        lista.AttackingWasp.Add(w); soltas++;
    }
    void Chegou(Wasp w) { lista.AttackingWasp.Remove(w); w.ReturnToPool(); }

    public void Passo(float dt, List<TastyPlayerInfo> L, float dura)
    {
        if (acabou || dt <= 0) return;
        Raquetadas(dt);
        if (chao.Count == 0) { t += dt; if (t > prox) { prox = t + .5f; if (!Mapear(L) && t > 6) throw new Exception("sem chao"); } if (chao.Count == 0) return; prox = .3f; t = 0; }
        t += dt;
        int n = 0;
        foreach (var p in L) if (p.IsSpawned) n++;
        float k = Mathf.Clamp01(t / Mathf.Max(20, dura)); bool fim = dura - t < 15 && dura > 30;
        if (fim && !avisouFim) { avisouFim = true; Titulo("t_enxame"); prox = 0; }
        for (int i = esperaT.Count - 1; i >= 0; i--)
        {
            esperaT[i] -= dt;
            if (esperaT[i] > 0) continue;
            Soltar(esperaDe[i], esperaAte[i], esperaV[i]);
            esperaDe.RemoveAt(i); esperaAte.RemoveAt(i); esperaT.RemoveAt(i); esperaV.RemoveAt(i);
        }
        var A = lista.AttackingWasp;
        for (int i = A.Count - 1; i >= 0; i--) if (A[i] == null || !A[i].gameObject.activeInHierarchy || A[i].CurrentState != Wasp.State.Attacking && A[i] != rainha) A.RemoveAt(i);
        prox -= dt;
        // sempre ha vespa no ar; o enxame cresce com o tempo e com o numero de doces
        if (prox <= 0 && A.Count < 10 + n * 3 || A.Count + esperaT.Count == 0)
        {
            // mais gente, mais vespas, e em grupos que cruzam lugares diferentes da fase
            float q = Mathf.Lerp(2f, 4.6f, k) * (.45f + .15f * n) * (fim ? 1.5f : 1); int grupos = 1 + n / 4;
            for (int g = 0; g < grupos; g++) Grupo(Mathf.Clamp(Mathf.RoundToInt(q / grupos + UnityEngine.Random.Range(-.5f, .7f)), 1, 8), Mathf.Lerp(2.9f, 4.3f, k) * UnityEngine.Random.Range(.92f, 1.08f));
            prox = Mathf.Lerp(1.9f, 1.15f, k) * (fim ? .7f : 1) * UnityEngine.Random.Range(.85f, 1.2f);
        }
        if (rainhas < quando.Length && k >= quando[rainhas] && rainha == null) { rainhas++; Chamar(n); }
    }

    // ---------- rainha ----------
    void Chamar(int n)
    {
        var go = Instantiate(modelo, new Vector3(0, -50, 0), Quaternion.identity, transform);
        var w = go.GetComponent<Wasp>();
        var r = go.AddComponent<CB10Rainha>();
        r.m_Animator = w.m_Animator; r.m_FleeSpeed = w.m_FleeSpeed; r.m_FleeHeightKill = 50; r.m_SquashedDuration = w.m_SquashedDuration; r.m_DistanceToStop = w.m_DistanceToStop;
        DestroyImmediate(w);
        go.name = "CB10_Rainha"; go.transform.localScale = new Vector3(2.3f, 2.3f, 2.3f);
        r.m_GroundLayer = camada; r.dono = this; r.vida = 3; r.m_AttackMoveSpeed = 1.6f;
        r.Pintar();
        rainha = r;
        lista.AttackingWasp.Add(r);
        r.Entrar();
        Titulo("t_rainha");
        // chega com a guarda
        for (int i = 0; i < 2 + n / 4; i++) { Vector3 a, b; Rota(out a, out b, Rumo(), .32f); Marcar(a, b, .5f + i * .3f, 3.4f); }
        CB10.Aviso("Vespas: rainha " + rainhas + ", vida " + r.vida);
    }
    public void Caiu(TastyPlayerInfo p)
    {
        lista.AttackingWasp.Remove(rainha);
        pontas++; Titulo("t_pegou");
        CB10.Aviso("Vespas: rainha derrubada por P" + (p == null ? 0 : p.PlayerIndex + 1));
    }

    public void Fim(List<TastyPlayerInfo> L)
    {
        if (acabou) return;
        acabou = true; esperaDe.Clear(); esperaAte.Clear(); esperaT.Clear(); esperaV.Clear();
        string s = "";
        foreach (var p in L) if (p.IsSpawned) s += " P" + (p.PlayerIndex + 1) + (p.IsBot ? "b=" : "=") + (int)p.CurrentScore;
        CB10.Aviso("Vespas: " + soltas + " soltas, " + rainhas + " rainhas, " + pontas + " derrubadas, " + atordoados + " doces atordoados;" + s);
    }

    // ---------- letreiro e coroa ----------
    void Titulo(string n) { pl.Trocar(titulo, n, Color.white, 3412, true); tTitulo = 0; }
    void LateUpdate()
    {
        if (Time.deltaTime > 0) Amassados(Mathf.Min(.05f, Time.deltaTime));
        var c = Camera.main;
        if (c == null || titulo == null) return;
        float dt = Time.deltaTime, D = 1.5f, H = Mathf.Tan(c.fieldOfView * .5f * .0174533f) * D;
        tTitulo += dt;
        float z = tTitulo < .16f ? tTitulo / .16f * 1.12f : tTitulo < .26f ? 1.12f - (tTitulo - .16f) * 1.2f : tTitulo < 1.8f ? 1 : Mathf.Max(0, 1 - (tTitulo - 1.8f) * 6);
        Transform k = c.transform;
        titulo.position = k.position + k.forward * D + k.up * (H * .42f); titulo.rotation = k.rotation;
        titulo.localScale = z < .01f ? new Vector3(.0001f, .0001f, .0001f) : new Vector3(1.24f * H * z, .31f * H * z, 1);
    }
}

// a rainha atravessa devagar, aguenta tres raquetadas e vale mais na ultima
public class CB10Rainha : Wasp, IHittable
{
    public CB10Enxame dono;
    public int vida = 4;
    public float Ha { get { return viva; } }
    public float Pisca { get; private set; }
    float imune = .3f, tFuga, visto;
    readonly List<Material> mats = new List<Material>();
    static readonly Color COR = new Color(1.25f, .86f, .62f);

    public void Pintar()
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (corpo == null) corpo = r;
            var m = r.sharedMaterials;
            for (int i = 0; i < m.Length; i++) if (m[i] != null) { m[i] = new Material(m[i]); if (m[i].HasProperty("_Color")) mats.Add(m[i]); }
            r.sharedMaterials = m;
        }
        Cor();
    }
    void Cor() { foreach (var m in mats) m.SetColor("_Color", Color.Lerp(COR, new Color(2.4f, .30f, .30f), Pisca)); }
    // desce do alto ate o meio da mesa, sem poder apanhar, e depois passeia sempre dentro da fase
    bool entrou; Quaternion giro; float vista, viva; Renderer corpo;
    public void Entrar()
    {
        Vector3 c = dono.Meio(.55f); transform.position = c + new Vector3(UnityEngine.Random.value < .5f ? -2.2f : 2.2f, 3.6f, 3.2f);
        imune = 99; m_AttackMoveSpeed = 3.4f; giro = Quaternion.LookRotation(c - transform.position, Vector3.up); SwipeThroughToTarget(c, 0, Passou);
    }
    public void Voar()
    {
        if (!entrou) { entrou = true; imune = .5f; m_AttackMoveSpeed = 1.7f; }
        SwipeThroughToTarget(dono.Destino(transform.position, .55f), 0, Passou);
    }
    void Passou(Wasp w) { volta = true; }
    void LateUpdate()
    {
        if (vida <= 0) return;
        // vira com peso, em vez de trocar de lado de uma vez
        giro = Quaternion.Slerp(giro, transform.rotation, 1 - Mathf.Exp(-Time.deltaTime * 5)); transform.rotation = giro;
        viva += Time.deltaTime; var k = Camera.main;
        if (k != null && corpo != null && corpo.enabled) { Vector3 q = Quaternion.Inverse(k.transform.rotation) * (transform.position - k.transform.position); float h = q.z * Mathf.Tan(k.fieldOfView * .00872665f); if (q.z > 0 && Mathf.Abs(q.y) < h && Mathf.Abs(q.x) < h * 1.78f) vista += Time.deltaTime; }
    }
    void OnDestroy() { CB10.Aviso("Vespas: rainha ficou " + viva.ToString("0.0") + "s, na tela " + vista.ToString("0.0") + "s"); }
    bool volta;
    void Update()
    {
        float dt = Time.deltaTime;
        imune -= dt;
        Pisca = Mathf.Max(0, Pisca - dt * 5);
        if (Pisca != visto) { visto = Pisca; Cor(); }
        if (volta && vida > 0) { volta = false; Voar(); }
        if (vida <= 0 && CurrentState == State.Fleeing) { tFuga += dt; if (tFuga > .7f) Destroy(gameObject); }
    }
    public new bool Hit(float dano, float empurra, float tonteia, float pausa, Vector3 dir, Vector3 pos, Vector3 normal, object quem = null) { return ForceHit(dano, empurra, tonteia, pausa, dir, pos, normal, quem); }
    public new bool ForceHit(float dano, float empurra, float tonteia, float pausa, Vector3 dir, Vector3 pos, Vector3 normal, object quem = null)
    {
        if (vida <= 0 || imune > 0 || CurrentState != State.Attacking) return false;
        var d = quem as TastyPlayerDataModule;
        if (d == null) { var ci = quem as CharacterInteraction; if (ci != null) d = ci.m_PlayerDataModule; }
        if (d == null) return false;
        vida--; Pisca = 1; imune = .9f;
        if (vida <= 0)
        {
            m_PointValue = 25;
            dono.Caiu(d.PlayerInfo);
            if (!base.ForceHit(dano, empurra, tonteia, pausa, dir, pos, normal, quem)) { Pontuar(d); Destroy(gameObject); }
            return true;
        }
        m_PointValue = 5; Pontuar(d);
        // segue o caminho dela, sem desviar
        return true;
    }
    void Pontuar(TastyPlayerDataModule d) { var l = d.ModeSpecificBehaviour as SwatAttackLauncher; if (l != null) l.OnWaspHit(this); }
}
