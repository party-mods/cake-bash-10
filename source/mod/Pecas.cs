using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

// modelos e materiais usados pelos modos novos (arquivo pecas.dat, com pecas do proprio jogo)
public static class CB10Pecas
{
    public class Peca { public Mesh mesh; public string tex; public Color cor; public float brilho; Material mat; public Material Mat { get { if (mat == null) mat = Doce(tex, cor, brilho); return mat; } } }
    public static readonly Dictionary<string, Peca> pecas = new Dictionary<string, Peca>();
    public static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
    static bool pronto;
    static Material modelo;

    public static byte[] Bytes(Stream s, int n)
    {
        var b = new byte[n];
        int k = 0;
        while (k < n) { int r = s.Read(b, k, n - k); if (r <= 0) throw new Exception("pecas.dat incompleto"); k += r; }
        return b;
    }
    public static int Int(Stream s) { var b = Bytes(s, 4); return b[0] | b[1] << 8 | b[2] << 16 | b[3] << 24; }
    public static float[] Reais(Stream s, int n) { var b = Bytes(s, n * 4); var f = new float[n]; Buffer.BlockCopy(b, 0, f, 0, n * 4); return f; }
    static int[] Ints(Stream s, int n) { var b = Bytes(s, n * 4); var f = new int[n]; Buffer.BlockCopy(b, 0, f, 0, n * 4); return f; }
    public static string Txt(Stream s) { int n = Int(s); var b = Bytes(s, n); string r = ""; for (int i = 0; i < n; i++) r += (char)b[i]; return r; }
    static Vector3[] V3(float[] f) { var v = new Vector3[f.Length / 3]; for (int i = 0; i < v.Length; i++) v[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]); return v; }
    static Vector2[] V2(float[] f) { var v = new Vector2[f.Length / 2]; for (int i = 0; i < v.Length; i++) v[i] = new Vector2(f[i * 2], f[i * 2 + 1]); return v; }

    // letreiros do idioma do jogo, com os mesmos nomes dos originais em portugues; so um idioma fica na memoria
    static readonly Dictionary<string, Texture2D> letrasPt = new Dictionary<string, Texture2D>(), letras = new Dictionary<string, Texture2D>();
    static string lido = "";
    static void Idioma()
    {
        string cod = CB10.Cod;
        if (cod != "pt" && cod != lido)
        {
            var velhas = new List<Texture2D>(letras.Values); letras.Clear(); lido = cod;
            try { foreach (var m in CB10Letras.Ler("letras_" + cod + ".dat", null)) letras[m.nome] = Textura(m.w, m.h, m.b, false); CB10.Aviso("letreiros: " + cod + ", " + letras.Count); }
            catch (Exception e) { CB10.Aviso("letreiros " + cod + ": " + e.Message); }
            foreach (var x in letrasPt) tex[x.Key] = x.Value;
            foreach (var t in velhas) UnityEngine.Object.Destroy(t);
        }
        foreach (var x in letrasPt) { Texture2D o; tex[x.Key] = cod != "pt" && letras.TryGetValue(x.Key, out o) ? o : x.Value; }
    }
    static Texture2D Textura(int w, int h, byte[] b, bool rel)
    {
        var c = new Color[w * h];
        if (rel) for (int i = 0; i < c.Length; i++) c[i] = new Color(1, b[i * 2 + 1] / 255f, 1, b[i * 2] / 255f);
        else for (int i = 0; i < c.Length; i++) c[i] = new Color(b[i * 4] / 255f, b[i * 4 + 1] / 255f, b[i * 4 + 2] / 255f, b[i * 4 + 3] / 255f);
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true, rel);
        t.SetPixels(c);
        t.Apply();
        t.wrapMode = TextureWrapMode.Repeat;
        t.anisoLevel = 4;
        UnityEngine.Object.DontDestroyOnLoad(t);
        return t;
    }
    public static void Carregar()
    {
        if (pronto) { Idioma(); return; }
        foreach (var a in new[] { "texturas1.dat", "texturas2.dat", "texturas3.dat", "pecas.dat", "chefe.dat", "pedestal.dat" }) Ler(a);
        pronto = true; Idioma();
        CB10.Aviso("pecas: " + pecas.Count + " modelos, " + tex.Count + " texturas");
    }
    static readonly HashSet<string> lidos = new HashSet<string>();
    public static void Mais(string arq) { if (lidos.Add(arq)) { Ler(arq); Idioma(); } }
    static void Ler(string arq)
    {
        using (Stream s = new FileStream(Application.streamingAssetsPath + "/CakeBash10/" + arq, FileMode.Open, FileAccess.Read))
        {
            for (int n = Int(s); n > 0; n--)
            {
                string nome = Txt(s);
                int w = Int(s), h = Int(s);
                // "_n" = relevo, so x e y; o jogo espera x no canal alfa e y no verde
                bool rel = nome.EndsWith("_n");
                var t = Textura(w, h, Bytes(s, w * h * (rel ? 2 : 4)), rel);
                if (nome.StartsWith("t_") || nome.StartsWith("d_") || nome.StartsWith("eq_") || nome == "ph_moldura" || nome == "cartao") letrasPt[nome] = t;
                tex[nome] = t;
            }
            for (int n = Int(s); n > 0; n--)
            {
                string nome = Txt(s);
                var p = new Peca { tex = Txt(s) };
                var f = Reais(s, 4);
                p.cor = new Color(f[0], f[1], f[2]);
                p.brilho = f[3];
                int nv = Int(s), ni = Int(s);
                var m = new Mesh();
                m.vertices = V3(Reais(s, nv * 3));
                m.normals = V3(Reais(s, nv * 3));
                m.uv = V2(Reais(s, nv * 2));
                m.triangles = Ints(s, ni);
                m.RecalculateBounds();
                if (tex.ContainsKey(p.tex + "_n")) m.RecalculateTangents();
                UnityEngine.Object.DontDestroyOnLoad(m);
                p.mesh = m;
                pecas[nome] = p;
            }
        }
    }

    // procura na fase um material do jogo com o mesmo tipo de pintura dos objetos originais
    static Material Modelo()
    {
        if (modelo != null) return modelo;
        foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>())
        {
            var m = r.sharedMaterial;
            if (m == null || m.name.Contains("Foliage") || m.name.Contains("Glass") || m.name.Contains("Bot") || !m.HasProperty("_FirstGroundTex") || !m.HasProperty("_DitherAmount")) continue;
            modelo = new Material(m);
            UnityEngine.Object.DontDestroyOnLoad(modelo);
            CB10.Aviso("material base: " + m.name);
            break;
        }
        return modelo;
    }
    static void Num(Material m, string p, float v) { int i = Shader.PropertyToID(p); if (m.HasProperty(i)) m.SetFloat(i, v); }
    static readonly string[] figuras = { "_MainTex", "_BumpMap", "_BumpMapSecond", "_DetailAlbedoMap", "_DetailMask", "_DetailNormalMap", "_DustTex", "_EmissionMap", "_FirstGroundTex", "_FirstGroundNormalTex", "_SecondGroundTex", "_ThirdGroundTex", "_MainTexSecond", "_MetallicGlossMap", "_OcclusionMap", "_ParallaxMap" };
    // recorte: a transparencia da figura vira borda nitida
    public static Material Material(Texture t, Color c, float brilho, bool recorte = false, Texture relevo = null, bool mistura = false)
    {
        var b = Modelo();
        if (b == null)
        {
            CB10.Aviso("material base ausente");
            b = Graphic.defaultGraphicMaterial;
        }
        var m = new Material(b);
        foreach (var f in figuras) { int i = Shader.PropertyToID(f); if (m.HasProperty(i)) { m.SetTexture(i, null); m.SetVector(Shader.PropertyToID(f + "_ST"), new Vector4(1, 1, 0, 0)); } }
        m.SetTexture(Shader.PropertyToID("_MainTex"), t);
        m.SetColor(Shader.PropertyToID("_Color"), c);
        if (m.HasProperty("_EmissionColor")) m.SetColor(Shader.PropertyToID("_EmissionColor"), Color.black);
        if (relevo != null) m.SetTexture(Shader.PropertyToID("_BumpMap"), relevo);
        m.shaderKeywords = recorte ? (relevo != null ? new[] { "SPECIAL_CULLING", "_ALPHATEST_ON", "_NORMALMAP" } : new[] { "SPECIAL_CULLING", "_ALPHATEST_ON" }) : new string[0];
        Num(m, "_Mode", recorte ? 1 : 0); Num(m, "_SrcBlend", 1); Num(m, "_DstBlend", 0); Num(m, "_ZWrite", 1);
        Num(m, "_Cutoff", .5f); Num(m, "_Cull", recorte && relevo == null ? 0 : 2); Num(m, "_BumpScale", 1);
        Num(m, "_Glossiness", brilho); Num(m, "_GlossMapScale", 1); Num(m, "_Metallic", 0); Num(m, "_SmoothnessTextureChannel", 0);
        Num(m, "_DitherAmount", 0); Num(m, "_TransparencyCloseFactor", 0); Num(m, "_DualTexLerpFactor", 0); Num(m, "_OcclusionStrength", 1);
        Num(m, "_AdditionalFresnelBias", 0); Num(m, "_AdditionalFresnelPower", 2.5f); Num(m, "_AdditionalFresnelScale", relevo != null ? .4f : .2f);
        m.renderQueue = recorte ? 2450 : 2000;
        if (mistura)
        {
            // borda com transparencia suave, sem serrilhado
            m.shaderKeywords = new[] { "_ALPHABLEND_ON", "_NORMALMAP" };
            Num(m, "_Mode", 2); Num(m, "_SrcBlend", 5); Num(m, "_DstBlend", 10); Num(m, "_ZWrite", 0); Num(m, "_AdditionalFresnelScale", .4f);
            m.renderQueue = 2460;
        }
        return m;
    }
    public static Material Material(string t, Color c, float brilho, bool recorte = false) { return Material(t == "" ? null : tex[t], c, brilho, recorte); }

    // a receita dos materiais do jogo: cor com o brilho no alfa, mais o relevo
    public static Material Doce(string t, Color c, float brilho)
    {
        Texture2D n;
        if (t == "carvao")
        {
            // os mesmos numeros do carvao do fogao
            var k = Material(tex[t], c, brilho); k.shaderKeywords = new[] { "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A" };
            Num(k, "_SmoothnessTextureChannel", 1); Num(k, "_GlossMapScale", .4f); Num(k, "_Metallic", 1);
            Num(k, "_AdditionalFresnelScale", 2); Num(k, "_AdditionalFresnelPower", 3); k.SetColor(Shader.PropertyToID("_AdditionalFresnelHighColor"), new Color(1, .79f, .46f)); return k;
        }
        if (t == "" || !tex.TryGetValue(t + "_n", out n)) return Material(t, c, brilho);
        var m = Material(tex[t], c, brilho);
        m.SetTexture(Shader.PropertyToID("_BumpMap"), n);
        m.shaderKeywords = new[] { "_NORMALMAP", "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A" };
        Num(m, "_SmoothnessTextureChannel", 1); Num(m, "_GlossMapScale", brilho); Num(m, "_BumpScale", 1);
        if (t == "metal") Num(m, "_Metallic", 1);
        if (t == "bolo") Num(m, "_Metallic", .39f);
        if (t == "urso_pe") { Num(m, "_AdditionalFresnelScale", .9f); Num(m, "_AdditionalFresnelPower", 1.5f); m.SetColor(Shader.PropertyToID("_AdditionalFresnelHighColor"), new Color(1, .69f, .69f)); }      // brilho da bala de goma do jogo
        return m;
    }

    public static Transform Nova(string nome, Transform pai, Material m = null)
    {
        var p = pecas[nome];
        var go = new GameObject("CB10_" + nome);
        if (pai != null) go.transform.SetParent(pai, false);
        go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m != null ? m : p.Mat;
        return go.transform;
    }

    // marca do ataque do garfo: a figura tem 4 quadros tremidos de X (embaixo) e de aro (em cima)
    public static void Quadro(Mesh m, int q, int linha)
    {
        float u = (q % 4) * .25f, v = linha * .5f;
        m.uv = new[] { new Vector2(u, v), new Vector2(u + .25f, v), new Vector2(u, v + .5f), new Vector2(u + .25f, v + .5f) };
    }
    public static Transform Marca(Transform pai, int linha, out Mesh me)
    {
        var t = Sombra(pai, Color.white);
        t.localPosition = new Vector3(0, linha == 1 ? 0 : .01f, 0);
        me = t.GetComponent<MeshFilter>().sharedMesh;
        Quadro(me, 0, linha);
        var m = t.GetComponent<MeshRenderer>().sharedMaterial;
        m.SetTexture(Shader.PropertyToID("_MainTex"), tex["marca"]);
        m.renderQueue = 2955 - linha;
        return t;
    }

    static Texture2D mancha;
    // sombra redonda no chao
    public static Transform Sombra(Transform pai, Color c)
    {
        if (mancha == null)
        {
            mancha = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var q = new Color[4096];
            for (int i = 0; i < 4096; i++)
            {
                float x = (i % 64 - 31.5f) / 31.5f, y = (i / 64 - 31.5f) / 31.5f, r = Mathf.Sqrt(x * x + y * y);
                q[i] = new Color(1, 1, 1, Mathf.Clamp01((1 - r) * 5f));
            }
            mancha.SetPixels(q); mancha.Apply();
            mancha.wrapMode = TextureWrapMode.Clamp;
            UnityEngine.Object.DontDestroyOnLoad(mancha);
        }
        var me = new Mesh();
        me.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1) };
        me.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        me.colors = new[] { c, c, c, c };
        me.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        var go = new GameObject("CB10_Sombra");
        go.transform.SetParent(pai, false);
        go.AddComponent<MeshFilter>().sharedMesh = me;
        var r2 = go.AddComponent<MeshRenderer>();
        var m = new Material(Graphic.defaultGraphicMaterial);
        m.SetFloat(Shader.PropertyToID("unity_GUIZTestMode"), 4f);
        m.SetTexture(Shader.PropertyToID("_MainTex"), mancha);
        m.renderQueue = 2950;
        r2.sharedMaterial = m;
        r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r2.receiveShadows = false;
        return go.transform;
    }
}

// a casca do ovo do jogo quebrando em cinco pedacos, com o som original
public class CB10Cascas : MonoBehaviour
{
    static readonly Vector3[] ONDE = { new Vector3(-.03f, .15f, .08f), new Vector3(0, -.11f, 0), new Vector3(-.01f, -.04f, .23f), new Vector3(-.05f, .29f, .04f), new Vector3(.02f, .15f, -.09f) };
    readonly Transform[] c = new Transform[5]; readonly Vector3[] v = new Vector3[5], g = new Vector3[5]; float t, esc, chao;
    public static void Quebrar(Transform pai, Vector3 p, float esc)
    {
        CB10Pecas.Mais("ovojogo.dat");
        var o = new GameObject("CB10_Cascas"); o.transform.SetParent(pai, false); o.transform.position = p;
        var q = o.AddComponent<CB10Cascas>(); q.esc = esc; q.chao = p.y; var r = Quaternion.Euler(0, UnityEngine.Random.value * 360, 0);
        for (int i = 0; i < 5; i++)
        {
            q.c[i] = CB10Pecas.Nova("casca" + i, o.transform); q.c[i].rotation = r; q.c[i].localScale = new Vector3(esc, esc, esc);
            Vector3 d = r * ONDE[i]; q.c[i].position = p + Vector3.up * (.40f * esc) + d * esc;
            d.y = 0; d = (d.sqrMagnitude < .001f ? Vector3.zero : d.normalized) + UnityEngine.Random.insideUnitSphere * .5f; d.y = 0;
            q.v[i] = d * UnityEngine.Random.Range(1.3f, 2.3f) + Vector3.up * UnityEngine.Random.Range(1.2f, 2.8f); q.g[i] = UnityEngine.Random.insideUnitSphere * 420;
        }
        try { AkSoundEngine.PostEvent(3659028589u, o); } catch (Exception e) { CB10.Aviso("som do ovo: " + e.Message); }
    }
    void Update()
    {
        float dt = Time.deltaTime; t += dt;
        if (t > 3.2f) { Destroy(gameObject); return; }
        float z = esc * (Mathf.Clamp01((3 - t) / .8f) + .001f);
        for (int i = 0; i < 5; i++)
        {
            v[i].y -= 9.8f * dt; Vector3 x = c[i].position + v[i] * dt; float h = chao + .10f * esc;
            if (x.y < h) { x.y = h; v[i] = new Vector3(v[i].x * .55f, v[i].y < -1 ? -v[i].y * .32f : 0, v[i].z * .55f); g[i] *= .35f; }
            c[i].position = x; c[i].rotation = Quaternion.Euler(g[i] * dt) * c[i].rotation; c[i].localScale = new Vector3(z, z, z);
        }
    }
}
