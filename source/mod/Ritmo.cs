using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

// toca som direto pelo Windows (o audio da Unity vem desligado no jogo) e diz em que ponto a musica esta
public class CB10Som
{
    [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, uint disp, byte[] formato, IntPtr aviso, IntPtr inst, uint op);
    [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, IntPtr cab, int tam);
    [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h, IntPtr cab, int tam);
    [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, IntPtr cab, int tam);
    [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
    [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);
    [DllImport("winmm.dll")] static extern int waveOutPause(IntPtr h);
    [DllImport("winmm.dll")] static extern int waveOutRestart(IntPtr h);
    [DllImport("winmm.dll")] static extern int waveOutGetPosition(IntPtr h, byte[] onde, int tam);
    const int CAB = 48;
    IntPtr h, cab, mem;
    readonly int canais;
    readonly byte[] onde = new byte[12];
    public bool ok, parado;
    // dados em 16 bits, 44100 Hz
    public CB10Som(short[] d, int canais, float volume)
    {
        this.canais = canais;
        int bytes = d.Length * 2, bl = canais * 2;
        var f = new byte[18];
        Por(f, 0, 1, 2); Por(f, 2, canais, 2); Por(f, 4, 44100, 4); Por(f, 8, 44100 * bl, 4); Por(f, 12, bl, 2); Por(f, 14, 16, 2);
        if (waveOutOpen(out h, 0xFFFFFFFF, f, IntPtr.Zero, IntPtr.Zero, 0) != 0) return;
        if (volume != 1) { var e = new short[d.Length]; for (int i = 0; i < d.Length; i++) { float x = d[i] * volume; e[i] = (short)(x > 32767 ? 32767 : x < -32768 ? -32768 : x); } d = e; }
        mem = Marshal.AllocHGlobal(bytes);
        Marshal.Copy(d, 0, mem, d.Length);
        cab = Marshal.AllocHGlobal(CAB);
        var z = new byte[CAB];
        Por(z, 0, mem.ToInt64(), 8); Por(z, 8, bytes, 4);
        Marshal.Copy(z, 0, cab, CAB);
        ok = waveOutPrepareHeader(h, cab, CAB) == 0;
    }
    static void Por(byte[] b, int p, long v, int n) { for (int i = 0; i < n; i++) b[p + i] = (byte)(v >> 8 * i); }
    public void Tocar() { if (!ok) return; waveOutReset(h); waveOutWrite(h, cab, CAB); }
    public void Pausar(bool p) { if (!ok || p == parado) return; parado = p; if (p) waveOutPause(h); else waveOutRestart(h); }
    public double Segundos()
    {
        if (!ok) return -1;
        onde[0] = 4; onde[1] = onde[2] = onde[3] = 0;       // em bytes
        if (waveOutGetPosition(h, onde, 12) != 0) return -1;
        uint v = BitConverter.ToUInt32(onde, 4), t = BitConverter.ToUInt32(onde, 0);
        return t == 4 ? v / (44100.0 * 2 * canais) : t == 2 ? v / 44100.0 : -1;
    }
    public void Fechar()
    {
        if (h == IntPtr.Zero) return;
        waveOutReset(h);
        if (cab != IntPtr.Zero) waveOutUnprepareHeader(h, cab, CAB);
        waveOutClose(h);
        if (cab != IntPtr.Zero) Marshal.FreeHGlobal(cab);
        if (mem != IntPtr.Zero) Marshal.FreeHGlobal(mem);
        h = cab = mem = IntPtr.Zero; ok = false;
    }

    // le uma faixa de dentro dos bancos de som do proprio jogo
    public static short[] Faixa(string banco, uint id, float ate, float some)
    {
        using (var s = new FileStream(Application.streamingAssetsPath + "/Audio/GeneratedSoundBanks/Windows/" + banco + ".bnk", FileMode.Open, FileAccess.Read))
        {
            var c = new byte[8];
            long dados = 0; uint ini = 0, tam = 0;
            while (s.Read(c, 0, 8) == 8)
            {
                string t = "" + (char)c[0] + (char)c[1] + (char)c[2] + (char)c[3];
                uint n = BitConverter.ToUInt32(c, 4);
                long prox = s.Position + n;
                if (t == "DIDX")
                {
                    var q = new byte[n];
                    s.Read(q, 0, (int)n);
                    for (int i = 0; i + 12 <= n; i += 12) if (BitConverter.ToUInt32(q, i) == id) { ini = BitConverter.ToUInt32(q, i + 4); tam = BitConverter.ToUInt32(q, i + 8); }
                }
                if (t == "DATA") { dados = s.Position; break; }
                s.Position = prox;
            }
            if (dados == 0 || tam == 0) return null;
            s.Position = dados + ini;
            var cabeca = new byte[256];
            s.Read(cabeca, 0, 256);
            int p = -1;
            for (int i = 12; i < 248; i++) if (cabeca[i] == 'd' && cabeca[i + 1] == 'a' && cabeca[i + 2] == 't' && cabeca[i + 3] == 'a') { p = i + 8; break; }
            // so serve sem compressao: 2 canais, 44100, 16 bits
            if (p < 0 || BitConverter.ToUInt16(cabeca, 22) != 2 || BitConverter.ToUInt32(cabeca, 24) != 44100 || BitConverter.ToUInt16(cabeca, 34) != 16) return null;
            int am = Mathf.Min((int)(ate * 44100) * 2, (int)((tam - p) / 2));
            var b = new byte[am * 2];
            s.Position = dados + ini + p;
            int lidos = 0;
            while (lidos < b.Length) { int k = s.Read(b, lidos, b.Length - lidos); if (k <= 0) break; lidos += k; }
            var r = new short[am];
            Buffer.BlockCopy(b, 0, r, 0, lidos);
            int f = (int)(some * 88200);
            for (int i = 0; i < f; i++) r[am - f + i] = (short)(r[am - f + i] * (1 - i / (float)f));
            return r;
        }
    }
    public static Dictionary<string, short[]> Efeitos()
    {
        var r = new Dictionary<string, short[]>();
        using (var s = new FileStream(Application.streamingAssetsPath + "/CakeBash10/sons.dat", FileMode.Open, FileAccess.Read))
        {
            for (int n = CB10Pecas.Int(s); n > 0; n--)
            {
                string nome = CB10Pecas.Txt(s);
                int k = CB10Pecas.Int(s);
                var b = CB10Pecas.Bytes(s, k * 2);
                var d = new short[k];
                Buffer.BlockCopy(b, 0, d, 0, k * 2);
                r[nome] = d;
            }
        }
        return r;
    }
}

// Cozinha no Ritmo: as comidas descem um degrau por batida; corte quando chegar em voce
public class RitmoGameMode : GameMode
{
    public static float BAT = 60f / 128;
    static readonly int[] BOTAO = { 9, 8, 10 };        // atacar corta; pegar e correr tambem valem
    const float OTIMO = .065f, BOM = .135f;
    public class Nota { public float t; public int ini, n; public bool visto, feito; public Transform go; public Transform[] fatias; public Transform aro; public string tipo; public int ordem; public readonly bool[] corte = new bool[16]; public readonly bool[] julgada = new bool[16]; public float[] bot; public bool soou; }
    class Jog { public TastyPlayerInfo p; public TastyPlayerDataModule d; public int i, combo, max, otimos, bons, erros; public float pontos, pulo, nega, firmeza; public Vector3 pos; public Transform aviso; public float tAviso = 9; public Vector3 base_; public bool temBase; public int proxima, col; public Transform faca, anel, linha; public float tCorte = 9, tAcerto = 9; public CB10Braco braco; public CB10Cartao placar; public Quaternion giro_; public int apertos; public float trava; }

    readonly List<Nota> notas = new List<Nota>();
    readonly List<Jog> jog = new List<Jog>();
    readonly List<float> desvios = new List<float>();
    CB10Cozinha cena;
    CB10Som musica;
    readonly Dictionary<string, CB10Som[]> fx = new Dictionary<string, CB10Som[]>();
    readonly Dictionary<string, int> vez = new Dictionary<string, int>();
    MusicInfo antes;
    CB10Trilha trilha; float volume = 1;
    float t = -1, fimT, atraso, alegria = .5f, imagem = .055f;      // imagem: a tela demora mais que o som, entao o desenho anda um pouco na frente
    bool tocando, erro, acabou;

    public RitmoGameMode(GameModeInfo info) : base(info) { }

    public override void Init()
    {
        base.Init();
        try { trilha = new CB10Trilha(); BAT = 60f / trilha.bpm; }
        catch (Exception e) { trilha = null; CB10.Aviso("Ritmo: trilha nao carregou: " + e.Message); }
        FRASES = CALMAS + RAPIDAS + FINAL;
        fimT = (INICIO + FRASES.Length * 8) * BAT + 1.4f;
        int ms;
        if (int.TryParse(CB10.Opcao("ritmo_atraso", "0"), out ms)) atraso = ms * .001f;
        if (int.TryParse(CB10.Opcao("ritmo_imagem", "55"), out ms)) imagem = Mathf.Clamp(ms * .001f, -.1f, .2f);
        try { cena = new GameObject("CB10_Cozinha").AddComponent<CB10Cozinha>(); cena.Montar(); }
        catch (Exception e) { CB10.Aviso("Ritmo: falha ao montar o cenario: " + e); }
        try
        {
            var g = PlayerDataSystem.Instance.GameSettings;
            float vol = Mathf.Clamp01(g.MasterVolume) * Mathf.Clamp01(g.MusicVolume), vfx = Mathf.Clamp01(g.MasterVolume) * Mathf.Clamp01(g.SFXVolume);
            volume = vol;
            foreach (var x in CB10Som.Efeitos()) fx[x.Key] = new[] { new CB10Som(x.Value, 1, vfx), new CB10Som(x.Value, 1, vfx) };
        }
        catch (Exception e) { CB10.Aviso("Ritmo: falha no som: " + e); }
        m_CharacterSystem.SpawnAllReadyPlayers(GameModeInfo.PlayerPrefab);
        Lugares();
        if (cena != null) cena.antes = Antes;
        // os cortes desta partida entram na propria musica
        if (trilha != null)
        {
            try { musica = new CB10Som(trilha.Misturar(notas, jog.Count, BAT), 2, volume); trilha = null; if (!musica.ok) { CB10.Aviso("Ritmo: o Windows nao abriu a saida de som"); musica = null; } }
            catch (Exception e) { musica = null; CB10.Aviso("Ritmo: falha na mistura: " + e); }
        }
        CB10.Aviso("Ritmo: " + jog.Count + " cozinheiros, " + notas.Count + " notas, musica=" + (musica != null));
    }

    protected override void OnPlayerSpawned(TastyPlayerInfo p)
    {
        jog.Add(new Jog { p = p, d = p.PlayerDataModule, i = Mathf.Min(15, p.PlayerIndex), firmeza = UnityEngine.Random.Range(.70f, .95f) });
        base.OnPlayerSpawned(p);
    }

    // todos numa fileira so, atras da panela
    void Lugares()
    {
        int n = jog.Count;
        float cx = cena != null ? cena.CX : 0, y = cena != null ? cena.piso : 0, passo = Passo(n);
        if (cena != null) cena.H = CB10.TamanhoPara(n);
        jog.Sort((a, b) => a.i.CompareTo(b.i));
        for (int k = 0; k < n; k++)
        {
            var pos = new Vector3(cx + (k - (n - 1) * .5f) * passo, y, CB10Cozinha.ZD);
            var j = jog[k];
            j.pos = pos; j.col = k;
            j.d.Teleport(pos, Quaternion.Euler(0, 180, 0));
            try
            {
                if (j.d.MovementController != null) { j.d.MovementController.DisableControl(); j.d.MovementController.DisableOrientation(); }
                if (j.d.AttackLauncher != null) j.d.AttackLauncher.enabled = false;
                if (j.d.InteractionController != null) j.d.InteractionController.enabled = false;
                if (j.d.Hittable != null) j.d.Hittable.AddInvincibility();
            }
            catch (Exception e) { CB10.Aviso("Ritmo: jogador " + k + ": " + e.Message); }
            if (cena == null) continue;
            j.aviso = cena.Placa("t_bom", 1.05f, .33f, 3300);
            j.anel = cena.Placa("anel_ponto", 1, 1, 3110); j.linha = cena.Placa("linha", .10f, 1, 3112);
            j.faca = cena.Lugar(pos, j.p);
            j.braco = j.faca.gameObject.AddComponent<CB10Braco>(); j.braco.faca = j.faca; j.braco.i = k;
            j.placar = new CB10Cartao(cena, j.p.PlayerColor, Mathf.Min(1.2f, passo * .95f));
        }
        Partitura(n);
        foreach (var x in notas)
        {
            x.bot = new float[16];
            for (int i = 0; i < 16; i++) x.julgada[i] = true;
            for (int i = x.ini; i < x.ini + x.n; i++)
            {
                var j = jog[i];
                x.julgada[j.i] = false;
                x.bot[j.i] = UnityEngine.Random.value < j.firmeza ? (UnityEngine.Random.value + UnityEngine.Random.value - 1) * (.16f - .10f * j.firmeza) : 9;
            }
        }
        if (cena != null) { cena.Preparar(n, passo); cena.Marcos(INICIO * BAT, (INICIO + CALMAS.Length * 8) * BAT, (INICIO + FRASES.Length * 8 - 8) * BAT, fimT - 1.4f); }
    }
    static float Passo(int n) { return n <= 3 ? 1.9f : n <= 5 ? 1.6f : Mathf.Min(1.4f, 7.3f / (n - 1)); }

    // cada letra e uma frase de oito batidas; em toda frase cada jogador corta o mesmo numero de vezes
    const int INICIO = 12;
    const string CALMAS = "TMCAGRPT", RAPIDAS = "amcgprcf", FINAL = "macgrf";      // o final repete o trecho animado da musica
    string FRASES = CALMAS;
    void Nota1(float bat, int ini, int n) { if (n > 0) notas.Add(new Nota { t = bat * BAT, ini = ini, n = n }); }
    void Grupos(float bat, int N, int q, float d, bool volta)
    {
        for (int i = 0; i < q; i++) { int k = volta ? q - 1 - i : i; int de = k * N / q, ate = (k + 1) * N / q; Nota1(bat + i * d, de, ate - de); }
    }
    void Cascata(float bat, int N, float d, bool volta) { for (int i = 0; i < N; i++) Nota1(bat + i * d, volta ? N - 1 - i : i, 1); }
    void Alterna(float bat, int N, int resto) { for (int i = resto; i < N; i += 2) Nota1(bat, i, 1); }
    void Partitura(int N)
    {
        notas.Clear();
        float casc = N <= 4 ? 1 : .5f;
        int metade = Mathf.Min(2, N), trio = N <= 3 ? N : N <= 6 ? 2 : N == 7 ? 3 : N <= 9 ? 3 : 4;
        for (int f = 0; f < FRASES.Length; f++)
        {
            float b = INICIO + f * 8;
            switch (FRASES[f])
            {
                case 'T': Nota1(b, 0, N); Nota1(b + 2, 0, N); Nota1(b + 4, 0, N); break;
                case 'M': Grupos(b, N, metade, 2, false); Grupos(b + 4, N, metade, 2, false); break;
                case 'C': Cascata(b, N, casc, false); Nota1(b + 6, 0, N); break;
                case 'R': Cascata(b, N, casc, true); Nota1(b + 6, 0, N); break;
                case 'A': for (int k = 0; k < 6; k++) Alterna(b + k, N, k % 2); break;
                case 'G': Grupos(b, N, trio, 1, false); Grupos(b + 4, N, trio, trio > 3 ? .5f : 1, true); break;
                case 'P': Pares(b, N, 1); Nota1(b + 6, 0, N); break;
                // segunda metade: mais rapido
                case 'a': for (int k = 0; k < 12; k++) Alterna(b + k * .5f, N, k % 2); break;
                case 'c': Cascata(b, N, N <= 3 ? .5f : N <= 5 ? .5f : .25f, false); Cascata(b + 4, N, N <= 3 ? .5f : N <= 5 ? .5f : .25f, true); break;
                case 'm': for (int k = 0; k < 3; k++) Grupos(b + k * 2, N, metade, 1, k % 2 == 1); break;
                case 'g': Grupos(b, N, trio, .5f, false); Grupos(b + 3, N, trio, .5f, true); Nota1(b + 6, 0, N); break;
                case 'p': Pares(b, N, .5f); Pares(b + 3, N, .5f); Nota1(b + 6, 0, N); break;
                case 'r': Cascata(b, N, N <= 5 ? .5f : .25f, true); Nota1(b + 4, 0, N); Nota1(b + 5, 0, N); Nota1(b + 6, 0, N); break;
                case 'f': Alterna(b, N, 0); Alterna(b + .5f, N, 1); Alterna(b + 1, N, 0); Alterna(b + 1.5f, N, 1); Nota1(b + 3, 0, N); Nota1(b + 4, 0, N); Nota1(b + 6, 0, N); break;
            }
        }
        notas.Sort((x, y) => x.t != y.t ? x.t.CompareTo(y.t) : x.ini.CompareTo(y.ini));
        for (int i = 0; i < notas.Count; i++) notas[i].ordem = i;
    }
    // das pontas para o meio
    void Pares(float bat, int N, float d)
    {
        for (int i = 0; i < (N + 1) / 2; i++) { Nota1(bat + i * d, i, 1); if (N - 1 - i != i) Nota1(bat + i * d, N - 1 - i, 1); }
    }

    protected override void OnMatchStateChange(TastyMatchSystem.MatchState s)
    {
        if (s == TastyMatchSystem.MatchState.Running && !tocando)
        {
            tocando = true; t = 0;
            var ss = Singleton<GameSystemsManager>.Instance.GetGameSystem<SoundSystem>();
            if (ss != null) antes = ss.CurrentPlayingTrack;
            SoundSystem.StopCurrentTrack();
            if (musica != null) musica.Tocar();
        }
        base.OnMatchStateChange(s);
    }

    void Som(string nome)
    {
        CB10Som[] v;
        if (!fx.TryGetValue(nome, out v)) return;
        int k; vez.TryGetValue(nome, out k);
        vez[nome] = k + 1;
        v[k % v.Length].Tocar();
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        if (erro || cena == null) return;
        try { Passo(); }
        catch (Exception e) { erro = true; CB10.Aviso("Ritmo: erro durante a partida: " + e); }
    }

    // na contagem inicial o jogo ainda nao chama o modo: a cena chama por aqui
    void Antes()
    {
        if (tocando || erro) return;
        try { cena.Passo(-1, notas, alegria); Doces(Time.deltaTime); }
        catch (Exception e) { erro = true; CB10.Aviso("Ritmo: erro na preparacao: " + e); }
    }
    void Passo()
    {
        if (!tocando) return;
        bool pausa = Time.timeScale < .01f;
        if (musica != null) musica.Pausar(pausa);
        if (pausa) return;
        float dt = Time.unscaledDeltaTime;
        if (dt > .25f) dt = .25f;
        t += dt;
        // acompanha o relogio da propria placa de som
        double q = musica != null ? musica.Segundos() : -1;
        if (q > 0 && q < fimT + 1)
        {
            float dif = (float)q - t;
            if (Mathf.Abs(dif) > .10f) t = (float)q; else t += dif * Mathf.Min(1, dt * 6);
        }
        float ouve = t - atraso;       // o que as pessoas estao vendo e ouvindo agora
        cena.espera = .15f + Mathf.Max(0, atraso) + Mathf.Max(0, imagem);
        cena.Passo(t + imagem, notas, alegria);
        foreach (var j in jog) if (j.p.IsBot || !j.p.HasPhysicalPlayer) Bot(j, t); else Humano(j, ouve);
        foreach (var j in jog)
            while (j.proxima < notas.Count && (notas[j.proxima].julgada[j.i] || notas[j.proxima].t < (j.p.IsBot ? t : ouve) - BOM))
            {
                if (!notas[j.proxima].julgada[j.i]) Julgar(j, notas[j.proxima], 9);
                j.proxima++;
            }
        Doces(dt);
        if (!acabou && t > fimT)
        {
            acabou = true;
            foreach (var j in jog) CB10.Aviso("Ritmo: P" + (j.i + 1) + (j.p.IsBot ? " bot" : "") + " " + j.pontos + " pontos, " + j.otimos + " perfeitos, " + j.bons + " bons, " + j.erros + " erros, sequencia " + j.max + ", apertos " + j.apertos);
            CB10.Aviso("Ritmo: atraso ajustado " + (int)(atraso * 1000) + " ms");
        }
    }

    void Humano(Jog j, float agora)
    {
        bool apertou = false;
        for (int b = 0; b < 3; b++) if (j.p.PhysicalPlayer.GetButtonDown(BOTAO[b])) apertou = true;
        j.trava -= Time.unscaledDeltaTime;
        if (!apertou) return;
        j.apertos++;
        if (j.trava > 0) return;                 // a faca ainda esta voltando: apertar sem parar nao adianta
        Nota m = null; float md = BOM;
        for (int k = j.proxima; k < notas.Count && notas[k].t < agora + BOM; k++)
        {
            float d = Mathf.Abs(notas[k].t - agora);
            if (!notas[k].julgada[j.i] && d < md) { m = notas[k]; md = d; }
        }
        j.pulo = 1; j.tCorte = 0;
        if (m == null)
        {
            // cedo demais: perde essa comida. sem comida perto: cortou o ar. nos dois a faca finca na tabua
            Nota c = null;
            for (int k = j.proxima; k < notas.Count && notas[k].t < agora + .30f; k++) if (!notas[k].julgada[j.i]) { c = notas[k]; break; }
            j.trava = j.braco.preso = .75f;
            if (c != null) Julgar(j, c, 9);
            else { j.combo = 0; j.erros++; j.nega = 1; Som("erro"); if (j.aviso != null) { cena.Trocar(j.aviso, "t_ops"); j.tAviso = 0; } }
            return;
        }
        j.trava = .27f;
        Calibrar(agora - m.t);
        Julgar(j, m, agora - m.t);
    }
    // televisao e som atrasam a imagem ou o audio: se todos erram para o mesmo lado, o jogo se ajusta sozinho
    void Calibrar(float d)
    {
        desvios.Add(d);
        if (desvios.Count < 14) return;
        desvios.Sort();
        atraso = Mathf.Clamp(atraso + desvios[desvios.Count / 2] * .6f, -.05f, .20f);
        desvios.Clear();
    }
    void Bot(Jog j, float agora)
    {
        for (int k = j.proxima; k < notas.Count && notas[k].t < agora + .2f; k++)
        {
            var m = notas[k];
            if (m.julgada[j.i] || m.bot == null || m.bot[j.i] > 1 || agora < m.t + m.bot[j.i]) continue;
            j.pulo = 1; j.tCorte = 0;
            Julgar(j, m, m.bot[j.i]);
        }
    }

    void Julgar(Jog j, Nota m, float d)
    {
        m.julgada[j.i] = true;
        d = Mathf.Abs(d);
        string s;
        if (d <= BOM)
        {
            bool o = d <= OTIMO;
            j.combo++; j.max = Mathf.Max(j.max, j.combo);
            if (o) j.otimos++; else j.bons++;
            j.pontos += (o ? 3 : 2) + (j.combo >= 20 ? 2 : j.combo >= 8 ? 1 : 0);
            j.p.SetScore(j.pontos);
            s = o ? "t_perfeito" : "t_bom";
            m.corte[j.col] = true; j.tAcerto = 0;
            if (!m.soou) { m.soou = true; Som("corte"); }
            if (j.combo == 8 || j.combo == 20 || j.combo == 40) cena.Festa(cena.Centro(j.pos), j.p.PlayerColor);
        }
        else
        {
            j.combo = 0; j.erros++; j.nega = 1; s = "t_ops";
            if (!j.p.IsBot) Som("erro");
        }
        alegria = Mathf.Lerp(alegria, d <= BOM ? 1 : 0, .06f);
        if (j.aviso != null) { cena.Trocar(j.aviso, s); j.tAviso = 0; }
    }

    // pulinho ao cortar, tremida ao errar, a faca e o aviso em cima da comida
    void Doces(float dt)
    {
        float lider = 0;
        foreach (var j in jog) lider = Mathf.Max(lider, j.pontos);
        foreach (var j in jog)
        {
            j.pulo = Mathf.Max(0, j.pulo - dt * 4.5f); j.nega = Mathf.Max(0, j.nega - dt * 3.5f); j.tAviso += dt; j.tCorte += dt; j.tAcerto += dt;
            float bate = t > 0 ? Mathf.Exp(-Mathf.Repeat(t / BAT, 1) * 5) : 0;
            if (j.p.IsSpawned && j.p.CakeModel != null)
            {
                float a = 4 * j.pulo * (1 - j.pulo) * .16f, e = .05f * bate - .10f * a;
                var m = j.p.CakeModel.transform;
                if (!j.temBase) { j.temBase = true; j.base_ = m.localPosition; j.giro_ = m.localRotation; j.braco.Achar(m); }
                m.localPosition = j.base_ + new Vector3(Mathf.Sin(j.nega * 25) * .07f * j.nega, a + CB10Cozinha.PALCO / Mathf.Max(.2f, m.parent != null ? m.parent.lossyScale.y : 1), 0);
                m.localScale = new Vector3(1 + e, 1 - e, 1 + e);
                // o corpo vai junto: recua para armar e se joga no corte
                m.localRotation = j.giro_ * Quaternion.Euler(16 * j.braco.Golpe - 9 * j.braco.Arma, 14 * j.braco.Golpe - 10 * j.braco.Arma, 0);
            }
            if (j.aviso == null) continue;
            float falta = 9;
            if (t >= 0) for (int q = j.proxima; q < notas.Count && notas[q].t < t + .6f; q++) if (!notas[q].julgada[j.i]) { falta = notas[q].t - t; break; }
            j.braco.corte = j.tCorte; j.braco.espera = falta; j.braco.bate = bate;
            j.placar.Passo(dt, cena, j.pos, (int)j.pontos, j.otimos, j.bons, j.erros, j.pontos > 0 && j.pontos >= lider);
            float k = j.tAviso, z = k < .10f ? .4f + 7f * k : k < .18f ? 1.1f - (k - .10f) * 1.25f : 1;
            if (k > .55f) z = 0;
            Vector3 c = cena.Centro(j.pos);
            cena.Mostrar(j.aviso, c + new Vector3(0, .10f + .55f * Mathf.Min(k, .4f), -.75f), z * Mathf.Lerp(1, cena.H, .9f));
            float g = j.tAcerto / .20f, h = cena.H;
            cena.Mostrar(j.anel, c + new Vector3(0, 0, -.60f), g < 1 ? h * (.75f + .75f * g) * (1 - g * g * g) : 0);
            cena.Mostrar(j.linha, c + new Vector3(0, 0, -.62f), g < 1 ? h * 1.35f * (1 - g * g) : 0);
        }
    }

    public override bool MustEnd() { return erro || acabou; }

    public override void Destroy()
    {
        try
        {
            if (musica != null) musica.Fechar();
            foreach (var v in fx.Values) foreach (var x in v) x.Fechar();
            fx.Clear();
            foreach (var j in jog)
            {
                if (j.temBase && j.p.IsSpawned && j.p.CakeModel != null) { j.p.CakeModel.transform.localPosition = j.base_; j.p.CakeModel.transform.localScale = Vector3.one; j.p.CakeModel.transform.localRotation = j.giro_; }
            }
            if (cena != null) UnityEngine.Object.Destroy(cena.gameObject);
            var ss = Singleton<GameSystemsManager>.Instance.GetGameSystem<SoundSystem>();
            if (antes != null && ss != null && ss.CurrentPlayingTrack == null) SoundSystem.PlayTrack(antes);
        }
        catch (Exception e) { CB10.Aviso("Ritmo: erro ao encerrar: " + e); }
        base.Destroy();
    }
}

// cenario: a panela de chocolate na frente, os doces em cima dos biscoitos e a comida descendo
public class CB10Cozinha : MonoBehaviour
{
    public float CX = -.2f, piso;
    public const float ZD = .35f, PALCO = .82f, DEGRAU = 1.02f;
    const float RX = 3.75f, RZ = 1.30f, ZP = -2.05f, YC = .25f;      // panela
    Transform cam, titulo, dica;
    Vector3 camPos;
    float relogio, tTitulo = 9, tremor;
    int fase, N; float passo = 1.4f;
    public float H = 1, espera = .15f;
    class Solto { public Transform go; public Vector3 v, gira; public float t, vida; public bool cai; public float peso; }
    readonly List<Solto> soltos = new List<Solto>();
    class Onda { public Transform go; public float t, tam; }
    readonly List<Onda> ondas = new List<Onda>();
    readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    Mesh quad, calda; Vector2[] uv0, uv1; Vector3[] cv0, cv1;
    Material gota;

    public Action antes;
    void Update() { if (antes != null) antes(); }
    public void Montar()
    {
        CB10Pecas.Carregar();
        CB10Pecas.Mais("ritmo.dat");
        RaycastHit rh;
        if (Physics.Raycast(new Vector3(0, 2, 0), Vector3.down, out rh, 4f, -5, QueryTriggerInteraction.Ignore) && rh.point.y < .5f) piso = rh.point.y;
        var csn = new GameObject("CB10_Camera");
        csn.transform.SetParent(transform, false);
        cam = new GameObject("CB10_CameraPonto").transform;
        cam.SetParent(csn.transform, false);
        camPos = new Vector3(CX, piso + 4.2f, ZD - 8.3f);
        cam.position = camPos;
        cam.rotation = Quaternion.LookRotation(new Vector3(CX, piso + 2.1f, ZD) - camPos);
        var sc = csn.AddComponent<SceneCameraSettings>();
        sc.m_CameraSpawnPoint = cam; sc.m_CameraFieldOfView = 44; sc.m_UseAveragePlayersLocation = false; sc.m_DisableSmoothing = true; sc.m_ReferenceDistance = 8; sc.m_Priority = -9999;

        quad = Retangulo(1, 1, 0);
        var pano = new CB10Pano(-4.15f, 3.72f, -3.45f, 3.45f);
        Peca("CB10_Toalha", pano.m, CB10Pecas.Doce("pano", Color.white, 1)).position = new Vector3(0, piso + .015f, 0);
        Panela();
        titulo = Placa("t_fase1", 3.6f, .9f, 3400, true);
        dica = Placa("d_corte", 4.6f, .46f, 3400, true);
        gota = CB10Pecas.Material((Texture)null, new Color(.42f, .21f, .11f), .85f);
    }
    Transform Peca(string nome, Mesh m, Material mat)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = m;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go.transform;
    }

    void Panela()
    {
        // borda esmaltada
        float[] r = { 1.01f, 1.03f, 1.045f, 1.055f, 1.045f, 1.02f, .995f, .985f, .98f }, y = { 0, .22f, .28f, .325f, .365f, .385f, .365f, .32f, .10f };
        const int S = 72;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < r.Length; i++) for (int k = 0; k <= S; k++)
            {
                float a = k / (float)S * 6.28318f, c = Mathf.Cos(a), s = Mathf.Sin(a), f = (r[i] - 1) * RX;
                Vector3 e = new Vector3(c / RX, 0, s / RZ).normalized;     // engrossa por igual em toda a volta
                v.Add(new Vector3(c * RX, y[i], s * RZ) + e * f);
                int i0 = Mathf.Max(0, i - 1), i1 = Mathf.Min(r.Length - 1, i + 1);
                Vector2 d = new Vector2((r[i1] - r[i0]) * RX, y[i1] - y[i0]);
                n.Add((e * d.y + Vector3.up * -d.x).normalized);
            }
        for (int i = 0; i < r.Length - 1; i++) for (int k = 0; k < S; k++)
            {
                int q = i * (S + 1) + k, w = q + S + 1;
                Vira(t, v, n, q, w, q + 1); Vira(t, v, n, q + 1, w, w + 1);
            }
        var m = new Mesh();
        m.vertices = v.ToArray(); m.normals = n.ToArray(); m.uv = new Vector2[v.Count]; m.triangles = t.ToArray();
        m.RecalculateBounds();
        Peca("CB10_Panela", m, CB10Pecas.Material((Texture)null, new Color(.98f, .62f, .74f), .82f)).position = new Vector3(CX, piso, ZP);
        // calda de chocolate com ondas de verdade
        const int NX = 64, NZ = 12;
        v = new List<Vector3>(); n = new List<Vector3>(); t = new List<int>(); var u = new List<Vector2>();
        for (int b = 0; b <= NZ; b++) for (int a = 0; a <= NX; a++)
            {
                // malha retangular encolhida para caber na elipse
                float px = a / (float)NX * 2 - 1, pz = b / (float)NZ * 2 - 1, ex = px * Mathf.Sqrt(1 - pz * pz * .5f), ez = pz * Mathf.Sqrt(1 - px * px * .5f);
                var p = new Vector3(ex * RX, 0, ez * RZ);
                v.Add(p); n.Add(Vector3.up); u.Add(new Vector2(p.x / 2.6f, p.z / 2.6f));
            }
        for (int b = 0; b < NZ; b++) for (int a = 0; a < NX; a++) { int q = b * (NX + 1) + a, w = q + NX + 1; Vira(t, v, n, q, w, q + 1); Vira(t, v, n, q + 1, w, w + 1); }
        calda = new Mesh();
        calda.MarkDynamic();
        cv0 = v.ToArray(); cv1 = v.ToArray(); uv0 = u.ToArray(); uv1 = u.ToArray();
        calda.vertices = cv0; calda.normals = n.ToArray(); calda.uv = uv0; calda.triangles = t.ToArray();
        calda.RecalculateBounds(); calda.RecalculateTangents();
        Peca("CB10_Calda", calda, CB10Pecas.Doce("calda", Color.white, 1)).position = new Vector3(CX, piso + YC, ZP);
    }
    static void Vira(List<int> t, List<Vector3> v, List<Vector3> n, int a, int b, int c)
    {
        Vector3 f = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
        if (Vector3.Dot(f, n[a] + n[b] + n[c]) < 0) { int q = b; b = c; c = q; }
        t.Add(a); t.Add(b); t.Add(c);
    }

    // o pedestal da final do torneio embaixo de cada doce, na cor do jogador, e a faca dele
    static readonly Color[] CORES = { new Color(.526f, .745f, .953f), new Color(.981f, .781f, .440f), new Color(.541f, .849f, .564f), new Color(.925f, .493f, .526f) };
    public Transform Lugar(Vector3 p, TastyPlayerInfo j)
    {
        float e = Mathf.Lerp(1, H, .9f);
        Color c = j.PlayerIndex < 4 ? CORES[j.PlayerIndex] : j.PlayerColor;
        var m = CB10Pecas.Doce("pedestal", c, 1); m.SetColor(Shader.PropertyToID("_AdditionalFresnelHighColor"), Color.Lerp(c, Color.white, .5f)); m.SetFloat(Shader.PropertyToID("_AdditionalFresnelPower"), 3);
        // como no jogo, o prato corre dentro do pe: ele desce ate a altura do palco
        float desce = PALCO / H - 1.5f, pe = Mathf.Min(1, (1.5f + desce - .13f) / .814f);
        var b = CB10Pecas.Nova("pedestal_pe", transform, m); b.position = new Vector3(p.x, piso, p.z); b.localScale = new Vector3(H, H * pe, H);
        b = CB10Pecas.Nova("pedestal_prato", transform, m); b.position = new Vector3(p.x, piso + desce * H, p.z); b.localScale = new Vector3(H, H, H);
        var f = CB10Pecas.Nova("chef_faca", transform); CB10Boneco.FacaFina(f);
        float z = .52f * e;
        f.localScale = new Vector3(z, z, z);
        return f;
    }
    public void Preparar(int n, float passo)
    {
        N = n; this.passo = passo;
    }
    public Vector3 Centro(Vector3 p) { return new Vector3(p.x, piso + PALCO + .56f * H, ZD); }
    // ---------- placas ----------
    static Mesh Retangulo(float w, float h, float canto)
    {
        // canto > 0: as pontas nao esticam, so o meio
        var m = new Mesh();
        if (canto <= 0)
        {
            m.vertices = new[] { new Vector3(-w / 2, -h / 2, 0), new Vector3(w / 2, -h / 2, 0), new Vector3(-w / 2, h / 2, 0), new Vector3(w / 2, h / 2, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            return m;
        }
        float[] x = { -w / 2, -w / 2 + canto, w / 2 - canto, w / 2 }, u = { 0, .5f, .5f, 1 };
        var v = new Vector3[8]; var q = new Vector2[8]; var c = new Color[8]; var t = new List<int>();
        for (int i = 0; i < 4; i++) { v[i * 2] = new Vector3(x[i], -h / 2, 0); v[i * 2 + 1] = new Vector3(x[i], h / 2, 0); q[i * 2] = new Vector2(u[i], 0); q[i * 2 + 1] = new Vector2(u[i], 1); c[i * 2] = c[i * 2 + 1] = Color.white; }
        for (int i = 0; i < 3; i++) { int a = i * 2; t.Add(a); t.Add(a + 1); t.Add(a + 2); t.Add(a + 2); t.Add(a + 1); t.Add(a + 3); }
        m.vertices = v; m.uv = q; m.colors = c; m.triangles = t.ToArray();
        return m;
    }
    Material Mat(string n, int fila, bool frente)
    {
        Material m; string k = n + fila + frente;
        if (mats.TryGetValue(k, out m)) return m;
        m = new Material(Graphic.defaultGraphicMaterial);
        m.SetFloat(Shader.PropertyToID("unity_GUIZTestMode"), frente ? 8f : 4f);
        m.SetTexture(Shader.PropertyToID("_MainTex"), CB10Pecas.tex[n]);
        m.renderQueue = fila;
        mats[k] = m;
        return m;
    }
    readonly Dictionary<Transform, Vector2> tam = new Dictionary<Transform, Vector2>();
    public Transform Placa(string n, float w, float h, int fila = 3000, bool frente = false, Mesh malha = null)
    {
        var t = Peca("CB10_Placa", malha != null ? malha : quad, Mat(n, fila, frente));
        t.localScale = new Vector3(.0001f, .0001f, .0001f);
        var r = t.GetComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        if (frente || n.StartsWith("t_")) t.gameObject.layer = 20;
        tam[t] = new Vector2(w, h);
        return t;
    }
    public void Trocar(Transform p, string n) { p.GetComponent<MeshRenderer>().sharedMaterial = Mat(n, 3300, false); }
    public void Mostrar(Transform p, Vector3 onde, float e)
    {
        var w = tam[p];
        p.position = onde; p.rotation = cam.rotation;
        p.localScale = e <= .01f ? new Vector3(.0001f, .0001f, .0001f) : new Vector3(w.x * e, w.y * e, 1);
    }
    public Mesh MalhaDe(Transform p) { return p.GetComponent<MeshFilter>().sharedMesh; }
    // placas do placar: presas na tela, embaixo de cada doce
    public Vector3 NaTela(float x, float y) { return camPos + cam.forward * 8.8f + cam.right * (x - CX) + cam.up * y; }
    public Quaternion Tela { get { return cam.rotation; } }
    public Transform PlacaCor(string n, Mesh malha, Color c, int fila)
    {
        var t = Peca("CB10_Placar", malha != null ? malha : quad, null);
        var m = new Material(Graphic.defaultGraphicMaterial);
        m.SetFloat(Shader.PropertyToID("unity_GUIZTestMode"), 8f);
        m.SetTexture(Shader.PropertyToID("_MainTex"), CB10Pecas.tex[n]);
        m.SetColor(Shader.PropertyToID("_Color"), c);
        m.renderQueue = fila;
        var r = t.GetComponent<MeshRenderer>();
        r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        t.gameObject.layer = 20;      // camera de letreiros: sem desfoque
        return t;
    }
    void Tirar(Transform p) { if (p == null) return; tam.Remove(p); Destroy(p.gameObject); }

    // ---------- comida ----------
    static readonly string[] PEQUENAS = { "morango", "amora", "trufa", "scone", "coracao" };
    static float Tam(string t) { return t == "morango" ? .68f : t == "amora" ? .68f : t == "trufa" ? .72f : t == "scone" ? .70f : .72f; }
    static readonly Dictionary<string, Mesh> aros = new Dictionary<string, Mesh>();
    float ColunaX(float c) { return CX + (c - (N - 1) * .5f) * passo; }
    void Nascer(RitmoGameMode.Nota m)
    {
        m.visto = true;
        float h = H;
        m.go = new GameObject("CB10_Comida").transform;
        m.go.SetParent(transform, false);
        if (m.n == 1)
        {
            m.tipo = PEQUENAS[(m.ordem * 7 + m.ordem / 5 + m.ini) % PEQUENAS.Length];
            float e = Tam(m.tipo) * h;
            m.fatias = new Transform[2];
            for (int l = 0; l < 2; l++)
            {
                var g = new GameObject("CB10_Metade").transform;
                g.SetParent(m.go, false);
                float meio = m.tipo == "scone" ? .40f : m.tipo == "trufa" ? .58f : m.tipo == "coracao" ? .30f : .60f;
                g.localPosition = new Vector3(0, -meio * e, 0);
                var a = CB10Pecas.Nova(m.tipo + (l == 0 ? "_e" : "_d"), g); a.localScale = new Vector3(e, e, e);
                var c = CB10Pecas.Nova(m.tipo + (l == 0 ? "_ec" : "_dc"), g); c.localScale = new Vector3(e, e, e);
                m.fatias[l] = g;
            }
        }
        else
        {
            m.tipo = m.n == N && N > 3 ? "churro" : m.n <= 3 && (m.ordem / 3) % 2 == 0 ? "eclair" : (m.ordem / 3) % 2 == 0 ? "churro" : "bala";
            float r = (m.tipo == "eclair" ? .42f : m.tipo == "bala" ? .33f : .39f) * h;
            var s = CB10Longa.Fazer(m.tipo, m.n, passo, r, Mathf.Min(.62f * h + .06f, passo * .72f));
            m.fatias = new Transform[s.Length];
            for (int i = 0; i < s.Length; i++)
            {
                var g = new GameObject("CB10_Fatia").transform;
                g.SetParent(m.go, false);
                g.localPosition = new Vector3(s[i].x, 0, 0);
                var a = Peca("casca", s[i].casca, CB10Pecas.Doce(m.tipo, Color.white, 1)); a.SetParent(g, false); a.localPosition = Vector3.zero;
                var b = Peca("miolo", s[i].miolo, CB10Pecas.Doce("dentro_" + m.tipo, Color.white, 1)); b.SetParent(g, false); b.localPosition = Vector3.zero;
                m.fatias[i] = g;
            }
        }
        // contorno branco em volta de quem vai cortar
        float alt = 1.28f * h, lar = (m.n - 1) * passo + Mathf.Min(alt, passo * 1.02f + .05f);
        string ch = m.n + "/" + (int)(lar * 100) + "/" + (int)(alt * 100);
        Mesh me;
        if (!aros.TryGetValue(ch, out me) || me == null) aros[ch] = me = Retangulo(lar, alt, Mathf.Min(alt, lar) * .5f);
        m.aro = Placa("contorno", 1, 1, 3105, false, me);
    }
    // separa onde houve corte; o que ninguem cortou cai inteiro
    void Soltar(RitmoGameMode.Nota m)
    {
        m.feito = true;
        Tirar(m.aro); m.aro = null;
        int cortes = 0;
        var grupo = new List<Transform>();
        for (int i = 0; i < m.fatias.Length; i++)
        {
            grupo.Add(m.fatias[i]);
            bool corta = i < m.fatias.Length - 1 && m.corte[m.ini + i];
            if (corta) cortes++;
            if (!corta && i < m.fatias.Length - 1) continue;
            Vector3 c = Vector3.zero;
            foreach (var f in grupo) c += f.position;
            c /= grupo.Count;
            var g = new GameObject("CB10_Pedaco").transform;
            g.SetParent(transform, false); g.position = c;
            foreach (var f in grupo) f.SetParent(g, true);
            float lado = m.n == 1 ? (i == 0 ? -1 : 1) : Mathf.Clamp((c.x - m.go.position.x) / Mathf.Max(.5f, passo), -2, 2);
            if (m.n == 1 && grupo.Count == 2) lado = 0;
            // mira dentro da panela: o tempo da queda decide o empurrao, e quem esta na ponta cai mais para o meio
            float sobe_ = 2.3f + UnityEngine.Random.value * .5f, cai_ = Mathf.Max(.05f, c.y - (piso + YC + .05f)), T = (sobe_ + Mathf.Sqrt(sobe_ * sobe_ + 22f * cai_)) / 11f;
            float borda_ = RX - .85f - (grupo.Count > 1 ? .25f * grupo.Count : 0), tx = CX + Mathf.Clamp(c.x - CX + lado * .22f, -borda_, borda_), tz = ZP + UnityEngine.Random.Range(-.22f, .30f);
            soltos.Add(new Solto { go = g, v = new Vector3((tx - c.x) / T, sobe_, (tz - c.z) / T), gira = new Vector3(-70 - 40 * UnityEngine.Random.value, 0, -lado * 45), vida = 5, cai = true, peso = grupo.Count > 1 ? 1.4f : 1 });
            grupo.Clear();
        }
        Destroy(m.go.gameObject); m.go = null;
        if (cortes > 0) tremor = Mathf.Max(tremor, .012f + .003f * cortes);
    }
    public void Festa(Vector3 p, Color c) { Pingos(p, CB10Pecas.Material((Texture)null, c, .5f), 12, 1.6f); }
    void Pingos(Vector3 p, Material m, int n, float f)
    {
        for (int i = 0; i < n && soltos.Count < 130; i++)
        {
            var g = CB10Pecas.Nova("gota", transform, m);
            g.position = p;
            float e = UnityEngine.Random.Range(.03f, .085f);
            g.localScale = new Vector3(e, e, e);
            soltos.Add(new Solto { go = g, v = new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), UnityEngine.Random.Range(1.6f, 3.6f), UnityEngine.Random.Range(-.9f, .9f)) * f, vida = 1.1f });
        }
    }

    float[] TITULOS = { .3f, 34, 60, 64 };
    public void Marcos(float um, float dois, float tres, float fim_) { TITULOS = new[] { .3f, dois - .4f, tres - .4f, fim_ }; }
    static readonly string[] NOMES = { "t_fase1", "t_fase2", "t_fase3", "t_fim" };
    public void Passo(float t, List<RitmoGameMode.Nota> notas, float alegria)
    {
        float BAT = RitmoGameMode.BAT;
        float dt = Mathf.Min(.1f, Time.unscaledDeltaTime), h = H;
        relogio += dt;
        float comp = t >= 0 ? t / BAT : relogio / BAT, bate = Mathf.Exp(-Mathf.Repeat(comp, 1) * 5f);
        float yc = piso + PALCO + .56f * h;
        if (t >= 0)
            for (int k = 0; k < notas.Count; k++)
            {
                var m = notas[k];
                float f = (m.t - t) / BAT;
                if (f > 5) break;
                if (m.feito) continue;
                if (!m.visto) Nascer(m);
                if (t - m.t > espera) { Soltar(m); continue; }
                // um degrau por batida: chega exatamente no tempo e espera
                float u = Mathf.Max(0, f), chao = Mathf.Floor(u), res = u - chao, deg = chao + Mathf.SmoothStep(0, 1, res / .34f);
                float pousa = Mathf.Exp(-(1 - (res < .34f ? 0 : res)) * 9);
                float amassa = res >= .34f || u <= 0 ? .10f * pousa : -.05f;
                float x = ColunaX(m.ini + (m.n - 1) * .5f);
                m.go.position = new Vector3(x, yc + deg * DEGRAU * Mathf.Lerp(1, .92f, 1 - h), ZD - .42f);
                m.go.localScale = new Vector3(1 + amassa * .4f, 1 - amassa, 1 + amassa * .4f);
                m.go.rotation = Quaternion.Euler(0, 0, m.n == 1 ? 7 * Mathf.Sin(relogio * 5 + k) : 1.2f * Mathf.Sin(relogio * 4 + k));
                // o contorno aparece duas batidas antes e fecha quando chega a hora
                float z = f > 2.2f ? 0 : Mathf.Clamp01((2.2f - f) * 6) * (1 + .16f * Mathf.Clamp01(f - .15f) + .05f * bate);
                Mostrar(m.aro, new Vector3(x, yc, ZD - .85f), z);
                // branco: prepare; amarelo: na proxima batida; verde: agora
                m.aro.GetComponent<MeshRenderer>().sharedMaterial = Mat(f > 1.02f ? "contorno" : f > .30f ? "contorno_a" : "contorno_v", 3105, false);
            }

        for (int i = soltos.Count - 1; i >= 0; i--)
        {
            var s = soltos[i];
            s.t += dt; s.v.y -= 11f * dt;
            s.go.position += s.v * dt;
            s.go.rotation = Quaternion.Euler(s.gira * dt) * s.go.rotation;
            var p = s.go.position;
            if (s.cai && p.y < piso + YC + .05f && s.v.y < 0)
            {
                // mergulho no chocolate
                s.cai = false; s.t = 0; s.vida = .45f; s.v = new Vector3(s.v.x * .2f, -1.0f, 0); s.gira *= .3f;
                Pingos(new Vector3(p.x, piso + YC + .08f, p.z), gota, s.peso > 1 ? 9 : 6, s.peso);
                Ondular(new Vector3(p.x, 0, p.z), s.peso);
            }
            else if (!s.cai && s.go.childCount > 0) s.v.y += 11f * dt;      // ja afundando devagar
            if (s.t > s.vida || p.y < piso - 1.5f) { Destroy(s.go.gameObject); soltos.RemoveAt(i); }
        }
        Calda(dt);

        if (t >= 0 && fase < TITULOS.Length && t > TITULOS[fase]) { titulo.GetComponent<MeshRenderer>().sharedMaterial = Mat(NOMES[fase], 3400, true); fase++; tTitulo = 0; }
        tTitulo += dt;
        float zt = tTitulo < .16f ? tTitulo / .16f * 1.12f : tTitulo < .26f ? 1.12f - (tTitulo - .16f) * 1.2f : tTitulo < 1.7f ? 1 : Mathf.Max(0, 1 - (tTitulo - 1.7f) * 6);
        Vector3 o = camPos + cam.forward * 6f;
        Mostrar(titulo, o + cam.up * .75f, zt);
        Mostrar(dica, o + cam.up * .05f, t < 0 ? 1 : Mathf.Clamp01((3.6f - t) * 5));
        tremor = Mathf.Max(0, tremor - dt * .2f);
        cam.position = camPos + UnityEngine.Random.insideUnitSphere * tremor;
    }
    void Ondular(Vector3 p, float f)
    {
        if (ondas.Count > 11) ondas.RemoveAt(0);
        ondas.Add(new Onda { t = 0, tam = f, go = null });
        ultimo[(vezO++) % 12] = new Vector4(p.x - CX, p.z - ZP, relogio, f);
    }
    readonly Vector4[] ultimo = new Vector4[12]; int vezO;
    void Calda(float dt)
    {
        for (int i = 0; i < cv0.Length; i++)
        {
            var p = cv0[i];
            float y = .018f * Mathf.Sin(p.x * 2.1f + relogio * 1.7f) + .014f * Mathf.Sin(p.z * 3.7f - relogio * 1.3f + p.x);
            for (int k = 0; k < 12; k++)
            {
                float a = relogio - ultimo[k].z;
                if (ultimo[k].w == 0 || a > 1.3f) continue;
                float dx = p.x - ultimo[k].x, dz = p.z - ultimo[k].y, r = Mathf.Sqrt(dx * dx + dz * dz), q = r - a * 2.6f;
                if (q < 1 && q > -1) y += .10f * ultimo[k].w * Mathf.Exp(-q * q * 14) * Mathf.Cos(q * 9) * (1 - a / 1.3f);
            }
            cv1[i] = new Vector3(p.x, y, p.z);
            uv1[i] = uv0[i] + new Vector2(relogio * .02f + .02f * Mathf.Sin(p.z * 2 + relogio), relogio * .012f);
        }
        calda.vertices = cv1; calda.uv = uv1; calda.RecalculateNormals();
    }
}

// cartao de cada jogador: pontos em cima; otimo, bom e erro embaixo
public class CB10Cartao
{
    readonly Transform fundo, topo, coroa;
    readonly Transform[] num = new Transform[4];
    readonly int[] visto = { -1, -1, -1, -1 };
    readonly float[] salto = new float[4];
    readonly float w; float tCoroa;
    const float PROP = .70f;
    public CB10Cartao(CB10Cozinha c, Color cor, float largura)
    {
        w = largura;
        fundo = c.PlacaCor("cartao", null, Color.white, 3350);
        topo = c.PlacaCor("cartao_cor", null, new Color(cor.r * .92f, cor.g * .92f, cor.b * .92f), 3351);
        coroa = c.PlacaCor("coroa", null, Color.white, 3353);
        for (int i = 0; i < 4; i++) num[i] = c.PlacaCor("numeros", new Mesh(), Color.white, 3352);
        foreach (var x in new[] { fundo, topo, coroa, num[0], num[1], num[2], num[3] }) x.localScale = new Vector3(.0001f, .0001f, .0001f);
    }
    // numero feito de quadradinhos da figura "numeros"; altura 1, centrado
    public static void Escrever(Mesh m, string s)
    {
        const float L = .60f;
        int n = s.Length;
        var p = new Vector3[n * 4]; var u = new Vector2[n * 4]; var c = new Color[n * 4]; var t = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            float x = (i - n * .5f) * L, k = (s[i] == '/' ? 10 : s[i] - '0') / 11f;
            p[i * 4] = new Vector3(x, -.5f, 0); p[i * 4 + 1] = new Vector3(x + L, -.5f, 0); p[i * 4 + 2] = new Vector3(x, .5f, 0); p[i * 4 + 3] = new Vector3(x + L, .5f, 0);
            u[i * 4] = new Vector2(k, 0); u[i * 4 + 1] = new Vector2(k + 1 / 11f, 0); u[i * 4 + 2] = new Vector2(k, 1); u[i * 4 + 3] = new Vector2(k + 1 / 11f, 1);
            for (int q = 0; q < 4; q++) c[i * 4 + q] = Color.white;
            t[i * 6] = i * 4; t[i * 6 + 1] = i * 4 + 2; t[i * 6 + 2] = i * 4 + 1; t[i * 6 + 3] = i * 4 + 1; t[i * 6 + 4] = i * 4 + 2; t[i * 6 + 5] = i * 4 + 3;
        }
        m.Clear();
        m.vertices = p; m.uv = u; m.colors = c; m.triangles = t;
        m.RecalculateBounds();
    }
    public void Passo(float dt, CB10Cozinha c, Vector3 pos, int pontos, int otimo, int bom, int erro, bool lider)
    {
        float h = w * PROP;
        Vector3 o = c.NaTela(pos.x, -3.36f + h * .5f), X = c.Tela * new Vector3(1, 0, 0), Y = c.Tela * new Vector3(0, 1, 0), Z = c.Tela * new Vector3(0, 0, -.01f);
        Por(fundo, o, c.Tela, w, h); Por(topo, o + Z, c.Tela, w, h);
        var v = new[] { pontos, otimo, bom, erro };
        for (int i = 0; i < 4; i++)
        {
            if (v[i] != visto[i]) { Escrever(c.MalhaDe(num[i]), v[i].ToString()); if (visto[i] >= 0) salto[i] = 1; visto[i] = v[i]; }
            salto[i] = Mathf.Max(0, salto[i] - dt * 5);
            float e = 1 + .35f * salto[i], a = (i == 0 ? .40f : .235f) * h * e;
            Vector3 q = i == 0 ? o + Y * (h * .235f) : o + X * (w * .305f * (i - 2)) - Y * (h * .325f);
            Por(num[i], q + Z * 2, c.Tela, a, a);
        }
        tCoroa += ((lider ? 1 : 0) - tCoroa) * (1 - Mathf.Exp(-dt * 10));
        float k = w * .30f * tCoroa;
        Por(coroa, o + Y * (h * .5f + w * .07f) + Z * 3, c.Tela, k, k * .72f);
    }
    static void Por(Transform t, Vector3 p, Quaternion r, float w, float h) { t.position = p; t.rotation = r; t.localScale = w < .01f ? new Vector3(.0001f, .0001f, .0001f) : new Vector3(w, h, 1); }
}

// musica propria do modo: a base vem pronta e os cortes da partida tocam a melodia, cravados na batida
public class CB10Trilha
{
    public readonly int bpm;
    readonly int[] compasso; readonly int[][] tons; readonly int grave;
    readonly short[][] nota, eco, madeira, golpe; readonly short[] fundo;
    static short[] Ler(Stream s) { int n = CB10Pecas.Int(s); var b = CB10Pecas.Bytes(s, n * 2); var r = new short[n]; Buffer.BlockCopy(b, 0, r, 0, n * 2); return r; }
    public CB10Trilha()
    {
        using (Stream s = new FileStream(Application.streamingAssetsPath + "/CakeBash10/musica.dat", FileMode.Open, FileAccess.Read))
        {
            bpm = CB10Pecas.Int(s);
            compasso = new int[CB10Pecas.Int(s)];
            int ac = CB10Pecas.Int(s);
            for (int i = 0; i < compasso.Length; i++) compasso[i] = CB10Pecas.Int(s);
            tons = new int[ac][];
            for (int i = 0; i < ac; i++) { tons[i] = new int[CB10Pecas.Int(s)]; for (int k = 0; k < tons[i].Length; k++) tons[i][k] = CB10Pecas.Int(s); }
            grave = CB10Pecas.Int(s);
            int n = CB10Pecas.Int(s);
            nota = new short[n][]; eco = new short[n][]; madeira = new short[2][]; golpe = new short[ac][];
            for (int i = 0; i < n; i++) nota[i] = Ler(s);
            for (int i = 0; i < n; i++) eco[i] = Ler(s);
            for (int i = 0; i < 2; i++) madeira[i] = Ler(s);
            for (int i = 0; i < ac; i++) golpe[i] = Ler(s);
            fundo = Ler(s);
        }
    }
    static void Somar(float[] m, short[] x, float t, float g, float lado)
    {
        int a = (int)(t * 44100) * 2;
        if (a < 0) return;
        float e = g * Mathf.Clamp01(1 - lado), d = g * Mathf.Clamp01(1 + lado);
        for (int i = 0; i < x.Length && a + 1 < m.Length; i++, a += 2) { m[a] += x[i] * e; m[a + 1] += x[i] * d; }
    }
    // aviso duas batidas e uma batida antes; na hora, a nota cheia. da esquerda para a direita a nota sobe
    public short[] Misturar(List<RitmoGameMode.Nota> notas, int N, float bat)
    {
        var m = new float[fundo.Length];
        for (int i = 0; i < m.Length; i++) m[i] = fundo[i];
        foreach (var x in notas)
        {
            float b = x.t / bat;
            int c = compasso[Mathf.Clamp((int)(b / 4 + .01f), 0, compasso.Length - 1)];
            var t = tons[c];
            if (x.n == N)
            {
                Somar(m, madeira[0], x.t - 2 * bat, .34f, 0); Somar(m, madeira[1], x.t - bat, .44f, 0);
                Somar(m, golpe[c], x.t, .62f, 0);
                Somar(m, nota[t[t.Length - 1] - grave], x.t, .30f, .2f);
                continue;
            }
            bool fino = Mathf.Abs(b * 2 - Mathf.Round(b * 2)) > .01f;
            for (int k = 0; k < (x.n > 1 ? 2 : 1); k++)
            {
                int col = k == 0 ? x.ini : x.ini + x.n - 1;
                float onde = col / (float)Mathf.Max(1, N - 1);
                int p = t[Mathf.RoundToInt(onde * (t.Length - 1))] - grave;
                float lado = (onde - .5f) * .7f, g = x.n > 1 ? .75f : 1;
                if (!fino) Somar(m, eco[p], x.t - 2 * bat, .13f * g, lado);
                Somar(m, eco[p], x.t - bat, .22f * g, lado);
                Somar(m, nota[p], x.t, .55f * g, lado);
            }
        }
        var r = new short[m.Length];
        for (int i = 0; i < m.Length; i++)
        {
            // limita sem estalar
            float v = m[i] / 32768f, a = v < 0 ? -v : v;
            if (a > .7f) { a = .7f + .29f * (1 - 1 / (1 + (a - .7f) / .29f)); v = v < 0 ? -a : a; }
            r[i] = (short)(v * 32767);
        }
        return r;
    }
}
