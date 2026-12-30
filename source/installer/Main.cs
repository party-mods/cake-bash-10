using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Cake Bash 10 installer")]
[assembly: AssemblyDescription("Unofficial fan mod for Cake Bash")]
[assembly: AssemblyVersion("1.0.0.0")]

// The installer never carries the game's code: it patches the DLLs of the copy installed on this PC.
static class Nucleo
{
    public static readonly string[] Nomes = { "CakeBashAssembly.dll", "HighTeaFrogAssembly.dll", "RewiredAssembly.dll" };
    static readonly string[] Md5 = { "52f900d2d4025a03d4bd3570baee2f4a", "9cb7df06371c3afac5daaf393cd9b9e2", "76569502a27ded176f05371cf33bcfc4" };
    const string Exe = "CakeBash_Win64_Steam.exe", Dados = "CakeBash_Win64_Steam_Data", Guarda = "CakeBash10_originais";
    public static bool Pt = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt";
    public static string L(string pt, string en) { return Pt ? pt : en; }
    public static bool Serve(string p) { return !string.IsNullOrEmpty(p) && File.Exists(Path.Combine(p, Exe)); }
    static string Hash(string f) { using (var m = MD5.Create()) using (var s = File.OpenRead(f)) return BitConverter.ToString(m.ComputeHash(s)).Replace("-", "").ToLowerInvariant(); }
    static bool Originais(string pasta) { for (int i = 0; i < 3; i++) { string f = Path.Combine(pasta, Nomes[i]); if (!File.Exists(f) || Hash(f) != Md5[i]) return false; } return true; }
    static Stream Rec(string n) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(n); }

    public static string Achar()
    {
        var L = new List<string>();
        foreach (var k in new[] { @"HKEY_CURRENT_USER\Software\Valve\Steam|SteamPath", @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam|InstallPath" })
            try { var q = k.Split('|'); var v = Microsoft.Win32.Registry.GetValue(q[0], q[1], null) as string; if (v != null) L.Add(v.Replace('/', '\\')); } catch (Exception) { }
        L.Add(@"C:\Program Files (x86)\Steam");
        foreach (var s in L.ToArray())
            try
            {
                string vdf = Path.Combine(s, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdf)) foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\"")) L.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
            }
            catch (Exception) { }
        foreach (var s in L) { string p = Path.Combine(s, "steamapps", "common", "CakeBash"); if (Serve(p)) return p; }
        return "";
    }
    static void Conferir(string jogo)
    {
        if (!Serve(jogo)) throw new Exception(L("Essa pasta não tem o Cake Bash.", "Cake Bash was not found in that folder."));
        if (Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Exe)).Length > 0) throw new Exception(L("O Cake Bash está aberto. Feche o jogo e tente de novo.", "Cake Bash is running. Close the game and try again."));
    }
    public static void Instalar(string jogo, Action<string> diz)
    {
        Conferir(jogo);
        string man = Path.Combine(jogo, Dados, "Managed"), str = Path.Combine(jogo, Dados, "StreamingAssets"), guarda = Path.Combine(jogo, Guarda);
        diz(L("Conferindo o jogo...", "Checking the game..."));
        if (Originais(man)) { Directory.CreateDirectory(guarda); foreach (var n in Nomes) File.Copy(Path.Combine(man, n), Path.Combine(guarda, n), true); }
        else if (!Originais(guarda))
            throw new Exception(L("Esta versão do Cake Bash não é a que o mod conhece.\n\nNa Steam: botão direito no jogo > Propriedades > Arquivos instalados > Verificar integridade. Depois rode o instalador de novo.\n\nSe continuar, o jogo foi atualizado e o mod precisa de uma versão nova. Nada foi mudado.",
                "This Cake Bash version is not the one the mod was made for.\n\nIn Steam: right-click the game > Properties > Installed Files > Verify integrity. Then run this installer again.\n\nIf it still fails, the game was updated and the mod needs a new version. Nothing was changed."));
        string tmp = Path.Combine(Path.GetTempPath(), "CakeBash10_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            using (var z = new ZipArchive(Rec("carga.zip"), ZipArchiveMode.Read))
            {
                string dll = Path.Combine(tmp, "CakeBash10.dll"), saida = Path.Combine(tmp, "out");
                using (var a = z.GetEntry("CakeBash10.dll").Open()) using (var b = File.Create(dll)) a.CopyTo(b);
                diz(L("Preparando os arquivos do jogo...", "Patching your game files..."));
                if (Patcher.Rodar(new[] { guarda, dll, saida, man }) != 0) throw new Exception(L("O ajuste do jogo falhou. Nada foi mudado.", "Patching failed. Nothing was changed."));
                string alvo = Path.Combine(str, "CakeBash10"); Directory.CreateDirectory(alvo);
                // arquivos de versoes antigas que nao sao mais usados
                foreach (var v in new[] { "ingles.dat", "ingles2.dat", "ingles3.dat", "tutorial.dat" }) { string x = Path.Combine(alvo, v); if (File.Exists(x)) File.Delete(x); }
                int i = 0;
                foreach (var e in z.Entries)
                {
                    if (!e.FullName.StartsWith("CakeBash10/") || e.Name == "") continue;
                    diz(L("Copiando ", "Copying ") + ++i + "/" + (z.Entries.Count - 3) + "...");
                    using (var a = e.Open()) using (var b = File.Create(Path.Combine(alvo, e.Name))) a.CopyTo(b);
                }
                foreach (var f in Directory.GetFiles(saida, "*.dll")) File.Copy(f, Path.Combine(man, Path.GetFileName(f)), true);
                string cfg = Path.Combine(jogo, "CakeBash10.txt");
                if (!File.Exists(cfg)) using (var a = z.GetEntry(Pt ? "cfg_pt.txt" : "cfg_en.txt").Open()) using (var b = File.Create(cfg)) a.CopyTo(b);
            }
        }
        finally { try { Directory.Delete(tmp, true); } catch (Exception) { } }
        diz(L("Pronto! Pode abrir o jogo.", "Done! You can start the game."));
    }
    public static void Remover(string jogo, Action<string> diz)
    {
        Conferir(jogo);
        string man = Path.Combine(jogo, Dados, "Managed"), guarda = Path.Combine(jogo, Guarda);
        if (!Originais(man))
        {
            if (!Originais(guarda)) throw new Exception(L("Não achei os arquivos originais guardados. Use \"Verificar integridade\" na Steam.", "The original files backup was not found. Use \"Verify integrity\" in Steam."));
            foreach (var n in Nomes) File.Copy(Path.Combine(guarda, n), Path.Combine(man, n), true);
        }
        string x = Path.Combine(man, "CakeBash10.dll"); if (File.Exists(x)) File.Delete(x);
        x = Path.Combine(jogo, Dados, "StreamingAssets", "CakeBash10"); if (Directory.Exists(x)) Directory.Delete(x, true);
        diz(L("Mod removido. O jogo está como o original.", "Mod removed. The game is back to the original."));
    }
}
class Janela : Form
{
    readonly TextBox pasta = new TextBox(); readonly Label estado = new Label(); readonly Button por = new Button(), tirar = new Button(), achar = new Button();
    public Janela()
    {
        Text = "Cake Bash 10"; ClientSize = new Size(560, 270); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; Font = new Font("Segoe UI", 10); BackColor = Color.FromArgb(255, 240, 248);
        var t = new Label { Text = "Cake Bash 10", Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = Color.FromArgb(139, 79, 184), Location = new Point(18, 12), AutoSize = true };
        var d = new Label { Text = Nucleo.L("Mod de fã, não oficial. Até 10 jogadores, 6 modos e 3 doces novos, em 11 idiomas.", "Unofficial fan mod. Up to 10 players, 6 new modes and 3 new cakes, in 11 languages."), Location = new Point(22, 58), Size = new Size(520, 24) };
        var p = new Label { Text = Nucleo.L("Pasta do jogo:", "Game folder:"), Location = new Point(22, 92), AutoSize = true };
        pasta.SetBounds(24, 116, 410, 26); pasta.Text = Nucleo.Achar();
        achar.SetBounds(442, 115, 96, 28); achar.Text = Nucleo.L("Procurar", "Browse"); achar.Click += delegate { using (var f = new FolderBrowserDialog()) if (f.ShowDialog(this) == DialogResult.OK) pasta.Text = f.SelectedPath; };
        por.SetBounds(24, 160, 250, 44); por.Text = Nucleo.L("Instalar", "Install"); por.BackColor = Color.FromArgb(249, 139, 196); por.ForeColor = Color.White; por.FlatStyle = FlatStyle.Flat; por.Font = new Font("Segoe UI", 12, FontStyle.Bold); por.Click += delegate { Rodar(Nucleo.Instalar); };
        tirar.SetBounds(288, 160, 250, 44); tirar.Text = Nucleo.L("Remover o mod", "Uninstall"); tirar.FlatStyle = FlatStyle.Flat; tirar.Click += delegate { Rodar(Nucleo.Remover); };
        estado.SetBounds(24, 218, 514, 40); estado.Text = pasta.Text == "" ? Nucleo.L("Não achei o jogo sozinho: clique em Procurar.", "Could not find the game: click Browse.") : "";
        Controls.AddRange(new Control[] { t, d, p, pasta, achar, por, tirar, estado });
        Shown += delegate { Updater.Start(this, "cake-bash-10", "CakeBash10-Installer.exe", Nucleo.Pt, () => por.Enabled, m => { por.Enabled = tirar.Enabled = achar.Enabled = m == null; estado.Text = m ?? ""; }); };
    }
    void Rodar(Action<string, Action<string>> o)
    {
        string j = pasta.Text.Trim(); por.Enabled = tirar.Enabled = achar.Enabled = false;
        var th = new Thread(delegate ()
        {
            string erro = null;
            try { o(j, m => BeginInvoke((Action)(() => estado.Text = m))); }
            catch (UnauthorizedAccessException) { erro = Nucleo.L("O Windows não deixou gravar na pasta do jogo. Clique com o botão direito no instalador e escolha \"Executar como administrador\".", "Windows did not allow writing to the game folder. Right-click the installer and choose \"Run as administrator\"."); }
            catch (Exception e) { erro = e.Message; }
            BeginInvoke((Action)(() => { por.Enabled = tirar.Enabled = achar.Enabled = true; if (erro != null) { estado.Text = Nucleo.L("Não deu certo.", "It did not work."); MessageBox.Show(this, erro, "Cake Bash 10", MessageBoxButtons.OK, MessageBoxIcon.Warning); } }));
        });
        th.IsBackground = true; th.Start();
    }
}
static class Inicio
{
    [STAThread]
    static int Main(string[] a)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            if (!e.Name.StartsWith("Mono.Cecil,")) return null;
            using (var r = Assembly.GetExecutingAssembly().GetManifestResourceStream("Mono.Cecil.dll")) { var b = new byte[r.Length]; int k = 0; while (k < b.Length) k += r.Read(b, k, b.Length - k); return Assembly.Load(b); }
        };
        if (a.Length == 2 && (a[0] == "/install" || a[0] == "/uninstall"))
        {
            try { if (a[0] == "/install") Nucleo.Instalar(a[1], Console.WriteLine); else Nucleo.Remover(a[1], Console.WriteLine); return 0; }
            catch (Exception e) { Console.WriteLine(e.Message); return 1; }
        }
        Application.EnableVisualStyles(); Application.Run(new Janela()); return 0;
    }
}
