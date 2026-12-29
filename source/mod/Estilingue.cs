using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// estilingue de doce: a turma puxa a corda juntos e arremessa um deles no pombo
public class CB10Estilingue : MonoBehaviour
{
    public class Puxador
    {
        public TastyPlayerInfo p; public TastyPlayerDataModule d; public bool vitima, solto;
        public Vector3 de, lugar; public Quaternion gira0; public float lado, forca, inclina; public int fila;
        public Transform raiz, meio; public readonly Transform[] ar = new Transform[3], al = new Transform[3], dr = new Transform[3], dl = new Transform[3];
        public void Achar()
        {
            raiz = p.CakeModel.transform;
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n == "_Mid_BONE") meio = t;
                else if (n == "ArmR_BONE00") ar[0] = t; else if (n == "ArmR_BONE01") ar[1] = t; else if (n == "HandR_BONE") ar[2] = t;
                else if (n == "ArmL_BONE00") al[0] = t; else if (n == "ArmL_BONE01") al[1] = t; else if (n == "HandL_BONE") al[2] = t;
                else if (n == "FingerR01_BONE") dr[0] = t; else if (n == "FingerR02_BONE") dr[1] = t; else if (n == "FingerR03_BONE") dr[2] = t;
                else if (n == "FingerL01_BONE") dl[0] = t; else if (n == "FingerL02_BONE") dl[1] = t; else if (n == "FingerL03_BONE") dl[2] = t;
            }
        }
    }
    public Vector3 p, d;                   // onde fica e para onde atira
    public float altura = 9, puxa;         // altura na queda; 0 frouxo, 1 esticado
    public bool corda; public float vento;     // vento: 0 a 1, tomba para longe do pombo
    public readonly List<Puxador> gente = new List<Puxador>();
    Transform corpo, bolso, fio; readonly Transform[] faixa = new Transform[2], ponta = new Transform[2];
    readonly List<Transform> varas = new List<Transform>();
    CB10Mola vib, amassa; float relogio; public float fim = -1;
    Vector3 X { get { return Vector3.Cross(Vector3.up, d); } }

    // estica uma vareta (o cabo do pirulito do jogo) entre dois pontos
    static void Vara(Transform v, Vector3 a, Vector3 b, float g)
    {
        Vector3 q = b - a; float L = Mathf.Max(.01f, q.magnitude); q /= L;
        Vector3 f = Vector3.Cross(q, Mathf.Abs(q.y) > .95f ? Vector3.forward : Vector3.up).normalized;
        var r = Quaternion.LookRotation(f, Vector3.Cross(f, q));
        var e = new Vector3(L / 2.18f, g / .1f, g / .1f);
        v.localScale = e; v.rotation = r; v.position = a - r * new Vector3(-.49f * e.x, .2f * e.y, 0);
    }
    Transform Peca(string n, Material m, Vector3 pos, Vector3 esc)
    {
        var t = CB10Pecas.Nova(n, corpo, m); t.localPosition = pos; t.localScale = esc; return t;
    }
    public void Montar()
    {
        corpo = new GameObject("CB10_EstilingueCorpo").transform; corpo.SetParent(transform, false);
        corpo.rotation = Quaternion.LookRotation(d);
        var creme = CB10Pecas.Material((Texture)null, new Color(1, .90f, .74f), .75f);
        var bala = CB10Pecas.Material((Texture)null, new Color(.96f, .16f, .30f), .85f);
        var couro = CB10Pecas.Material((Texture)null, new Color(.98f, .55f, .74f), .7f);
        // forquilha: tronco e dois bracos curvos, com nos redondos
        var P = new[] { new Vector3(0, .05f, 0), new Vector3(0, .56f, 0), new Vector3(.32f, .80f, 0), new Vector3(.42f, 1.22f, 0), new Vector3(-.32f, .80f, 0), new Vector3(-.42f, 1.22f, 0) };
        int[,] L = { { 0, 1 }, { 1, 2 }, { 2, 3 }, { 1, 4 }, { 4, 5 } };
        for (int i = 0; i < 5; i++) { var v = CB10Pecas.Nova("cabo", corpo, creme); Vara(v, corpo.TransformPoint(P[L[i, 0]]), corpo.TransformPoint(P[L[i, 1]]), i == 0 ? .095f : .08f); varas.Add(v); }
        Peca("gota", creme, P[1], new Vector3(.12f, .12f, .12f)); Peca("gota", creme, P[2], new Vector3(.088f, .088f, .088f)); Peca("gota", creme, P[4], new Vector3(.088f, .088f, .088f));
        Peca("scone", null, new Vector3(0, -.02f, 0), new Vector3(.62f, .32f, .62f));
        for (int i = 0; i < 2; i++)
        {
            ponta[i] = Peca("trufa", null, P[3 + i * 2] + new Vector3(0, .05f, 0), new Vector3(.24f, .24f, .24f));
            var a = Peca("anel", null, P[3 + i * 2] - new Vector3(0, .14f, 0), new Vector3(.24f, .24f, .24f)); a.localRotation = Quaternion.Euler(0, 0, 90);
            faixa[i] = CB10Pecas.Nova("cabo", transform, bala);
        }
        Encher();
        bolso = CB10Pecas.Nova("gota", transform, couro); fio = CB10Pecas.Nova("cabo", transform, bala);
        Por();
    }
    public Vector3 Bolso
    {
        get
        {
            Vector3 solto = p + Vector3.up * (1.02f + altura) - d * (.10f - vib.v), preso = p - d * 1.10f + Vector3.up * .46f;
            return solto + (preso - solto) * puxa;
        }
    }
    // ---------- chegada: desce do ceu pendurado em tres baloes, eles estouram e ele despenca, quica e se firma ----------
    public readonly Material[] balao = new Material[3]; readonly Transform[] bola = new Transform[3], linha = new Transform[3]; Transform sombra;
    bool baloes; float tomba, gira, bal; int passo;
    static readonly Vector3[] BP = { new Vector3(-.42f, 2.35f, .06f), new Vector3(.40f, 2.45f, -.05f), new Vector3(0, 2.95f, .10f) };
    void Encher()
    {
        Color[] c = { new Color(1, .34f, .52f), new Color(.30f, .72f, 1), new Color(1, .80f, .22f) };
        var fio_ = CB10Pecas.Material((Texture)null, new Color(1, .97f, .94f), .4f);
        for (int i = 0; i < 3; i++) { balao[i] = CB10Pecas.Material((Texture)null, c[i], .92f); bola[i] = CB10Pecas.Nova("gota", transform, balao[i]); linha[i] = CB10Pecas.Nova("cabo", transform, fio_); }
        sombra = CB10Pecas.Sombra(transform, new Color(.12f, .04f, .10f, .55f));
        baloes = true; altura = 7.4f;
    }
    public Vector3 Balao(int i) { return bola[i].position; }
    static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
    // k de 0 a 1; devolve 1 quando os baloes estouram, 2 quando bate no chao, 3 no quique
    public int Cair(float k)
    {
        const float E = .70f, B = .81f, Q = .93f; int ev = 0;
        if (k < E) { float x = Mathf.Clamp01(k / E); altura = Mathf.Lerp(7.4f, 1.55f, 1 - Mathf.Pow(1 - x, 1.7f)); bal = 1; tomba = 0; }
        else if (k < B)
        {
            if (passo == 0) { passo = 1; ev = 1; Estourar(); }
            float x = (k - E) / (B - E); altura = 1.55f * (1 - x * x) + .22f * 4 * x * (1 - x); bal = 0; tomba = 26 * Mathf.Sin(x * 3.1416f);
        }
        else if (k < Q)
        {
            if (passo == 1) { passo = 2; ev = 2; Bater(); Tremer(1.6f); }
            float x = (k - B) / (Q - B); altura = .38f * 4 * x * (1 - x); tomba = -13 * Mathf.Sin(x * 3.1416f);
        }
        else { if (passo == 2) { passo = 3; ev = 3; amassa.d -= 2.4f; Tremer(.8f); } altura = 0; tomba = 0; }
        if (k >= 1) { altura = 0; tomba = 0; }
        return ev;
    }
    void Estourar() { baloes = false; for (int i = 0; i < 3; i++) { bola[i].localScale = linha[i].localScale = new Vector3(.0001f, .0001f, .0001f); } }
    void Baloes()
    {
        // balanca pendurado, como um pendulo
        gira = bal * 9 * Mathf.Sin(relogio * 2.3f + p.x);
        if (sombra != null)
        {
            float s = Mathf.Lerp(1.35f, .55f, Mathf.Clamp01(altura / 6)) * (altura > 6.5f ? Mathf.Clamp01((7.4f - altura) / .9f) : 1);
            sombra.position = p + Vector3.up * .03f; s *= .62f; sombra.localScale = altura > .02f ? new Vector3(s, 1, s) : new Vector3(.0001f, .0001f, .0001f);
        }
        if (!baloes) return;
        Vector3 topo = corpo.TransformPoint(new Vector3(0, .95f, 0));
        for (int i = 0; i < 3; i++)
        {
            Vector3 b = p + Vector3.up * altura + corpo.right * (BP[i].x + .10f * Mathf.Sin(relogio * 1.9f + i * 2)) + Vector3.up * (BP[i].y + .05f * Mathf.Sin(relogio * 2.7f + i)) + d * BP[i].z;
            Vector3 q = (b - topo).normalized;
            bola[i].position = b; bola[i].rotation = Quaternion.LookRotation(Vector3.Cross(q, X).sqrMagnitude < .01f ? d : Vector3.Cross(X, q), q); bola[i].localScale = new Vector3(.37f, .46f, .37f);
            Vector3 no = i < 2 ? ponta[1 - i].position : topo;
            Vara(linha[i], no, b - q * .44f, .014f);
        }
    }
    // solta as pecas para voarem cada uma para um lado
    public List<Transform> Quebrar(Transform pai)
    {
        var r = new List<Transform>();
        for (int i = corpo.childCount - 1; i >= 0; i--) { var t = corpo.GetChild(i); t.SetParent(pai, true); r.Add(t); }
        return r;
    }
    public void Tremer(float f) { vib.d += f; }
    public void Bater() { amassa.d -= 5; }

    void Por()
    {
        float q = 1 + Mathf.Clamp(amassa.v, -.35f, .35f), some = fim < 0 ? 1 : Mathf.Clamp01(1 - fim * 3);
        corpo.position = p + Vector3.up * altura; corpo.localScale = new Vector3(2 - q, q, 2 - q) * Mathf.Max(.001f, some);
        corpo.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(-7 * puxa + vib.v * 26 + tomba - 34 * vento, 0, gira + 5 * vento * Mathf.Sin(relogio * 37));
        Baloes();
        Vector3 b = Bolso, x = X;
        for (int i = 0; i < 2; i++)
        {
            Vector3 a = ponta[i].position - corpo.up * .16f;
            Vara(faixa[i], a, b + x * ((i == 0 ? 1 : -1) * .17f), Mathf.Lerp(.040f, .026f, puxa) * some + .0005f);
        }
        bolso.position = b; bolso.rotation = Quaternion.LookRotation(d); bolso.localScale = new Vector3(.23f, .17f, .065f) * Mathf.Max(.001f, some);
        if (corda && some > .01f) { Vector3 c = Ponta(.20f + .42f * Filas()); Vara(fio, b - d * .04f, c, .030f); }
        else fio.localScale = new Vector3(.0001f, .0001f, .0001f);
    }
    int Filas() { int m = 1; foreach (var g in gente) if (!g.vitima) m = Mathf.Max(m, g.fila + 1); return m; }
    // ponto da corda, a uma distancia do bolso
    Vector3 Ponta(float s) { return Bolso - d * s - Vector3.up * (.10f * s); }

    // lugar de cada um atras do bolso, dois a dois
    public Vector3 Lugar(Puxador g) { Vector3 v = Bolso - d * (.42f + .42f * g.fila) + X * (.25f * g.lado); v.y = p.y; return v; }

    void LateUpdate()
    {
        float dt = Mathf.Min(.05f, Time.deltaTime);
        if (dt <= 0) return;
        relogio += dt; if (fim >= 0) fim += dt;
        vib.Passo(0, 5.5f, .09f, dt); amassa.Passo(0, 3.2f, .22f, dt);
        Por();
        foreach (var g in gente)
        {
            if (g.solto || g.d == null || g.p.CakeModel == null) continue;
            if (g.raiz != g.p.CakeModel.transform) g.Achar();
            if (g.meio == null) continue;
            Quaternion R = g.raiz.rotation;
            // o corpo joga o peso para tras a cada puxao
            float a = g.vitima ? -14 * puxa : -(10 + 20 * g.forca) * g.inclina;
            g.meio.rotation = R * Quaternion.Euler(a, 0, g.vitima ? 5 * Mathf.Sin(relogio * 31) * puxa : 3 * Mathf.Sin(relogio * 27 + g.fila) * g.forca) * Quaternion.Inverse(R) * g.meio.rotation;
            if (g.inclina < .05f || g.ar[0] == null || g.al[0] == null || g.ar[2] == null || g.al[2] == null) continue;
            Vector3 onde, k = d, hr, hl;
            if (g.vitima) { hr = Bolso + X * .17f + Vector3.up * .03f; hl = Bolso - X * .17f + Vector3.up * .03f; k = Vector3.up; }      // segura nas faixas
            else
            {
                float s = Vector3.Dot(Bolso - g.raiz.position, d);
                hr = Ponta(Mathf.Max(.08f, s - .17f)); hl = Ponta(Mathf.Max(.08f, s - .05f));
            }
            CB10Braco.Resolver(g.raiz, g.ar[0], g.ar[1], g.ar[2], g.dr, hr, k, g.inclina, out onde);
            CB10Braco.Resolver(g.raiz, g.al[0], g.al[1], g.al[2], g.dl, hl, k, g.inclina, out onde, true);
        }
    }

    // ---------- tirar e devolver o controle ----------
    public void Prender(TastyPlayerInfo q, bool vitima, int k)
    {
        var g = new Puxador { p = q, d = q.PlayerDataModule, vitima = vitima, lado = k % 2 == 0 ? 1 : -1, fila = k / 2 };
        g.de = g.d.transform.position; g.gira0 = g.d.transform.rotation;
        gente.Add(g);
        g.d.SetNavigationActive(false);
        g.d.MovementController.DisableAgent(); g.d.MovementController.DisableOrientation();
        if (g.d.NavMeshRigidbody != null) g.d.NavMeshRigidbody.ForceDisable = true;
        if (g.d.Hittable != null) g.d.Hittable.AddInvincibility();
        if (g.d.AttackLauncher != null) g.d.AttackLauncher.DisableAttack();
    }
    public static void Largar(Puxador g)
    {
        if (g.solto) return;
        g.solto = true;
        if (g.d == null) return;
        try
        {
            Vector3 v = g.d.transform.position; v.y = 0; NavMeshHit h;
            if (NavMesh.SamplePosition(v, out h, 3f, -1)) v = h.position;
            Vector3 f = g.d.transform.forward; f.y = 0; var r = Quaternion.LookRotation(f.sqrMagnitude < .01f ? Vector3.back : f.normalized);
            g.d.transform.position = v; g.d.transform.rotation = r;
            g.d.MovementController.EnableAgent();
            g.d.Teleport(v, r);
            g.d.MovementController.EnableOrientation();
            if (g.d.NavMeshRigidbody != null) g.d.NavMeshRigidbody.ForceDisable = false;
            if (g.d.Hittable != null) g.d.Hittable.RemoveInvincibility();
            if (g.d.AttackLauncher != null) g.d.AttackLauncher.EnableAttack();
            g.d.SetNavigationActive(true);
        }
        catch (Exception e) { CB10.Aviso("Estilingue: ao soltar: " + e.Message); }
    }
    public void LargarTodos() { foreach (var g in gente) Largar(g); }
    void OnDestroy() { LargarTodos(); }
}
