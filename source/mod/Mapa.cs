using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

// "mapa maior": com 6 ou mais, tudo que e dos jogadores (doces, biscoitos, armas, balas) fica na mesma proporcao,
// entao a fase inteira cresce em volta deles. O cenario nao e esticado: parte dele vem soldada num bloco so
public class CB10Medida : MonoBehaviour
{
    Vector3 cheio; bool tem;
    static bool Perto(Vector3 a, Vector3 b) { return (a - b).sqrMagnitude < 1e-6f; }
    void Awake() { cheio = transform.localScale; tem = true; }
    void LateUpdate()
    {
        // so mexe quando o jogo devolve o item ao tamanho cheio. Quem esta sumindo ou grudado num doce ja vem na proporcao certa
        if (!tem || !Perto(transform.localScale, cheio)) return;
        float e = CB10Itens.escala; if (e == 1) return;
        var pai = transform.parent; if (pai != null && pai.lossyScale.x < .95f) return;
        transform.localScale = cheio * e;
    }
    // os itens sao reaproveitados pelo jogo: voltam ao tamanho cheio antes de ir para a reserva
    void OnDisable() { if (tem) transform.localScale = cheio; }
}

public class CB10Itens : MonoBehaviour
{
    public static float escala = 1; float t; int n; public bool frutas, pinta;
    void Medir(Component c)
    {
        if (c == null || c.gameObject.GetComponent<CB10Medida>() != null) return;
        c.gameObject.AddComponent<CB10Medida>(); n++;
    }
    void LateUpdate()
    {
        escala = CB10.tamanho; t -= Time.deltaTime; if (t > 0) return; t = frutas ? .05f : .12f;
        if (frutas) { foreach (var x in FindObjectsOfType<JamFruit>()) Medir(x); return; }     // so as frutas da torta
        // no Pinta Tudo nao ha balas nem biscoitos: so o pirulito e o que cai e suja a mesa
        if (pinta) { foreach (var x in FindObjectsOfType<ItemGrabInteractable>()) if (x.GetComponent<TastyPlayerDataModule>() == null) Medir(x); foreach (var x in FindObjectsOfType<WeaponItem>()) Medir(x); foreach (var x in FindObjectsOfType<FracturedContainerObject>()) if (x.GetComponent<PoolableDataModule>() != null) Medir(x); return; }
        foreach (var x in FindObjectsOfType<ItemGrabInteractable>()) if (x.GetComponent<TastyPlayerDataModule>() == null) Medir(x);
        foreach (var x in FindObjectsOfType<WeaponItem>()) Medir(x);
        foreach (var x in FindObjectsOfType<PickableCandy>()) Medir(x);
        foreach (var x in FindObjectsOfType<CookieBashBreakable>()) Medir(x);
        foreach (var x in FindObjectsOfType<FracturedContainerObject>()) if (x.GetComponent<PoolableDataModule>() != null) Medir(x);     // o que cai e suja a mesa
    }
    void OnDestroy() { escala = 1; if (n > 0) CB10.Aviso("mapa maior: " + n + (frutas ? " frutas" : " itens") + " na proporcao dos doces"); }
}

// a camera chega mais perto ate caber todo mundo, para os doces nao ficarem pequenos na tela
public class CB10Lente : MonoBehaviour
{
    public float limite = .28f;
    SceneCameraSettings s; Transform c; Vector3 p0; float d0, f, dx, dy, soma, tempo; bool pronta;
    readonly List<Vector3> q = new List<Vector3>();
    // o jogo desfoca por distancia fixa em cada mapa; se a camera chega perto e o foco nao vem junto, a frente da mesa embaca
    class Foco { public DepthOfField d; public float s, n; }
    List<Foco> focos;
    void Focar(float perto)
    {
        if (focos == null)
        {
            focos = new List<Foco>();
            foreach (var v in FindObjectsOfType<PostProcessVolume>())
            {
                DepthOfField d = null; if (v.profile == null || !v.profile.TryGetSettings<DepthOfField>(out d) || d == null) continue;
                focos.Add(new Foco { d = d, s = d.focusDistance.value, n = d.aperture.value });
            }
            CB10.Aviso("camera: foco acompanha em " + focos.Count + " ajuste(s)" + (focos.Count > 0 ? ", era " + focos[0].s + " m" : ""));
        }
        foreach (var x in focos)
        {
            float fl = x.d.focalLength.value * .001f, s = Mathf.Max(1.5f, x.s - perto), z = x.s * .72f;
            // de perto a lente desfoca mais; a abertura compensa e a mesa fica tao nitida quanto no original, com uma folga
            x.d.focusDistance.value = s; x.d.aperture.value = x.n * (x.s - fl) / (s - fl) * z / Mathf.Max(.8f, z - perto) * (1 + .35f * Mathf.Clamp01(perto * 2));
        }
    }
    bool Cabe(float a, float lim, float cima, float baixo, out float x, out float y)
    {
        float x0 = -99, x1 = 99, y0 = -99, y1 = 99;
        foreach (var v in q)
        {
            float z = v.z - a; if (z < 1) { x = y = 0; return false; }
            x0 = Mathf.Max(x0, v.x + .45f - z * lim); x1 = Mathf.Min(x1, v.x - .45f + z * lim);
            y0 = Mathf.Max(y0, v.y + 1.0f - z * cima); y1 = Mathf.Min(y1, v.y - .30f + z * baixo);
        }
        x = Mathf.Clamp(0, x0, x1); y = Mathf.Clamp(0, y0, y1); return x0 <= x1 && y0 <= y1;
    }
    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0) return;
        if (s == null)
        {
            s = SceneCameraSettings.GetHighestPriorityActiveSettings(); if (s == null || s.m_CameraSpawnPoint == null) { s = null; return; }
            c = s.m_CameraSpawnPoint; p0 = c.position; d0 = s.m_ReferenceDistance;
        }
        var ms = Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyMatchSystem>(); var cs = CB10.Sistema();
        float alvo = 0, ax = 0, ay = 0; bool achou = false;
        if (ms != null && cs != null && ms.CurrentMatchState != TastyMatchSystem.MatchState.Invalid && ms.CurrentMatchState != TastyMatchSystem.MatchState.Ended)
        {
            q.Clear(); var inv = Quaternion.Inverse(c.rotation);
            foreach (var p in cs.PlayersParty.Players) if (p.IsSpawned && p.PlayerDataModule != null) { Vector3 v = p.PlayerDataModule.transform.position; if (v.y > p0.y - 12) q.Add(inv * (v - p0)); }
            if (q.Count > 0)
            {
                float tan = Mathf.Tan(s.m_CameraFieldOfView * .00872665f), lim = tan * 1.7778f * .93f, cima = tan * .80f, baixo = tan * .90f, lo = 0, hi = d0 * limite, x, y;
                if (Cabe(hi, lim, cima, baixo, out x, out y)) { lo = hi; ax = x; ay = y; }
                else for (int i = 0; i < 9; i++) { float m = (lo + hi) * .5f; if (Cabe(m, lim, cima, baixo, out x, out y)) { lo = m; ax = x; ay = y; } else hi = m; }
                alvo = lo; tempo += dt; soma += dt * f / d0; achou = true;
            }
        }
        // a partida ja abre enquadrada: nada de zoom na largada
        if (!pronta)
        {
            if (!achou) return;
            pronta = true; f = alvo; dx = ax; dy = ay; c.position = p0 + c.rotation * new Vector3(dx, dy, f); s.m_ReferenceDistance = d0 - f;
            foreach (var k in FindObjectsOfType<TastyCameraController>()) k.Warp(s);
            Focar(f); return;
        }
        // afasta depressa quando alguem se distancia e aproxima devagar, para nao enjoar
        f += (alvo - f) * (1 - Mathf.Exp(-dt * (alvo < f ? 3.2f : .30f))); dx += (ax - dx) * (1 - Mathf.Exp(-dt * 1.8f)); dy += (ay - dy) * (1 - Mathf.Exp(-dt * 1.8f));
        c.position = p0 + c.rotation * new Vector3(dx, dy, f); s.m_ReferenceDistance = d0 - f; Focar(f);
    }
    void OnDestroy()
    {
        if (focos != null) foreach (var x in focos) if (x.d != null) { x.d.focusDistance.value = x.s; x.d.aperture.value = x.n; }
        if (c != null) c.position = p0; if (s != null) s.m_ReferenceDistance = d0;
        if (tempo > 1) CB10.Aviso("camera: em media " + (int)(100 * soma / tempo) + "% mais perto");
    }
}

// confeitaria: a caixa de doces que cai fica na proporcao dos doces e mais longe da beira, para dar para passar por tras
public class CB10Caixas : MonoBehaviour
{
    readonly List<KeyValuePair<Transform, Vector3>> tam = new List<KeyValuePair<Transform, Vector3>>(), lugar = new List<KeyValuePair<Transform, Vector3>>();
    void Start()
    {
        try
        {
            float e = CB10.tamanho; int n = 0;
            foreach (var x in FindObjectsOfType<CakeBoxMapEvent>())
            {
                for (int i = 0; i < x.transform.childCount; i++)
                {
                    var t = x.transform.GetChild(i); if (!t.name.StartsWith("CakeBox_")) continue; n++;
                    // o aviso no chao e de particulas, e cada uma so obedece ao proprio tamanho
                    if (t.GetComponent<ParticleSystem>() == null) Menor(t, e); else foreach (var q in t.GetComponentsInChildren<ParticleSystem>(true)) Menor(q.transform, e);
                }
                foreach (var a in x.m_CakeBoxPatterns) foreach (var b in a.CakeBoxes)
                    {
                        var t = b.BoxLocation; bool ja = t == null; foreach (var k in lugar) if (k.Key == t) ja = true; if (ja) continue;
                        lugar.Add(new KeyValuePair<Transform, Vector3>(t, t.position)); Vector3 p = t.position;
                        t.position = new Vector3(Mathf.Abs(p.x) > 1 ? p.x * .88f : p.x, p.y, Mathf.Abs(p.z) > 1 ? p.z * .88f : p.z);
                    }
            }
            if (n > 0) CB10.Aviso("caixa de doces: " + n + " pecas em " + (int)(e * 100) + "%");
        }
        catch (Exception ex) { CB10.Aviso("caixa de doces: " + ex); }
    }
    void Menor(Transform t, float e) { tam.Add(new KeyValuePair<Transform, Vector3>(t, t.localScale)); t.localScale = t.localScale * e; }
    void OnDestroy() { foreach (var x in tam) if (x.Key != null) x.Key.localScale = x.Value; foreach (var x in lugar) if (x.Key != null) x.Key.position = x.Value; }
}
