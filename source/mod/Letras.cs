using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

// letreiros e tutoriais desenhados de cada idioma: letras_xx.dat e tutorial_xx.dat, comprimidos por repeticao
public static class CB10Letras
{
    public class Imagem { public string nome; public int w, h; public byte[] b; }
    static string Arq(string n) { return Application.streamingAssetsPath + "/CakeBash10/" + n; }
    public static IEnumerable<Imagem> Ler(string arq, string so)
    {
        using (Stream s = new FileStream(Arq(arq), FileMode.Open, FileAccess.Read))
        {
            int n = CB10Pecas.Int(s), k = CB10Pecas.Int(s);
            for (int i = 0; i < n; i++)
            {
                var m = new Imagem { nome = CB10Pecas.Txt(s), w = CB10Pecas.Int(s), h = CB10Pecas.Int(s) }; int z = CB10Pecas.Int(s);
                if (so != null && so != m.nome) { s.Seek(z, SeekOrigin.Current); continue; }
                m.b = Abrir(CB10Pecas.Bytes(s, z), m.w * m.h * k, k);
                yield return m;
            }
        }
    }
    static byte[] Abrir(byte[] a, int n, int k)
    {
        var b = new byte[n]; int i = 0, o = 0;
        while (o < n)
        {
            int c = a[i++];
            if (c < 128) { int q = (c + 1) * k; Buffer.BlockCopy(a, i, b, o, q); i += q; o += q; continue; }
            for (c -= 125; c > 0; c--) for (int j = 0; j < k; j++) b[o++] = a[i + j];
            i += k;
        }
        return b;
    }
}

// a fonte asiatica do jogo so tem as letras dos textos dele; esta completa as que os nossos usam
public static class CB10Fonte
{
    static TMP_FontAsset nova; static bool falhou;
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static void Campo(string n, object v) { var f = typeof(TMP_FontAsset).GetField(n, BF); if (f != null) f.SetValue(nova, v); else CB10.Aviso("fonte: sem campo " + n); }
    public static void Por()
    {
        if (falhou) return;
        try
        {
            foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (f.name != "MainFont_CJK_SDF") continue;
                if (nova == null) Fazer(f);
                var l = f.fallbackFontAssetTable; if (l == null) f.fallbackFontAssetTable = l = new List<TMP_FontAsset>();
                if (!l.Contains(nova)) { l.Insert(0, nova); CB10.Aviso("fonte: complemento ligado"); }
            }
        }
        catch (Exception e) { falhou = true; CB10.Aviso("fonte: " + e); }
    }
    static float Real(Stream s) { return CB10Pecas.Reais(s, 1)[0]; }
    static void Fazer(TMP_FontAsset molde)
    {
        using (Stream s = new FileStream(Application.streamingAssetsPath + "/CakeBash10/fonte.dat", FileMode.Open, FileAccess.Read))
        {
            int w = CB10Pecas.Int(s), n = CB10Pecas.Int(s); var G = new List<Glyph>(); var C = new List<TMP_Character>();
            for (int i = 0; i < n; i++)
            {
                int u = CB10Pecas.Int(s), x = CB10Pecas.Int(s), y = CB10Pecas.Int(s), gw = CB10Pecas.Int(s), gh = CB10Pecas.Int(s); float bx = Real(s), by = Real(s), av = Real(s);
                var g = new Glyph((uint)(i + 1), new GlyphMetrics(gw, gh, bx, by, av), new GlyphRect(x, y, gw, gh), 1, 0);
                G.Add(g); C.Add(new TMP_Character((uint)u, g));
            }
            var b = CB10Pecas.Bytes(s, w * w); var c = new Color[w * w]; for (int i = 0; i < c.Length; i++) c[i] = new Color(1, 1, 1, b[i] / 255f);
            var t = new Texture2D(w, w, TextureFormat.Alpha8, false, true); t.SetPixels(c); t.Apply(); t.name = "CB10_Fonte"; t.hideFlags = HideFlags.HideAndDontSave;
            var m = new Material(molde.material); m.name = "CB10_Fonte"; m.hideFlags = HideFlags.HideAndDontSave; m.SetTexture(Shader.PropertyToID("_MainTex"), t); m.SetFloat(Shader.PropertyToID("_TextureWidth"), w); m.SetFloat(Shader.PropertyToID("_TextureHeight"), w);
            nova = UnityEngine.Object.Instantiate(molde); nova.name = "CB10_Fonte"; nova.hideFlags = HideFlags.HideAndDontSave; nova.material = m;
            Campo("m_GlyphTable", G); Campo("m_CharacterTable", C); Campo("m_AtlasTexture", t); Campo("m_AtlasTextures", new[] { t }); Campo("m_AtlasTextureIndex", 0); Campo("m_AtlasWidth", w); Campo("m_AtlasHeight", w);
            Campo("m_GlyphLookupDictionary", null); Campo("m_CharacterLookupDictionary", null);
            nova.fallbackFontAssetTable = new List<TMP_FontAsset>();
            nova.ReadFontAssetDefinition();
            CB10.Aviso("fonte: " + n + " letras, tem " + nova.HasCharacter(C[0].unicode > 0 ? (char)C[0].unicode : ' '));
        }
    }
}
