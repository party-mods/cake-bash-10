using System;
using System.Collections.Generic;
using UnityEngine;

// a pomba do patio avisa onde vai bicar: para, a marca fecha no chao e so entao vem a bicada
public class CB10Bicada : MonoBehaviour
{
    const float ESPERA = .55f, SOME = .16f;
    static bool livre;
    PigeonDataModule p; Attack a; float forca, t, fim; GameObject alvo; int fase = -1;
    Transform s, fundo, aro, xis; Mesh aroM, xisM;
    // verdadeiro quando a bicada fica para depois do aviso
    public static bool Segurar(AttackLauncher l, Attack at, float forca, GameObject alvo)
    {
        if (livre || at == null || PombaoGameMode.ativo) return false;
        var p = l.GetComponent<PigeonDataModule>(); if (p == null || p.AttackLauncher != l || p.AIController == null || p.NavMeshAgent == null) return false;
        if (l.IsAttacking) return false;
        var b = p.GetComponent<CB10Bicada>(); if (b == null) { b = p.gameObject.AddComponent<CB10Bicada>(); b.p = p; b.Montar(); }
        if (b.fase >= 0) return true;
        b.a = at; b.forca = forca; b.alvo = alvo; b.fase = 0; b.t = 0; p.AIController.enabled = false; p.NavMeshAgent.velocity = Vector3.zero;
        return true;
    }
    void Montar()
    {
        if (!CB10Pecas.tex.ContainsKey("marca")) CB10Pecas.Mais("bicada.dat");
        s = new GameObject("CB10_AvisoBicada").transform;
        fundo = CB10Pecas.Sombra(s, new Color(1, .16f, .22f, .34f));
        aro = CB10Pecas.Marca(s, 1, out aroM); xis = CB10Pecas.Marca(s, 0, out xisM);
        aro.localPosition = new Vector3(0, .012f, 0); xis.localPosition = new Vector3(0, .02f, 0); s.gameObject.SetActive(false);
    }
    void LateUpdate()
    {
        if (fase < 0) return;
        // o jogo mandou a pomba embora no meio do aviso
        if (!p.NavMeshAgent.enabled) { Largar(false); return; }
        t += Time.deltaTime;
        if (fase == 0)
        {
            p.NavMeshAgent.velocity = Vector3.zero;
            if (!s.gameObject.activeSelf) s.gameObject.SetActive(true);
            if (t >= ESPERA)
            {
                fase = 1; fim = ESPERA + a.m_Delay + a.m_Duration;
                livre = true; try { p.AttackLauncher.ExecuteAttack(a, forca, alvo); } finally { livre = false; }
            }
        }
        else if (t >= fim) { Largar(true); return; }
        // o bico acerta um pouco a frente do corpo
        float k = Mathf.Clamp01(t / (ESPERA + a.m_Delay)), e = p.transform.lossyScale.z, r = .66f * Mathf.Clamp01(t / .10f) * Mathf.Clamp01((fim - t) / SOME + (fase == 0 ? 1 : 0));
        s.position = p.transform.position + p.transform.forward * (1.8f * e) + Vector3.up * .05f; s.localScale = new Vector3(r + .0001f, 1, r + .0001f);
        int n = (int)(t / .15f); CB10Pecas.Quadro(aroM, n, 1); CB10Pecas.Quadro(xisM, n + 1, 0);
        float f = Mathf.Lerp(.25f, 1.02f, Mathf.Clamp01(k * 2.5f)), g = Mathf.Lerp(2.1f, 1.22f, k * k * (3 - 2 * k)), x = k < 1 ? .52f : .95f;
        fundo.localScale = new Vector3(f, 1, f); aro.localScale = new Vector3(g, 1, g); xis.localScale = new Vector3(x, 1, x);
    }
    void Largar(bool volta) { fase = -1; if (s != null) s.gameObject.SetActive(false); if (volta) p.AIController.enabled = true; }
    void OnDisable() { if (fase >= 0) Largar(false); }
    void OnDestroy() { if (s != null) Destroy(s.gameObject); }
}

// ovo quebrado que deixa a poca da cozinha do jogo: quem pisa anda devagar
public class CB10Derrame
{
    class Suja { public GameObject go; public Vector3 p; public float t; }
    readonly List<Suja> pocas = new List<Suja>(); readonly HashSet<TastyPlayerDataModule> lentos = new HashSet<TastyPlayerDataModule>();
    const float SECA = 10; readonly float tam; readonly Transform pai; readonly bool pode; public int quantas; public readonly bool coco; readonly Vector4 canal = new Vector4(0, 1, 0, 0);
    public CB10Derrame(Transform pai, float tam, string quem)
    {
        this.pai = pai; this.tam = tam;
        try
        {
            var ms = Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyMatchSystem>();
            string cena = ms == null || ms.CurrentMapInfo == null || ms.CurrentMapInfo.SceneName == null ? "" : ms.CurrentMapInfo.SceneName.ToLower();
            // so a confeitaria mostra ovo de fabrica; as outras mesas passam a mostrar tambem
            bool patio = cena.Contains("gardencafe"), pronta = cena.Contains("bakerydisplay");
            if (patio) { foreach (var x in UnityEngine.Object.FindObjectsOfType<PigeonPooEvent>()) if (!coco) coco = CB10Coco.Achar(x); if (coco) canal = new Vector4(1, 0, 0, 0); }
            // no resto, o que ja cai em cada mapa do jogo: gelatina no aniversario, areia na praia, bomba de banho no fogao
            else if (!pronta && CB10Coco.Queda()) { coco = true; canal = cena.Contains("factory") ? new Vector4(0, 1, 0, 0) : new Vector4(1, 0, 0, 0); }
            foreach (var l in UnityEngine.Object.FindObjectsOfType<LiquidRenderer>())
            {
                if (l.m_LiquidRenderer == null) continue; pode = true; if (pronta || coco) continue;
                CB10Pecas.Mais("ovojogo.dat"); l.m_LiquidRenderer.sharedMaterial = ComOvo(l.m_LiquidRenderer.sharedMaterial);
                // no aniversario o primeiro liquido e a geleia verde, que tingia o ovo onde ele e mais fino
                if (cena.Contains("birthday")) { var m = l.m_LiquidRenderer.sharedMaterial; m.SetTexture(Shader.PropertyToID("_FirstLiquidTex"), CB10Pecas.tex["ovo_liquido"]); m.SetVector(Shader.PropertyToID("_FirstLiquidTex_ST"), new Vector4(.4f, .4f, 0, 0)); m.SetColor(Shader.PropertyToID("_FirstLiquidColor"), Color.white); }
            }
            CB10.Aviso(quem + (coco ? ": " + CB10Coco.nome : ": ovo") + " deixa poca " + pode + " em " + cena);
        }
        catch (Exception e) { pode = false; CB10.Aviso(quem + ": poca de ovo: " + e); }
    }
    // o segundo liquido da mesa vira o ovo, com os numeros do material da confeitaria
    static Material ComOvo(Material de)
    {
        var m = new Material(de); m.shaderKeywords = new[] { "HTF_TWO_LIQUID_TYPE", "_ALPHATEST_ON", "_NORMALMAP" };
        m.SetTexture(Shader.PropertyToID("_SecondLiquidTex"), CB10Pecas.tex["ovo_liquido"]); m.SetVector(Shader.PropertyToID("_SecondLiquidTex_ST"), new Vector4(.4f, .4f, 0, 0));
        m.SetTexture(Shader.PropertyToID("_SecondLiquidNormalTex"), de.GetTexture(Shader.PropertyToID("_FirstLiquidNormalTex"))); m.SetVector(Shader.PropertyToID("_SecondLiquidNormalTex_ST"), new Vector4(1, 1, 0, 0));
        m.SetColor(Shader.PropertyToID("_SecondLiquidColor"), Color.white); m.SetColor(Shader.PropertyToID("_AdditionalFresnelHighColor"), Color.white);
        m.SetFloat(Shader.PropertyToID("_AdditionalFresnelScale"), .4f); m.SetFloat(Shader.PropertyToID("_AdditionalFresnelPower"), 2.5f);
        m.SetFloat(Shader.PropertyToID("_Glossiness"), .75f); m.SetFloat(Shader.PropertyToID("_Cutoff"), .5f); m.SetFloat(Shader.PropertyToID("_LighterEdgesFactor"), 1);
        return m;
    }
    public void Por(Vector3 p)
    {
        if (!pode) return; if (pocas.Count >= 8) pocas[0].t = Mathf.Max(pocas[0].t, SECA);
        var g = new GameObject("CB10_OvoDerramado"); g.SetActive(false); g.transform.SetParent(pai, false); g.transform.position = p;
        var l = g.AddComponent<LiquidSpillBrush>();
        l.m_LiquidColliderLayer = 1 << 19; l.m_SpillDuration = .5f; l.m_UseWithPool = false; l.m_RemoveSpillOnDisable = true;
        l.m_Brush = new BrushStroke { Size = new Vector2(tam, tam), Color = canal, Strength = .3f, Falloff = 1 };
        g.SetActive(true); pocas.Add(new Suja { p = p, go = g }); quantas++;
    }
    public void Passo(float dt)
    {
        if (!pode) return; float r = .45f * tam;
        for (int i = pocas.Count - 1; i >= 0; i--) { var s = pocas[i]; s.t += dt; if (s.t >= SECA) { UnityEngine.Object.Destroy(s.go); pocas.RemoveAt(i); } }
        foreach (var p in CB10.Sistema().PlayersParty.Players)
        {
            if (!p.IsSpawned || p.PlayerDataModule == null || p.PlayerDataModule.MovementController == null) continue;
            var d = p.PlayerDataModule; bool pisa = false;
            foreach (var s in pocas) { Vector3 v = d.transform.position - s.p; if (s.t > .15f && Mathf.Abs(v.y) < .5f && v.x * v.x + v.z * v.z < r * r) pisa = true; }
            if (pisa) { if (lentos.Add(d)) d.MovementController.AddSpeedMultiplier(.20f, this); } else if (lentos.Remove(d)) d.MovementController.RemoveSpeedMultiplier(this);
        }
    }
    public void Limpar()
    {
        foreach (var s in pocas) if (s.go != null) UnityEngine.Object.Destroy(s.go); pocas.Clear();
        foreach (var d in lentos) if (d != null && d.MovementController != null) d.MovementController.RemoveSpeedMultiplier(this); lentos.Clear();
    }
}

// o coco da pomba do patio, com a peca, o estouro e o som originais
public static class CB10Coco
{
    static GameObject pre; public static float tam = 1.8f; public static string nome = "";
    // a peca suja que o proprio mapa derruba nos modos originais
    public static bool Queda()
    {
        foreach (var s in UnityEngine.Object.FindObjectsOfType<ItemSpawner>())
        {
            if (!s.name.Contains("Gross") || s.m_PickablePrefabs == null || s.m_PickablePrefabs.Length == 0 || s.m_PickablePrefabs[0] == null) continue;
            var g = s.m_PickablePrefabs[0]; if (g.GetComponentInChildren<MeshFilter>(true) == null) continue; pre = g; tam = 1.35f; nome = "cai " + g.name; return true;
        }
        return false;
    }
    public static bool Achar(PigeonPooEvent e)
    {
        tam = 1.8f; nome = "coco da pomba"; pre = null; if (e != null && e.m_BirdPooPrefab != null) pre = e.m_BirdPooPrefab.gameObject;
        if (pre != null && pre.GetComponentInChildren<MeshFilter>(true) == null) pre = null;
        return pre != null;
    }
    public static Transform Nova(Transform pai)
    {
        var f = pre.GetComponentInChildren<MeshFilter>(true); var o = new GameObject("CB10_Coco").transform; o.SetParent(pai, false);
        var g = new GameObject("CB10_CocoPeca"); g.transform.SetParent(o, false); g.transform.localRotation = f.transform.localRotation; g.transform.localScale = f.transform.localScale;
        Copia(f, g);
        foreach (var k in f.GetComponentsInChildren<MeshFilter>(true)) if (k != f) { var h = new GameObject("CB10_Dentro"); h.transform.SetParent(g.transform, false); h.transform.localPosition = k.transform.localPosition; h.transform.localRotation = k.transform.localRotation; h.transform.localScale = k.transform.localScale; Copia(k, h); }
        return o;
    }
    static void Copia(MeshFilter f, GameObject g) { g.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh; g.AddComponent<MeshRenderer>().sharedMaterials = f.GetComponent<MeshRenderer>().sharedMaterials; }
    public static void Quebrar(Transform pai, Vector3 p, float esc = 1)
    {
        if (pre == null) return;
        try
        {
            var o = new GameObject("CB10_CocoEstouro"); o.transform.SetParent(pai, false); o.transform.position = p; UnityEngine.Object.Destroy(o, 3);
            var c = pre.GetComponent<FracturedContainerObject>();
            if (c != null && c.m_OnFractureParticlePrefab != null)
            {
                var q = UnityEngine.Object.Instantiate(c.m_OnFractureParticlePrefab.gameObject, p + Vector3.up * .1f, Quaternion.identity);
                foreach (var x in q.GetComponentsInChildren<ParticleSystemPoolPusher>(true)) UnityEngine.Object.Destroy(x);
                foreach (var x in q.GetComponentsInChildren<ParticleSystem>(true)) x.Play();
                UnityEngine.Object.Destroy(q, 3);
            }
            // os pedacos quebrados do proprio objeto
            CB10Cacos q2 = null; var giro = Quaternion.Euler(0, UnityEngine.Random.value * 360, 0);
            foreach (var k in pre.GetComponentsInChildren<FracturedElement>(true))
            {
                var f = k.GetComponent<MeshFilter>(); if (f == null || tam > 1.5f) continue; if (q2 == null) { q2 = o.AddComponent<CB10Cacos>(); q2.chao = p.y; }
                var h = new GameObject("CB10_Caco"); h.transform.SetParent(o.transform, false); Copia(f, h); Vector3 d = giro * pre.transform.InverseTransformPoint(f.transform.position); h.transform.rotation = giro * f.transform.rotation; h.transform.localScale = f.transform.localScale * esc; h.transform.position = p + (d + Vector3.up * .3f) * esc; q2.Mais(h.transform, d);
            }
            var l = pre.GetComponent<WwiseEventList>(); if (l != null && l.m_Events.Count > 0 && l.m_Events[0] != null) l.m_Events[0].Post(o);
        }
        catch (Exception e) { CB10.Aviso("coco da pomba: " + e.Message); }
    }
}

// pedacos que saltam, quicam e somem
public class CB10Cacos : MonoBehaviour
{
    class Um { public Transform o; public Vector3 v, g, e; } readonly List<Um> L = new List<Um>(); float t; public float chao;
    public void Mais(Transform o, Vector3 d) { d.y = 0; L.Add(new Um { o = o, e = o.localScale, v = d.normalized * UnityEngine.Random.Range(1.2f, 2.1f) + Vector3.up * UnityEngine.Random.Range(1.2f, 2.6f), g = UnityEngine.Random.insideUnitSphere * 380 }); }
    void Update()
    {
        float dt = Time.deltaTime; t += dt; float z = Mathf.Clamp01((2.7f - t) / .7f) + .001f;
        foreach (var u in L)
        {
            u.v.y -= 9.8f * dt; Vector3 x = u.o.position + u.v * dt; float h = chao + .10f;
            if (x.y < h) { x.y = h; u.v = new Vector3(u.v.x * .55f, u.v.y < -1 ? -u.v.y * .3f : 0, u.v.z * .55f); u.g *= .35f; }
            u.o.position = x; u.o.rotation = Quaternion.Euler(u.g * dt) * u.o.rotation; u.o.localScale = u.e * z;
        }
    }
}
