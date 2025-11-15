using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.ProcessBuilder;
using CmlLib.Core.Version;
using McLauncherCachones;
using System;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MiLauncher
{
    public partial class Form1 : Form
    {
        private Button launchButton;
        private Label statusLabel;
        private TextBox textBoxLogs;
        private ComboBox versionComboBox;
        private MinecraftLauncher launcher;
        public Form1()
        {
            InitializeComponent(); // Este método debe crear los controles manualmente
            LoadVersionsAsync();
        }

        private void InitializeComponent()
        {
            usernameBox = new TextBox();
            versionComboBox = new ComboBox();
            launchButton = new Button();
            statusLabel = new Label();
            textBoxLogs = new TextBox();
            SuspendLayout();
            // 
            // usernameBox
            // 
            usernameBox.Font = new Font("Tahoma", 13.8F, FontStyle.Regular, GraphicsUnit.Point, 0);
            usernameBox.Location = new Point(556, 531);
            usernameBox.Name = "usernameBox";
            usernameBox.PlaceholderText = "Username";
            usernameBox.ScrollBars = ScrollBars.Horizontal;
            usernameBox.Size = new Size(190, 35);
            usernameBox.TabIndex = 0;
            usernameBox.TextChanged += usernameBox_TextChanged;
            // 
            // versionComboBox
            // 
            versionComboBox.Location = new Point(422, 497);
            versionComboBox.Name = "versionComboBox";
            versionComboBox.Size = new Size(462, 28);
            versionComboBox.TabIndex = 1;
            // 
            // launchButton
            // 
            launchButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            launchButton.BackColor = Color.Green;
            launchButton.CausesValidation = false;
            launchButton.Font = new Font("Tahoma", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
            launchButton.ForeColor = SystemColors.ButtonHighlight;
            launchButton.Location = new Point(556, 573);
            launchButton.Name = "launchButton";
            launchButton.Size = new Size(190, 58);
            launchButton.TabIndex = 2;
            launchButton.Text = "Lanzar";
            launchButton.UseVisualStyleBackColor = false;
            launchButton.Click += LaunchButton_Click;
            // 
            // statusLabel
            // 
            statusLabel.Location = new Point(12, 9);
            statusLabel.Name = "statusLabel";
            statusLabel.Size = new Size(100, 23);
            statusLabel.TabIndex = 3;
            statusLabel.Text = "Estado: Cargando versiones...";
            // 
            // textBoxLogs
            // 
            textBoxLogs.BackColor = SystemColors.ActiveCaptionText;
            textBoxLogs.ForeColor = SystemColors.InactiveBorder;
            textBoxLogs.Location = new Point(12, 35);
            textBoxLogs.Multiline = true;
            textBoxLogs.Name = "textBoxLogs";
            textBoxLogs.ReadOnly = true;
            textBoxLogs.ScrollBars = ScrollBars.Vertical;
            textBoxLogs.Size = new Size(1235, 456);
            textBoxLogs.TabIndex = 4;
            textBoxLogs.Text = "Logs:\r\n\r\n";
            // 
            // Form1
            // 
            BackColor = Color.LimeGreen;
            ClientSize = new Size(1259, 643);
            Controls.Add(usernameBox);
            Controls.Add(versionComboBox);
            Controls.Add(launchButton);
            Controls.Add(statusLabel);
            Controls.Add(textBoxLogs);
            Name = "Form1";
            Text = "Minecraft Launcher (con versión seleccionable)";
            Load += Form1_Load;
            ResumeLayout(false);
            PerformLayout();
        }

        public class Profile
        {
            public string name { get; set; }
            public string lastVersionId { get; set; }
            public string gameDir { get; set; }
            public string javaArgs { get; set; }
            public string launcherVisibilityOnGameClose { get; set; }
        }

        public class LauncherProfileRoot
        {
            public Dictionary<string, Profile> profiles { get; set; }
            public string selectedProfile { get; set; }
        }
        public static (string username, string lastVersion) LoadFromLauncherProfiles()
        {
            try
            {
                string profilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft", "launcher_profiles.json");

                if (!File.Exists(profilePath))
                    return ("", "");

                string json = File.ReadAllText(profilePath);
                var launcherProfiles = JsonSerializer.Deserialize<LauncherProfileRoot>(json);

                if (launcherProfiles == null || launcherProfiles.selectedProfile == null)
                    return ("", "");

                if (!launcherProfiles.profiles.TryGetValue(launcherProfiles.selectedProfile, out var selected))
                    return ("", "");

                return (selected.name ?? "", selected.lastVersionId ?? "");
            }
            catch
            {
                return ("", "");
            }
        }

        private void AppendLog(string log)
        {
            if (textBoxLogs.InvokeRequired)
            {
                textBoxLogs.Invoke(new Action(() => AppendLog(log)));
            }
            else
            {
                textBoxLogs.AppendText(log + Environment.NewLine);
            }
        }
        private async void LoadVersionsAsync()
        {
            try
            {
                var (username, lastVersion) = LoadFromLauncherProfiles();
                if (!string.IsNullOrWhiteSpace(username))
                    usernameBox.Text = username;

                if (!string.IsNullOrWhiteSpace(lastVersion))
                    versionComboBox.SelectedValue = lastVersion;
                var path = new MinecraftPath();
                launcher = new MinecraftLauncher(path);

                launcher.FileProgressChanged += (_, e) =>
                {
                    AppendLog($"Descargando {e.Name} ({e.EventType}) - {e.ProgressedTasks}/{e.TotalTasks} tareas completadas.");
                };
                launcher.ByteProgressChanged += (_, e) =>
                {
                    AppendLog($"Descargando {e.ToRatio() * 100}) - {e.ProgressedBytes}/{e.TotalBytes} bytes descargados.");
                };

                var allVersions = await launcher.GetAllVersionsAsync();
                var filteredVersions = allVersions
                    .Where(v =>
                        v.Type == "release" ||
                        v.Name.Contains("fabric", StringComparison.OrdinalIgnoreCase) ||
                        v.Name.Contains("forge", StringComparison.OrdinalIgnoreCase) ||
                        v.Name.Contains("optifine", StringComparison.OrdinalIgnoreCase)
                     ) 
                    .ToList();
                versionComboBox.Invoke(() =>
                {
                    foreach (var v in filteredVersions)
                        versionComboBox.Items.Add(v.Name);

                    if (versionComboBox.Items.Count > 0)
                        versionComboBox.SelectedIndex = 0;

                    statusLabel.Text = "Estado: Listo para lanzar.";
                });
            }
            catch (Exception ex)
            {
                statusLabel.Text = "Error cargando versiones: " + ex.Message;
            }
        }

        private async void LaunchButton_Click(object sender, EventArgs e)
        {

            string username = usernameBox.Text.Trim();
            string selectedVersion = versionComboBox.SelectedItem?.ToString();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(selectedVersion))
            {
                MessageBox.Show("Por favor, ingresa un nombre de usuario y selecciona una versión.");
                return;
            }


            launchButton.Enabled = false;
            statusLabel.Text = $"Estado: Preparando {selectedVersion}...";

            try
            {

                var launchOptions = new MLaunchOption
                {
                    MaximumRamMb = 4096,
                    Session = MSession.CreateOfflineSession(username)
                };
                string minecraftFolder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + "\\.minecraft";

                LauncherProfiles.CreateOrUpdateProfile(minecraftFolder, selectedVersion, username);

                var process = await launcher.CreateProcessAsync(selectedVersion, launchOptions);
                statusLabel.Text = "Iniciando Minecraft...";
                process.StartInfo.RedirectStandardOutput = true;
                process.StartInfo.RedirectStandardError = true;
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.CreateNoWindow = true;
                process.OutputDataReceived += (s, ev) =>
                {
                    if (!string.IsNullOrEmpty(ev.Data))
                        AppendLog("[OUT] " + ev.Data);
                };

                process.ErrorDataReceived += (s, ev) =>
                {
                    if (!string.IsNullOrEmpty(ev.Data))
                        AppendLog("[ERR] " + ev.Data);
                };
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                statusLabel.Text = "Minecraft iniciado.";

            }
            catch (Exception ex)
            {
                statusLabel.Text = "Error: " + ex.Message;
            }

            launchButton.Enabled = true;
        }

        private void usernameBox_TextChanged(object sender, EventArgs e)
        {

        }
        protected internal TextBox usernameBox;

        private void statusLabel_Click(object sender, EventArgs e)
        {

        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void progressLabel_Click(object sender, EventArgs e)
        {

        }
    }

    // Extensión para poder invocar en UI desde threads distintos (necesario en LoadVersionsAsync)
    public static class ControlExtensions
    {
        public static void Invoke(this Control control, Action action)
        {
            if (control.InvokeRequired)
                control.Invoke(action);
            else
                action();
        }
    }
}