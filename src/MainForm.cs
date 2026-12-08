using System;
using System.Drawing;
using System.Windows.Forms;

namespace FolderKolor
{
    sealed class MainForm : Form
    {
        readonly Label status;
        readonly Button installButton;
        readonly Button uninstallButton;

        public MainForm()
        {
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

            Label how = new Label();
            how.Text =
                "Cómo se usa:\n" +
                "1.  Pulsa «Instalar» (no necesita permisos de administrador).\n" +
                "2.  Clic derecho sobre una carpeta → «Mostrar más opciones» → «Color de carpeta».\n" +
                "     Atajo: selecciona la carpeta y pulsa Shift + F10.\n" +
                "3.  Elige la prioridad. «Quitar color» la deja como estaba.";
            how.Location = new Point(25, 198);
            how.Size = new Size(515, 104);
            Controls.Add(how);

            status = new Label();
            status.Font = new Font("Segoe UI Semibold", 9.75f);
            status.Location = new Point(25, 310);
            status.Size = new Size(515, 24);
            Controls.Add(status);

            installButton = new Button();
            installButton.Location = new Point(25, 348);
            installButton.Size = new Size(210, 38);
            installButton.Click += OnInstall;
            Controls.Add(installButton);

            uninstallButton = new Button();
            uninstallButton.Text = "Desinstalar";
            uninstallButton.Location = new Point(247, 348);
            uninstallButton.Size = new Size(140, 38);
            uninstallButton.Click += OnUninstall;
            Controls.Add(uninstallButton);

            AcceptButton = installButton;
            RefreshState();
        }

        void RefreshState()
        {
            bool installed = Installer.IsInstalled;
            status.Text = installed ? "● Instalado — el menú «Color de carpeta» está activo."
                                    : "○ No instalado todavía.";
            status.ForeColor = installed ? Color.FromArgb(46, 125, 50) : Color.FromArgb(120, 120, 120);
            installButton.Text = installed ? "Reinstalar / actualizar" : "Instalar";
            uninstallButton.Enabled = installed;
        }

        void OnInstall(object sender, EventArgs e)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                Installer.Install();
                Cursor = Cursors.Default;
                MessageBox.Show(this, Installer.InstalledMessage, Program.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default;
                MessageBox.Show(this, "No se pudo instalar:\n" + ex.Message, Program.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            RefreshState();
        }

        void OnUninstall(object sender, EventArgs e)
        {
            if (MessageBox.Show(this, Installer.UninstallQuestion, Program.Name,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                Cursor = Cursors.WaitCursor;
                bool runningFromInstall = Application.ExecutablePath.StartsWith(
                    AppPaths.InstallDir + "\\", StringComparison.OrdinalIgnoreCase);
                Installer.Uninstall();
                Cursor = Cursors.Default;
                MessageBox.Show(this, "Folder Kolor se desinstaló correctamente.", Program.Name,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                if (runningFromInstall) { Close(); return; }
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default;
                MessageBox.Show(this, "No se pudo desinstalar:\n" + ex.Message, Program.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            RefreshState();
        }
    }
}
