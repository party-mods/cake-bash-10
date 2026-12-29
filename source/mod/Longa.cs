using System.Collections.Generic;
using UnityEngine;

// comidas compridas do Cozinha no Ritmo, ja feitas em fatias que se encaixam
public static class CB10Longa
{
    public class Fatia { public Mesh casca, miolo; public float x; }
    static readonly Dictionary<string, Fatia[]> prontas = new Dictionary<string, Fatia[]>();
    const int NA = 32;
    static float Raio(string tipo, float a, float r)
    {
        if (tipo == "churro") return r * (.92f + .11f * Mathf.Cos(a * 9));
        return r;
    }
    static Vector3 Ponto(string tipo, float x, float a, float L, float r)
    {
        // pontas arredondadas e um leve torto natural
        float re = r * (tipo == "churro" ? .45f : .95f), d = Mathf.Clamp01(Mathf.Min(x, L - x) / re), f = Mathf.Sqrt(Mathf.Max(0, 1 - (1 - d) * (1 - d)));
        float g = a + (tipo == "churro" ? x * .55f : 0), q = Raio(tipo, a, r) * f;
        float y = Mathf.Sin(g) * q, z = Mathf.Cos(g) * q;
        if (tipo == "eclair") { y *= y > 0 ? .92f : .72f; z *= 1.02f; }
        return new Vector3(x, y + .035f * r * Mathf.Sin(x * 2.1f), z);
    }
    // n doces lado a lado, "passo" entre eles; devolve n + 1 fatias
    public static Fatia[] Fazer(string tipo, int n, float passo, float r, float sobra)
    {
        string ch = tipo + n + "/" + (int)(passo * 1000) + "/" + (int)(r * 1000);
        Fatia[] s;
        if (prontas.TryGetValue(ch, out s) && s[0].casca != null) return s;
        float L = (n - 1) * passo + 2 * sobra;
        s = new Fatia[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float xa = i == 0 ? 0 : sobra + (i - 1) * passo, xb = i == n ? L : sobra + i * passo, xm = (xa + xb) * .5f;
            int nx = Mathf.Max(6, Mathf.CeilToInt((xb - xa) / .07f));
            var v = new List<Vector3>(); var nn = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int k = 0; k <= nx; k++)
            {
                float u = k / (float)nx;
                // mais aneis perto das pontas redondas
                if (i == 0) u = u * u * (n > 0 ? .6f : 1) + u * .4f; else if (i == n) { u = 1 - u; u = 1 - (u * u * .6f + u * .4f); }
                float x = Mathf.Lerp(xa, xb, u);
                for (int j = 0; j <= NA; j++)
                {
                    float a = j / (float)NA * 6.28318f - 1.5708f;
                    float x2 = Mathf.Clamp(x, .004f, L - .004f);
                    Vector3 p = Ponto(tipo, x, a, L, r), da = Ponto(tipo, x2, a + .02f, L, r) - Ponto(tipo, x2, a - .02f, L, r), dx = Ponto(tipo, x2 + .003f, a, L, r) - Ponto(tipo, x2 - .003f, a, L, r);
                    Vector3 m = Vector3.Cross(da.normalized, dx.normalized);
                    Vector3 fora = new Vector3(0, p.y, p.z);
                    if (Vector3.Dot(m, fora) < 0) m = -m;
                    if (m.sqrMagnitude < .01f) m = new Vector3(x < L * .5f ? -1 : 1, 0, 0);
                    v.Add(p - new Vector3(xm, 0, 0)); nn.Add(m.normalized); uv.Add(new Vector2(x / (r * 6.28f), j / (float)NA));
                }
            }
            for (int k = 0; k < nx; k++) for (int j = 0; j < NA; j++)
                {
                    int q = k * (NA + 1) + j, w = q + NA + 1;
                    t.Add(q); t.Add(w); t.Add(q + 1); t.Add(q + 1); t.Add(w); t.Add(w + 1);
                }
            var f = new Fatia { x = xm - L * .5f, casca = Malha(v, nn, uv, t) };
            v = new List<Vector3>(); nn = new List<Vector3>(); uv = new List<Vector2>(); t = new List<int>();
            for (int lado = 0; lado < 2; lado++)
            {
                if (lado == 0 && i == 0 || lado == 1 && i == n) continue;
                float x = lado == 0 ? xa : xb;
                int c = v.Count;
                Vector3 nr = new Vector3(lado == 0 ? -1 : 1, 0, 0);
                v.Add(new Vector3(x - xm, 0, 0)); nn.Add(nr); uv.Add(new Vector2(.5f, .5f));
                for (int j = 0; j <= NA; j++)
                {
                    float a = j / (float)NA * 6.28318f - 1.5708f;
                    v.Add(Ponto(tipo, x, a, L, r) - new Vector3(xm, 0, 0)); nn.Add(nr); uv.Add(new Vector2(.5f + .49f * Mathf.Cos(a), .5f + .49f * Mathf.Sin(a)));
                }
                for (int j = 1; j <= NA; j++) { t.Add(c); t.Add(c + j); t.Add(c + j + 1); }
            }
            f.miolo = Malha(v, nn, uv, t);
            s[i] = f;
        }
        prontas[ch] = s;
        return s;
    }
    static Mesh Malha(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
    {
        // cada triangulo virado para o lado da propria normal
        for (int i = 0; i < t.Count; i += 3)
        {
            Vector3 f = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
            if (Vector3.Dot(f, n[t[i]] + n[t[i + 1]] + n[t[i + 2]]) < 0) { int a = t[i]; t[i] = t[i + 1]; t[i + 1] = a; }
        }
        var m = new Mesh();
        m.vertices = v.ToArray(); m.normals = n.ToArray(); m.uv = uv.ToArray(); m.triangles = t.ToArray();
        m.RecalculateBounds(); m.RecalculateTangents();
        return m;
    }
}
