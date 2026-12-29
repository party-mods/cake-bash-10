using System.Collections.Generic;
using System;
using UnityEngine;

// mola amortecida: da peso e balanco aos movimentos
public struct CB10Mola
{
    public float v, d;
    public float Passo(float alvo, float freq, float amort, float dt)
    {
        float w = freq * 6.2832f, a = (alvo - v) * w * w - d * 2 * amort * w;
        d += a * dt; v += d * dt;
        return v;
    }
}

// mao com cinco dedos dobraveis; a malha e deformada a cada quadro
public class CB10Mao
{
    // base, direcao, falange 1, falange 2 (iguais aos usados para modelar)
    static readonly Vector3[] B = { new Vector3(-.44f, 0, -.80f), new Vector3(-.15f, .03f, -.93f), new Vector3(.15f, .03f, -.94f), new Vector3(.44f, 0, -.84f), new Vector3(.50f, -.06f, -.42f) };
    static readonly Vector3[] D = { new Vector3(-.13f, -.03f, -1).normalized, new Vector3(-.04f, -.03f, -1).normalized, new Vector3(.04f, -.03f, -1).normalized, new Vector3(.13f, -.03f, -1).normalized, new Vector3(.72f, -.10f, -.68f).normalized };
    static readonly float[] L1 = { .36f, .44f, .44f, .40f, .38f }, L2 = { .34f, .40f, .40f, .36f, .32f };
    public static readonly float[] ABERTA = { -8, -4, 9, -10, -4, 3, -10, -4, -3, -8, -4, -9, -4, 0, 0 }, DESCANSO = { 16, 24, 5, 12, 20, 2, 12, 20, -2, 14, 22, -5, 8, 8, 0 },
        PINCA = { 62, 50, 2, 60, 48, 0, 58, 46, 0, 54, 44, -2, 40, 22, 0 }, PUNHO = { 32, 84, 4, 42, 82, 1, 40, 84, -1, 30, 84, -4, -6, 14, 14 };
    public Transform go;
    readonly Mesh m;
    readonly Vector3[] v0, n0, v1, n1;
    readonly int[] dedo;
    readonly float[] w1, w2;
    readonly CB10Mola[] mola = new CB10Mola[15];
    readonly bool espelho;

    static float Suave(float x) { x = x < 0 ? 0 : x > 1 ? 1 : x; return x * x * (3 - 2 * x); }
    public CB10Mao(Transform t, Mesh molde, bool esq)
    {
        go = t; espelho = esq;
        v0 = molde.vertices; n0 = molde.normals;
        int n = v0.Length;
        v1 = new Vector3[n]; n1 = new Vector3[n]; dedo = new int[n]; w1 = new float[n]; w2 = new float[n];
        for (int k = 0; k < n; k++)
        {
            float melhor = 99, s = 0;
            for (int i = 0; i < 5; i++)
            {
                Vector3 q = v0[k] - B[i];
                float x = Vector3.Dot(q, D[i]), y = x < 0 ? 0 : x > L1[i] + L2[i] ? L1[i] + L2[i] : x, d = (q - D[i] * y).magnitude;
                if (d < melhor) { melhor = d; dedo[k] = i; s = x; }
            }
            w1[k] = melhor > .30f ? 0 : Suave((s + .13f) / .26f);
            w2[k] = Suave((s - L1[dedo[k]] + .12f) / .24f);
        }
        var tr = molde.triangles;
        if (esq) for (int k = 0; k < tr.Length; k += 3) { int a = tr[k]; tr[k] = tr[k + 1]; tr[k + 1] = a; }
        m = new Mesh();
        m.MarkDynamic();
        m.vertices = v0; m.normals = n0; m.uv = molde.uv; m.triangles = tr;
        m.RecalculateTangents();
        m.bounds = new Bounds(Vector3.zero, new Vector3(5, 5, 5));
        t.GetComponent<MeshFilter>().sharedMesh = m;
        for (int i = 0; i < 15; i++) mola[i].v = DESCANSO[i];
    }
    // cada dedo chega um pouco depois do vizinho
    public void Pose(float[] a, float[] b, float k, float rapidez, float dt, float batuca, float tempo)
    {
        for (int i = 0; i < 15; i++)
        {
            float x = a[i] + (b[i] - a[i]) * k;
            if (batuca > 0 && i % 3 == 0 && i < 12) { float s = Mathf.Sin(tempo * 9f - (3 - i / 3) * .85f); if (s > 0) x -= 34 * batuca * s * s; }
            mola[i].Passo(x, rapidez * (1 - .07f * (i / 3)), .62f, dt);
        }
    }
    public void Mexe(int dedo, float graus) { mola[dedo * 3].v += graus * .25f; }
    public void Deformar()
    {
        var q1 = new Quaternion[5]; var q2 = new Quaternion[5]; var j = new Vector3[5]; var j1 = new Vector3[5];
        for (int i = 0; i < 5; i++)
        {
            Vector3 eixo = i < 4 ? new Vector3(-1, 0, 0) : Vector3.Cross(D[4], new Vector3(-.35f, -.85f, -.1f)).normalized;
            q1[i] = Quaternion.AngleAxis(mola[i * 3 + 2].v, Vector3.up) * Quaternion.AngleAxis(mola[i * 3].v, eixo);
            q2[i] = q1[i] * Quaternion.AngleAxis(mola[i * 3 + 1].v, eixo);
            j[i] = B[i] + D[i] * L1[i];
            j1[i] = B[i] + q1[i] * (j[i] - B[i]);
        }
        for (int k = 0; k < v0.Length; k++)
        {
            float a = w1[k];
            Vector3 p = v0[k], n = n0[k];
            if (a > 0)
            {
                int i = dedo[k];
                float b = w2[k];
                Vector3 p1 = B[i] + q1[i] * (p - B[i]), h = q1[i] * n;
                if (b > 0) { p1 += (j1[i] + q2[i] * (p - j[i]) - p1) * b; h += (q2[i] * n - h) * b; }
                p += (p1 - p) * a; n += (h - n) * a;
            }
            if (espelho) { p.x = -p.x; n.x = -n.x; }
            v1[k] = p; n1[k] = n;
        }
        m.vertices = v1; m.normals = n1;
    }
    // distancia do punho ate o ponto mais baixo da mao, ja com os dedos dobrados
    public float Alcance()
    {
        Vector3 y = Quaternion.Inverse(go.rotation) * Vector3.up;
        float r = 0;
        for (int k = 0; k < v1.Length; k++) { float q = y.x * v1[k].x + y.y * v1[k].y + y.z * v1[k].z; if (q < r) r = q; }
        return -r * go.localScale.x;
    }
    // anota no pano a altura da pele logo acima de cada ponto
    public void Teto(float[] teto, int nx, int nz, float x0, float z0, float px, float pz)
    {
        Quaternion q = go.rotation; Vector3 p = go.position; float e = go.localScale.x;
        for (int k = 0; k < v1.Length; k++)
        {
            Vector3 w = p + q * (v1[k] * e);
            int a = Mathf.FloorToInt((w.x - x0) / px), b = Mathf.FloorToInt((w.z - z0) / pz);
            for (int j = b - 1; j <= b + 2; j++) for (int i = a - 1; i <= a + 2; i++)
                    if (i >= 0 && i < nx && j >= 0 && j < nz && w.y < teto[j * nx + i]) teto[j * nx + i] = w.y;
        }
    }
}

// o chefe comilao inteiro: tronco, cabeca, bracos com cotovelo, maos e garfo.
// direita dele (esquerda da tela) puxa a toalha; a esquerda dele segura o garfo
public class CB10Boneco
{
    public const float E = .86f, FE = E * 1.12f, OSSO = 2.3f * E, PONTA = 2.62f * FE, CABO = .95f * FE;     // do punho ate os dentes e ate a ponta do cabo
    static readonly Vector3 PEGA = new Vector3(0, -.35f, -.85f) * E;
    public float piso, cx, zMesa = 3.45f, vel, perto, olhar;      // entradas
    public float parede = -99, paredeZ = 3.60f;      // canto da vitrine da padaria: nada dele pode passar de x para a esquerda enquanto estiver com z na frente dela
    public bool fim, mastigando, comendo;
    public float puxo = 1, agarra;                 // saidas: tranco da toalha e quanto a mao esta segurando
    public float mira { get { return fase == 1 ? Mathf.Clamp01(tm / .85f) : 1; } }     // quanto falta para o garfo travar no lugar
    public float tempo { get { return tm; } }
    float folga = .3f, fogeAlvo, recuaAlvo; CB10Mola foge, recua;
    public float cruza;       // quanto o garfo entra na cabeca (negativo = livre)
    public Vector3 maoPano, ponta, dirGarfo = Vector3.up, boca, golpe;
    public bool livre = true, mirando, bateu, mordeu, pegou;
    public int fase;
    Transform cabeca, queixo, tronco, garfo, palE, palD, chapeu, bigode, sobE, sobD;
    readonly Transform[] ante = new Transform[2], braco = new Transform[2];
    readonly CB10Mao[] mao = new CB10Mao[2];
    readonly Vector3[] pulso = new Vector3[2], cotov = new Vector3[2];
    CB10Mola mx, my, mz, mPitch, mYaw, mRoll, cPitch, cYaw, cRoll, mAbre, treme, oz, oy, ox, hP, hR, hS, bR, bY, sY, sR;
    float riso, mastTempo, engole;
    float rel, ciclo, tm, pisca = 2f, humor, frustra;
    Vector3 g0, d0, pegaG;
    Transform alvo;
    float zGarra;

    static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
    static float Entra(float x) { x = Mathf.Clamp01(x); return x * x * x; }

    public void Montar(Func<string, Transform> parte, Mesh moldeMao)
    {
        cabeca = parte("chef_cima"); queixo = parte("chef_baixo"); tronco = parte("chef_corpo"); chapeu = parte("chef_chapeu"); bigode = parte("chef_bigode"); sobE = parte("chef_sobr_e"); sobD = parte("chef_sobr_d"); garfo = parte("garfochef");
        Afinar(garfo, .55f, 1.6f); Pontas(garfo.GetComponent<MeshFilter>().sharedMesh.vertices);
        palE = parte("chef_palpebra"); palD = parte("chef_palpebra");
        for (int i = 0; i < 2; i++) { ante[i] = parte("chef_ante"); braco[i] = parte("chef_braco"); mao[i] = new CB10Mao(parte("chef_mao"), moldeMao, i == 1); }
        foreach (var t in new[] { cabeca, queixo, tronco, chapeu, bigode, sobE, sobD, ante[0], ante[1], braco[0], braco[1], mao[0].go, mao[1].go }) t.localScale = new Vector3(E, E, E);
        garfo.localScale = cozinha ? new Vector3(.0001f, .0001f, .0001f) : new Vector3(FE, FE, FE);
        if (cozinha) { faca = parte("chef_faca"); Afinar(faca, .68f, .95f); faca.localScale = new Vector3(FE, FE, FE); gF = tabua + new Vector3(.1f, .8f, 1.4f); gE = new Vector3(cx + 2, piso + 1.2f, zMesa); }
        mx.v = olhar = cx;
        pegaG = RepousoGarfo(); dirGarfo = DirRepouso();
        ox.v = cx - 2.1f; oy.v = .42f; oz.v = zMesa + .5f;
        cotov[0] = new Vector3(cx - 2.8f, piso + 1, 5); cotov[1] = new Vector3(cx + 2.8f, piso + 1, 5);
        for (int i = 0; i < 60; i++) Passo(1 / 60f);
    }

    // o cabo fica roliço onde a mao segura, para caber dentro dos dedos fechados
    // cabo da faca dos doces: bem mais fino, para a maozinha fechar em volta
    static Mesh facaFina;
    public static void FacaFina(Transform t)
    {
        var f = t.GetComponent<MeshFilter>();
        if (facaFina == null)
        {
            facaFina = UnityEngine.Object.Instantiate(f.sharedMesh); var v = facaFina.vertices;
            for (int i = 0; i < v.Length; i++) { float z = .5f + .5f * S((v[i].y - .22f) / .3f); v[i].x *= z; v[i].z *= z; }
            facaFina.vertices = v; UnityEngine.Object.DontDestroyOnLoad(facaFina);
        }
        f.sharedMesh = facaFina;
    }
    static void Afinar(Transform t, float largura, float grossura)
    {
        var f = t.GetComponent<MeshFilter>(); var m = UnityEngine.Object.Instantiate(f.sharedMesh); var v = m.vertices;
        for (int i = 0; i < v.Length; i++)
        {
            float u = S((Mathf.Abs(v[i].y) * 1.12f - .55f) / .35f);
            v[i].z *= largura + (1 - largura) * u; v[i].x *= grossura + (1 - grossura) * u;
        }
        m.vertices = v; f.sharedMesh = m;
    }

    // pontos mais salientes do garfo: a curva dos dentes nao pode passar do tampo da mesa
    Vector3[] saliente;
    void Pontas(Vector3[] v)
    {
        var r = new List<Vector3>();
        for (int i = 0; i < 26; i++)
        {
            float y = i < 24 ? new[] { 0f, .8f, 2f }[i / 8] : i == 24 ? 9 : -9, a = i * .7854f; var d = new Vector3(Mathf.Cos(a), y, Mathf.Sin(a)); int m = 0;
            for (int k = 1; k < v.Length; k++) if (Vector3.Dot(v[k], d) > Vector3.Dot(v[m], d)) m = k;
            if (!r.Contains(v[m])) r.Add(v[m]);
        }
        saliente = r.ToArray();
    }
    static Quaternion GiroGarfo(Vector3 dir) { Vector3 l = Vector3.Cross(dir, new Vector3(0, .35f, -1)); return Quaternion.LookRotation(l.sqrMagnitude < .01f ? Vector3.right : l.normalized, dir); }
    // quanto subir para nada ficar abaixo do tampo; so a pontinha entra no pano
    float Sobra(Vector3 onde, Vector3 dir)
    {
        var q = GiroGarfo(dir); float y = 99;
        for (int i = 0; i < saliente.Length; i++) y = Mathf.Min(y, onde.y + (q * (saliente[i] * FE)).y);
        return Mathf.Max(0, piso + .004f - y);
    }

    Vector3 RepousoGarfo()
    {
        // de tempos em tempos bate duas vezes o punho na mesa, com fome
        float c = Mathf.Repeat(rel, 3.4f), toc = c < .62f && !fim ? Mathf.Abs(Mathf.Sin(c / .31f * 3.1416f)) : 0;
        return new Vector3(mx.v + 2.25f, piso + CABO + .05f + .30f * toc + .02f * Mathf.Sin(rel * 2.3f), zMesa - .35f);
    }
    Vector3 DirRepouso() { return new Vector3(.10f + .05f * Mathf.Sin(rel * 2.1f), 1, -.10f + .06f * Mathf.Sin(rel * 1.7f)).normalized; }

    public void Atacar(Transform quem)
    {
        if (!livre) return;
        livre = false; mirando = true; pegou = mordeu = false; alvo = quem; golpe = quem.position; golpe.y = piso; fase = 1; tm = 0; g0 = pegaG; d0 = dirGarfo;
    }
    // direcao do garfo para cair em cima do alvo: mais deitado quando o alvo esta longe
    Vector3 DirGolpe()
    {
        float k = Mathf.InverseLerp(2.1f, -2.2f, golpe.z), a = Mathf.Lerp(64, 34, k) * .0174533f;
        Vector3 h = new Vector3(golpe.x - (mx.v + 1.9f), 0, golpe.z - (zMesa + 1.8f)).normalized;
        return new Vector3(h.x * Mathf.Cos(a), -Mathf.Sin(a), h.z * Mathf.Cos(a));
    }

    public void Passo(float dt)
    {
        for (int n = Mathf.Max(1, Mathf.CeilToInt(dt * 90)), i = 0; i < n; i++) Sub(dt / n);
        mao[0].Deformar(); mao[1].Deformar();
        if (cozinha) return;
        // os dedos encostam no pano sem atravessar
        folga = mao[0].Alcance();
        for (int i = 0; i < 2; i++)
        {
            float falta = piso + .05f + (i == 0 ? folga : mao[1].Alcance()) - mao[i].go.position.y;
            if (falta > 0 && (i == 0 || fase == 0)) mao[i].go.position += Vector3.up * falta;
        }
    }
    public void Teto(float[] teto, int nx, int nz, float x0, float z0, float px, float pz) { mao[0].Teto(teto, nx, nz, x0, z0, px, pz); mao[1].Teto(teto, nx, nz, x0, z0, px, pz); }

    void Sub(float dt)
    {
        if (cozinha) { SubCozinha(dt); return; }
        rel += dt;
        // ---------- mao que puxa a toalha ----------
        bool puxa = vel > .25f && !fim;
        float inclinaP = 0, rolaP = 0;
        float xm = mx.v - 1.95f;
        if (puxa)
        {
            float T = Mathf.Max(.44f, 2.6f / vel), pr = Mathf.Max(1, .80f / T), des = vel * .714f * T, zf = zMesa + .42f, zi = zf - des;
            ciclo += dt / T;
            if (ciclo >= 1) ciclo -= 1;
            float u = ciclo, yb = .40f * E;
            if (u < .34f)
            {
                // solta, estica o braco e vai buscar mais pano
                float k = S(u / .34f);
                ox.Passo(xm + .10f, 3.6f * pr, .75f, dt); oz.Passo(Mathf.Lerp(zf, zi - .12f, k), 5f * pr, .8f, dt); oy.Passo(yb + .52f * Mathf.Sin(k * 3.1416f) + .02f, 4.5f * pr, .8f, dt);
                agarra = Mathf.Max(0, agarra - dt * 7f * pr);
                mao[0].Pose(CB10Mao.PINCA, CB10Mao.ABERTA, S(u / .12f), 5.5f * pr, dt, 0, 0);
                inclinaP = -.9f * k; puxo = .5f;
                zGarra = oz.v;
            }
            else if (u < .46f)
            {
                // fecha os dedos no pano
                float k = (u - .34f) / .12f;
                oz.Passo(zi, 6f * pr, .9f, dt); oy.Passo(yb - .05f, 6f * pr, .9f, dt); ox.Passo(xm + .10f, 3.6f * pr, .75f, dt);
                agarra = S(k);
                mao[0].Pose(CB10Mao.ABERTA, CB10Mao.PINCA, S(k * 1.4f), 7f * pr, dt, 0, 0);
                inclinaP = -.9f; puxo = .5f;
                zGarra = oz.v;
            }
            else if (u < .88f)
            {
                // puxa: a mao anda junto com o pano e o corpo vai para tras
                float k = (u - .46f) / .42f, f = S(k / .15f) * S((1 - k) / .15f);
                puxo = .5f + 1.4f * f;
                zGarra += vel * puxo * dt;
                oz.v = Mathf.Min(zGarra, zf + .25f); oz.d = vel * puxo;
                oy.Passo(yb + .02f + .10f * k, 5f * pr, .9f, dt); ox.Passo(xm - .12f * k, 3f * pr, .8f, dt);
                agarra = 1;
                mao[0].Pose(CB10Mao.PINCA, CB10Mao.PUNHO, .35f * f, 7f * pr, dt, 0, 0);
                inclinaP = Mathf.Lerp(-.7f, 1.0f, S(k * 1.3f)); rolaP = S(k * 1.5f);
            }
            else
            {
                puxo = .5f;
                agarra = Mathf.Max(0, agarra - dt * 5f * pr);
                oz.Passo(zf, 4f * pr, .8f, dt); oy.Passo(yb + .12f, 4f * pr, .8f, dt); ox.Passo(xm, 3f * pr, .8f, dt);
                mao[0].Pose(CB10Mao.PINCA, CB10Mao.ABERTA, S((u - .88f) / .08f), 5f * pr, dt, 0, 0);
                inclinaP = .6f;
            }
        }
        else
        {
            // esperando: tamborila os dedos na mesa
            puxo = 1; ciclo = 0; agarra = Mathf.Max(0, agarra - dt * 4);
            ox.Passo(xm, 2.5f, .8f, dt); oy.Passo(.30f * E, 3f, .8f, dt); oz.Passo(zMesa + .35f, 2.5f, .8f, dt);
            float ritmo = Mathf.Repeat(rel, 2.6f) < 1.9f ? 1 : 0;
            mao[0].Pose(CB10Mao.DESCANSO, CB10Mao.DESCANSO, 0, 6f, dt, ritmo, rel);
        }

        // ---------- garfo ----------
        float inclinaG = 0, giraG = 0, avanca = 0, sobe = 0;
        Vector3 rg = RepousoGarfo(), rd = DirRepouso();
        if (fase == 0) { float k = 1 - Mathf.Exp(-dt * 9); pegaG = Vector3.Lerp(pegaG, rg, k); dirGarfo = Vector3.Slerp(dirGarfo, rd, k).normalized; }
        else
        {
            tm += dt;
            Vector3 dg = DirGolpe();
            float longe = Mathf.InverseLerp(1.4f, -2.2f, golpe.z);
            Vector3 alto = golpe - dg * (PONTA + 1.25f + .3f * longe) + Vector3.up * .75f;
            Vector3 chao = golpe - dg * (PONTA - .07f);
            if (fase == 1)
            {
                if (tm < .85f && alvo != null)
                {
                    Vector3 a = alvo.position;
                    a.x = Mathf.Clamp(a.x, cx - 3.5f, cx + 3.5f); a.z = Mathf.Clamp(a.z, -2.2f, 2.1f); a.y = piso;
                    golpe = Vector3.Lerp(golpe, a, 1 - Mathf.Exp(-dt * 7));
                }
                float k = S(tm / .62f), arco = Mathf.Sin(Mathf.Clamp01(tm / .62f) * 3.1416f);
                Vector3 tras = alto + new Vector3(0, .10f, .25f) * S((tm - .95f) / .3f);    // recua um tico antes de descer
                pegaG = Vector3.Lerp(g0, tras, k) + new Vector3(.45f, .55f, .25f) * arco;
                pegaG += new Vector3(Mathf.Sin(rel * 31), Mathf.Sin(rel * 37), 0) * .012f * S((tm - .7f) / .3f);
                dirGarfo = Vector3.Slerp(d0, dg, S((tm - .12f) / .58f)).normalized;
                inclinaG = 1.1f * k; giraG = -8 * k; sobe = .25f * k;
                if (tm > 1.25f) { fase = 2; tm = 0; g0 = pegaG; d0 = dirGarfo; }
            }
            else if (fase == 2)
            {
                float k = Entra(tm / .15f);
                pegaG = Vector3.Lerp(g0, chao, k); dirGarfo = Vector3.Slerp(d0, dg, k).normalized;
                inclinaG = -1.6f; avanca = 1.7f * longe + .25f; sobe = .35f * longe; giraG = 7;
                if (tm >= .15f) { fase = 3; tm = 0; bateu = true; mirando = false; treme.v = 0; treme.d = 95; g0 = pegaG = chao; d0 = dg; }
            }
            else if (fase == 3)
            {
                // garfo fincado balancando
                treme.Passo(0, 9f, .13f, dt);
                pegaG = chao;
                dirGarfo = (Quaternion.AngleAxis(treme.v, Vector3.right) * dg).normalized;
                pegaG = golpe - dirGarfo * (PONTA - .07f);
                inclinaG = -1.3f; avanca = 1.7f * longe + .2f; sobe = .3f * longe; giraG = 6;
                if (tm > .34f) { fase = pegou ? 4 : 6; tm = 0; g0 = pegaG; d0 = dirGarfo; frustra = pegou ? 0 : 1; }
            }
            else if (fase == 4)
            {
                // leva o espetado ate a boca
                float k = S(tm / .60f);
                Vector3 db = (new Vector3(-.80f, .22f, .55f)).normalized, gb = boca - db * (PONTA - .15f);
                pegaG = Vector3.Lerp(g0, gb, k) + new Vector3(.25f, .9f, -.35f) * Mathf.Sin(k * 3.1416f);
                dirGarfo = Vector3.Slerp(Vector3.Slerp(d0, new Vector3(-.25f, .9f, -.35f).normalized, S(k * 1.7f)), db, S(k * 1.5f - .5f)).normalized;
                inclinaG = .3f * k; giraG = 5 * k;
                if (tm >= .62f) { fase = 5; tm = 0; mordeu = true; }
            }
            else if (fase == 5)
            {
                // puxa o garfo limpo para fora da boca
                Vector3 db = (new Vector3(-.80f, .22f, .55f)).normalized;
                float k = S((tm - .12f) / .30f);
                pegaG = boca - db * (PONTA - .15f + 1.1f * k); dirGarfo = db;
                giraG = -5 * k;
                if (tm > .42f) { fase = 6; tm = 0; g0 = pegaG; d0 = dirGarfo; }
            }
            else
            {
                float k = S(tm / .70f);
                pegaG = Vector3.Lerp(g0, rg, k) + new Vector3(.35f, .75f, 0) * Mathf.Sin(k * 3.1416f);
                dirGarfo = Vector3.Slerp(d0, rd, S(k * 1.25f)).normalized;
                if (tm >= .70f) { fase = 0; livre = true; }
            }
        }
        frustra = Mathf.Max(0, frustra - dt / .9f);

        Corpo(dt, inclinaP, rolaP, inclinaG, giraG, avanca, sobe);

        // ---------- bracos ----------
        // direita dele: a palma acompanha o antebraco, com a ponta dos dedos no pano
        Vector3 fr = pulso[0] - cotov[0]; fr.y *= .25f; fr = fr.normalized;
        Vector3 dedos = (new Vector3(fr.x * .45f, 0, -1).normalized + Vector3.down * (.10f + .28f * agarra + .25f * Mathf.Max(0, oy.v - .5f))).normalized;
        Quaternion qm = Quaternion.LookRotation(-dedos, new Vector3(-.12f, 1, 0));
        float toca = folga + .055f, yp = Mathf.Lerp(Mathf.Max(oy.v, toca), toca, agarra * .85f);
        pulso[0] = new Vector3(ox.v, piso + yp, oz.v);
        mao[0].go.rotation = qm;
        maoPano = pulso[0] + qm * (new Vector3(0, -.25f, -1.25f) * E);
        Braco(0, new Vector3(-1f, .50f, .20f));
        mao[0].go.position = pulso[0];

        // esquerda dele: o garfo atravessa a palma
        pegaG.y += Sobra(pegaG, dirGarfo);
        Vector3 fg = (pulso[1] - cotov[1]).normalized;
        fg = fg - dirGarfo * Vector3.Dot(fg, dirGarfo);
        fg = fg.sqrMagnitude < .02f ? new Vector3(-1, 0, 0) : fg.normalized;
        Quaternion qg = Quaternion.LookRotation(-fg, Vector3.Cross(fg, dirGarfo));
        pulso[1] = pegaG - qg * PEGA;
        Vector3 quis = pulso[1];
        Braco(1, new Vector3(1.0f, fase == 0 ? .55f : .45f, .15f));
        pegaG += pulso[1] - quis;      // se o braco nao alcanca, o garfo fica com a mao
        { float so = Sobra(pegaG, dirGarfo); pegaG.y += so; pulso[1].y += so; }
        mao[1].go.position = pulso[1]; mao[1].go.rotation = qg;
        // segura firme; de vez em quando reajusta os dedos no cabo
        float solta = fase == 0 ? Mathf.Clamp01(Mathf.Sin(rel * 1.9f) * 3 - 2) * .30f : fase == 1 && tm > .62f && tm < .95f ? .28f : 0;
        mao[1].Pose(CB10Mao.PUNHO, CB10Mao.DESCANSO, solta, 6f, dt, 0, 0);
        garfo.position = pegaG;
        garfo.rotation = GiroGarfo(dirGarfo);
        ponta = pegaG + dirGarfo * PONTA;
    }

    void Corpo(float dt, float inclinaP, float rolaP, float inclinaG, float giraG, float avanca, float sobe)
    {
        // ---------- tronco ----------
        mx.Passo(cozinha ? cx + .10f * Mathf.Sin(compasso * 3.14159f) : Mathf.Clamp(olhar, cx - 1.35f, cx + 1.35f), .75f, .85f, dt);
        float ar = Mathf.Sin(rel * 2.2f);
        // engole e da risada depois de comer
        if (mastigando) mastTempo += dt; else { if (mastTempo > .9f) { riso = 1; engole = 1; } mastTempo = 0; }
        riso = Mathf.Max(0, riso - dt / 1.1f); engole = Mathf.Max(0, engole - dt * 4);
        float ha = riso > 0 ? Mathf.Abs(Mathf.Sin(rel * 15f)) * S(riso * 3) : 0;
        mz.Passo(.22f * inclinaP - avanca + .10f * inclinaG - .30f * perto, avanca > 0 ? 3.6f : 1.9f, .62f, dt);
        my.Passo(sobe + .035f * ar + .09f * ha - .10f * Mathf.Sin(engole * 3.1416f) + (mastigando ? .03f * Mathf.Sin(rel * 13f) : 0), 2.4f, .6f, dt);
        mPitch.Passo(5f * inclinaP + 7f * inclinaG, 2.6f, .55f, dt);
        mYaw.Passo(giraG + 3.5f * rolaP, 2.2f, .6f, dt);
        mRoll.Passo(2.6f * rolaP + 1.2f * Mathf.Sin(rel * 1.1f), 2f, .6f, dt);
        Quaternion qt = Quaternion.Euler(mPitch.v, mYaw.v, mRoll.v);
        foge.Passo(fogeAlvo, 3.4f, .8f, dt); recua.Passo(recuaAlvo, 3.4f, .8f, dt);
        qt = qt * Quaternion.Euler(0, 0, 5f * foge.v);
        Vector3 cintura = new Vector3(mx.v - foge.v, piso + 2.0f - 3.4f * E + my.v, zMesa + 1.75f + mz.v + recua.v), pt = cintura + qt * (new Vector3(0, 3.4f, -.55f) * E);
        tronco.position = pt; tronco.rotation = qt;

        // ---------- cabeca: chega um pouco depois do tronco e olha para o alvo ----------
        float ax = cozinha ? tabua.x + (falta[0] > 1 && falta[1] > 1 && falta[2] > 1 ? 1.5f : 0) : mirando ? golpe.x : olhar, yaw = Mathf.Clamp((mx.v - ax) * -7f, -20, 20) * -1;
        if (frustra > 0) yaw += 16 * Mathf.Sin(frustra * 19f) * frustra;
        cYaw.Passo(-yaw - mYaw.v * .5f, 2.4f, .6f, dt);
        cPitch.Passo(9f * S(riso * 3) * (riso > 0 ? 1 : 0) - mPitch.v * .55f - (mirando ? 5 : 2) + (mastigando ? 2.2f * Mathf.Sin(rel * 13f + 1) : 0), 2.6f, .5f, dt);
        cRoll.Passo(-mRoll.v * .8f + 2.6f * Mathf.Sin(rel * 1.3f) + (mastigando ? 3f * Mathf.Sin(rel * 6.5f) : 0), 1.8f, .55f, dt);
        Quaternion qc = qt * Quaternion.Euler(cPitch.v, cYaw.v, cRoll.v);
        Vector3 pc = pt + qt * (new Vector3(0, -1.0f, .1f) * E) + qc * (new Vector3(0, 1.0f, -.1f) * E);

        // ---------- vidro da vitrine: o corpo recua para tras dele antes de encostar ----------
        if (parede > -50)
        {
            // desvia para a direita ate onde da e so o resto vira recuo
            Vector3 quadril = pt - qt * (new Vector3(0, 1.4f, 0) * E);
            float dx = Mathf.Max(Lado(pc, 2.02f, 2.30f), Lado(quadril, 2.05f, 1.75f)) * TW; pt.x += dx; pc.x += dx; quadril.x += dx;
            float dz = Mathf.Max(Atras(pc, 2.02f, 2.30f), Atras(quadril, 2.05f, 1.75f));
            pt.z += dz; pc.z += dz; tronco.position = pt;
        }

        // a cabeca sai da frente do punho e do cabo do garfo
        fogeAlvo = recuaAlvo = 0;
        if (!cozinha && fase != 4 && fase != 5)
        {
            const float R = 1.95f * E + .30f;
            Vector3 c = pc + qc * (new Vector3(0, .35f, -.1f) * E), a = pegaG - dirGarfo * (CABO + .1f), ab_ = dirGarfo * (CABO + 1.0f);
            Vector3 p = a + ab_ * Mathf.Clamp01(Vector3.Dot(c - a, ab_) / ab_.sqrMagnitude);
            float dy = (p.y - c.y) * .9f, dz = p.z - c.z, falta_ = Mathf.Sqrt(Mathf.Max(0, R * R - dy * dy - dz * dz)) - (p.x - c.x);
            cruza = R - .30f - Mathf.Sqrt(dy * dy + dz * dz + (p.x - c.x) * (p.x - c.x));
            fogeAlvo = Mathf.Clamp(foge.v + falta_, 0, 1.7f);
            // alvo do lado esquerdo: o braco cruza na frente, entao o corpo fica atras dele
            float dx = p.x - c.x, atras = Mathf.Sqrt(Mathf.Max(0, R * R - dy * dy - dx * dx)) - (c.z - p.z);
            recuaAlvo = Mathf.Clamp(recua.v + atras, 0, 1.6f) * Mathf.Clamp01((foge.v + falta_ - 1.0f) / .7f);
            if (fase == 1 && tm > .7f) { float e = Mathf.Clamp01((cx + 1.4f - golpe.x) / 2.2f); fogeAlvo = Mathf.Max(fogeAlvo, .75f + .9f * e); recuaAlvo = Mathf.Max(recuaAlvo, .9f * e); }
        }
        float quer = .10f + .45f * perto + .04f * ar;
        if (fase == 4) quer = Mathf.Lerp(.25f, 1.05f, S(tm / .4f)); else if (comendo) quer = 1.05f; else if (fase == 5 && tm < .14f) quer = 0;
        else if (riso > .15f) quer = .30f + .30f * ha; else if (mastigando) quer = .20f * (1 + Mathf.Sin(rel * 13f)) * .8f; else if (cozinha) quer = .16f + (.20f + .22f * alegria) * Mathf.Exp(-Mathf.Repeat(compasso, 1) * 4f); else if (mirando) quer = .50f; else if (frustra > .1f) quer = .12f;
        mAbre.Passo(quer, comendo || fase >= 4 ? 5.5f : 3.4f, .68f, dt);
        float ab = Mathf.Clamp(mAbre.v, 0, 1.15f), g = .50f * ab;
        cabeca.position = pc + qc * new Vector3(0, 1.1f * E * Mathf.Sin(g), 1.1f * E * (1 - Mathf.Cos(g)));
        cabeca.rotation = qc * Quaternion.Euler(g * 57.3f, 0, 0);
        queixo.position = pc + qc * new Vector3(mastigando ? .05f * Mathf.Sin(rel * 6.5f) : 0, -.38f * ab * E, 0);
        queixo.rotation = qc * Quaternion.Euler(-9f * ab, 0, 0);
        boca = pc + qc * new Vector3(0, .05f, -.35f);

        // ---------- pecas soltas: chapeu, bigode e sobrancelhas chegam atrasados ----------
        float bochecha = mastigando ? .028f * Mathf.Sin(rel * 13f + .6f) : 0;
        cabeca.localScale = new Vector3(E * (1 + bochecha), E * (1 - bochecha * .6f), E * (1 + bochecha * .5f));
        queixo.localScale = new Vector3(E * (1 + bochecha * 1.3f), E, E);
        hP.Passo(Mathf.Clamp(-cPitch.d * .10f - mPitch.d * .10f - mz.d * 2.2f - mAbre.d * 1.1f, -16, 16), 2.7f, .20f, dt);
        hR.Passo(Mathf.Clamp(-cRoll.d * .16f - mRoll.d * .12f + mx.d * 3f + cYaw.d * .05f, -15, 15), 2.5f, .20f, dt);
        hS.Passo(Mathf.Clamp(-my.d * .10f, -.10f, .10f), 3.4f, .22f, dt);
        Solta(chapeu, new Vector3(0, 1.62f, .05f), Quaternion.Euler(hP.v, 0, hR.v), new Vector3(1 - hS.v * .5f, 1 + hS.v, 1 - hS.v * .5f));
        bR.Passo(mastigando ? 5f * Mathf.Sin(rel * 6.5f + .8f) : Mathf.Clamp(-cRoll.d * .10f, -7, 7), 4f, .35f, dt);
        bY.Passo((mastigando ? .035f * Mathf.Sin(rel * 13f + 2.2f) : 0) + .05f * ha - .03f * ab, 4.5f, .35f, dt);
        Solta(bigode, new Vector3(0, .42f + bY.v, -1.80f), Quaternion.Euler(-cPitch.d * .02f, 0, bR.v), new Vector3(1 + .05f * ab + bochecha, 1 - .04f * ab, 1));
        // bravo ao mirar, surpreso ao errar, satisfeito ao comer
        float qy = mirando ? -.13f : frustra > .1f ? .16f : riso > 0 ? .10f : mastigando ? .05f + .02f * Mathf.Sin(rel * 13f) : cozinha ? .05f * Mathf.Exp(-Mathf.Repeat(compasso, 1) * 4f) + .06f * alegria : .03f * Mathf.Sin(rel * .9f);
        float qr = mirando ? 15 : frustra > .1f ? -12 : riso > 0 ? -9 : 0;
        sY.Passo(qy, 3.6f, .5f, dt); sR.Passo(qr, 3.2f, .5f, dt);
        Solta(sobE, new Vector3(-.67f, 1.58f + sY.v, -1.25f), Quaternion.Euler(0, 0, -sR.v), Vector3.one);
        Solta(sobD, new Vector3(.67f, 1.58f + sY.v, -1.25f), Quaternion.Euler(0, 0, sR.v), Vector3.one);

        // ---------- palpebras ----------
        pisca -= dt;
        if (pisca < -.16f) pisca = 1.4f + Mathf.Repeat(rel * 7.31f, 2.6f);
        humor = Mathf.Lerp(humor, mirando ? .36f : riso > .1f ? .95f : mastigando ? .72f : 0, 1 - Mathf.Exp(-dt * 12));
        float pal = Mathf.Max(humor, pisca < 0 ? Mathf.Sin(-pisca / .16f * 3.1416f) * 1.05f : 0);
        Palpebra(palE, -.64f, pal, mirando ? 14 : 0); Palpebra(palD, .64f, pal, mirando ? -14 : 0);
    }

    // ---------- modo cozinha: acompanha a musica ----------
    // direita dele: faca que corta. esquerda dele: poe a cobertura e joga o tempero
    public bool cozinha;
    public float compasso;                         // tempo da musica, em batidas
    public Vector3 tabua;                          // onde a comida e preparada
    public readonly float[] falta = { 9, 9, 9 }, passou = { 9, 9, 9 };   // segundos ate o proximo e desde o ultimo: corte, cobertura, tempero
    public Vector3 dedosE;                         // ponta dos dedos da mao esquerda
    public Transform faca;
    public float alegria;                          // 0 a 1: como o grupo esta indo
    float kM, kT;

    // 0 parado, 1 no alto, -1 embaixo
    static float Golpe(float falta, float passou, float antes, float fica, float volta)
    {
        float r = 0;
        if (passou < fica) r = -1; else if (passou < fica + volta) r = -1 + S((passou - fica) / volta);
        if (falta < antes)
        {
            float d = Mathf.Min(.075f, antes * .3f), a = falta > d ? S((antes - falta) / (antes - d)) : 1 - 2 * Entra((d - falta) / d);
            float m = Mathf.Clamp01((antes - falta) / (antes * .35f));
            r = r + (a - r) * m;
        }
        return r;
    }

    void SubCozinha(float dt)
    {
        rel += dt;
        float bat = Mathf.Repeat(compasso, 1), pulo = Mathf.Exp(-bat * 5f) , dois = Mathf.Sin(compasso * 3.14159f);
        // ---- faca ----
        float g = Golpe(falta[0], passou[0], .30f, .05f, .16f);
        Vector3 cabo = tabua + new Vector3(.12f, .62f, 1.42f), dir = new Vector3(-.03f, .42f, -1);
        if (g > 0) { cabo += new Vector3(.08f, .48f, .22f) * g; dir.y += .55f * g; }
        else { cabo += new Vector3(-.04f, -.33f, -.05f) * -g; dir.y -= .50f * -g; }
        cabo.y += .05f * pulo;
        float kk = 1 - Mathf.Exp(-dt * (falta[0] < .1f || passou[0] < .1f ? 60 : 16));
        gF = Vector3.Lerp(gF, cabo, kk); dF = Vector3.Slerp(dF, dir.normalized, kk).normalized;

        // ---- mao esquerda ----
        float m = Golpe(falta[1], passou[1], .34f, .07f, .20f);
        bool quer1 = falta[1] < .55f || passou[1] < .22f, quer2 = falta[2] < .50f || passou[2] < .28f;
        if (quer1 && quer2) { if (falta[2] < falta[1] || passou[2] < passou[1] && falta[1] > .3f) quer1 = false; else quer2 = false; }
        kM += ((quer1 ? 1 : 0) - kM) * (1 - Mathf.Exp(-dt * 15)); kT += ((quer2 ? 1 : 0) - kT) * (1 - Mathf.Exp(-dt * 13));
        // descanso: a mao marca o tempo no ar, como um maestro
        Vector3 alvoE = new Vector3(mx.v + 2.0f, piso + 1.15f + .22f * dois + .10f * pulo, zMesa - .1f), dedos = new Vector3(-.25f, .35f + .25f * dois, -1).normalized, costas = new Vector3(.25f, 1, .3f);
        // cobertura: dedos em pinca trazem a cereja e soltam em cima do bolo
        Vector3 cob = tabua + new Vector3(.95f, 1.30f + (m > 0 ? .55f * m : .42f * m), 1.05f), dc = new Vector3(-.62f, -.62f, -.62f).normalized;
        // tempero: braco alto, punho dobrado e o sal escorrendo dos dedos
        float esfrega = Mathf.Sin(rel * 34f);
        Vector3 tem = tabua + new Vector3(.55f + .03f * esfrega, 2.55f, .55f), dt_ = new Vector3(-.28f, -1, -.10f).normalized;
        alvoE = Vector3.Lerp(Vector3.Lerp(alvoE, cob, S(kM)), tem, S(kT));
        dedos = Vector3.Slerp(Vector3.Slerp(dedos, dc, S(kM)), dt_, S(kT)).normalized;
        costas = Vector3.Lerp(costas, new Vector3(.45f, .35f, -.9f), S(kT));
        float ke = 1 - Mathf.Exp(-dt * (quer1 && (falta[1] < .1f || passou[1] < .1f) ? 55 : 18));
        gE = Vector3.Lerp(gE, alvoE, ke); fE = Vector3.Slerp(fE, dedos, ke).normalized; uE = Vector3.Lerp(uE, costas, ke);
        float aperta = Mathf.Max(kM * (passou[1] < .15f ? .35f : 1), kT);
        mao[1].Pose(CB10Mao.ABERTA, CB10Mao.PINCA, aperta, 7f, dt, 0, 0);
        if (kT > .5f) for (int i = 0; i < 2; i++) mao[1].Mexe(i == 0 ? 3 : 4, 6 * esfrega * (i == 0 ? 1 : -1));

        // ---- corpo: danca no ritmo ----
        Corpo(dt, -.35f * (kM + (g < 0 ? .5f : 0)), .35f * dois, .30f * kT, 5f * dois + 5f * kT, .15f * kM, .07f * pulo + .05f * alegria * pulo);

        Quaternion qf;
        Vector3 ff = (pulso[0] - cotov[0]).normalized;
        ff = ff - dF * Vector3.Dot(ff, dF);
        ff = ff.sqrMagnitude < .02f ? Vector3.down : ff.normalized;
        qf = Quaternion.LookRotation(-ff, Vector3.Cross(dF, ff));
        pulso[0] = gF - qf * PEGA;
        Vector3 quis = pulso[0];
        Braco(0, new Vector3(-1f, .35f, .25f));
        gF += pulso[0] - quis;
        mao[0].go.position = pulso[0]; mao[0].go.rotation = qf;
        mao[0].Pose(CB10Mao.PUNHO, CB10Mao.DESCANSO, falta[0] > 1.2f ? .18f * pulo : 0, 7f, dt, 0, 0);
        faca.position = gF; faca.rotation = Quaternion.LookRotation(Vector3.Cross(dF, Vector3.up).normalized, dF);

        Quaternion qe = Quaternion.LookRotation(-fE, uE);
        pulso[1] = gE;
        Braco(1, new Vector3(1f, .30f + .5f * kT, .15f));
        gE = pulso[1];
        mao[1].go.position = gE; mao[1].go.rotation = qe;
        dedosE = gE + qe * (new Vector3(-.12f, -.42f, -1.30f) * E);
    }
    Vector3 gF, dF = Vector3.up, gE, fE = Vector3.down, uE = Vector3.up;

    // peca presa na cabeca, com movimento proprio
    void Solta(Transform t, Vector3 p, Quaternion r, Vector3 e)
    {
        t.position = cabeca.position + cabeca.rotation * (p * E);
        t.rotation = cabeca.rotation * r;
        t.localScale = e * E;
    }
    void Palpebra(Transform t, float x, float k, float gira)
    {
        k = Mathf.Clamp01(k);
        Vector3 p = new Vector3(x, 1.10f + .36f * (1 - k), -1.24f + .05f * (1 - k)) * E;
        t.position = cabeca.position + cabeca.rotation * p;
        t.rotation = cabeca.rotation * Quaternion.Euler(0, 0, gira * k);
        t.localScale = k < .04f ? new Vector3(.0001f, .0001f, .0001f) : new Vector3(E, E * k, E);
    }

    // dois ossos de tamanho fixo: o cotovelo dobra em vez de o braco esticar
    public static float TW = .5f;
    float Lado(Vector3 c, float lado, float frente) { return Mathf.Max(0, parede + .03f - (c.x - lado)) * S((paredeZ + .5f - (c.z - frente)) / .5f); }
    float Dentro(Vector3 a, Vector3 b)
    {
        const float G = .60f; float m = 0;
        for (int k = 0; k <= 8; k++) { Vector3 q = Vector3.Lerp(a, b, k / 8f); m = Mathf.Max(m, Mathf.Min(parede - (q.x - G), paredeZ - (q.z - G))); }
        return m;
    }
    // quanto falta para tras quando o lado esquerdo passa do canto do vidro
    float Atras(Vector3 c, float lado, float frente)
    {
        float passa = parede - (c.x - lado), falta = paredeZ - (c.z - frente);
        return falta <= 0 ? 0 : falta * S((passa + .45f) / .50f);
    }
    void Braco(int i, Vector3 polo)
    {
        Vector3 o = tronco.position + tronco.rotation * (new Vector3(i == 0 ? -1.72f : 1.72f, -1.98f, .55f) * E), d = pulso[i] - o;
        float c = d.magnitude, max = OSSO * 1.985f;
        // com o corpo desviado do vidro, o ombro vai um pouco junto para o garfo ainda chegar no alvo
        if (parede > -50 && i == 1 && c > max) { o += d / c * Mathf.Min(c - max, .45f); d = pulso[i] - o; c = d.magnitude; }
        Vector3 u = c < .01f ? Vector3.forward : d / c;
        if (c > max) { c = max; pulso[i] = o + u * c; }
        polo = tronco.rotation * polo;
        polo = (polo - u * Vector3.Dot(polo, u)).normalized;
        float h = Mathf.Sqrt(Mathf.Max(0, OSSO * OSSO - c * c * .25f));
        Vector3 e = o + u * (c * .5f) + polo * h;
        if (parede > -50 && i == 0)
        {
            // o cotovelo sobe girando em volta do braco ate o braco inteiro livrar o vidro
            Vector3 lado = Vector3.Cross(u, polo); if (lado.y < 0) lado = -lado; float melhor = 9;
            for (int k = 0; k <= 30; k++)
            {
                float g = k * .0873f; Vector3 t = o + u * (c * .5f) + (polo * Mathf.Cos(g) + lado * Mathf.Sin(g)) * h; float f = Mathf.Max(Dentro(o, t), Dentro(t, pulso[i]));
                if (f < melhor - .002f) { melhor = f; e = t; } if (f <= 0) break;
            }
        }
        cotov[i] = e;
        braco[i].position = e; braco[i].rotation = Quaternion.LookRotation((o - e).normalized, Vector3.up);
        ante[i].position = pulso[i]; ante[i].rotation = Quaternion.LookRotation((e - pulso[i]).normalized, Vector3.up);
    }
}

// toalha xadrez: corre em direcao ao chefe, franze onde a mao agarra e cai pela beirada
public class CB10Pano
{
    const int NX = 56, NZ = 46, CAI = 4;
    const float L = 1.45f;
    readonly float x0, x1, z0, z1;
    public readonly Mesh m;
    readonly Vector3[] v, n; readonly Vector2[] uv; readonly float[] arco;
    public CB10Pano(float x0, float x1, float z0, float z1)
    {
        this.x0 = x0; this.x1 = x1; this.z0 = z0; this.z1 = z1;
        int c = (NX + 1) * (NZ + CAI + 1);
        v = new Vector3[c]; n = new Vector3[c]; uv = new Vector2[c]; arco = new float[NZ + CAI + 1];
        var t = new int[NX * (NZ + CAI) * 6];
        int k = 0;
        for (int b = 0; b < NZ + CAI; b++) for (int a = 0; a < NX; a++)
            {
                int i = b * (NX + 1) + a;
                t[k++] = i; t[k++] = i + NX + 1; t[k++] = i + 1; t[k++] = i + 1; t[k++] = i + NX + 1; t[k++] = i + NX + 2;
            }
        m = new Mesh(); m.MarkDynamic();
        Mudar(0, Vector3.zero, 0, 0);
        m.triangles = t;
        m.RecalculateTangents();
        m.bounds = new Bounds(new Vector3((x0 + x1) / 2, 0, (z0 + z1) / 2), new Vector3(x1 - x0 + 2, 4, z1 - z0 + 4));
    }
    float Altura(float x, float z, Vector3 h, float g, float onda)
    {
        float dx = x - h.x, dz = z - h.z;
        // a sobra de pano se junta atras da palma e dos lados da mao
        float perto = Mathf.Exp(-(dx * dx) / .95f), frente = 1 / (1 + Mathf.Exp(-(dz + .25f) * 7)), some = Mathf.Exp(-Mathf.Max(0, dz) * .9f);
        float y = g * perto * frente * some * (.13f + .11f * Mathf.Cos(dz * 9f));
        // rugas em leque puxadas pela mao, para tras dela
        float r = Mathf.Sqrt(dx * dx + dz * dz), an = Mathf.Atan2(dx, -dz);
        if (dz < .3f) y += g * .070f * Mathf.Exp(-r * .85f) * (1 + Mathf.Cos(an * 9f)) * Mathf.Clamp01(r * 1.6f);
        y += onda * .02f * (1 + Mathf.Sin(z * 5.5f + x * .8f)) * Mathf.Clamp01((z - z0) * .4f);
        return y;
    }
    readonly float[] alt = new float[(NX + 1) * (NZ + 1)], teto = new float[(NX + 1) * (NZ + 1)];
    // altura do pano perto de um ponto, ja com as dobras (a maior em volta, para nada furar a marca)
    public float Alto(float x, float z, float r)
    {
        float px = (x1 - x0) / NX, pz = (z1 - z0) / NZ, y = 0;
        int a0 = Mathf.Clamp(Mathf.FloorToInt((x - r - x0) / px), 0, NX), a1 = Mathf.Clamp(Mathf.CeilToInt((x + r - x0) / px), 0, NX), b0 = Mathf.Clamp(Mathf.FloorToInt((z - r - z0) / pz), 0, NZ), b1 = Mathf.Clamp(Mathf.CeilToInt((z + r - z0) / pz), 0, NZ);
        for (int b = b0; b <= b1; b++) for (int a = a0; a <= a1; a++) y = Mathf.Max(y, alt[b * (NX + 1) + a]);
        return y;
    }
    public void Mudar(float anda, Vector3 h, float g, float onda, CB10Boneco b2 = null, float base_ = 0)
    {
        const int C = NX + 1;
        float px = (x1 - x0) / NX, pz = (z1 - z0) / NZ;
        for (int i = 0; i < teto.Length; i++) teto[i] = 99;
        if (b2 != null) b2.Teto(teto, C, NZ + 1, x0, z0, px, pz);
        for (int b = 0, k = 0; b <= NZ; b++) for (int a = 0; a <= NX; a++, k++)
            {
                float y = Altura(x0 + px * a, z0 + pz * b, h, g, onda), lim = teto[k] - base_ - .03f;
                alt[k] = y > lim ? Mathf.Max(0, lim) : y;
            }
        float s = 0;
        for (int b = 0, k = 0; b <= NZ + CAI; b++)
        {
            float z = b <= NZ ? z0 + pz * b : z1 + .10f + .035f * (b - NZ - 1), cai = b <= NZ ? 0 : .05f + .30f * (b - NZ - 1);
            if (b > 0) s += b <= NZ ? pz : b == NZ + 1 ? .11f : .30f;
            int l = Mathf.Min(b, NZ), l0 = Mathf.Max(0, l - 1), l1 = Mathf.Min(NZ, l + 1);
            for (int a = 0; a <= NX; a++, k++)
            {
                int a0 = Mathf.Max(0, a - 1), a1 = Mathf.Min(NX, a + 1);
                float x = x0 + px * a, y = alt[l * C + a];
                float sx = (alt[l * C + a1] - alt[l * C + a0]) / (px * (a1 - a0)), sz = (alt[l1 * C + a] - alt[l0 * C + a]) / (pz * (l1 - l0));
                float aperto = g * Mathf.Exp(-((x - h.x) * (x - h.x) + (z - h.z) * (z - h.z)) * 1.6f) * .10f;
                v[k] = new Vector3(x + (h.x - x) * aperto, y - cai + (cai > 0 ? .02f * Mathf.Sin(x * 6) : 0), z + (cai > 0 ? .05f * Mathf.Sin(x * 5) * (cai) : 0));
                n[k] = cai > .06f ? new Vector3(-.3f * Mathf.Cos(x * 5), .25f, 1).normalized : new Vector3(-sx, 1, -sz).normalized;
                uv[k] = new Vector2((x - x0) / L, (z0 + s - anda) / L);
            }
        }
        m.vertices = v; m.normals = n; m.uv = uv;
    }
}
