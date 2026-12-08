using System;
using System.Drawing;
using System.Windows.Forms;

namespace FolderKolor
{
    sealed class MainForm : Form
    {
        enum Mode
        {
            Packaged,   // abierto desde la extensión instalada (Store o GitHub)
            Extension,  // Windows 11 con el paquete incrustado: instala la extensión
            Classic     // Windows 10 (o sin paquete): menú clásico del registro
        }

        readonly Mode mode;
        readonly Label how;
        readonly Label status;
        readonly Button primaryButton;
        readonly Button secondaryButton;

        public MainForm()
        {
            mode = PackageInfo.IsPackaged ? Mode.Packaged
                 : ExtensionSetup.IsAvailable ? Mode.Extension
                 : Mode.Classic;

            Text = Program.Name;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9.75f);
            ClientSize = new Size(560, 410);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Label title = new Label();
            title.Text = Program.Name;
            title.Font = new Font("Segoe UI Semibold", 20f);
            title.AutoSize = true;
            title.Location = new Point(22, 16);
            Controls.Add(title);

            Label version = new Label();
            version.Text = "v" + Program.Version;
            version.ForeColor = Color.FromArgb(140, 140, 140);
            version.AutoSize = true;
            version.Location = new Point(196, 31);
            Controls.Add(version);

            Label subtitle = new Label();
            subtitle.Text = "Dale color a tus carpetas según su prioridad, directo desde el clic derecho.";
            subtitle.ForeColor = Color.FromArgb(90, 90, 90);
            subtitle.Location = new Point(25, 60);
            subtitle.Size = new Size(515, 22);
            Controls.Add(subtitle);

            FlowLayoutPanel preview = new FlowLayoutPanel();
            preview.Location = new Point(20, 94);
            preview.Size = new Size(522, 96);
            preview.WrapContents = false;
            foreach (KolorColor c in Palette.All)
            {
                Panel cell = new Panel();
                cell.Size = new Size(72, 92);
                cell.Margin = new Padding(1, 0, 1, 0);

                PictureBox pic = new PictureBox();
                pic.Image = IconMaker.Render(c.Value, 96);
                pic.SizeMode = PictureBoxSizeMode.Zoom;
                pic.Location = new Point(10, 0);
                pic.Size = new Size(52, 52);
                cell.Controls.Add(pic);

                Label lbl = new Label();
                lbl.Text = c.Priority;
                lbl.TextAlign = ContentAlignment.TopCenter;
                lbl.Location = new Point(0, 54);
                lbl.Size = new Size(72, 36);
                cell.Controls.Add(lbl);

                preview.Controls.Add(cell);
            }
            Controls.Add(preview);

            how = new Label();
            how.Location = new Point(25, 198);
            how.Size = new Size(515, 104);
            Controls.Add(how);

            status = new Label();
            status.Font = new Font("Segoe UI Semibold", 9.75f);
            status.Location = new Point(25, 310);
            status.Size = new Size(515, 24);
            Controls.Add(status);

            primaryButton = new Button();
            primaryButton.Location = new Point(25, 348);
            primaryButton.Size = new Size(230, 38);
            primaryButton.Click += OnPrimary;
            Controls.Add(primaryButton);

            secondaryButton = new Button();
            secondaryButton.Location = new Point(267, 348);
            secondaryButton.Size = new Size(170, 38);
            secondaryButton.Click += OnSecondary;
            Controls.Add(secondaryButton);

            AcceptButton = primaryButton;
            RefreshState();
        }

        bool IsInstalled
        {
            get
            {
                switch (mode)
                {
                    case Mode.Packaged: return true;
                    case Mode.Extension: return ExtensionSetup.IsInstalled;
                    default: return Installer.IsInstalled;
                }
            }
        }

        void RefreshState()
        {
            bool installed = IsInstalled;
            const string usage =
                "3.  Elige la prioridad. «Quitar color» la deja como estaba.\n" +
                "     Puedes seleccionar varias carpetas a la vez.";

            switch (mode)
            {
                case Mode.Packaged:
                    how.Text =
                        "Cómo se usa:\n" +
                        "1.  Haz clic derecho sobre una carpeta (o en el fondo de una carpeta abierta).\n" +
                        "2.  Elige «Color de carpeta».\n" + usage +
                        "\n\nPara desinstalar, primero pulsa «Quitar todos los colores».";
                    primaryButton.Text = "Quitar todos los colores";
                    secondaryButton.Text = "Cómo desinstalar";
                    secondaryButton.Enabled = true;
                    break;

                case Mode.Extension:
                    how.Text =
                        "Cómo se usa:\n" +
                        "1.  Pulsa «Instalar». Windows pedirá permiso de administrador una sola vez\n" +
                        "     para confiar en el certificado de Folder Kolor.\n" +
                        "2.  Clic derecho sobre una carpeta → «Color de carpeta».\n" + usage;
                    primaryButton.Text = installed ? "Reinstalar / actualizar" : "Instalar";
                    secondaryButton.Text = "Desinstalar";
                    secondaryButton.Enabled = installed;
                    break;

                default:
                    how.Text =
                        "Cómo se usa:\n" +
                        "1.  Pulsa «Instalar» (no necesita permisos de administrador).\n" +
                        "2.  Clic derecho sobre una carpeta → «Color de carpeta».\n" + usage;
                    primaryButton.Text = installed ? "Reinstalar / actualizar" : "Instalar";
                    secondaryButton.Text = "Desinstalar";
                    secondaryButton.Enabled = installed;
                    break;
            }

            status.Text = installed ? "● Instalado — «Color de carpeta» está en el menú del clic derecho."
                                    : "○ No instalado todavía.";
            status.ForeColor = installed ? Color.FromArgb(46, 125, 50) : Color.FromArgb(120, 120, 120);
        }

        void OnPrimary(object sender, EventArgs e)
        {
            if (mode == Mode.Packaged)
            {
                Run(delegate
                {
                    int n = FolderColorizer.RemoveAll();
                    Info("Se quitó el color de " + n + " carpeta(s).");
                });
                return;
            }

            Run(delegate
            {
                if (mode == Mode.Extension) ExtensionSetup.Install();
                else Installer.Install();
                Info(Installer.InstalledMessage);
            });
        }

        void OnSecondary(object sender, EventArgs e)
        {
            if (mode == Mode.Packaged)
            {
                Info("Para desinstalar Folder Kolor:\n\n" +
                     "1.  Pulsa «Quitar todos los colores» (si no, esas carpetas se quedarán sin icono).\n" +
                     "2.  Ve a Configuración → Aplicaciones → Aplicaciones instaladas → Folder Kolor → Desinstalar.");
                return;
            }

            if (MessageBox.Show(this, Installer.UninstallQuestion, Program.Name,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            bool runningFromInstall = Application.ExecutablePath.StartsWith(
                AppPaths.InstallDir + "\\", StringComparison.OrdinalIgnoreCase);
            bool ok = Run(delegate
            {
                if (mode == Mode.Extension) ExtensionSetup.Uninstall();
                else Installer.Uninstall();
                Info("Folder Kolor se desinstaló correctamente.");
            });
            if (ok && runningFromInstall) Close();
        }

        bool Run(MethodInvoker action)
        {
            UseWaitCursor = true;
            Enabled = false;
            try
            {
                Application.DoEvents();
                action();
                return true;
            }
            catch (OperationCanceledException ex)
            {
                MessageBox.Show(this, ex.Message, Program.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Program.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally
            {
                Enabled = true;
                UseWaitCursor = false;
                if (!IsDisposed) RefreshState();
            }
        }

        void Info(string text)
        {
            UseWaitCursor = false;
            MessageBox.Show(this, text, Program.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
