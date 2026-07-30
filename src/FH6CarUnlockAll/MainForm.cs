using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using FH6CarUnlockAll.Core;

namespace FH6CarUnlockAll;

internal sealed class MainForm : Form
{
    private readonly Label _gameStatus;
    private readonly CheckBox _backupConfirmed;
    private readonly Button _refreshButton;
    private readonly Button _grantButton;
    private readonly Button _copyLogButton;
    private readonly TextBox _logBox;
    private readonly System.Windows.Forms.Timer _pollTimer;

    private bool _busy;

    public MainForm()
    {
        Text = "FH6 Car Unlock All";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(720, 640);
        ClientSize = new Size(780, 638);
        Font = new Font("Segoe UI", 10f);
        BackColor = Color.FromArgb(19, 22, 28);
        ForeColor = Color.White;

        var title = new Label
        {
            Text = "FH6 Car Unlock All",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 22f, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(28, 22),
        };

        var subtitle = new Label
        {
            Text = "Ajoute uniquement les voitures absentes de ton garage.",
            AutoSize = true,
            ForeColor = Color.Gainsboro,
            Location = new Point(31, 70),
        };

        var warningPanel = new Panel
        {
            Location = new Point(30, 108),
            Size = new Size(720, 94),
            BackColor = Color.FromArgb(45, 37, 22),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
        };

        var warning = new Label
        {
            Text =
                "À utiliser hors ligne. Fais une copie de ta sauvegarde FH6 avant de continuer.\r\n" +
                "L'outil ignore les CarId déjà présents dans Profile0_Career_Garage et ceux déjà en attente.",
            Location = new Point(14, 13),
            Size = new Size(688, 62),
            ForeColor = Color.FromArgb(255, 220, 145),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
        };
        warningPanel.Controls.Add(warning);

        _gameStatus = new Label
        {
            Text = "FH6 : recherche…",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 11f, FontStyle.Bold),
            Location = new Point(31, 224),
            ForeColor = Color.Silver,
        };

        _refreshButton = NewButton("Détecter FH6", new Point(30, 258), new Size(150, 40));
        _refreshButton.Click += (_, _) => RefreshGameStatus();

        _backupConfirmed = new CheckBox
        {
            Text = "J'ai sauvegardé ma sauvegarde et FH6 est hors ligne.",
            Location = new Point(202, 266),
            AutoSize = true,
            ForeColor = Color.White,
        };
        _backupConfirmed.CheckedChanged += (_, _) => UpdateGrantButton();

        _grantButton = NewButton(
            "UNLOCK ALL CARS",
            new Point(30, 318),
            new Size(430, 52));
        _grantButton.Font = new Font("Segoe UI Semibold", 11f, FontStyle.Bold);
        _grantButton.Enabled = false;
        _grantButton.Click += async (_, _) => await GrantAsync();

        _copyLogButton = NewButton("Copier le journal", new Point(478, 318), new Size(160, 52));
        _copyLogButton.Click += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_logBox.Text))
                Clipboard.SetText(_logBox.Text);
        };

        _logBox = new TextBox
        {
            Location = new Point(30, 392),
            Size = new Size(720, 184),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Color.FromArgb(10, 12, 16),
            ForeColor = Color.FromArgb(210, 230, 220),
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Consolas", 9.5f),
        };

        var privacy = new Label
        {
            Text = "Aucune télémétrie • aucun updater • journal non écrit sur le disque",
            AutoSize = true,
            ForeColor = Color.FromArgb(145, 155, 170),
            Location = new Point(31, 592),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };

        Controls.Add(title);
        Controls.Add(subtitle);
        Controls.Add(warningPanel);
        Controls.Add(_gameStatus);
        Controls.Add(_refreshButton);
        Controls.Add(_backupConfirmed);
        Controls.Add(_grantButton);
        Controls.Add(_copyLogButton);
        Controls.Add(_logBox);
        Controls.Add(privacy);

        _pollTimer = new System.Windows.Forms.Timer { Interval = 2000 };
        _pollTimer.Tick += (_, _) =>
        {
            if (!_busy)
                RefreshGameStatus();
        };
        _pollTimer.Start();

        Shown += (_, _) => RefreshGameStatus();
    }

    private static Button NewButton(string text, Point location, Size size)
    {
        return new Button
        {
            Text = text,
            Location = location,
            Size = size,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(55, 95, 155),
            ForeColor = Color.White,
            FlatAppearance =
            {
                BorderColor = Color.FromArgb(80, 130, 200),
                MouseOverBackColor = Color.FromArgb(65, 110, 178),
            },
        };
    }

    private void RefreshGameStatus()
    {
        var process = Process.GetProcessesByName(GameMemory.ProcessName).FirstOrDefault();
        try
        {
            if (process is null)
            {
                _gameStatus.Text = "FH6 : non détecté";
                _gameStatus.ForeColor = Color.FromArgb(235, 125, 125);
            }
            else
            {
                _gameStatus.Text = $"FH6 : détecté — PID {process.Id}";
                _gameStatus.ForeColor = Color.FromArgb(115, 225, 155);
            }
        }
        finally
        {
            process?.Dispose();
        }

        UpdateGrantButton();
    }

    private void UpdateGrantButton()
    {
        _grantButton.Enabled = !_busy && IsGameRunning() && _backupConfirmed.Checked;
        _refreshButton.Enabled = !_busy;
        _backupConfirmed.Enabled = !_busy;
    }

    private static bool IsGameRunning()
    {
        var processes = Process.GetProcessesByName(GameMemory.ProcessName);
        try
        {
            return processes.Length > 0;
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }
    }

    private async Task GrantAsync()
    {
        _busy = true;
        UpdateGrantButton();
        AppendLog("Début de l'opération.");

        try
        {
            await Task.Run(() =>
            {
                using var memory = new GameMemory();

                AppendLogThreadSafe("Connexion à ForzaHorizon6.exe…");
                memory.Attach();
                AppendLogThreadSafe($"Attaché au processus FH6 (PID {memory.ProcessId}).");

                var sql = new SqlExecutor(memory);
                AppendLogThreadSafe("Recherche de la base SQL en mémoire…");
                sql.Resolve();
                AppendLogThreadSafe("Base SQL résolue.");

                var grant = new GrantService(sql);
                grant.GrantMissingCars(AppendLogThreadSafe);
            });

            AppendLog("Terminé : toutes les voitures manquantes ont été mises dans la file de grant.");
            AppendLog("Ouvre/ferme l'Autoshow ou redémarre FH6 si elles n'apparaissent pas immédiatement.");

            MessageBox.Show(
                this,
                "Les grants des voitures manquantes ont été ajoutés.\r\n\r\n" +
                "FH6 crée lui-même les vraies entrées du garage. Redémarre le jeu si nécessaire.",
                "Opération terminée",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            AppendLog("ERREUR : " + exception.Message);
            MessageBox.Show(
                this,
                exception.Message,
                "Échec",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            _busy = false;
            RefreshGameStatus();
        }
    }

    private void AppendLogThreadSafe(string text)
    {
        if (InvokeRequired)
        {
            BeginInvoke((Action)(() => AppendLog(text)));
            return;
        }

        AppendLog(text);
    }

    private void AppendLog(string text)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {text}";
        _logBox.AppendText(line + Environment.NewLine);
    }
}
