using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

// a tela desenhada que ensina o modo antes da partida: a mesma moldura, faixa e botoes dos modos originais, com os nossos desenhos
public static class CB10Tutorial
{
    static Transform guarda;
    static readonly Dictionary<string, Texture2D> feitas = new Dictionary<string, Texture2D>();
    public static SimpleTutorialHUDElement Criar(SimpleTutorialHUDElement molde, string id, int nome, int faixa, int dica, bool desenho)
    {
        if (molde == null) { CB10.Aviso("tutorial: molde ausente para " + id); return null; }
        if (guarda == null) { var g = new GameObject("CB10_Tutoriais"); g.SetActive(false); UnityEngine.Object.DontDestroyOnLoad(g); guarda = g.transform; }
        var go = UnityEngine.Object.Instantiate(molde.gameObject, guarda); go.name = "CB10_Tutorial" + id;
        Transform centro = null;
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "CenterGroup" || t.name == "CentralGroup") centro = t;
            if (desenho && (t.name == "Scores" || t.name == "MainGameModeIconImage" || t.name == "MinigameIcon")) t.gameObject.SetActive(false);
        }
        foreach (var h in go.GetComponentsInChildren<LocalisationHelperComponent>(true))
        {
            string n = h.gameObject.name;
            if (n == "TutorialName") h.m_TextID = nome;
            else if (n == "TutorialTitle") { h.m_TextID = faixa; if (desenho) ((RectTransform)h.transform).sizeDelta = new Vector2(1500, 180); }
            else if (n == "TutorialText" && desenho) h.m_TextID = dica;
        }
        if (!desenho) return go.GetComponent<SimpleTutorialHUDElement>();
        if (centro == null) { CB10.Aviso("tutorial: centro ausente em " + id); UnityEngine.Object.Destroy(go); return null; }
        float cy = ((RectTransform)centro).anchoredPosition.y;
        for (int i = centro.childCount - 1; i >= 0; i--)
        {
            var c = centro.GetChild(i);
            if (!c.name.Contains("Tutorial")) { c.gameObject.SetActive(false); continue; }
            // a dica com o botao fica numa linha so dela, abaixo das legendas dos desenhos
            Meio((RectTransform)c, new Vector2(0, -470 - cy)); ((RectTransform)c).pivot = new Vector2(.5f, .5f);
            for (int k = 0; k < c.childCount; k++) if (c.GetChild(k).name == "TutorialText") { var tx = (RectTransform)c.GetChild(k); tx.pivot = new Vector2(.5f, .5f); Meio(tx, Vector2.zero); }
        }
        var d = new GameObject("CB10_Desenho"); d.layer = go.layer;
        var rt = d.AddComponent<RectTransform>(); rt.SetParent(centro, false); rt.pivot = new Vector2(.5f, .5f); rt.sizeDelta = new Vector2(1620, 580); Meio(rt, new Vector2(0, -104 - cy));
        var r = d.AddComponent<RawImage>(); r.raycastTarget = false;
        d.AddComponent<CB10Desenho>().id = id;
        return go.GetComponent<SimpleTutorialHUDElement>();
    }
    static void Meio(RectTransform t, Vector2 p) { t.anchorMin = t.anchorMax = new Vector2(.5f, .5f); t.anchoredPosition = p; }

    // cada quadro e lido so quando aparece
    public static Texture2D Quadro(string id)
    {
        Texture2D t;
        if (feitas.TryGetValue(id, out t) && t != null) return t;
        using (Stream s = new FileStream(Application.streamingAssetsPath + "/CakeBash10/" + (CB10.Portugues ? "tutorial.dat" : "tutorial_en.dat"), FileMode.Open, FileAccess.Read))
        {
            int n = Int(s), w = Int(s), h = Int(s);
            for (int i = 0; i < n; i++)
            {
                var b = Ler(s, 16); string q = ""; foreach (var x in b) if (x != 32) q += (char)x;
                if (q != id) { s.Seek(w * h, SeekOrigin.Current); continue; }
                b = Ler(s, w * h); var c = new Color[w * h];
                for (int k = 0; k < c.Length; k++) c[k] = new Color(1, 1, 1, b[k] / 255f);
                t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.SetPixels(c); t.Apply(); t.wrapMode = TextureWrapMode.Clamp;
                feitas[id] = t; return t;
            }
        }
        return null;
    }
    static byte[] Ler(Stream s, int n) { var b = new byte[n]; for (int k = 0; k < n;) { int r = s.Read(b, k, n - k); if (r <= 0) throw new Exception("tutorial.dat curto"); k += r; } return b; }
    static int Int(Stream s) { var b = Ler(s, 4); return b[0] | b[1] << 8 | b[2] << 16 | b[3] << 24; }
}

// dois quadros se alternam, como o rabisco tremido dos desenhos do jogo
public class CB10Desenho : MonoBehaviour
{
    public string id; Texture2D[] q; RawImage r; float t; int k;
    void Start()
    {
        r = GetComponent<RawImage>();
        try { q = new[] { CB10Tutorial.Quadro(id + "0"), CB10Tutorial.Quadro(id + "1") }; r.texture = q[0]; CB10.Aviso("tutorial: " + id); }
        catch (Exception e) { CB10.Aviso("tutorial: " + e); r.enabled = false; q = null; }
    }
    void Update() { if (q == null) return; t += Time.unscaledDeltaTime; if (t > .32f) { t = 0; k = 1 - k; r.texture = q[k]; } }
    void OnDestroy() { if (q != null) foreach (var x in q) if (x != null) Destroy(x); }
}

// as musicas das fases duram pouco mais de dois minutos; se a partida passar disso, a musica volta do comeco
public class CB10Musica : MonoBehaviour
{
    float t; TastyMatchSystem ms; SoundSystem ss;
    static float Dura(string n)
    {
        return n == "GardenCafeTrack" ? 128.6f : n == "BeachTrack" ? 128.7f : n == "BirthdayTrack" ? 129.4f : n == "BakeryTrack" ? 128.7f : n == "FactoryTrack" ? 127.2f : 0;
    }
    void Update()
    {
        if (ms == null) ms = Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyMatchSystem>();
        if (ss == null) ss = Singleton<GameSystemsManager>.Instance.GetGameSystem<SoundSystem>();
        if (ms == null || ss == null) return;
        var s = ms.CurrentMatchState;
        if (s != TastyMatchSystem.MatchState.Countdown && s != TastyMatchSystem.MatchState.Running) return;
        t += Time.deltaTime;
        var m = ss.CurrentPlayingTrack; float d = m == null ? 0 : Dura(m.Name);
        if (d <= 0 || t < d - .3f) return;
        t = 0; SoundSystem.PlayTrack(m, true); CB10.Aviso("musica: recomecou " + m.Name);
    }
}
