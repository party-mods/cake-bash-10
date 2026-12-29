using UnityEngine;

// o doce segura a faca com a mao direita, arma o golpe quando a comida chega perto e corta
public class CB10Braco : MonoBehaviour
{
    public Transform raiz, faca;
    public float corte = 9, espera = 9, bate;      // tempo desde o corte, tempo ate a proxima comida dele, pulso da batida
    public int i;
    public float preso;                            // cortou o ar: a faca fica fincada por um instante
    public float Golpe { get; private set; }       // 0 a 1: quanto do corte esta aplicado
    public float Arma { get; private set; }
    Transform b0, b1, mao, e0, e1, maoE;
    readonly Transform[] dedo = new Transform[3], dedoE = new Transform[3]; Vector3[] guarda;
    const float ESC = 1.9f, SEP = .085f, U0 = .243f, U1 = .182f;      // tamanho das maozinhas, distancia entre elas, comprimento do braco
    static readonly Quaternion Q0 = new Quaternion(0, 0, 1, 0);         // como os ossos do braco nascem no modelo do jogo
    static readonly Quaternion[] QD = { new Quaternion(0, 0, -.838f, .545f), new Quaternion(0, 0, 1, 0), new Quaternion(0, 0, -.825f, -.565f) };
    static readonly Quaternion[] QE = { new Quaternion(0, 0, .838f, .545f), new Quaternion(0, 0, 1, 0), new Quaternion(0, 0, .825f, -.565f) };
    float relogio;

    public void Achar(Transform r)
    {
        Devolver();
        raiz = r; b0 = b1 = mao = e0 = e1 = maoE = null;
        foreach (var t in r.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "ArmR_BONE00") b0 = t; else if (t.name == "ArmR_BONE01") b1 = t; else if (t.name == "HandR_BONE") mao = t;
            else if (t.name == "FingerR01_BONE") dedo[0] = t; else if (t.name == "FingerR02_BONE") dedo[1] = t; else if (t.name == "FingerR03_BONE") dedo[2] = t;
            else if (t.name == "ArmL_BONE00") e0 = t; else if (t.name == "ArmL_BONE01") e1 = t; else if (t.name == "HandL_BONE") maoE = t;
            else if (t.name == "FingerL01_BONE") dedoE[0] = t; else if (t.name == "FingerL02_BONE") dedoE[1] = t; else if (t.name == "FingerL03_BONE") dedoE[2] = t;
        }
        if (Pronto) guarda = new[] { b1.localPosition, mao.localPosition, mao.localScale, Duas ? e1.localPosition : Vector3.zero, Duas ? maoE.localPosition : Vector3.zero, Duas ? maoE.localScale : Vector3.one };
    }
    bool Duas { get { return e0 != null && e1 != null && maoE != null; } }
    // no fim do modo os ossos voltam ao tamanho e ao lugar deles
    void Devolver()
    {
        if (guarda == null) return;
        if (b1 != null) b1.localPosition = guarda[0]; if (mao != null) { mao.localPosition = guarda[1]; mao.localScale = guarda[2]; }
        if (e1 != null) e1.localPosition = guarda[3]; if (maoE != null) { maoE.localPosition = guarda[4]; maoE.localScale = guarda[5]; }
        guarda = null;
    }
    void OnDestroy() { Devolver(); }
    public bool Pronto { get { return raiz != null && b0 != null && b1 != null && mao != null; } }

    // leva a mao ate o ponto e fecha os dedos em volta do eixo K; peso mistura com a animacao do jogo
    public static Quaternion Resolver(Transform raiz, Transform b0, Transform b1, Transform mao, Transform[] dedo, Vector3 h, Vector3 K, float peso, out Vector3 onde, bool esq = false, float c0 = 0, float c1 = 0)
    {
        Vector3 s = b0.position, polo = raiz.TransformDirection(new Vector3(esq ? -.75f : .75f, -.75f, -.25f));
        float l0 = (b1.position - s).magnitude, l1 = (mao.position - b1.position).magnitude;
        if (peso < 1) h = Vector3.Lerp(mao.position, h, peso);
        Vector3 d = h - s;
        // com os tamanhos conhecidos, o braco estica um pouco, como de desenho animado, para alcancar
        if (c0 > 0) { float z = Mathf.Clamp(d.magnitude / ((c0 + c1) * .97f), 1, 1.7f); l0 = c0 * z; l1 = c1 * z; }
        float c = Mathf.Clamp(d.magnitude, .04f, (l0 + l1) * .985f);
        d = d.normalized; h = s + d * c;
        polo = (polo - d * Vector3.Dot(polo, d)).normalized;
        float x = (l0 * l0 - l1 * l1 + c * c) / (2 * c), y = Mathf.Sqrt(Mathf.Max(0, l0 * l0 - x * x));
        Vector3 cot = s + d * x + polo * y, f = (h - cot).normalized;
        Quaternion a0 = Quadro((cot - s).normalized, -polo) * Q0, a1 = Quadro(f, -polo) * Q0;
        f = f - K * Vector3.Dot(f, K);
        f = f.sqrMagnitude < .02f ? raiz.TransformDirection(new Vector3(esq ? 1 : -1, 0, 0)) : f.normalized;
        Quaternion q = Quadro(f, K);
        b0.rotation = Quaternion.Slerp(b0.rotation, a0, peso);
        b1.position = Vector3.Lerp(b1.position, cot, peso); b1.rotation = Quaternion.Slerp(b1.rotation, a1, peso);
        mao.position = h; mao.rotation = Quaternion.Slerp(mao.rotation, q * Q0, peso);
        for (int n = 0; n < 3; n++) if (dedo[n] != null) dedo[n].rotation = Quaternion.Slerp(dedo[n].rotation, q * Quaternion.AngleAxis(esq ? 72 : -72, new Vector3(0, 1, 0)) * (esq ? QE[n] : QD[n]), peso);
        onde = h;
        return q;
    }
    static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
    // eixo x = direcao, y o mais perto possivel de "cima"
    static Quaternion Quadro(Vector3 x, Vector3 cima)
    {
        Vector3 z = Vector3.Cross(x, cima).normalized;
        return Quaternion.LookRotation(z, Vector3.Cross(z, x));
    }
    void LateUpdate() { Posar(Time.deltaTime); }
    public void Posar(float dt)
    {
        if (!Pronto || faca == null) return;
        relogio += dt;
        Golpe = corte < .02f ? Mathf.Clamp01(corte / .02f) : corte < .14f ? 1 : corte < .38f ? 1 - S((corte - .14f) / .24f) : 0;
        if (preso > 0) { preso -= dt; Golpe = Mathf.Max(Golpe, S(preso / .16f)); }
        float quer = espera < .46f && corte > .2f && preso <= 0 ? S((.46f - espera) / .26f) : 0;
        Arma += (quer - Arma) * (1 - Mathf.Exp(-dt * 18));
        float g = Golpe, a = Arma, ar = Mathf.Sin(relogio * 2.1f + i);
        // a faca no espaco do doce: x direita dele, y cima, z frente. As duas maos seguram abaixo do rosto e a lamina fica para o lado
        Vector3 m = new Vector3(.13f, .17f + .012f * ar + .03f * bate, .50f), k = new Vector3(.80f + .04f * ar, 1, .05f), w = new Vector3(-.75f, .1f, .65f);
        m = Vector3.Lerp(m, new Vector3(.14f, .93f, .30f), a); k = Vector3.Lerp(k.normalized, new Vector3(.25f, .86f, -.40f).normalized, a);
        m = Vector3.Lerp(m, new Vector3(.03f, .30f, .62f), g); k = Vector3.Slerp(k.normalized, new Vector3(-.05f, -.10f, 1).normalized, g); w = Vector3.Lerp(w, new Vector3(0, 1, 0), g);

        float u = raiz.lossyScale.y;
        Vector3 K = raiz.TransformDirection(k).normalized, C = raiz.TransformPoint(m), F = raiz.TransformDirection(new Vector3(0, 0, 1)) * (.045f * u);
        Vector3 W = raiz.TransformDirection(w);
        W = (W - K * Vector3.Dot(W, K)).normalized;
        faca.position = C; faca.rotation = Quaternion.LookRotation(W, K);
        Agarrar(b0, b1, mao, dedo, C + K * (SEP * u) + F, K, u, false);
        if (Duas) Agarrar(e0, e1, maoE, dedoE, C - K * (SEP * u) + F, K, u, true);
    }
    // o cabo passa por dentro da mao fechada
    void Agarrar(Transform a, Transform b, Transform c, Transform[] d, Vector3 alvo, Vector3 K, float u, bool esq)
    {
        c.localScale = new Vector3(ESC, ESC, ESC);
        Vector3 h = alvo, onde;
        for (int i = 0; i < 3; i++) { var q = Resolver(raiz, a, b, c, d, h, K, 1, out onde, esq, U0 * u, U1 * u); h = alvo - q * new Vector3(.018f * ESC * u, 0, 0); }
        Resolver(raiz, a, b, c, d, h, K, 1, out onde, esq, U0 * u, U1 * u);
    }
}

// saco de confeiteiro nas costas: a cor do glace e a do jogador. carregando o ataque ele vem para a frente e dispara
public class CB10Saco : MonoBehaviour
{
    public TastyPlayerInfo p;
    public float carga;                 // 0 guardado; ate 1 = cheio
    public float cheio = 1;             // quanto glace ha no saco
    public CakeAnimationController religar;
    Transform raiz, meio, b0, b1, mao, e0, e1, maoE, bolsa, bico;
    readonly Transform[] dedo = new Transform[3], dedoE = new Transform[3];
    CB10Mola frente, aperto, ladoX, ladoZ;
    float relogio, tTiro = 9, vistoCheio = 1;
    Vector3 antes, vel;
    const float ESC = .44f;
    // ---- o saco de confeiteiro do Rechear, segurado debaixo do braco com a pose original ----
    PipingBag jogo; Transform tr, raizO, bp; readonly Transform[] ossos = new Transform[12], pecas = new Transform[6]; Transform nib; float[] guardado; Vector3 vistoP, postoP; Quaternion vistoR, postoR; float aperta, tempoPose; bool soprando;
    static float[] D; const int NF = 16, PF = 14 + 18 * 10;
    static readonly string[] OSSO = { "ArmL_BONE00", "ArmL_BONE01", "HandL_BONE", "FingerL01_BONE", "FingerL02_BONE", "FingerL03_BONE", "ArmR_BONE00", "ArmR_BONE01", "HandR_BONE", "FingerR01_BONE", "FingerR02_BONE", "FingerR03_BONE" };
    static readonly string[] PECA = { "PipingBagROOT_BONE", "PipingBagMain_BONE", "PipingBagMain02_BONE", "PipingBagNib_BONE", "PipingBagTail01_BONE", "PipingBagTail02_BONE" };
    static PipingBag Molde()
    {
        foreach (var g in GameSystemSingleton<GameModeDatabase>.Instance.m_ElementList)
            if (g.GameModeClassName == "DecoratingGameMode" && g.PlayerPrefab != null) foreach (var a in g.PlayerPrefab.GetComponentsInChildren<DecoratingAimController>(true)) if (a.m_PipingBagPrefab != null) return a.m_PipingBagPrefab;
        return null;
    }
    bool DoJogo(Color c)
    {
        try
        {
            if (D == null)
                using (var f = new System.IO.FileStream(Application.streamingAssetsPath + "/CakeBash10/segura.dat", System.IO.FileMode.Open, System.IO.FileAccess.Read)) { int n = 7 + 2 * (1 + NF * PF); var q = new float[n]; System.Buffer.BlockCopy(CB10Pecas.Bytes(f, n * 4), 0, q, 0, n * 4); D = q; }
            var m = Molde(); if (m == null) { CB10.Aviso("Pinta Tudo: saco do Rechear nao encontrado"); return false; }
            jogo = Instantiate(m.gameObject, transform).GetComponent<PipingBag>(); jogo.enabled = false; if (jogo.m_Animator != null) jogo.m_Animator.enabled = false;
            foreach (var t in jogo.GetComponentsInChildren<Transform>(true)) { for (int i = 0; i < 6; i++) if (t.name == PECA[i]) pecas[i] = t; }
            nib = jogo.m_NibEnd; tr = jogo.transform;
            for (int i = 0; i < 6; i++) if (pecas[i] == null) throw new System.Exception("peca " + PECA[i]);
            tecido = new Material(jogo.m_MaterialPerPlayerIndex[0]); jogo.m_Renderer.sharedMaterial = tecido;
            if (jogo.m_ParticlesMaterial != null) { creme = new Material(jogo.m_ParticlesMaterial); if (jogo.m_Particles != null) foreach (var x in jogo.m_Particles) if (x != null) x.sharedMaterial = creme; }
            // a bolha de glace do Rechear ligava sozinha toda vez que o saco aparecia e ficava grudada no bico: desligada de vez
            if (jogo.m_NibParticles != null) Calar(jogo.m_NibParticles.transform); if (jogo.m_MainIcingParticles != null) Calar(jogo.m_MainIcingParticles.transform);
            if (jogo.m_Particles != null) foreach (var x in jogo.m_Particles) if (x != null) Calar(x.transform);
            if (jogo.gameObject.GetComponent<AkGameObj>() == null) jogo.gameObject.AddComponent<AkGameObj>();
            return true;
        }
        catch (System.Exception e) { CB10.Aviso("Pinta Tudo: saco do Rechear: " + e); if (jogo != null) Destroy(jogo.gameObject); jogo = null; tr = null; return false; }
    }
    void Calar(Transform t)
    {
        foreach (var r in t.GetComponents<ParticleSystemRenderer>()) r.enabled = false;
        if (t == tr || nib.IsChildOf(t)) return; for (int i = 0; i < 6; i++) if (pecas[i] != null && pecas[i].IsChildOf(t)) return;
        t.gameObject.SetActive(false);
    }
    Material creme;
    static Vector3 V3(int k) { return new Vector3(D[k], D[k + 1], D[k + 2]); }
    static Quaternion Q4(int k) { return new Quaternion(D[k], D[k + 1], D[k + 2], D[k + 3]); }
    // le um trecho da pose: mistura os dois quadros vizinhos e as duas animacoes (so segurando e apertando)
    void Ler(int o, out Vector3 v, out Quaternion q, bool esc, out Vector3 e)
    {
        v = e = Vector3.zero; q = Quaternion.identity;
        for (int c = 0; c < 2; c++)
        {
            float w = c == 0 ? 1 - aperta : aperta; if (c == 1 && w <= 0) break;
            int b = 7 + c * (1 + NF * PF); float f = tempoPose / D[b] % 1 * NF; int i = Mathf.Min(NF - 1, (int)f), j = (i + 1) % NF; f -= i; int k0 = b + 1 + i * PF + o, k1 = b + 1 + j * PF + o;
            Vector3 x = Vector3.Lerp(V3(k0), V3(k1), f); Quaternion y = Quaternion.Slerp(Q4(k0 + 3), Q4(k1 + 3), f); Vector3 z = esc ? Vector3.Lerp(V3(k0 + 7), V3(k1 + 7), f) : Vector3.one;
            if (c == 0) { v = x; q = y; e = z; } else { v = Vector3.Lerp(v, x, w); q = Quaternion.Slerp(q, y, w); e = Vector3.Lerp(e, z, w); }
        }
    }
    void AcharJogo(Transform r)
    {
        Devolver(); raizO = bp = null; for (int i = 0; i < 12; i++) ossos[i] = null;
        foreach (var t in r.GetComponentsInChildren<Transform>(true)) { if (t.name == "_Root_BONE") raizO = t; for (int i = 0; i < 12; i++) if (t.name == OSSO[i]) ossos[i] = t; }
        if (raizO == null) return; bp = raizO.parent; guardado = new float[72]; postoP = new Vector3(99, 99, 99);
        for (int i = 0; i < 12; i++) if (ossos[i] != null) { Vector3 a = ossos[i].localPosition, b = ossos[i].localScale; guardado[i * 6] = a.x; guardado[i * 6 + 1] = a.y; guardado[i * 6 + 2] = a.z; guardado[i * 6 + 3] = b.x; guardado[i * 6 + 4] = b.y; guardado[i * 6 + 5] = b.z; }
    }
    void Devolver() { Repor(); guardado = null; }
    bool eraLivre;
    void Repor()
    {
        if (guardado == null) return;
        for (int i = 0; i < 12; i++) if (ossos[i] != null) { int k = i * 6; ossos[i].localPosition = new Vector3(guardado[k], guardado[k + 1], guardado[k + 2]); ossos[i].localScale = new Vector3(guardado[k + 3], guardado[k + 4], guardado[k + 5]); }
    }
    void OnDestroy() { Devolver(); if (jogo != null && soprando && jogo.m_LiquidLoopStop != null) jogo.m_LiquidLoopStop.Post(jogo.gameObject); }
    void PosarJogo(float dt)
    {
        if (raizO == null) return;
        bool livre = !p.PlayerDataModule.IsStunned; if (eraLivre && !livre) Repor(); eraLivre = livre; tempoPose += dt; aperta += ((carga > .01f || tTiro < .3f ? 1 : 0) - aperta) * (1 - Mathf.Exp(-dt * 12));
        // o corpo continua correndo e pulando com a animacao dele; a pose entra por cima
        if ((raizO.localPosition - postoP).sqrMagnitude > 1e-9f || Quaternion.Dot(raizO.localRotation, postoR) < .999999f) { vistoP = raizO.localPosition; vistoR = raizO.localRotation; }
        Quaternion d = vistoR * Quaternion.Inverse(Q4(3)), q; Vector3 v, e, n = V3(0);
        if (livre) { Ler(0, out v, out q, false, out e); postoP = vistoP + d * (v - n); postoR = d * q; raizO.localPosition = postoP; raizO.localRotation = postoR; }
        else postoP = new Vector3(99, 99, 99);
        if (livre) for (int i = 0; i < 12; i++) if (ossos[i] != null) { Ler(14 + i * 10, out v, out q, true, out e); ossos[i].localPosition = v; ossos[i].localRotation = q; ossos[i].localScale = e; }
        Ler(7, out v, out q, false, out e);
        float coice = tTiro < .4f ? .16f * Mathf.Exp(-tTiro * 10) : 0;
        float u = bp.lossyScale.y; tr.position = bp.TransformPoint(vistoP + d * (v - n - new Vector3(0, 0, coice))); tr.rotation = bp.rotation * d * q; tr.localScale = new Vector3(u, u, u);
        // murcho depois do tiro, gordo com a carga
        float pulsa = carga > .97f && cheio >= .5f ? .5f - .5f * Mathf.Cos(bPisca * 15) : 0, g = Mathf.Clamp(.30f * vistoCheio + .70f * enche + aperto.v * .25f, -.1f, 1.15f), f1 = .88f + .18f * g + .02f * pulsa, f2 = .85f + .37f * g + .06f * pulsa;
        for (int i = 0; i < 6; i++)
        {
            Ler(134 + i * 10, out v, out q, true, out e); pecas[i].localPosition = v; pecas[i].localRotation = q;
            float f = i == 1 ? f1 : i == 2 ? f2 : 1; pecas[i].localScale = new Vector3(e.x, e.y * f, e.z * f);
        }
        Chao(u);
        bool sopra = tTiro < .30f;
        if (sopra != soprando)
        {
            soprando = sopra;      // a particula de glace do Rechear e uma bola parada no bico: aqui ela ficava boiando depois do tiro, e os pingos do modo ja bastam
            var s = sopra ? jogo.m_LiquidLoopStart : jogo.m_LiquidLoopStop; if (s != null) s.Post(jogo.gameObject);
        }
        float gt = enche < .03f || carga <= .01f ? .0001f : (.05f + .11f * enche) * u * (1 + .10f * Mathf.Sin(relogio * 19) * enche + .15f * pulsa);
        pingo.position = nib.position + bp.rotation * d * new Vector3(0, 0, gt * .3f); pingo.localScale = new Vector3(gt, gt, gt);
    }
    // o corpo inclina ao correr, pular ou cair, e o bico entrava no chao: gira o saco em volta das maos ate ele livrar o piso
    void Chao(float u)
    {
        float piso = p.PlayerDataModule.transform.position.y + .07f * u; Vector3 c = (pecas[1].position + pecas[2].position) * .5f;
        for (int i = 0; i < 2; i++)
        {
            Vector3 b = nib.position - c; if (nib.position.y >= piso) break; float L = b.magnitude, alto = Mathf.Clamp((piso - c.y) / Mathf.Max(.01f, L), -1, .5f);
            Vector3 h = new Vector3(b.x, 0, b.z); if (h.sqrMagnitude < 1e-5f) h = p.PlayerDataModule.transform.forward; h.Normalize();
            Vector3 quer = h * Mathf.Sqrt(Mathf.Max(0, 1 - alto * alto)) + Vector3.up * alto; Quaternion g = Quaternion.FromToRotation(b, quer);
            tr.position = c + g * (tr.position - c); tr.rotation = g * tr.rotation;
        }
        // se ainda sobrar alguma ponta embaixo, sobe o saco inteiro
        float baixo = nib.position.y; for (int i = 1; i < 6; i++) baixo = Mathf.Min(baixo, pecas[i].position.y); if (baixo < piso) tr.position += Vector3.up * (piso - baixo);
    }
    public Vector3 Bico { get { if (jogo != null && raizO != null) return nib.position; return transform.position + transform.forward * .79f * transform.localScale.z; } }

    Material tecido, matPingo; Transform pingo; Color corDo; float enche, bPisca;
    public void Pintar(Color c) { corDo = c; Tinta(c); if (matPingo != null) matPingo.SetColor(Shader.PropertyToID("_Color"), c); if (creme != null) creme.SetColor(Shader.PropertyToID("_Color"), c); if (jogo != null) tecido.SetColor(Shader.PropertyToID("_AdditionalFresnelHighColor"), Color.Lerp(c, Color.white, .5f)); }
    void Tinta(Color c) { if (tecido != null) tecido.SetColor(Shader.PropertyToID("_Color"), c); }
    public void Montar(Color c)
    {
        if (DoJogo(c)) { matPingo = CB10Pecas.Material((Texture)null, c, .90f); pingo = CB10Pecas.Nova("gota", transform, matPingo); pingo.localScale = new Vector3(.0001f, .0001f, .0001f); Pintar(c); jogo.gameObject.SetActive(false); return; }
        var m = CB10Pecas.Doce("saco", c, 1); tecido = m; corDo = c;
        matPingo = CB10Pecas.Material((Texture)null, c, .90f); pingo = CB10Pecas.Nova("gota", transform, matPingo); pingo.localScale = new Vector3(.0001f, .0001f, .0001f);
        bolsa = CB10Pecas.Nova("saco", transform, m); bico = CB10Pecas.Nova("saco_bico", transform);
        // lacinho branco no pescoco do saco
        var br = CB10Pecas.Material((Texture)null, new Color(1, .97f, .98f), .55f);
        for (int i = -1; i <= 1; i++)
        {
            var g = CB10Pecas.Nova("gota", bolsa, br);
            g.localPosition = new Vector3(i * .15f, .15f, -.56f); g.localRotation = Quaternion.Euler(0, 0, i * 22); g.localScale = i == 0 ? new Vector3(.055f, .06f, .06f) : new Vector3(.14f, .045f, .095f);
        }
        transform.localScale = new Vector3(.0001f, .0001f, .0001f);
    }
    void Achar(Transform r)
    {
        raiz = r; meio = b0 = b1 = mao = e0 = e1 = maoE = null;
        foreach (var t in r.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "_Mid_BONE") meio = t; else if (t.name == "ArmR_BONE00") b0 = t; else if (t.name == "ArmR_BONE01") b1 = t; else if (t.name == "HandR_BONE") mao = t;
            else if (t.name == "FingerR01_BONE") dedo[0] = t; else if (t.name == "FingerR02_BONE") dedo[1] = t; else if (t.name == "FingerR03_BONE") dedo[2] = t;
            else if (t.name == "ArmL_BONE00") e0 = t; else if (t.name == "ArmL_BONE01") e1 = t; else if (t.name == "HandL_BONE") maoE = t;
            else if (t.name == "FingerL01_BONE") dedoE[0] = t; else if (t.name == "FingerL02_BONE") dedoE[1] = t; else if (t.name == "FingerL03_BONE") dedoE[2] = t;
        }
        antes = r.position; vel = Vector3.zero;
    }
    static float S01(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
    public void Atirar() { tTiro = 0; aperto.d -= 16; frente.v = Mathf.Max(frente.v, .85f); }
    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (religar != null) { religar.m_AttackAnimationsEnabled = true; religar = null; }
        if (p == null || !p.IsSpawned || p.CakeModel == null || !p.CakeModel.gameObject.activeInHierarchy) { if (jogo != null) { jogo.gameObject.SetActive(false); pingo.localScale = new Vector3(.0001f, .0001f, .0001f); } else transform.localScale = new Vector3(.0001f, .0001f, .0001f); raiz = null; return; }
        if (raiz != p.CakeModel.transform) { Achar(p.CakeModel.transform); if (jogo != null) { AcharJogo(raiz); jogo.gameObject.SetActive(raizO != null); } }
        if (dt <= 0) return;
        relogio += dt; tTiro += dt; cheio = Mathf.Min(1, cheio + dt / 1.9f); vistoCheio += (cheio - vistoCheio) * (1 - Mathf.Exp(-dt * 14));
        float u = raiz.lossyScale.y;
        // balanca com o andar
        vel = Vector3.Lerp(vel, (raiz.position - antes) / dt, 1 - Mathf.Exp(-dt * 12)); antes = raiz.position;
        Vector3 vl = raiz.InverseTransformDirection(vel);
        if (vl.sqrMagnitude > 400) vl = Vector3.zero;
        ladoX.Passo(Mathf.Clamp(-vl.x * .07f, -.4f, .4f), 2.6f, .28f, dt); ladoZ.Passo(Mathf.Clamp(-vl.z * .07f, -.4f, .4f), 2.6f, .28f, dt);
        frente.Passo(carga > .01f || tTiro < .28f ? 1 : 0, carga > .01f ? 3.2f : 2.2f, .75f, dt);
        aperto.Passo(carga * .30f, 3.6f, .26f, dt);
        if (jogo != null)
        {
            float al = carga * Mathf.Clamp01(cheio * 1.1f); enche += (al - enche) * (1 - Mathf.Exp(-dt * (al > enche ? 11 : 20))); bool ok = carga > .97f && cheio >= .5f; bPisca = ok ? bPisca + dt : 0;
            Tinta(Color.Lerp(corDo, Color.white, ok ? .15f - .15f * Mathf.Cos(bPisca * 15) : 0)); PosarJogo(dt); return;
        }
        float w = Mathf.Clamp01(frente.v), arco = Mathf.Sin(w * 3.1416f);
        Vector3 corpo = meio != null ? raiz.InverseTransformPoint(meio.position) - new Vector3(0, .42f, 0) : Vector3.zero;
        float treme = carga > .5f ? (carga - .5f) * .03f : 0;
        Vector3 pos = Vector3.Lerp(new Vector3(-.03f, .50f, -.42f), new Vector3(.03f, .43f, .60f), w) + new Vector3(.52f, .16f, .05f) * arco + corpo * (1 - w * .5f) + new Vector3(Mathf.Sin(relogio * 47), Mathf.Sin(relogio * 53), 0) * treme;
        Vector3 dir = Vector3.Slerp(new Vector3(.50f + ladoX.v, -.86f, -.18f + ladoZ.v).normalized, new Vector3(-.02f, .02f - .10f * carga, 1).normalized, w);
        if (tTiro < .3f) pos.z -= .17f * Mathf.Exp(-tTiro * 9);        // coice
        Vector3 d = raiz.TransformDirection(dir).normalized;
        transform.position = raiz.TransformPoint(pos);
        transform.rotation = Quaternion.LookRotation(d, raiz.TransformDirection(Vector3.Slerp(new Vector3(-.35f, .25f, -.9f).normalized, new Vector3(-.15f, 1, 0).normalized, S01(w))));
        // o corpo ajuda: inclina para tras mirando, dobra sobre o saco no aperto e balanca com o coice
        if (meio != null && w > .02f && !p.PlayerDataModule.IsStunned)
        {
            float g = -9 * w * Mathf.Clamp01(.35f + carga) + (tTiro < .5f ? 26 * Mathf.Exp(-tTiro * 7) * Mathf.Cos(tTiro * 13) : 0);
            Quaternion R = raiz.rotation;
            meio.rotation = R * Quaternion.Euler(g, 0, 2.5f * carga * Mathf.Sin(relogio * 23)) * Quaternion.Inverse(R) * meio.rotation;
        }
        float e = ESC * u, a = Mathf.Clamp(aperto.v, -.45f, .45f);
        transform.localScale = new Vector3(e, e, e);
        // segurando o ataque o tubo enche de glace: engorda, junta um pingo no bico e, cheio, fica pulsando
        float alvo = carga * Mathf.Clamp01(cheio * 1.1f); enche += (alvo - enche) * (1 - Mathf.Exp(-dt * (alvo > enche ? 11 : 20)));
        bool pronto = carga > .97f && cheio >= .5f; bPisca = pronto ? bPisca + dt : 0; float pulsa = pronto ? .5f - .5f * Mathf.Cos(bPisca * 15) : 0;
        Tinta(Color.Lerp(corDo, Color.white, .30f * pulsa));
        float gt = enche < .03f || carga <= .01f ? .0001f : (.05f + .13f * enche) * (1 + .10f * Mathf.Sin(relogio * 19) * enche + .15f * pulsa);
        pingo.localPosition = new Vector3(0, -.02f * enche, .79f + gt * .35f); pingo.localScale = new Vector3(gt, gt, gt);
        float gordo = .60f + .14f * vistoCheio + .28f * enche + .05f * pulsa; bolsa.localScale = new Vector3((1 + a) * gordo, (1 + a) * gordo, 1 - a * .25f); bico.localScale = Vector3.one;
        if (b0 != null && b1 != null && mao != null && w > .35f && !p.PlayerDataModule.IsStunned)
        {
            Vector3 onde;
            // uma mao de cada lado, espremendo
            float peso = Mathf.Clamp01((w - .35f) * 2.2f), largo = (.175f * gordo + .06f * a) * u + .02f * u;
            Vector3 lado = raiz.TransformDirection(new Vector3(1, 0, 0)), tras = transform.position - d * .34f * e;
            CB10Braco.Resolver(raiz, b0, b1, mao, dedo, tras + lado * largo, d, peso, out onde);
            if (e0 != null && e1 != null && maoE != null) CB10Braco.Resolver(raiz, e0, e1, maoE, dedoE, tras - lado * largo, d, peso, out onde, true);
        }
    }
}
