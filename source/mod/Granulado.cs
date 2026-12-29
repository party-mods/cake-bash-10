using System;
using System.Collections.Generic;
using UnityEngine;

// Centenas e milhares com 6 ou mais: um segundo lugar por onde cai granulado, sempre do outro lado da mesa
public class CB10Granulado : MonoBehaviour
{
    SprinklerStateEvent a, b; SprinklesGameModeDataModule dados; float rx = 2, rz = 1.6f, ang, chao; bool vivo; TastyMatchSystem ms;
    static CB10Granulado agora; readonly int[] escolha = new int[16]; readonly float[] ate = new float[16];
    public static void Montar(int n)
    {
        agora = null; if (n < 6) return;
        try
        {
            var d = GameModeDataModule<SprinklesGameModeDataModule>.Instance; if (d == null || d.Sprinkler == null) return;
            var c = new GameObject("CB10_Granulado").AddComponent<CB10Granulado>(); c.dados = d; c.a = d.Sprinkler;
            float x = 0, z = 0; foreach (var s in d.Sprinkler.m_MoveEvent.m_Splines) foreach (var q in s.m_Data.ControlPoints) { x = Mathf.Max(x, Mathf.Abs(q.Position.x)); z = Mathf.Max(z, Mathf.Abs(q.Position.z)); }
            if (x > 1) c.rx = Mathf.Min(x, 3) * .85f; if (z > .8f) c.rz = z * .85f;
            Menor(d.Sprinkler);
            var g = Instantiate(d.Sprinkler.gameObject, d.Sprinkler.transform.parent); g.name = "CB10_Granulado2"; c.b = g.GetComponent<SprinklerStateEvent>();
            c.chao = d.Sprinkler.transform.position.y; c.ang = UnityEngine.Random.value * 6.2832f; c.Por();
            if (c.b.m_MoveEvent != null) { c.b.m_MoveEvent.m_SplineWalker.m_Spline = null; c.b.m_MoveEvent.m_SplineWalker.m_AutoStart = false; }
            c.b.SetRandomSeed(UnityEngine.Random.Range(1, 60000)); agora = c; CB10.Aviso("granulado: dois lugares com 25% menos area, passeio de " + c.rx + " x " + c.rz);
        }
        catch (Exception e) { CB10.Aviso("granulado: " + e); }
    }
    // a pedido: com dois lugares, cada um fica com 25% menos area (marca no chao, onde pontua, explosao e a chuva)
    static void Menor(SprinklerStateEvent s)
    {
        const float K = .866f; var r = s.transform; if (r.localScale.x < .99f) return; r.localScale = new Vector3(K, 1, K); s.m_AttackSphereRadius *= K;
        foreach (var p in s.GetComponentsInChildren<ParticleSystem>(true))
        {
            // a chuva so obedece ao proprio tamanho; na vertical fica igual, para continuar chegando ao chao
            var t = p.transform; Vector3 e = t.localScale; e.x *= Lado(t.right, K); e.y *= Lado(t.up, K); e.z *= Lado(t.forward, K); t.localScale = e;
        }
    }
    static float Lado(Vector3 v, float k) { return Mathf.Abs(v.y) > .7f ? 1 : k; }
    void Por() { b.transform.position = new Vector3(Mathf.Cos(ang) * rx, chao, Mathf.Sin(ang) * rz); }
    void Update()
    {
        if (a == null || b == null) return;
        try
        {
            if (ms == null) ms = Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyMatchSystem>();
            if (!vivo) { if (!a.gameObject.activeInHierarchy) return; b.Init(); vivo = true; }      // liga junto com o do jogo
            if (ms.CurrentMatchState != TastyMatchSystem.MatchState.Running) return;
            // cada um tem a sua hora de bonus e de explosao
            if (b.MustHappen()) b.TriggerEvent();
            if (b.m_MoveEvent != null && !b.m_MoveEvent.enabled) return;     // no bonus ele fica parado, como o original
            Vector3 p = a.transform.position; if (p.x * p.x + p.z * p.z > .04f)
            {
                float alvo = Mathf.Atan2(-p.z / rz, -p.x / rx), dif = Mathf.Repeat(alvo - ang + 3.14159f, 6.28319f) - 3.14159f;
                float perto = (b.transform.position - p).magnitude, vel = (perto < 2.6f ? 1.7f : 1f) / Mathf.Max(1, (rx + rz) * .5f) * Time.deltaTime;
                ang += Mathf.Clamp(dif, -vel, vel);
            }
            Por();
        }
        catch (Exception e) { CB10.Aviso("granulado: " + e); b = null; }
    }
    // cada bot escolhe um dos dois: o mais perto e menos cheio, e foge do que vai explodir
    public static void Escolher(AgentTreeData d)
    {
        var c = agora; if (c == null || c.b == null || !c.vivo || c.dados == null) return;
        var t = d as TastyAgentData; if (t == null || t.AIController == null || t.AIController.PlayerInfo == null) return; var p = t.AIController.PlayerInfo; int j = p.PlayerIndex; if (j < 0 || j > 15 || !p.IsSpawned) return;
        if (Time.time >= c.ate[j] || (c.escolha[j] == 0 ? c.a : c.b).CurrentState == SprinklerStateEvent.State.Attack)
        {
            c.ate[j] = Time.time + UnityEngine.Random.Range(1.5f, 3f); Vector3 v = p.PlayerDataModule.transform.position;
            float na = Nota(c.a, v, p, c.escolha[j] == 0), nb = Nota(c.b, v, p, c.escolha[j] == 1); c.escolha[j] = nb < na ? 1 : 0;
        }
        c.dados.Sprinkler = c.escolha[j] == 0 ? c.a : c.b;
    }
    static float Nota(SprinklerStateEvent s, Vector3 v, TastyPlayerInfo eu, bool atual)
    {
        float r = (s.transform.position - v).magnitude - (atual ? .5f : 0); foreach (var q in CB10.Sistema().PlayersParty.Players) if (q != eu && q.IsSpawned && s.IsPlayerInTrigger(q.PlayerDataModule)) r += .9f;
        if (s.CurrentState == SprinklerStateEvent.State.Attack) r += 20; else if (s.CurrentState == SprinklerStateEvent.State.Bonus) r -= 2.5f; return r;
    }
    void OnDestroy() { if (agora == this) agora = null; }
}

// Sequencia de fondue com 6 ou mais: as tres rodas levam mais frutas e elas voltam mais depressa
public class CB10Fondue : MonoBehaviour
{
    float pausa = 1, t = 1; SkewerableInsertionLane[] entradas; TastyMatchSystem ms; int postas;
    public static void Montar(SkewerTargetSpawner s)
    {
        try
        {
            var cs = CB10.Sistema(); int n = 0; foreach (var p in cs.PlayersParty.Players) if (p.IsTakingPartInGame()) n++;
            if (n < 6 || OnlineGameSystem.IsPlayingOnline) return; float f = Mathf.Lerp(1, 1.67f, (n - 4) / 6f); int total = 0;
            foreach (var l in s.m_Lanes) { int q = Mathf.RoundToInt(l.StartSkewerableCount * f); l.AngleSpaceBetweenFruits *= l.StartSkewerableCount / (float)q; l.StartSkewerableCount = q; total += q; }
            s.m_MaxGrossFruitsCount = Mathf.RoundToInt(s.m_MaxGrossFruitsCount * f); s.m_MaxGoldenFruitsCount = Mathf.RoundToInt(s.m_MaxGoldenFruitsCount * n / 4f);
            var c = s.gameObject.AddComponent<CB10Fondue>(); c.pausa = 1.75f * 4 / n; CB10.Aviso("fondue: " + total + " frutas nas rodas, uma nova a cada " + c.pausa + "s");
        }
        catch (Exception e) { CB10.Aviso("fondue: " + e); }
    }
    void Update()
    {
        if (ms == null) ms = Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyMatchSystem>(); if (ms.CurrentMatchState != TastyMatchSystem.MatchState.Running) return;
        t -= Time.deltaTime; if (t > 0) return; t = pausa;
        if (entradas == null) entradas = FindObjectsOfType<SkewerableInsertionLane>(); if (entradas.Length == 0) return;
        int k = UnityEngine.Random.Range(0, entradas.Length);
        for (int i = 0; i < entradas.Length; i++) { var x = entradas[(i + k) % entradas.Length]; if (x != null && x.CanSpawn && x.TargetLane.CanInsertAt(x.CircleAngleInsertionPoint, x.TimeBeforeInsertion)) { x.TriggerEvent(); postas++; return; } }
    }
    void OnDestroy() { if (postas > 0) CB10.Aviso("fondue: " + postas + " frutas a mais"); }
}
