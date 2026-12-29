using System;
using System.Collections.Generic;
using UnityEngine;

// Modos do jogo com 6 ou mais: a quantidade das coisas acompanha o numero de jogadores
public class CB10Equilibrio : MonoBehaviour
{
    string modo; int teto; int n; float t; bool feito; CaterpillarCakeSpawnerEvent centopeia; float ultima = -99; int soltas; TastyMatchSystem ms;
    public static void Montar(TastyMatchSystem m, int n)
    {
        if (n < 6 || m.CurrentGameMode == null) return; string x = m.CurrentGameMode.GetType().Name;
        if (Array.IndexOf(new[] { "TastyCakeGameMode", "CookieBashGameMode", "JamJarGameMode", "SparklerGameMode", "SprinklesGameMode", "IceCreamGameMode", "CaterpillarGameMode" }, x) < 0) return;
        var c = new GameObject("CB10_Equilibrio").AddComponent<CB10Equilibrio>(); c.modo = x; c.n = n; c.ms = m;
        if (x == "CaterpillarGameMode") c.Pratos();
    }
    void Update()
    {
        try
        {
            t += Time.deltaTime; if (!feito && (Ajustar() || t > 30)) feito = true;
            if (centopeia != null && ms.CurrentMatchState == TastyMatchSystem.MatchState.Running) Segunda();
        }
        catch (Exception e) { CB10.Aviso("equilibrio: " + e); enabled = false; }
    }
    bool Ajustar()
    {
        if (modo == "CaterpillarGameMode") return true; float f = n / 4f; int armas = 0; var L = FindObjectsOfType<ItemSpawner>(); if (L.Length == 0) return false;
        if (modo == "IceCreamGameMode")
        {
            float g = 1 + (n - 4) * .2f; foreach (var s in L) { s.m_MinSpawnPerTick = Mathf.RoundToInt(s.m_MinSpawnPerTick * g); s.m_MaxSpawnPerTick = Mathf.RoundToInt(s.m_MaxSpawnPerTick * g); s.m_BurstSpawnDelay /= g; }
            CB10.Aviso("equilibrio: napolitano, " + L[0].m_MinSpawnPerTick + " bolas por vez"); return true;
        }
        foreach (var s in L) if ((int)s.m_EventType == 1 && s.m_MaximumLiveSpawnedItems == 2) { s.m_MaximumLiveSpawnedItems = n / 2; if (n >= 8) { s.m_MinSpawnPerTick = 2; s.m_MaxSpawnPerTick = 3; } armas++; }
        string o = "";
        float meio = (4 + (n - 4) * .5f) / 4; int ouro = n >= 8 ? 4 : 3;      // a pedido: so metade do aumento em frutas e biscoitos
        foreach (var s in FindObjectsOfType<CookieSpawner>()) { s.m_BasicCookieDropPerPlayer *= meio; s.m_MaxGoldenSpawnCount = ouro; s.m_DelayBeforeFirstGoldenSpawn = s.m_DelayBetweenGoldenSpawn = 90f / (ouro); o += ", biscoitos por vez " + Mathf.CeilToInt(4 * s.m_BasicCookieDropPerPlayer) + ", dourados " + ouro; }
        foreach (var s in FindObjectsOfType<JamJarFruitSpawner>()) { s.m_BasicFruitDropPerPlayer *= meio; s.m_MaxGoldenSpawnCount = ouro; s.m_DelayBeforeFirstGoldenSpawn = s.m_DelayBetweenGoldenSpawn = 90f / (ouro); o += ", frutas por vez " + Mathf.CeilToInt(4 * s.m_BasicFruitDropPerPlayer) + ", douradas " + ouro; }
        foreach (var s in FindObjectsOfType<LocalisedItemSpawner>()) { float g = Mathf.Min(f, 1.6f); s.m_DropRatePerActivePlayer *= g; s.m_MaxCandyCount = Mathf.RoundToInt(s.m_MaxCandyCount * f); teto = s.m_MaxCandyCount; o += ", teto " + teto + ", doces por vez " + Mathf.RoundToInt(4 * s.m_DropRatePerActivePlayer * s.m_DropDuration); }
        if (modo == "TastyCakeGameMode") foreach (var s in FindObjectsOfType<LocalisedItemSpawner>()) { CB10Jujuba.Montar(s, gameObject); break; }
        CB10.Aviso("equilibrio: " + modo + ", " + n + " jogadores, " + n / 2 + " armas no mapa (" + armas + ")" + o); return true;
    }
    // Centopeia: dois pratos em vez de um, e duas centopeias passeando
    CaterpillarCakePlateController a, b; static CB10Equilibrio agora;
    void Pratos()
    {
        try
        {
            var d = GameModeDataModule<CaterpillarGameModeDataModule>.Instance; if (d == null || d.PlateController == null) return; centopeia = d.CaterpillarSpawner; a = d.PlateController;
            Vector3 p = a.transform.position; b = Instantiate(a.gameObject, a.transform.parent).GetComponent<CaterpillarCakePlateController>(); b.name = "CB10_Prato2";
            a.transform.position = p + Vector3.left * 2.4f; b.transform.position = p + Vector3.right * 2.4f; foreach (var x in new[] { a, b }) { var k = x.GetComponent<NavMeshDynamicSourceCollector>(); if (k != null) k.SetDirty(); }
            agora = this; CB10.Aviso("equilibrio: centopeia com 2 pratos e 2 centopeias");
        }
        catch (Exception e) { CB10.Aviso("equilibrio: " + e); }
    }
    void Segunda()
    {
        int vivas = 0; var L = centopeia.m_CurrentLiveCakes; foreach (var c in L) if (c.RemainingSlicesCount > 1) vivas++;
        if (L.Count > soltas) ultima = Time.time; soltas = L.Count;      // o jogo soltou uma
        if (L.Count == 0 || vivas >= 2 || L.Count > 3 || Time.time - ultima < (vivas == 0 ? 1 : 6)) return;
        // por outro caminho, para as duas nao andarem coladas
        var d = GameModeDataModule<CaterpillarGameModeDataModule>.Instance; var todos = d.CaterpillarSplines; var livres = new List<CaterpillarGameModeDataModule.CaterpillarSpline>();
        foreach (var s in todos) { bool usa = false; foreach (var c in L) if (c.m_SplineWalker != null && c.m_SplineWalker.m_Spline == s.Spline) usa = true; if (!usa) livres.Add(s); }
        ultima = Time.time; if (livres.Count > 0) d.CaterpillarSplines = livres; try { centopeia.TriggerEvent(); } finally { d.CaterpillarSplines = todos; } soltas = L.Count;
    }
    // cada bot leva o pedaco ao prato livre mais perto
    public static void Prato(AgentTreeData g)
    {
        var c = agora; if (c == null || c.a == null || c.b == null || g.Entity == null) return; Vector3 v = g.Entity.transform.position;
        float na = Nota(c.a, v), nb = Nota(c.b, v); GameModeDataModule<CaterpillarGameModeDataModule>.Instance.PlateController = nb < na ? c.b : c.a;
    }
    static float Nota(CaterpillarCakePlateController p, Vector3 v) { float r = (p.transform.position - v).magnitude; bool livre = false; foreach (var x in p.m_Plates) if (x.Plate.IsAvailable && x.Plate.HasSpace()) livre = true; return livre ? r : r + 50; }
    void OnDestroy() { if (agora == this) agora = null; }
}

// Tela de controles das opcoes: do jogador 5 ao 10, e uma linha para cada controle ligado
public static class CB10Controles
{
    public static int[] Vagas() { var r = new int[11]; for (int i = 0; i < 11; i++) r[i] = -1; return r; }
    public static void Antes(ControllerAssignmentElement e) { var a = e.m_LocalisedPlayerNamesID; if (a.Length >= 10) return; var n = new int[10]; for (int i = 0; i < 10; i++) n[i] = a[Mathf.Min(i, a.Length - 1)]; e.m_LocalisedPlayerNamesID = n; }
    // os nomes vao de "Jogador 1" a "Jogador 4": completa ate o 10
    public static void Depois(ControllerAssignmentElement e, int[] vagas)
    {
        var o = e.m_Dropdown.options; if (vagas == null) return; string um = LocalisationDatabase.GetLocalisedTextByID(e.m_LocalisedPlayerNamesID[0]);
        for (int i = 0; i < o.Count && i < vagas.Length; i++) if (vagas[i] >= 4) o[i].text = um.Replace("1", (vagas[i] + 1).ToString());
        e.m_Dropdown.RefreshShownValue();
    }
    public static void Linhas(OptionsMenu.DeviceAssignmentSubMenu s)
    {
        var L = s.ControllerDropDownElements; if (L.Count == 0 || L.Count > 11) return; int n = 0; var c = Rewired.ReInput.controllers.Controllers; for (int i = 0; i < c.Count; i++) if ((int)c[i].type != 1) n++;
        if (n <= 7 && L.Count <= 7) return;
        while (L.Count < n && L.Count < 11) { var g = UnityEngine.Object.Instantiate(L[0].gameObject, L[0].transform.parent); g.name = "CB10_Controle" + L.Count; L.Add(g.GetComponent<ControllerAssignmentElement>()); }
        float e = n <= 7 ? 1 : 7f / n; L[0].transform.parent.localScale = new Vector3(e, e, 1);
    }
}

// Vitoria Doce com 6 ou mais: as jujubas caem em dois lugares ao mesmo tempo, em cantos separados
public class CB10Jujuba : MonoBehaviour
{
    LocalisedItemSpawner a, b; readonly List<Transform> la = new List<Transform>(), lb = new List<Transform>(); bool antes; int vezes;
    public static void Montar(LocalisedItemSpawner s, GameObject onde)
    {
        try
        {
            if (s.m_UseFullyRandomSpawn || s.m_SpawnerPotentialLocations.Count < 4 || s.m_MarkerAndSpawnersContainer == null) return;
            s.m_DropRatePerActivePlayer /= 2;      // o total e o mesmo, metade em cada lugar
            var c = onde.AddComponent<CB10Jujuba>(); c.a = s; var g = Instantiate(s.gameObject, s.transform.parent); g.name = "CB10_Jujuba2"; c.b = g.GetComponent<LocalisedItemSpawner>();
            c.b.Init(); c.b.SetRandomSeed(UnityEngine.Random.Range(1, 60000)); c.la.AddRange(s.m_SpawnerPotentialLocations); c.lb.AddRange(c.b.m_SpawnerPotentialLocations);
            c.b.m_MarkerAndSpawnersContainer.gameObject.SetActive(false); c.antes = s.m_MarkerAndSpawnersContainer.gameObject.activeSelf;
            c.Dividir(true); c.Afastar(); CB10.Aviso("equilibrio: jujubas em dois lugares");
        }
        catch (Exception e) { CB10.Aviso("equilibrio: jujuba: " + e); }
    }
    // a primeira queda e a saida das marcas nao podem ser as duas no centro
    void Afastar() { Vector3 c = a.transform.position; a.m_MarkerAndSpawnersContainer.position = c + Vector3.left * 1.7f; b.m_MarkerAndSpawnersContainer.position = c + Vector3.right * 1.7f; }
    // metade dos cantos para cada uma: esquerda e direita, ou frente e fundo
    bool lados;
    void Dividir(bool deLado) { lados = deLado; a.m_SpawnerPotentialLocations = Metade(la, -1); }
    List<Transform> Metade(List<Transform> L, int s) { var r = new List<Transform>(); foreach (var t in L) { Vector3 p = t.position - a.transform.position; if ((lados ? p.x : p.z) * s > .5f) r.Add(t); } return r.Count > 0 ? r : new List<Transform>(L); }
    void Update()
    {
        if (a == null || b == null) return;
        bool ja = a.m_MarkerAndSpawnersContainer.gameObject.activeSelf;
        if (ja && !antes)
        {
            try { if (!b.m_MarkerAndSpawnersContainer.gameObject.activeSelf) { b.m_SpawnerPotentialLocations = Metade(lb, 1); b.TriggerEvent(); vezes++; } if (vezes > 1) Afastar(); Dividir(UnityEngine.Random.value < .5f); }
            catch (Exception e) { CB10.Aviso("equilibrio: jujuba: " + e); b = null; }
        }
        antes = ja;
    }
}
