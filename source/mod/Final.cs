using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// Final do torneio com mais de 4: a cena do jogo so apresenta 4 jogadores. Depois do quarto, voltamos a cena no trecho
// de um dos quatro e mostramos o 5o, o 6o... com a camera, a luz, a fala e as coberturas de cada um.
public class CB10Apresenta : MonoBehaviour
{
    public static CB10Apresenta agora; public static bool extra; static bool meu; static WwiseEventList sons;
    static string[] falas { get { var r = new string[falasEn.Length]; for (int i = 0; i < r.Length; i++) r[i] = CB10.L(falasPt[i], falasEn[i]); return r; } }
    static readonly string[] falasEn = { "Look alive, it's player number five!", "Full of tricks, it's player number six!", "Sent from heaven, it's player number seven!", "Fashionably late, it's player number eight!", "Looking so fine, it's player number nine!", "Let's hear it again for player number ten!" };
    static readonly string[] falasPt = { "Já chega com afinco, é o jogador número cinco!", "Chegou a sua vez, é o jogador número seis!", "Ninguém se mete com o jogador número sete!", "Veio todo afoito, é o jogador número oito!", "Olha como se move, é o jogador número nove!", "Da cabeça aos pés, é o jogador número dez!" };
    const float Inicio = 17.6f, Trecho = 5, Salto = .51f, Fim = 4.9f;
    TournamentModeDataModule t; TournamentResultState estado; Cutscene cena; Transform camera_; readonly List<TastyPlayerInfo> fila = new List<TastyPlayerInfo>();
    float relogio; int ultimo = -1, vez = -1, trecho, feito; Vector3 camP; Quaternion camR; Transform tampo, tampoBase; GameObject luz, luzBase; Vector3 tampoP, tampoE; bool acabou;

    public static Transform Filho(Transform p, string nome)
    {
        if (p == null) return null; if (p.name == nome) return p;
        for (int i = 0; i < p.childCount; i++) { var r = Filho(p.GetChild(i), nome); if (r != null) return r; }
        return null;
    }
    static int Base(int j, List<TastyPlayerInfo> L) { int s = j % 4; if (s < L.Count && L[s].IsSpawned) return s; for (int i = 0; i < 4 && i < L.Count; i++) if (L[i].IsSpawned) return i; return 0; }

    // chamado quando qualquer cena comeca
    public static void Cena(Cutscene c)
    {
        try
        {
            extra = false; var t = GameModeDataModule<TournamentModeDataModule>.Instance; if (t == null || c == null || OnlineGameSystem.IsPlayingOnline) return;
            bool fala = c == t.ResultCutscene, sobe = c == t.OutroCutscene; if (!fala && !sobe) return;
            var P = CB10.Sistema().PlayersParty.Players; int n = 0;
            for (int i = 4; i < P.Count; i++)
            {
                var p = P[i]; if (!p.IsSpawned || p.CakeModel == null) continue; n++; var q = P[Base(i, P)]; if (q.CakeModel == null) continue;
                var x = p.CakeModel.gameObject.GetComponent<CB10Espelho>(); if (x == null) x = p.CakeModel.gameObject.AddComponent<CB10Espelho>();
                x.Ligar(q.CakeModel, c); x.ate = sobe ? Time.time + 2.3f : 0;      // senta no pedestal igual aos quatro primeiros
            }
            if (n == 0) return;
            if (fala)
            {
                foreach (var p in P) if (p.IsSpawned && escala < 1) p.PlayerDataModule.transform.localScale = p.PlayerDataModule.transform.localScale * escala;
                CB10Nitido.Ligar(t);
                if (agora != null) Destroy(agora); agora = c.gameObject.AddComponent<CB10Apresenta>(); agora.cena = c; agora.t = t; agora.camera_ = c.m_SceneCameraSettingsToUse == null ? null : c.m_SceneCameraSettingsToUse.transform;
                for (int i = 4; i < P.Count; i++) if (P[i].IsSpawned) agora.fila.Add(P[i]);
                for (int i = 0; i < 4 && i < P.Count; i++) if (P[i].IsSpawned) agora.ultimo = i;
                sons = c.GetComponent<WwiseEventList>();
            }
            CB10.Aviso("final: " + (fala ? "apresenta mais " + n + " depois do quarto" : "pedestais sobem"));
        }
        catch (Exception e) { CB10.Aviso("final: " + e); }
    }
    // o jogo avisa a hora de mostrar as coberturas de cada um; false = ignora
    public static bool Evento(TournamentResultState s, int id)
    {
        if (agora == null) return true; if (extra) return false;
        agora.estado = s; agora.relogio = Inicio + 1 + Trecho * id; return true;
    }
    public static bool Som(WwiseEventList l) { return !extra || meu || (UnityEngine.Object)l == null || l != sons; }
    void Tocar(int i) { if (sons == null) return; meu = true; try { sons.SendSoundEvent(i); } finally { meu = false; } }

    void Update()
    {
        if (acabou || cena == null) return; if (Cutscene.CurrentPlayingCutscene != cena) { if (relogio > 1) Parar(); return; }
        relogio += Time.deltaTime;
        try
        {
            if (vez < 0) { if (estado != null && ultimo >= 0 && relogio >= Inicio + Trecho * ultimo + Fim) Proximo(); return; }
            float x = relogio - Inicio - Trecho * trecho;
            if (feito == 0 && x > .55f) { feito = 1; Tocar(0); }
            if (feito == 1 && x > .65f) { feito = 2; Tocar(4); }
            if (feito == 2 && x > 1) { feito = 3; typeof(TournamentResultState).GetMethod("DisplayScoreSummaryForPlayer", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(estado, new object[] { fila[vez], null }); }
            if (feito == 3 && x > 1.35f) { feito = 4; Tocar(1); }
            if (x >= Fim) Proximo();
        }
        catch (Exception e) { CB10.Aviso("final: " + e); Sair(); }
    }
    void Proximo()
    {
        Apagar(); if (vez >= 0 && casas != null) antesCasa = Casa(fila[vez]); vez++; if (vez >= fila.Count) { Sair(); return; }
        var p = fila[vez]; trecho = Base(p.PlayerIndex, CB10.Sistema().PlayersParty.Players); feito = 0; extra = true;
        relogio = Inicio + Trecho * trecho + Salto; cena.m_Director.time = relogio;
        if (camera_ != null) { camP = camera_.position; camR = camera_.rotation; }
        PlayerResultPlate a = Prato(p), b = Prato(CB10.Sistema().PlayersParty.Players[trecho]); tampo = tampoBase = null; luz = luzBase = null; if (a == null || b == null) return;
        tampo = Filho(a.transform, "StandTop"); tampoBase = Filho(b.transform, "StandTop"); if (tampo != null) { tampoP = tampo.localPosition; tampoE = tampo.localScale; }
        var l = Filho(a.transform, "WinnerSpotLight"); if (l != null) luz = l.gameObject; l = Filho(b.transform, "WinnerSpotLight"); if (l != null) luzBase = l.gameObject;
    }
    PlayerResultPlate Prato(TastyPlayerInfo p) { foreach (var x in t.DecorationPlateInstances) if (x != null && x.PlayerInfo == p) return x; return null; }
    void Apagar() { if (tampo != null) { tampo.localPosition = tampoP; tampo.localScale = tampoE; } if (luz != null) luz.SetActive(false); tampo = null; luz = null; }
    // volta para o resto da cena do jogo, bem na hora em que a camera se afasta
    void Sair() { bool ia = extra; Parar(); if (ia && cena != null && Cutscene.CurrentPlayingCutscene == cena) cena.m_Director.time = Inicio + 20; CB10.Aviso("final: apresentou " + Mathf.Min(vez, fila.Count) + " a mais"); }
    void Parar() { Apagar(); Todos(); extra = false; acabou = true; if (agora == this) agora = null; }
    void OnDestroy() { if (agora == this) { agora = null; extra = false; } }

    void LateUpdate()
    {
        if (!extra || acabou || vez < 0 || vez >= fila.Count || agora != this) return; float x = relogio - Inicio - Trecho * trecho;
        Acordar(x);
        if (tampo != null && tampoBase != null) { tampo.localPosition = tampoBase.localPosition; tampo.localScale = tampoBase.localScale; }
        if (luz != null && luzBase != null && luz.activeSelf != luzBase.activeSelf) luz.SetActive(luzBase.activeSelf);
        var a = Prato(fila[vez]); var foco = a == null ? null : Filho(a.transform, "CameraPositionForFocus");
        if (camera_ != null && foco != null) { float k = Mathf.SmoothStep(0, 1, (x - Salto) / .5f); camera_.position = Vector3.Lerp(camP, foco.position, k); camera_.rotation = Quaternion.Slerp(camR, foco.rotation, k); }
        var d = t.TutorialDialogPopup; int j = fila[vez].PlayerIndex - 4;
        if (d != null && d.IsOpen && d.m_MainText != null && j >= 0 && j < falas.Length && d.CurrentDialogData.MainTextID >= 259 && d.CurrentDialogData.MainTextID <= 262 && d.m_MainText.text != falas[j]) d.m_MainText.text = falas[j];
    }

    // a mesa desse canto so tem 6 m de largura: com mais de 4, pedestais, doces e luzes encolhem juntos ate a fileira caber nela
    public static float escala = 1;
    public static void Arrumar(TournamentModeDataModule t)
    {
        try
        {
            escala = 1; if (OnlineGameSystem.IsPlayingOnline) return; int n = 0; foreach (var p in CB10.Sistema().PlayersParty.Players) if (p.IsSpawned) n++; if (n <= 4 || t.CentralPlateLocation == null) return;
            float k = escala = Mathf.Min(1, 5.64f / ((n - 1) * 1.17f + 1.14f)), w = Mathf.Clamp01((1 - k) / .517f); t.DecorationPlateSpacing = 1.17f * k;
            foreach (var l in t.DecorationPlateInstances)
            {
                l.transform.localScale = l.transform.localScale * k; var luz = Filho(l.transform, "WinnerSpotLight");
                if (luz != null) { var q = luz.localPosition; q.y *= Mathf.Lerp(1, .73f, w) / k; luz.localPosition = q; }
            }
            if (t.OutroCutscene != null) { Perto(Filho(t.OutroCutscene.transform, "CameraPos_DuringSpin"), 1.44f, 10.5f, w); Perto(Filho(t.OutroCutscene.transform, "CameraPos_AfterSpin"), 2.15f, 9.4f, w); }
            if (t.ResultCutscene != null)
            {
                var r = t.ResultCutscene.transform; Perto(Filho(r, "DefaultPos"), .9f, 9.7f, w);
                var m = Filho(r, "MascotEndPosition"); var s = Filho(r, "MascotToEndLocationSpline");
                if (m != null)
                {
                    var alvo = Vector3.Lerp(m.position, new Vector3(-5.55f, m.position.y, 13), w); m.position = alvo; var h = s == null ? null : s.GetComponent<BezierCurveHolder>();
                    if (h != null && h.m_Data != null && h.m_Data.ControlPoints.Count > 1) { var c = h.m_Data.ControlPoints[h.m_Data.ControlPoints.Count - 1]; Vector3 l = s.InverseTransformPoint(alvo), dif = l - c.Position; c.Position = l; c.LeftTangent += dif; c.RightTangent += dif; h.m_Data.CreateSamplePoints(); }
                }
            }
            CB10.Aviso("final: " + n + " pedestais na mesa, tamanho " + k);
        }
        catch (Exception e) { CB10.Aviso("final: " + e); }
    }
    static void Perto(Transform c, float y, float z, float w) { if (c != null) c.position = Vector3.Lerp(c.position, new Vector3(c.position.x, y, z), w); }

    // o jogo congela a animacao de quem esta fora da tela, e os extras copiam a pose de um dos quatro primeiros: enquanto ele estiver
    // longe da camera, fica bem pequenino dentro do doce apresentado, so para continuar se mexendo
    class Fonte { public TastyPlayerInfo p; public Vector3 lugar, tam; public bool fora; public int casa; }
    List<Fonte> fontes; Dictionary<TastyPlayerInfo, int> casas; int antesCasa;
    int Casa(TastyPlayerInfo p) { int r; return casas != null && casas.TryGetValue(p, out r) ? r : 0; }
    void Acordar(float x)
    {
        if (fontes == null)
        {
            casas = new Dictionary<TastyPlayerInfo, int>(); fontes = new List<Fonte>(); foreach (var p in CB10.Sistema().PlayersParty.Players) if (p.IsSpawned) casas[p] = casas.Count;
            foreach (var p in CB10.Sistema().PlayersParty.Players) if (p.IsSpawned && p.PlayerIndex < 4) { var r = p.PlayerDataModule.transform; fontes.Add(new Fonte { p = p, lugar = r.position, tam = r.localScale, casa = Casa(p) }); }
            antesCasa = Casa(CB10.Sistema().PlayersParty.Players[ultimo]);
        }
        var q = fila[vez]; int c = Casa(q); bool chegou = x > Salto + .6f;
        foreach (var f in fontes)
        {
            bool fora = Mathf.Abs(f.casa - c) >= 3 && (chegou || Mathf.Abs(f.casa - antesCasa) >= 3); var r = f.p.PlayerDataModule.transform;
            if (fora) { r.position = q.PlayerDataModule.transform.position + Vector3.up * .3f * escala; r.localScale = f.tam * .02f; f.fora = true; } else if (f.fora) Voltar(f);
        }
    }
    static void Voltar(Fonte f) { f.fora = false; if (f.p.PlayerDataModule == null) return; var r = f.p.PlayerDataModule.transform; r.position = f.lugar; r.localScale = f.tam; }
    void Todos() { if (fontes != null) foreach (var f in fontes) if (f.fora) Voltar(f); }
    public bool Fechada { get { return !acabou && relogio > Inicio + .1f; } }

    public static void Cor(PlayerResultPlate p, TastyPlayerInfo j)
    {
        try
        {
            if (j == null || j.PlayerIndex < 4 || p.Renderers == null) return;
            foreach (var r in p.Renderers) if (r != null && r.sharedMaterial != null) { var m = new Material(r.sharedMaterial); m.SetColor(Shader.PropertyToID("_Color"), j.PlayerColor); m.SetColor(Shader.PropertyToID("_AdditionalFresnelHighColor"), Color.Lerp(j.PlayerColor, Color.white, .5f)); r.sharedMaterial = m; }
            foreach (var x in p.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)) if (x.name == "PlayerText") x.text = "P" + (j.PlayerIndex + 1);
            CB10.PintarPapel(p.transform, j.PlayerColor);
        }
        catch (Exception e) { CB10.Aviso("final: " + e); }
    }
}

// Loja com 6 ou mais: 5 produtos no carrinho, reposicao mais rapida e mais tempo
public static class CB10Loja
{
    static float tempo = -1; static int itens;
    public static void Abrir(TournamentShoppingState e)
    {
        try
        {
            var ts = Singleton<GameSystemsManager>.Instance.GetGameSystem<TastyTournamentSystem>(); if (ts == null || ts.CurrentTournamentData == null) return; var cfg = ts.Settings;
            if (tempo < 0) { tempo = cfg.TimeToPickReward; itens = cfg.RewardCountToSpawn; }
            cfg.TimeToPickReward = tempo; cfg.RewardCountToSpawn = itens; if (OnlineGameSystem.IsPlayingOnline) return;
            cfg.TimeToPickReward = 30;      // a pedido: 30 segundos em todas as lojas, com qualquer numero de jogadores
            int n = 0; foreach (var p in CB10.Sistema().PlayersParty.Players) if (p.IsSpawned) n++; if (n < 6) { CB10.Aviso("loja: " + n + " jogadores, 30s"); return; }
            cfg.RewardCountToSpawn = 5;
            var lugar = ts.CurrentTournamentData.CurrentSceneLocation; var s = lugar == null ? null : lugar.IngredientShop; if (s != null) Mais(s);
            CB10.Aviso("loja: " + n + " jogadores, " + (s == null ? 0 : s.m_IngredientAnchors.Length) + " produtos, " + cfg.TimeToPickReward + "s");
        }
        catch (Exception x) { CB10.Aviso("loja: " + x); }
    }
    static void Mais(TournamentIngredientShop s)
    {
        var a = s.m_IngredientAnchors; if (a.Length != 3) return; var meio = a[1]; var bandeira = CB10Apresenta.Filho(s.transform, "PriceFlagAnchor02"); if (bandeira == null || meio.Anchor == null) return;
        var L = new List<TournamentIngredientShop.IngredientAnchor>(a);
        for (int k = -1; k <= 1; k += 2)
        {
            // no vao entre o produto do meio e o da porta
            var ap = UnityEngine.Object.Instantiate(meio.Anchor.gameObject, meio.Anchor.parent).transform; ap.name = "CB10_Produto"; ap.localPosition = meio.Anchor.localPosition + new Vector3(.7f * k, 0, 0);
            var b = UnityEngine.Object.Instantiate(bandeira.gameObject, bandeira.parent).transform; b.name = "CB10_Preco"; b.localPosition = bandeira.localPosition + new Vector3(.7f * k, 0, 0);
            Transform f = CB10Apresenta.Filho(b, "PriceFlag"), g = CB10Apresenta.Filho(b, "PriceFlagLarge"), pt = CB10Apresenta.Filho(b, "ToppingAppear_PFX");
            var x = new TournamentIngredientShop.IngredientAnchor { ChanceForLargeSpawn = 0, Anchor = ap, DelayBeforeRespawn = meio.DelayBeforeRespawn };
            if (f != null) { x.DefaultPriceObject = f.gameObject; x.DefaultPriceText = f.GetComponentInChildren<TMPro.TextMeshProUGUI>(true); f.gameObject.SetActive(false); }
            if (g != null) { x.LargePriceObject = g.gameObject; x.LargePriceText = g.GetComponentInChildren<TMPro.TextMeshProUGUI>(true); g.gameObject.SetActive(false); }
            if (pt != null) x.m_SpawnParticleInstance = pt.GetComponent<ParticleSystem>();
            x.TournamentIngredientShop = s; L.Add(x);
        }
        foreach (var x in L) x.DelayBeforeRespawn = .5f;
        s.m_IngredientAnchors = L.ToArray();
    }
}

// com tudo menor a camera chega mais perto do doce, e o foco do jogo (distancia fixa) precisa chegar junto
public class CB10Nitido : MonoBehaviour
{
    class Foco { public UnityEngine.Rendering.PostProcessing.DepthOfField d; public float s, n; }
    readonly List<Foco> L = new List<Foco>(); TournamentModeDataModule t; float k = 1; bool vencedor;
    public static void Ligar(TournamentModeDataModule t)
    {
        if (CB10Apresenta.escala >= 1 || t.gameObject.GetComponent<CB10Nitido>() != null) return; var c = t.gameObject.AddComponent<CB10Nitido>(); c.t = t;
        foreach (var v in FindObjectsOfType<UnityEngine.Rendering.PostProcessing.PostProcessVolume>())
        {
            UnityEngine.Rendering.PostProcessing.DepthOfField d = null; if (v.profile == null || !v.profile.TryGetSettings<UnityEngine.Rendering.PostProcessing.DepthOfField>(out d) || d == null) continue;
            c.L.Add(new Foco { d = d, s = d.focusDistance.value, n = d.aperture.value });
        }
    }
    void LateUpdate()
    {
        if (t.FinalCutscene != null && Cutscene.CurrentPlayingCutscene == t.FinalCutscene) vencedor = true;
        float quer = vencedor || CB10Apresenta.agora != null && CB10Apresenta.agora.Fechada ? CB10Apresenta.escala : 1;
        k = Mathf.Lerp(k, quer, Mathf.Clamp01(Time.deltaTime * 7)); foreach (var f in L) if (f.d != null) { f.d.focusDistance.value = f.s * k; f.d.aperture.value = Mathf.Min(32, f.n / k); }
    }
    void OnDestroy() { foreach (var f in L) if (f.d != null) { f.d.focusDistance.value = f.s; f.d.aperture.value = f.n; } }
}
